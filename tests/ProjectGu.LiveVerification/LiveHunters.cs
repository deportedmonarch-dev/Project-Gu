using System.Diagnostics;
using System.Text.Json;
using HarmonyLib;
using ProjectGu;
using ProjectGu.Domain;
using ProjectGu.Hunting;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static bool Hunters => GenCommandLine.CommandLineArgPassed("guhunters");
    private static int hunterPathRequests;
    private static string HuntersStatePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "gu-hunters.json");
    private static WorkTypeDef HunterWork => GuHunterDefOf.GU_GuHunting;
    private static Pawn[] HunterWorkers => Find.CurrentMap.mapPawns.FreeColonistsSpawned
        .Where(pawn => GuHunterDefOf.GU_ScoutAndCapture.Worker.MissingRequiredCapacity(pawn) == null)
        .OrderBy(pawn => pawn.thingIDNumber).ToArray();
    private record HunterState(string Worker, int ScoutX, int ScoutZ, string Target = null, string NativeId = null, int Revision = -1,
        int Retry = 0, long CohortRevision = -1);

    private static void SaveHunters(HunterState state)
    {
        File.WriteAllText(HuntersStatePath, JsonSerializer.Serialize(state));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static HunterState ReadHunters() => JsonSerializer.Deserialize<HunterState>(File.ReadAllText(HuntersStatePath));

    private static void HunterPriorities(Pawn pawn, int hunt, int haul = 0)
    {
        foreach (var work in DefDatabase<WorkTypeDef>.AllDefsListForReading)
            if (!pawn.WorkTypeIsDisabled(work))
                pawn.workSettings.SetPriority(work, work == HunterWork ? hunt : work == WorkTypeDefOf.Hauling ? haul : 0);
        pawn.jobs.StopAll();
        for (int hour = 0; hour < 24; hour++) pawn.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
    }

    private static Job NativeHunterOffer(Pawn pawn) => new JobGiver_Work().TryIssueJobPackage(pawn, default).Job;

    private static void ExerciseHunters()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        var map = Find.CurrentMap;
        var workers = HunterWorkers;
        Check(workers.Length >= 3 && workers.All(pawn => pawn.workSettings.GetPriority(HunterWork) == 0),
            "The native work column starts disabled for freshly initialized colonists. "
            + $"Found {workers.Length} workers with priorities {string.Join(", ", workers.Select(pawn => pawn.workSettings.GetPriority(HunterWork)))}");
        Find.PlaySettings.useWorkPriorities = true;
        foreach (var pawn in workers) HunterPriorities(pawn, 0);
        TickUntil(() => FoundingDone, 600, "The clan startup establishes its awakened and mortal roster");
        var actor = workers.First(pawn => pawn.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("GU_Aperture")) == null);
        HunterPriorities(actor, 2);
        Check(!WorkGiver_GuHunter.CanHunt(actor) && NativeHunterOffer(actor) == null,
            "Assignment is inert before Basic Gu Hunting");
        Find.ResearchManager.FinishProject(DefDatabase<ResearchProjectDef>.GetNamed("GU_BasicGuHunting"), doCompletionDialog: false);
        Check(WorkGiver_GuHunter.CanHunt(actor) && workers.Where(pawn => pawn != actor).All(pawn => !WorkGiver_GuHunter.CanHunt(pawn))
            && actor.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("GU_Aperture")) == null,
            "The assigned mortal can hunt and the unassigned worker stays inactive");
        for (int hour = 0; hour < 24; hour++) actor.timetable.SetAssignment(hour, TimeAssignmentDefOf.Sleep);
        TickUntil(() => actor.CurJob is { } job && WorkGiver_GuHunter.IsHunting(job), 360);
        Check(actor.CurJob == null || !WorkGiver_GuHunter.IsHunting(actor.CurJob),
            "The native Sleep schedule keeps an enabled hunter off duty");
        HunterPriorities(actor, 2);
        var origin = actor.Position;
        TickUntil(() => actor.CurJobDef == GuHunterDefOf.GU_SearchSurface && actor.Position == actor.CurJob.targetA.Cell
            && actor.jobs.curDriver.CurToilIndex == 1, 5000, "Native work AI walked to a physical scout cell and began searching");
        Check(origin.DistanceToSquared(actor.Position) >= 64 && Zones(map).Length == 0
            && map.listerThings.ThingsOfDef(GuLureDeployment.Deployed).Count == 0,
            "The scout traveled without zones or lures");
        GameDataSaveLoader.SaveGame("hunters-review");
        SaveHunters(new HunterState(actor.GetUniqueLoadID(), actor.Position.x, actor.Position.z));
        AssertNoErrors("hunters new");
    }

    private static (Pawn_GuWildProjection Wild, GuPopulationRecord Cohort) AmbientHunterTarget(Map map)
    {
        var ecology = GuSurfaceEcology.Instance;
        RegionalTick();
        var cohort = ecology.LocalityAt(map, WhiteSpecies).Cohort;
        if (cohort.MatureCount == 0) Check(cohort.TryRecruitMature(4, 0), "Fixture reserves an adult in the finite surface cohort");
        var existing = SurfaceBodies(map).Where(pawn => IndividualRegistry.Resolve(pawn)?.SpeciesDefName == WhiteSpecies).ToHashSet();
        for (int sample = 0; sample < 8; sample++)
        {
            EncounterSample(ecology, Now + 1);
            var wild = SurfaceBodies(map).FirstOrDefault(pawn => !existing.Contains(pawn)
                && IndividualRegistry.Resolve(pawn)?.SpeciesDefName == WhiteSpecies);
            if (wild != null) return (wild, cohort);
        }
        throw new InvalidOperationException("The ambient White Boar fixture could not manifest its reserved adult");
    }

    private static void StationHunter(Pawn actor, Pawn_GuWildProjection wild, int distance, bool reachable = true)
    {
        var map = wild.Map;
        var spot = GenRadial.RadialCellsAround(wild.Position, 6f, false).First(cell =>
            cell.DistanceToSquared(wild.Position) >= distance * distance && cell.InBounds(map)
            && GuIndividualRegistry.CanPlaceSurfaceWild(map, cell, null) && !cell.Fogged(map)
            && GenSight.LineOfSight(cell, wild.Position, map, true)
            && (!reachable || map.reachability.CanReach(cell, wild, PathEndMode.Touch, TraverseMode.PassDoors)));
        actor.jobs.StopAll();
        TransferToFixture(actor, map, spot);
    }

    private static void HoldHunterTarget(Pawn_GuWildProjection wild)
    {
        wild.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait, 4000), JobCondition.InterruptForced);
        AccessTools.Field(typeof(Pawn_GuWildProjection), "nextEvadeTick").SetValue(wild, Now + 4000);
    }

    private static void ResumeHunterScout()
    {
        var map = Find.CurrentMap;
        var state = ReadHunters();
        var actor = HunterWorkers.Single(pawn => pawn.GetUniqueLoadID() == state.Worker);
        var rival = HunterWorkers.First(pawn => pawn != actor);
        var scout = actor.CurJob;
        Check(scout.def == GuHunterDefOf.GU_SearchSurface && WorkGiver_GuHunter.IsHunting(scout)
            && actor.Position == new IntVec3(state.ScoutX, 0, state.ScoutZ) && actor.workSettings.GetPriority(HunterWork) == 2,
            "Fresh process restored the scouting job, its physical position and native priority");
        Check(Cultivation.GetOrCreate(actor).State != AwakeningState.Awakened, "The natural Gu hunter is still mortal");
        int scoutId = scout.loadID;
        TickUntil(() => actor.CurJob?.loadID != scoutId, 650, "The saved observation completes normally");
        HunterPriorities(actor, 0);
        var (wild, cohort) = AmbientHunterTarget(map);
        var record = IndividualRegistry.Resolve(wild);
        map.fogGrid.Unfog(wild.Position);
        StationHunter(actor, wild, 4);
        StationHunter(rival, wild, 4);
        HoldHunterTarget(wild);
        HunterPriorities(actor, 1);
        HunterPriorities(rival, 1);

        var cell = wild.Position;
        var revision = cohort.Revision;
        int records = IndividualRegistry.Records.Count;
        map.fogGrid.Refog(new CellRect(cell.x, cell.z, 1, 1));
        Check(NativeHunterOffer(actor)?.targetA.Thing != wild && cell.Fogged(map)
            && cohort.Revision == revision && IndividualRegistry.Records.Count == records,
            "A native work offer cannot target a fogged projection or disclose, move or add population");
        map.fogGrid.Unfog(cell);
        Check(map.areaManager.TryMakeNewAllowed(out var allowed), "Native allowed area available");
        allowed[rival.Position] = true;
        rival.playerSettings.AreaRestrictionInPawnCurrentMap = allowed;
        Check(wild.IsForbidden(rival) && NativeHunterOffer(rival)?.targetA.Thing != wild,
            "A native forbidden cell excludes a visible target");
        rival.playerSettings.AreaRestrictionInPawnCurrentMap = null;
        Find.TickManager.DebugSetTicksGame(Now + 200);
        var job = NativeHunterOffer(actor);
        var rivalJob = NativeHunterOffer(rival);
        Check(job?.targetA.Thing == wild && rivalJob?.targetA.Thing == wild, "Two workers can evaluate the visible natural Gu");
        JobDriver first = job.MakeDriver(actor);
        JobDriver second = rivalJob.MakeDriver(rival);
        Check(first.TryMakePreToilReservations(false) && !second.TryMakePreToilReservations(false)
            && !rival.CanReserve(wild), "Only one hunter can reserve the exact individual");
        map.reservationManager.ReleaseAllForTarget(wild);
        wild.AutomaticPursuitAfter = 0;
        actor.jobs.StartJob(job, JobCondition.InterruptOptional);
        Check(actor.CurJob == job && map.reservationManager.IsReserved(wild), "The native pursuit starts with an exclusive reservation");
        int interruptedId = job.loadID;
        actor.workSettings.SetPriority(HunterWork, 0);
        Check(actor.CurJob?.loadID != interruptedId && !map.reservationManager.IsReserved(wild),
            "Withdrawing the work priority interrupts pursuit and releases the claim");
        Check(NativeHunterOffer(actor) == null && wild.AutomaticPursuitAfter > Now, "The interrupted target is on shared retry cooldown");
        wild.AutomaticPursuitAfter = 0;
        Find.TickManager.DebugSetTicksGame(Now + 200);
        HunterPriorities(actor, 1);
        HunterPriorities(rival, 0);
        actor.jobs.StartJob(NativeHunterOffer(actor), JobCondition.InterruptOptional);
        Check(actor.CurJob?.targetA.Thing == wild && actor.CurJobDef == GuHunterDefOf.GU_CaptureWildGu,
            "The assigned mortal starts a fresh native pursuit");
        Report($"Hunter scouting and pursuit offers {map.GetComponent<GuHuntingPlanner>().HunterMetrics}");
        SaveHunters(state with { Target = record.Id, Revision = record.CustodyRevision,
            Retry = wild.AutomaticPursuitAfter, CohortRevision = revision });
        AssertNoErrors("hunters scout");
    }

    private static void ResumeHunterPursuit()
    {
        var map = Find.CurrentMap;
        var state = ReadHunters();
        var hunter = HunterWorkers.Single(pawn => pawn.GetUniqueLoadID() == state.Worker);
        var record = IndividualRegistry.FindRecord(state.Target);
        var wild = (Pawn_GuWildProjection)IndividualRegistry.ProjectionOf(record);
        Check(hunter.CurJob?.targetA.Thing == wild && hunter.CurJobDef == GuHunterDefOf.GU_CaptureWildGu
            && record.CustodyRevision == state.Revision && wild.AutomaticPursuitAfter == state.Retry
            && map.reservationManager.IsReserved(wild), "Fresh process restored native pursuit, claim, revision and retry deadline");
        TickUntil(() => IndividualRegistry.ProjectionOf(record) is Thing_GuDormantProjection, 1400,
            "The saved pursuit captures the natural Gu");
        HunterPriorities(hunter, 0);
        var dormant = (Thing_GuDormantProjection)IndividualRegistry.ProjectionOf(record);
        var cohort = GuSurfaceEcology.Instance.LocalityAt(map, WhiteSpecies).Cohort;
        var origin = dormant.Position;
        TickUntil(() => false, 180);
        Check(dormant.Spawned && dormant.Position == origin && dormant.GuId == state.Target && dormant.stackCount == 1
            && record.Refinement == null && record.CustodyRevision == state.Revision + 1 && cohort.Revision == state.CohortRevision,
            "Without storage the same unrefined Gu rests on the capture ground and the cohort is unchanged");
        var hauler = HunterWorkers.First(pawn => pawn != hunter && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Hauling));
        var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(zone);
        zone.AddCell(EmptyCargoCell(map, origin, hauler, 7));
        var filter = zone.GetStoreSettings().filter;
        filter.SetDisallowAll();
        filter.SetAllow(dormant.def, true);
        HunterPriorities(hauler, 2, haul: 1);
        dormant.SetForbidden(true);
        Check(NativeHunterOffer(hauler)?.targetA.Thing != dormant, "Native hauling refuses the forbidden captured Gu");
        dormant.SetForbidden(false);
        TickUntil(() => hauler.carryTracker.CarriedThing == dormant, 4000,
            "Higher-priority native Hauling carries the recovered Gu toward valid storage");
        SaveHunters(state with { NativeId = dormant.GetUniqueLoadID(), Revision = record.CustodyRevision });
        GameDataSaveLoader.SaveGame("hunters-before-recovery");
        AssertNoErrors("hunters pursuit");
    }

    private static void FinishHunters()
    {
        var map = Find.CurrentMap;
        var state = ReadHunters();
        var record = IndividualRegistry.FindRecord(state.Target);
        var dormant = (Thing_GuDormantProjection)IndividualRegistry.ProjectionOf(record);
        var zone = map.zoneManager.AllZones.OfType<Zone_Stockpile>().Single();
        Check(dormant.GetUniqueLoadID() == state.NativeId && dormant.ParentHolder is Pawn_CarryTracker
            && record.CustodyRevision == state.Revision, "Fresh process restores the same captured Gu in native transit");
        TickUntil(() => dormant.Spawned && zone.ContainsCell(dormant.Position), 2000, "The native haul finishes after reload");
        Check(record.CustodyRevision == state.Revision && record.Refinement == null && IndividualRegistry.Resolve(dormant) == record,
            "Storage preserves custody revision, identity and unrefined condition");
        ExerciseHunterWorkload(map);
        VerifyHunterDeadline(map);
        VerifyHunterPersonalPickup(dormant);
        AssertNoErrors("hunters finish");
    }

    private static void VerifyHunterDeadline(Map map)
    {
        var hunter = HunterWorkers[0];
        foreach (var pawn in HunterWorkers) HunterPriorities(pawn, 0);
        var cell = EmptyCargoCell(map, hunter.Position, hunter, 5);
        Check(IndividualRegistry.TrySpawnDevelopmentGu(DefDatabase<GuSpeciesDef>.GetNamed(WhiteSpecies), map, cell,
            configuredSpecies: true, out var wild), "Fixture places a fresh evasion target");
        StationHunter(hunter, wild, 5);
        HunterPriorities(hunter, 1);
        var job = NativeHunterOffer(hunter);
        Check(job?.targetA.Thing == wild, "The fresh target can be pursued");
        hunter.jobs.StartJob(job, JobCondition.InterruptOptional);
        var flee = FleeUtility.FleeJob(wild, hunter, 9);
        Check(flee != null && hunter.CurJob == job, "The live target has a native escape route during pursuit");
        wild.jobs.StartJob(flee, JobCondition.InterruptOptional);
        Find.TickManager.DebugSetTicksGame(Now + GuHuntingPlanner.PursuitTicks);
        int pursuitId = job.loadID;
        TickUntil(() => hunter.CurJob?.loadID != pursuitId, 10, "The pursuit expires while the native target is fleeing");
        Check(wild.Spawned && !map.reservationManager.IsReserved(wild) && wild.AutomaticPursuitAfter > Now
            && NativeHunterOffer(hunter)?.targetA.Thing != wild, "The escaping Gu keeps its body and receives a break from repeated pursuit");
    }

    private static void VerifyHunterPersonalPickup(Thing_GuDormantProjection dormant)
    {
        var pawn = HunterWorkers.First(worker => worker.story != null);
        pawn.story.Adulthood = DefDatabase<BackstoryDef>.AllDefs.First(backstory => backstory.slot == BackstorySlot.Adulthood
            && (backstory.workDisables & WorkTypeDefOf.Hauling.workTags) != 0
            && (backstory.workDisables & HunterWork.workTags) == 0);
        pawn.Notify_DisabledWorkTypesChanged();
        HunterPriorities(pawn, 1);
        EnsureInventoryFixtureSpace(pawn);
        Check(pawn.WorkTypeIsDisabled(WorkTypeDefOf.Hauling) && WorkGiver_GuHunter.CanHunt(pawn),
            "A hauling-disabled colonist still qualifies for personal hunting");
        var map = dormant.Map;
        var approach = GenAdj.CellsAdjacent8Way(dormant).First(cell => cell.InBounds(map)
            && cell.Standable(map) && !cell.Fogged(map) && cell.GetFirstPawn(map) == null
            && map.reachability.CanReach(cell, dormant, PathEndMode.ClosestTouch, TraverseMode.PassDoors));
        TransferToFixture(pawn, map, approach);
        var pickup = OrdinaryPickupOption(pawn, dormant);
        Check(pickup != null, "Ordinary right-click pickup is available to the hauling-disabled pawn");
        pickup.action();
        TickUntil(() => dormant.holdingOwner == pawn.inventory.GetDirectlyHeldThings(), 3200,
            "Personal pickup transfers the same dormant Thing into the pawn's native inventory");
    }

    private static void ExerciseHunterWorkload(Map map)
    {
        var workers = HunterWorkers.Take(3).ToArray();
        var master = workers.First(pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Hauling));
        var naturalHunter = workers.First(pawn => pawn != master);
        var third = workers.Single(pawn => pawn != master && pawn != naturalHunter);
        foreach (var pawn in HunterWorkers) HunterPriorities(pawn, 0);
        var springCell = EmptyCargoCell(map, master.Position, master, 6);
        var spring = SpawnAwakeningSpring(map, springCell);
        if (Cultivation.GetOrCreate(master).State != AwakeningState.Awakened)
            Check(GuAwakeningService.TryAwakenAtSpring(master, spring, out var result)
                && Cultivation.GetOrCreate(master).State == AwakeningState.Awakened, $"Fixture awakens the lure hunter. {result}");
        FixtureStack(GuLureDeployment.Stock, 1, map, EmptyCargoCell(map, master.Position, master, 2));
        var bait = GenRadial.RadialCellsAround(springCell, 9f, false).First(cell =>
            cell.DistanceToSquared(springCell) >= 16 && GuLureDeployment.CanSetOut(map, cell)
            && cell.GetThingList(map).Count == 0 && master.CanReach(cell, PathEndMode.OnCell, Danger.None));
        var lure = DeployFixtureLure(master, bait);
        var liquorCohort = GuIndividualRegistry.ForSpring(spring).CohortFor(LiquorSpecies);
        int adults = liquorCohort.MatureCount;
        string eventKey = lure.EventKey;
        ResolveFixtureLure(lure, 1f);
        var attracted = IndividualRegistry.Records.Single(record => record.CreationEventKey == eventKey);
        var liquor = (Pawn_GuWildProjection)IndividualRegistry.ProjectionOf(attracted);
        Check(liquor.HasLureLinger(map, Now) && liquorCohort.MatureCount == adults - 1, "Actual physical attraction settles one spring debit");

        var (natural, _) = AmbientHunterTarget(map);
        var naturalRecord = IndividualRegistry.Resolve(natural);
        map.fogGrid.Unfog(natural.Position);
        var blockedCell = EmptyCargoCell(map, third.Position, third, 4);
        var unsupportedCell = EmptyCargoCell(map, third.Position, third, 3);
        Check(IndividualRegistry.TrySpawnDevelopmentGu(DefDatabase<GuSpeciesDef>.GetNamed(WhiteSpecies), map, blockedCell,
            configuredSpecies: true, out var blocked), "Fixture places a supported target before isolating the terrain");
        Check(IndividualRegistry.TrySpawnDevelopmentGu(DefDatabase<GuSpeciesDef>.GetNamed(BlackSpecies), map, unsupportedCell,
            configuredSpecies: true, out var unsafeWild), "Fixture places an unsupported wild target");
        foreach (var cell in GenAdjFast.AdjacentCells8Way(blockedCell))
            map.terrainGrid.SetTerrain(cell, TerrainDef.Named("WaterDeep"));
        StationHunter(third, blocked, 2, reachable: false);
        Check(!third.CanReach(blocked, PathEndMode.Touch, Danger.None)
            && !WorkGiver_GuHunter.IsSupportedTarget(unsafeWild), "One target is unreachable and the unsupported species is excluded");
        StationHunter(master, liquor, 3);
        StationHunter(naturalHunter, natural, 3);
        foreach (var wild in new[] { liquor, natural, blocked, unsafeWild }) HoldHunterTarget(wild);

        var planner = map.GetComponent<GuHuntingPlanner>();
        var start = planner.HunterMetrics;
        HunterPriorities(master, 1);
        HunterPriorities(naturalHunter, 1);
        HunterPriorities(third, 2, haul: 1);
        var unrelated = FixtureStack(ThingDefOf.Steel, 1, map, EmptyCargoCell(map, third.Position, third, 2));
        var store = map.zoneManager.AllZones.OfType<Zone_Stockpile>().Single();
        store.AddCell(EmptyCargoCell(map, third.Position, third, 3));
        store.GetStoreSettings().filter.SetAllow(unrelated.def, true);
        var samples = new double[2400];
        bool masterPursued = false, hauled = false;
        hunterPathRequests = 0;
        new Harmony("projectgu.priority0test.hunterpaths").Patch(
            AccessTools.DeclaredMethod(typeof(Pawn_PathFollower), "GenerateNewPathRequest"),
            postfix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(CountHunterPath)));
        for (int tick = 0; tick < samples.Length; tick++)
        {
            long stamp = Stopwatch.GetTimestamp();
            Find.TickManager.DoSingleTick();
            samples[tick] = Stopwatch.GetElapsedTime(stamp).TotalMilliseconds;
            masterPursued |= master.CurJob?.targetA.Thing == liquor && master.CurJobDef == GuHunterDefOf.GU_CaptureWildGu;
            hauled |= third.carryTracker.CarriedThing == unrelated;
        }
        var end = planner.HunterMetrics;
        Array.Sort(samples);
        Report($"Hunter workload 3 assigned, {samples.Length} ticks, 4 fixture targets. "
            + $"Scout offers={end.Scouts - start.Scouts}, capture offers={end.CaptureOffers - start.CaptureOffers}, "
            + $"attempts={end.Attempts - start.Attempts}, captures={end.Captures - start.Captures}, "
            + $"candidate checks={end.Candidates - start.Candidates}, planner reach requests={end.ReachChecks - start.ReachChecks}, "
            + $"native path requests={hunterPathRequests}, "
            + $"scout samples={end.ScoutChecks - start.ScoutChecks}; whole-engine tick p50={samples[1200]:F3} ms, p95={samples[2280]:F3} ms.");
        Check(masterPursued && hauled && end.Captures - start.Captures >= 2
            && IndividualRegistry.ProjectionOf(attracted) is Thing_GuDormantProjection
            && IndividualRegistry.ProjectionOf(naturalRecord) is Thing_GuDormantProjection
            && liquorCohort.MatureCount == adults - 1 && blocked.Spawned && unsafeWild.Spawned,
            "Awakened hunter captures the lured identity while natural capture, competing hauling and blocked exclusions coexist");
    }

    private static void CountHunterPath(Pawn ___pawn, PathRequest __result)
    {
        if (__result != null && ___pawn.CurJob is { } job && WorkGiver_GuHunter.IsHunting(job)) hunterPathRequests++;
    }

    private static IEnumerable<Func<bool>> HuntersVisual()
    {
        var state = ReadHunters();
        var hunter = HunterWorkers.Single(pawn => pawn.GetUniqueLoadID() == state.Worker);
        Find.TickManager.Pause();
        Prefs.DevMode = false;
        Find.CameraDriver.SetRootPosAndSize(hunter.DrawPos, 13f);
        Find.Selector.ClearSelection();
        Find.Selector.Select(hunter);
        yield return Frames(20);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, "gu-hunter-scouting.png"));
        yield return Frames(10);
        Find.MainTabsRoot.SetCurrentTab(DefDatabase<MainButtonDef>.GetNamed("Work"));
        yield return Frames(20);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, "gu-hunter-work-tab.png"));
        yield return Frames(10);
    }
}
