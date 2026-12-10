using System.Text.Json;
using HarmonyLib;
using ProjectGu;
using ProjectGu.Domain;
using ProjectGu.Hunting;
using ProjectGu.Springs;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static bool Hunting => GenCommandLine.CommandLineArgPassed("guhunting");
    private static string HuntingStatePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "gu-hunting.json");
    private static GuLureProperties HuntingProps => GuLureDeployment.Stock.GetModExtension<GuLureProperties>();
    private sealed record HuntingState(string Spring, string FirstLure, string SecondLure, int Due, int Adults, long Revision,
        string Bait, string Gu = null, int LingerUntil = 0, string LegacyEvent = null);

    private static Building_GuDeployedLure LureAt(Map map, IntVec3 cell) =>
        cell.GetThingList(map).OfType<Building_GuDeployedLure>().SingleOrDefault();

    private static Building_GuDeployedLure LureByEvent(Map map, string key) =>
        map.listerThings.ThingsOfDef(DefDatabase<ThingDef>.GetNamed("GU_DeployedLure"))
            .OfType<Building_GuDeployedLure>().SingleOrDefault(lure => lure.EventKey == key);

    private static WorkGiver_GuDeployLure HuntingGiver =>
        (WorkGiver_GuDeployLure)DefDatabase<WorkGiverDef>.GetNamed("GU_DeployLure").Worker;

    private static Job OrderHuntingLure(Pawn actor, IntVec3 cell)
    {
        var designator = new Designator_GuDeployLure();
        Check(designator.Visible && designator.CanDesignateCell(cell).Accepted, "The native order accepts open ground after research");
        designator.DesignateSingleCell(cell);
        var job = HuntingGiver.JobOnCell(actor, cell);
        Check(job != null && actor.jobs.TryTakeOrderedJob(job), "A colonist accepts the native deployment job");
        return job;
    }

    private static Thing FixtureStack(ThingDef def, int count, Map map, IntVec3 cell)
    {
        Thing stack = ThingMaker.MakeThing(def);
        stack.stackCount = count;
        return GenSpawn.Spawn(stack, cell, map);
    }

    private static void VerifyHuntingCraft(Map map, Pawn actor)
    {
        var research = DefDatabase<ResearchProjectDef>.GetNamed("GU_BasicGuHunting");
        var recipe = DefDatabase<RecipeDef>.GetNamed("GU_MakeAlcoholSoakedLure");
        Check(!research.IsFinished && !recipe.AvailableNow && !new Designator_GuDeployLure().Visible,
            "Research gates the bill and deployment order");
        Find.ResearchManager.FinishProject(research, doCompletionDialog: false);
        Check(research.IsFinished && recipe.AvailableNow && new Designator_GuDeployLure().Visible,
            "Research unlocks crafting and physical deployment");

        var def = DefDatabase<ThingDef>.GetNamed("GU_GuHuntingWorkbench");
        var cell = GenRadial.RadialCellsAround(actor.Position, 16f, false).First(candidate =>
            GenAdj.OccupiedRect(candidate, Rot4.North, def.size).Cells.All(part =>
                part.InBounds(map) && part.Standable(map) && !part.Fogged(map) && part.GetThingList(map).Count == 0)
            && (candidate + IntVec3.South).Standable(map) && actor.CanReach(candidate + IntVec3.South, PathEndMode.OnCell, Danger.None));
        var bench = (Building_WorkTable)GenSpawn.Spawn(def, cell, map);
        bench.SetFaction(Faction.OfPlayer);
        bench.BillStack.AddBill(recipe.MakeNewBill());
        var cloth = FixtureStack(ThingDefOf.Cloth, 6, map, EmptyCargoCell(map, cell, actor, 3));
        var beer = FixtureStack(ThingDefOf.Beer, 2, map, EmptyCargoCell(map, cell, actor, 3));
        var giver = (WorkGiver_DoBill)DefDatabase<WorkGiverDef>.GetNamed("GU_DoBillsGuHunting").Worker;
        var job = giver.JobOnThing(actor, bench, true);
        Check(job?.def == JobDefOf.DoBill && actor.jobs.TryTakeOrderedJob(job), "A native bill claims its inputs");
        TickUntil(() => map.listerThings.ThingsOfDef(GuLureDeployment.Stock).Count > 0, 3500, "Native crafting creates one lure");
        Check(cloth.stackCount == 1 && beer.stackCount == 1
            && map.listerThings.ThingsOfDef(GuLureDeployment.Stock).Sum(item => item.stackCount) == 1,
            "The bill consumes exactly five cloth and one beer");
        bench.BillStack.Clear();
    }

    private static void ExerciseHunting()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        var map = Find.CurrentMap;
        var actors = map.mapPawns.FreeColonistsSpawned.Take(2).ToArray();
        var actor = actors[0];
        var competitor = actors[1];
        Check(HuntingProps is { scentRadius: 10, attractionChance: 0.5f, activeDurationTicks: 60000,
            successfulLingerTicks: 60000, consumeEntireLure: true }, "The production configuration uses one real 50% roll");
        Check(Find.DesignatorManager != null
            && DefDatabase<DesignationCategoryDef>.GetNamed("Orders").AllResolvedDesignators.OfType<Designator_GuDeployLure>().Any(),
            "Architect Orders loads the deployment designator");
        VerifyHuntingCraft(map, actor);

        var stock = map.listerThings.ThingsOfDef(GuLureDeployment.Stock).Single();
        stock.stackCount = 5;
        var springCell = EmptyCargoCell(map, actor.Position, actor, 6);
        var spring = SpawnAwakeningSpring(map, springCell);
        var row = GuIndividualRegistry.ForSpring(spring).CohortFor(LiquorSpecies);
        Check(row?.MatureCount > 1, "The real spring has eligible mature Liquor Worms");
        Check(!spring.parent.GetGizmos().OfType<Command_Action>().Any(command => command.defaultLabel == "Lure Liquor Worm")
            && !spring.parent.GetFloatMenuOptions(actor).Any(option => option.Label.StartsWith("Lure Liquor Worm", StringComparison.Ordinal))
            && spring.parent.GetInspectString().Contains("deploy a compatible Gu lure"),
            "The spring directs players to physical deployment");

        IntVec3 Site() => GenRadial.RadialCellsAround(springCell, 9f, false).First(cell =>
            cell.DistanceToSquared(springCell) >= 16 && GuLureDeployment.CanSetOut(map, cell)
            && cell.GetThingList(map).Count == 0 && actor.CanReach(cell, PathEndMode.OnCell, Danger.None));
        var first = Site();
        var order = OrderHuntingLure(actor, first);
        Check(HuntingGiver.JobOnCell(competitor, first) == null, "A competing pawn cannot reserve the same cell");
        TickUntil(() => actor.carryTracker.CarriedThing?.def == GuLureDeployment.Stock, 1000, "A mortal physically takes one item");
        Check(stock.stackCount == 4 && actor.carryTracker.CarriedThing.stackCount == 1, "The carried item is split from the stack");
        map.designationManager.RemoveDesignation(map.designationManager.DesignationAt(first, GuLureDeployment.Order));
        TickUntil(() => actor.CurJob != order && actor.carryTracker.CarriedThing == null, 1500, "Canceling the order interrupts delivery");
        Check(LureAt(map, first) == null && map.listerThings.ThingsOfDef(GuLureDeployment.Stock).Sum(item => item.stackCount) == 5,
            "Interrupted delivery returns the unset lure to the map");

        var stockItems = map.listerThings.ThingsOfDef(GuLureDeployment.Stock).ToArray();
        foreach (var item in stockItems) item.SetForbidden(true, false);
        new Designator_GuDeployLure().DesignateSingleCell(first);
        Check(HuntingGiver.JobOnCell(actor, first) == null, "Forbidden stock cannot be acquired");
        foreach (var item in stockItems) item.SetForbidden(false, false);
        var blocker = GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.WoodLog), first, map);
        Check(HuntingGiver.JobOnCell(actor, first) == null, "A blocked destination refuses deployment");
        blocker.Destroy();
        map.designationManager.RemoveDesignation(map.designationManager.DesignationAt(first, GuLureDeployment.Order));

        OrderHuntingLure(actor, first);
        TickUntil(() => LureAt(map, first) != null, 2000, "The mortal carries and sets out one lure");
        var firstLure = LureAt(map, first);
        int firstDue = firstLure.ScheduledTick;
        Check(firstLure.GetDirectlyHeldThings().Count == 1 && firstLure.BaitIsPresent
            && map.designationManager.DesignationAt(first, GuLureDeployment.Order) == null
            && !firstLure.ClaimableBy(Faction.OfPlayer).Accepted && !firstLure.DeconstructibleBy(Faction.OfPlayer).Accepted
            && !new Designator_GuDeployLure().CanDesignateCell(first).Accepted, "Deployment keeps the exact item and retires the one-shot order");

        var second = Site();
        Cultivation.GetOrCreate(competitor).LatentAptitude = 63;
        Check(Cultivation.TryAwaken(competitor, out _) && competitor.health.hediffSet.hediffs.OfType<Hediff_Aperture>().Any(),
            "The competing colonist is now a Gu Master");
        OrderHuntingLure(competitor, second);
        TickUntil(() => LureAt(map, second) != null, 2000, "A Gu Master deploys the second lure in the same spring's range");
        var secondLure = LureAt(map, second);
        Check(map.listerThings.ThingsOfDef(GuLureDeployment.Stock).Sum(item => item.stackCount) == 3,
            "Two active lures account for exactly two units of stock");
        File.WriteAllText(HuntingStatePath, JsonSerializer.Serialize(new HuntingState(spring.HabitatId, firstLure.EventKey,
            secondLure.EventKey, firstDue, row.MatureCount, row.Revision, firstLure.StockId)));
        Find.TickManager.DebugSetTicksGame(firstDue - 1);
        AssertNoErrors("hunting new");
        GameDataSaveLoader.SaveGame(SaveName);
        if (GenCommandLine.CommandLineArgPassed("guhuntingreview")) GameDataSaveLoader.SaveGame("hunting-before");
    }

    private static void ResolveHunting()
    {
        var state = JsonSerializer.Deserialize<HuntingState>(File.ReadAllText(HuntingStatePath));
        var map = Find.CurrentMap;
        var spring = HuntingSpring(map, state);
        var row = GuIndividualRegistry.ForSpring(spring).CohortFor(LiquorSpecies);
        var first = LureByEvent(map, state.FirstLure);
        var second = LureByEvent(map, state.SecondLure);
        Check(first is { BaitIsPresent: true } && second is { BaitIsPresent: true } && first.StockId == state.Bait
            && first.ScheduledTick == state.Due && row.Revision == state.Revision,
            $"Fresh process restores both active lures and unused opportunities. First {first?.BaitIsPresent}, {first?.StockId}, "
            + $"due {first?.ScheduledTick}/{state.Due}. Second {second?.BaitIsPresent}. Tick {Now}. Revision {row.Revision}/{state.Revision}.");

        HuntingProps.attractionChance = 1f;
        var schedule = map.GetComponent<GuLureSchedule>();
        schedule.MapComponentTick();
        Check(!first.Destroyed && row.Revision == state.Revision, "The due queue does not resolve before the scheduled tick");
        Find.TickManager.DebugSetTicksGame(second.ScheduledTick);
        schedule.MapComponentTick();
        HuntingProps.attractionChance = 0.5f;
        var record = IndividualRegistry.Records.SingleOrDefault(record => record.CreationEventKey == state.FirstLure);
        var wild = IndividualRegistry.ProjectionOf(record) as Pawn_GuWildProjection;
        Check(first.Destroyed && second is { Destroyed: false, BaitIsPresent: true }
            && second.GetInspectString().Contains("Spent") && !IndividualRegistry.Records.Any(record => record.CreationEventKey == state.SecondLure)
            && wild?.HasLureLinger(map, Now) == true && row.MatureCount == state.Adults - 1 && row.Revision == state.Revision + 1
            && record.CreationEvidence is { Trigger: GuSourceTriggers.PhysicalLure, Settlement: GuAssetSettlement.Settled }
            && record.CreationEvidence.AssetId == state.Bait, "Overlapping successful rolls produce one Gu, one debit and one settled lure");
        File.WriteAllText(HuntingStatePath, JsonSerializer.Serialize(state with { Gu = record.Id, LingerUntil = Now + 60000 }));
        AssertNoErrors("hunting resolution");
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static CompGuSpiritSpring HuntingSpring(Map map, HuntingState state) =>
        map.listerThings.ThingsOfDef(SpringAnchorDef).Select(thing => thing.TryGetComp<CompGuSpiritSpring>())
            .Single(spring => spring.HabitatId == state.Spring);

    private static void FinishHunting()
    {
        var state = JsonSerializer.Deserialize<HuntingState>(File.ReadAllText(HuntingStatePath));
        var map = Find.CurrentMap;
        var spring = HuntingSpring(map, state);
        var row = GuIndividualRegistry.ForSpring(spring).CohortFor(LiquorSpecies);
        var record = IndividualRegistry.Resolve(state.Gu);
        var wild = IndividualRegistry.ProjectionOf(record) as Pawn_GuWildProjection;
        var spent = LureByEvent(map, state.SecondLure);
        Check(wild?.HasLureLinger(map, state.LingerUntil - 1) == true && !wild.HasLureLinger(map, state.LingerUntil)
            && spent?.GetInspectString().Contains("Spent") == true && LureByEvent(map, state.FirstLure) == null,
            "Fresh process restores exact lingering deadline and a spent overlapping lure");
        var actor = map.mapPawns.FreeColonistsSpawned.First();
        var capture = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("GU_CaptureWildGu"), wild);
        Check(actor.jobs.TryTakeOrderedJob(capture), "Native capture is available during lingering");
        TickUntil(() => IndividualRegistry.ProjectionOf(record) is Thing_GuDormantProjection, 1800,
            "Native capture preserves the individual in dormant custody");
        Find.TickManager.DebugSetTicksGame(spent.ScheduledTick);
        map.GetComponent<GuLureSchedule>().MapComponentTick();
        Check(spent.Destroyed && row.Revision == state.Revision + 1, "The spent lure expires without another draw");

        ClearBeer(actor);
        GiveBeer(actor, 1);
        var legacyJob = OrderLure(actor, spring.parent);
        string eventKey = spring.LureEventKey(DefDatabase<GuSpeciesDef>.GetNamed(LiquorSpecies), actor, legacyJob);
        TickUntil(() => actor.CurJob == legacyJob && actor.jobs.curDriver.CurToilIndex == 1, 2000, "The historical driver reaches its wait");
        File.WriteAllText(HuntingStatePath, JsonSerializer.Serialize(state with { LegacyEvent = eventKey }));
        AssertNoErrors("hunting finish");
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyHuntingLegacy()
    {
        var state = JsonSerializer.Deserialize<HuntingState>(File.ReadAllText(HuntingStatePath));
        var spring = HuntingSpring(Find.CurrentMap, state);
        var actor = Find.CurrentMap.mapPawns.FreeColonistsSpawned.Single(pawn => pawn.CurJobDef?.defName == "GU_LureWildGu");
        WaitLure(actor, actor.CurJob);
        var record = IndividualRegistry.Records.SingleOrDefault(record => record.CreationEventKey == state.LegacyEvent);
        Check(record?.CreationEvidence is { Trigger: GuSourceTriggers.SpringLure, Settlement: GuAssetSettlement.Settled }
            && HeldBeer(actor) == 0 && GuIndividualRegistry.ForSpring(spring).CohortFor(LiquorSpecies).Revision == state.Revision + 2,
            "A saved legacy spring job resumes and settles exactly once");
        VerifyExistingAndFailedHunting(actor, spring, record);
        VerifySurfaceLingerReturn(actor);
        AssertNoErrors("hunting legacy");
    }

    private static Building_GuDeployedLure DeployFixtureLure(Pawn actor, IntVec3 cell)
    {
        OrderHuntingLure(actor, cell);
        TickUntil(() => LureAt(actor.Map, cell) != null, 2200, "The next physical lure is deployed");
        return LureAt(actor.Map, cell);
    }

    private static void ResolveFixtureLure(Building_GuDeployedLure lure, float chance)
    {
        var map = lure.Map;
        float previous = HuntingProps.attractionChance;
        HuntingProps.attractionChance = chance;
        try
        {
            Find.TickManager.DebugSetTicksGame(lure.ScheduledTick);
            map.GetComponent<GuLureSchedule>().MapComponentTick();
        }
        finally { HuntingProps.attractionChance = previous; }
    }

    private static void VerifyExistingAndFailedHunting(Pawn actor, CompGuSpiritSpring spring, GuRecord oldRecord)
    {
        var map = actor.Map;
        var row = GuIndividualRegistry.ForSpring(spring).CohortFor(LiquorSpecies);
        var wild = (Pawn_GuWildProjection)IndividualRegistry.ProjectionOf(oldRecord);
        var cell = EmptyCargoCell(map, wild.Position, actor, 2);
        wild.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait, 3000), JobCondition.InterruptForced);
        var failed = DeployFixtureLure(actor, cell);
        long revision = row.Revision;
        ResolveFixtureLure(failed, 0f);
        Check(failed is { Destroyed: false, BaitIsPresent: true } && failed.GetInspectString().Contains("Spent")
            && !wild.HasLureLinger(map, Now) && row.Revision == revision, "A forced failed roll spends the opportunity but leaves the lure");
        ResolveFixtureLure(failed, 1f);
        Check(failed.Destroyed && !wild.HasLureLinger(map, Now) && row.Revision == revision,
            "A spent lure expires without rerolling even with a guaranteed roll");

        wild.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait, 3000), JobCondition.InterruptForced);
        cell = EmptyCargoCell(map, wild.Position, actor, 2);
        var existing = DeployFixtureLure(actor, cell);
        ResolveFixtureLure(existing, 1f);
        Check(existing.Destroyed && wild.HasLureLinger(map, Now) && IndividualRegistry.Resolve(wild) == oldRecord
            && row.Revision == revision, "The existing manifested Gu answers under its original identity without a new debit");
        wild.Position = EmptyCargoCell(map, cell, actor, 6);
        wild.Notify_Teleported();
        TickUntil(() => wild.Position.DistanceToSquared(cell) <= 9, 1500, "Native movement brings the lingering wild Gu back toward the lure site");

        var capture = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("GU_CaptureWildGu"), wild);
        Check(actor.jobs.TryTakeOrderedJob(capture), "The legacy Gu can also be pursued while lingering");
        TickUntil(() => IndividualRegistry.ProjectionOf(oldRecord) is Thing_GuDormantProjection, 1800, "The lingering Gu enters dormant custody");
        Check(row.MatureCount == 0, "The source now has no anonymous adults");
        var empty = DeployFixtureLure(actor, EmptyCargoCell(map, spring.parent.Position, actor, 3));
        ResolveFixtureLure(empty, 1f);
        Check(!empty.Destroyed && empty.GetInspectString().Contains("Spent") && row.Revision == revision,
            "A guaranteed roll with empty compatible stock and other incompatible spring species produces no Gu");
    }

    private static void VerifySurfaceLingerReturn(Pawn actor)
    {
        var home = actor.Map;
        var origin = actor.Position;
        var tile = Find.WorldGrid.Surface.Tiles.First(candidate => candidate.PrimaryBiome.defName == "TemperateForest"
            && TileFinder.IsValidTileForNewSettlement(candidate.tile) && !Find.WorldObjects.AnyWorldObjectAt(candidate.tile)).tile;
        var map = RegionalSettlement(tile).Map;
        var ecology = GuSurfaceEcology.Instance;
        RegionalTick();
        var row = ecology.LocalityAt(map, BlackSpecies);
        if (row.Cohort.MatureCount == 0) Check(row.Cohort.TryRecruitMature(4, 0), "The test supplies one finite existing adult");
        row.NextManifestationTick = int.MaxValue;
        var target = DefDatabase<GuSpeciesDef>.GetNamed(BlackSpecies);
        var cell = map.AllCells.First(candidate => GuSurfaceEcology.AmbientHabitat(map, candidate, target.surfaceHabitat)
            && GuLureDeployment.CanSetOut(map, candidate));
        foreach (var nearby in GenRadial.RadialCellsAround(cell, 12f, true).Where(nearby => nearby.InBounds(map)))
            map.fogGrid.Unfog(nearby);
        TransferToFixture(actor, map, cell);
        Current.Game.CurrentMap = map;
        FixtureStack(GuLureDeployment.Stock, 3, map, EmptyCargoCell(map, cell, actor, 3));
        int adults = row.Cohort.MatureCount;
        long revision = row.Cohort.Revision;
        var roofs = GenRadial.RadialCellsAround(cell, HuntingProps.scentRadius, true)
            .Where(nearby => nearby.InBounds(map)).ToDictionary(nearby => nearby, map.roofGrid.RoofAt);
        var unsuitable = DeployFixtureLure(actor, cell);
        HuntingProps.compatibleSpecies.Add(target);
        try
        {
            foreach (var nearby in roofs.Keys) map.roofGrid.SetRoof(nearby, RoofDefOf.RoofConstructed);
            ResolveFixtureLure(unsuitable, 1f);
        }
        finally
        {
            HuntingProps.compatibleSpecies.Remove(target);
            foreach (var (nearby, roof) in roofs) map.roofGrid.SetRoof(nearby, roof);
        }
        Check(unsuitable is { Destroyed: false, BaitIsPresent: true } && row.Cohort.Revision == revision
            && !IndividualRegistry.Records.Any(entry => entry.CreationEventKey == unsuitable.EventKey),
            "Roofed habitat cannot manifest a compatible Gu, debit its cohort or consume the lure");

        cell = EmptyCargoCell(map, cell, actor, 2);
        var faulted = DeployFixtureLure(actor, cell);
        bool reached = false;
        var harmony = new Harmony("projectgu.verification.hunting");
        harmony.Patch(AccessTools.DeclaredMethod(typeof(GuTransactionProbe), nameof(GuTransactionProbe.Reach)),
            prefix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(Slice0ProbePrefix)));
        slice0Probe = (point, key) =>
        {
            if (point != GuTransactionPoint.AfterStagingBeforeDebit || key != faulted.EventKey) return;
            reached = true;
            throw new InvalidOperationException("Verification interrupts a staged lure draw.");
        };
        HuntingProps.compatibleSpecies.Add(target);
        try { ResolveFixtureLure(faulted, 1f); }
        finally
        {
            HuntingProps.compatibleSpecies.Remove(target);
            slice0Probe = null;
            harmony.UnpatchAll(harmony.Id);
        }
        Check(reached && faulted is { Destroyed: false, BaitIsPresent: true } && row.Cohort.MatureCount == adults
            && row.Cohort.Revision == revision && !IndividualRegistry.Records.Any(entry => entry.CreationEventKey == faulted.EventKey),
            "An interrupted native materialization preserves the lure, exact cohort stock and registry");

        var lure = DeployFixtureLure(actor, EmptyCargoCell(map, cell, actor, 2));
        HuntingProps.compatibleSpecies.Add(target);
        try { ResolveFixtureLure(lure, 1f); }
        finally { HuntingProps.compatibleSpecies.Remove(target); }
        var record = IndividualRegistry.Records.SingleOrDefault(entry => entry.CreationEventKey == lure.EventKey);
        var wild = IndividualRegistry.ProjectionOf(record) as Pawn_GuWildProjection;
        Check(lure.Destroyed && wild?.HasLureLinger(map, Now) == true && row.Cohort.MatureCount == adults - 1
            && row.Cohort.Revision == revision + 1, "A compatible surface lure debits only its already established local cohort");
        TransferToFixture(actor, home, origin);
        Current.Game.CurrentMap = home;
        int expiry = Now + HuntingProps.successfulLingerTicks;
        Find.TickManager.DebugSetTicksGame(expiry - 1);
        Check(!IndividualRegistry.TryReturnSurfaceResident(record.Id, record.CustodyRevision, map, out _)
            && wild.Spawned && wild.HasLureLinger(map, Now), "A valid lingering deadline protects a surface Gu from ecological return");
        Find.TickManager.DebugSetTicksGame(expiry);
        Check(!wild.HasLureLinger(map, Now) && IndividualRegistry.TryReturnSurfaceResident(record.Id, record.CustodyRevision, map, out _)
            && row.Cohort.MatureCount == adults, "Ordinary ecological return resumes at expiration and credits exactly one adult");
    }

    private static IEnumerator<Func<bool>> huntingVisual;

    private static void UpdateHuntingVisual()
    {
        if (huntingVisual == null) return;
        try
        {
            if (huntingVisual.Current?.Invoke() == false) return;
            if (huntingVisual.MoveNext()) return;
            huntingVisual = null;
            Report("PASS visual");
        }
        catch (Exception error) { Report($"FAIL visual {error}"); }
        huntingVisual = null;
        Application.Quit();
    }

    private static IEnumerable<Func<bool>> HuntingVisual()
    {
        Find.TickManager.Pause();
        Prefs.DevMode = false;
        var state = JsonSerializer.Deserialize<HuntingState>(File.ReadAllText(HuntingStatePath));
        var map = Find.CurrentMap;
        var first = LureByEvent(map, state.FirstLure);
        var other = LureByEvent(map, state.SecondLure);
        Find.CameraDriver.SetRootPosAndSize(first.DrawPos, 16f);
        Find.Selector.ClearSelection();
        Find.Selector.Select(first);
        yield return Frames(20);
        first.TickRare();
        yield return Frames(3);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, "hunting-active.png"));
        yield return Frames(8);

        HuntingProps.attractionChance = 1;
        Find.TickManager.DebugSetTicksGame(other.ScheduledTick);
        map.GetComponent<GuLureSchedule>().MapComponentTick();
        HuntingProps.attractionChance = 0.5f;
        var record = IndividualRegistry.Records.Single(entry => entry.CreationEventKey == state.FirstLure);
        Find.Selector.ClearSelection();
        Find.Selector.Select(other);
        yield return Frames(12);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, "hunting-spent.png"));
        yield return Frames(8);
        var wild = IndividualRegistry.ProjectionOf(record);
        Find.Selector.ClearSelection();
        Find.Selector.Select(wild);
        Find.CameraDriver.SetRootPosAndSize(wild.DrawPos, 12f);
        yield return Frames(12);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, "hunting-lingering.png"));
        yield return Frames(8);
        AssertNoErrors("hunting visual");
    }
}
