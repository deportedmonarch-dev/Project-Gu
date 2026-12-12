using System.Text.Json;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Springs;
using ProjectGu.Underground;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static bool SpringCultivationFixture => GenCommandLine.CommandLineArgPassed("guspringcultivation");
    private static string SpringCultivationState => Path.Combine(GenFilePaths.SaveDataFolderPath, "spring-cultivation.json");
    private static ThingDef MoonlightManual => DefDatabase<ThingDef>.GetNamed("GU_AncestralMoonlightManual");
    private static RecipeDef NourishBasic => DefDatabase<RecipeDef>.GetNamed("GU_NourishSpring");
    private static RecipeDef NourishGuYue => DefDatabase<RecipeDef>.GetNamed("GU_NourishSpringGuYue");
    private sealed record SpringCultivationSnapshot(string CultivatorId, int Basic, int GuYue, int Stones, int Pulse);

    private static void ExerciseSpringCultivation()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        Check(Find.Scenario == ClanQuickStart.Def.scenario, "Gu Yue started from the actual clan scenario");
        var home = Home;
        var elder = Clan(GuClanRole.Elder).Single();
        var cultivator = new[] { elder }.Concat(Clan(GuClanRole.Disciple))
            .First(pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing));
        var reader = home.mapPawns.FreeColonistsSpawned.First(p => !StatDefOf.ResearchSpeed.Worker.IsDisabledFor(p));
        var manual = (Book)home.listerThings.ThingsOfDef(MoonlightManual).Single();
        int seeds = home.listerThings.ThingsOfDef(DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidSeeds")).Sum(thing => thing.stackCount);
        Check(seeds == 6, "The scenario supplied six Moon Orchid seeds alongside the physical manual");
        TickUntil(() => FoundingDone, 600, "The scenario founded the clan and opened the elder's aperture");
        var foundation = DefDatabase<ResearchProjectDef>.GetNamed("GU_SpringCultivation");
        var guYue = GuMoonlightStudy.Research;
        var bench = (Building)GenSpawn.Spawn(ThingMaker.MakeThing(
            DefDatabase<ThingDef>.GetNamed("SimpleResearchBench"), ThingDefOf.WoodLog),
            GenRadial.RadialCellsAround(reader.Position, 10f, false).First(cell =>
                GenAdj.OccupiedRect(cell, Rot4.North, new IntVec2(3, 1)).Cells.All(c => c.InBounds(home) &&
                    c.Standable(home) && c.GetThingList(home).Count == 0) && (cell + IntVec3.South).Standable(home)), home);
        bench.SetFaction(Faction.OfPlayer);
        Current.Game.playSettings.useWorkPriorities = true;
        reader.workSettings.SetPriority(WorkTypeDefOf.Research, 1);
        DebugSettings.fastResearch = true;
        Find.ResearchManager.SetCurrentProject(foundation);
        TickUntil(() => foundation.IsFinished, 12000, "Native autonomous colony research completed the foundation");
        Check(!guYue.CanStartNow && !NourishGuYue.AvailableNow, "Foundation alone does not unlock specialized research or the bill");
        manual.PawnReadNow(reader);
        TickUntil(() => guYue.CanStartNow, 6500, "Reading the physical book unlocked specialized colony research");
        if (reader.CurJobDef == JobDefOf.Reading) reader.jobs.EndCurrentJob(JobCondition.InterruptForced);
        Check(!manual.Destroyed, "Study kept the original manual");
        Find.ResearchManager.SetCurrentProject(guYue);
        TickUntil(() => guYue.IsFinished, 12000, "Native research completed the specialized Gu Yue method");
        DebugSettings.fastResearch = false;
        manual.Destroy();

        var entry = Pits(home).Single();
        TransferToFixture(cultivator, home, entry.Position + East);
        Check(JobDriver_GuPocketProbeTravel.TryTravel(cultivator, entry, out var travelFailure), $"Cultivator entered the spring cavern. {travelFailure}");
        var map = cultivator.Map;
        map.fogGrid.ClearAllFog();
        Current.Game.CurrentMap = map;
        var spring = SpringOn(map);
        var table = (Building_GuSpiritSpring)spring.parent;
        if (cultivator != elder)
        {
            Order(cultivator, table, "Attempt awakening at spirit spring");
            TickUntil(() => Apertures(cultivator).Count > 0, 3500, "A Grow-capable disciple awakened naturally");
        }
        var aperture = Apertures(cultivator).Single();
        var basicBill = (Bill_GuSpringNourishment)NourishBasic.MakeNewBill();
        var guYueBill = (Bill_GuSpringNourishment)NourishGuYue.MakeNewBill();
        table.BillStack.AddBill(basicBill);
        table.BillStack.AddBill(guYueBill);
        SetOnlyHaulingWork(cultivator, WorkTypeDefOf.Growing);
        cultivator.needs.food.CurLevelPercentage = 1f;
        cultivator.needs.rest.CurLevelPercentage = 1f;
        int stones = spring.Reserve;
        spring.ProductionDeadline = Now + 60000;
        spring.Resource.NextFloraTick = Now + 60000;
        var orchidDef = DefDatabase<ThingDef>.GetNamed("GU_MoonOrchid");
        var grassDef = DefDatabase<ThingDef>.GetNamed("GU_SpiritGrass");
        Check(orchidDef.plant.neverBlightable && grassDef.plant.neverBlightable, "Both native plant Defs prevent ordinary blight");
        var orchids = map.listerThings.ThingsOfDef(orchidDef).OfType<Plant>().ToArray();
        var orchidCells = orchids.Select(orchid => orchid.Position).ToArray();
        foreach (var orchid in orchids) orchid.Destroy();
        var grassPlants = map.listerThings.ThingsOfDef(grassDef).OfType<Plant>().ToArray();
        var grass = grassPlants.First();
        grass.HitPoints = grass.MaxHitPoints - 12;
        grassPlants.Skip(1).First(plant => grassPlants.Any(source => source != plant &&
            source.Position.DistanceToSquared(plant.Position) <= 9 && source.Growth >= 0.65f)).Destroy();
        int grassBefore = map.listerThings.ThingsOfDef(grassDef).Count;
        SetEssence(aperture, aperture.MaxEssence);
        float before = aperture.Essence;
        TickUntil(() => cultivator.CurJob?.bill == basicBill, 5000,
            $"The Grow-capable cultivator {cultivator.LabelShort} autonomously selected a native basic bill");
        TickUntil(() => spring.BasicNourishment > 0, 3500, "The basic bill filled the persistent reserve");
        float payment = before - aperture.Essence;
        Check(payment <= 3.001f && payment >= 2.999f - aperture.RegenerationPerHour / 10f && basicBill.repeatCount == 0,
            $"A completed bill spent three personal primeval essence, net {payment:F2} after any recovery on the completion tick");
        TickUntil(() => spring.GuYueNourishment > 0, 5000, "The cultivator completed a specialized bill after manual removal");
        int firstPulse = spring.Resource.Nourishment.NextPulse;
        TickUntil(() => spring.Resource.Nourishment.NextPulse != firstPulse, 5500, "A nourishment pulse dissipated and tended vegetation");
        Check(spring.BasicNourishment < 12 && spring.GuYueNourishment < 12 &&
            map.listerThings.ThingsOfDef(orchidDef).Count == 0 && spring.Reserve == stones,
            "Nourishment dissipates without creating unintroduced Orchids or restoring primeval stones");
        int grassAfter = map.listerThings.ThingsOfDef(grassDef).Count;
        Check(grass.HitPoints > grass.MaxHitPoints - 12 && grassAfter > grassBefore,
            $"Basic nourishment healed grass ({grass.HitPoints}/{grass.MaxHitPoints}) and replenished it ({grassBefore} to {grassAfter} patches)");
        var footprint = table.OccupiedRect();
        var approach = GuSpringCavernLayout.MakeDryApproach(spring.Resource.Approach, footprint);
        var planting = orchidCells.SelectMany(source => GenRadial.RadialCellsAround(source, 4.5f, false)
            .Where(cell => cell.InBounds(map) && spring.HabitatContains(cell) && !footprint.ExpandedBy(1).Contains(cell) &&
                !approach.Contains(cell) && cell.Standable(map) && !cell.GetTerrain(map).IsWater &&
                Math.Max(Math.Abs(cell.x - source.x), Math.Abs(cell.z - source.z)) >= 3 &&
                cell.GetThingList(map).All(thing => thing is Plant && thing.def == grassDef))
            .Select(cell => (Source: source, Destination: cell))).First();
        planting.Destination.GetPlant(map)?.Destroy();
        map.terrainGrid.SetTerrain(planting.Destination, DefDatabase<TerrainDef>.GetNamed("GU_PrimevalQiRichSoil"));
        var introduced = (Plant)GenSpawn.Spawn(orchidDef, planting.Source, map);
        introduced.Growth = 0.75f;
        guYueBill.repeatMode = BillRepeatModeDefOf.Forever;
        TickUntil(() => map.listerThings.ThingsOfDef(orchidDef).Count > 1, 11000,
            "The introduced Moon Orchid spread under the specialized bill");
        Check(introduced.Growth > 0.75f && map.listerThings.ThingsOfDef(orchidDef).All(thing =>
            spring.HabitatContains(thing.Position) && GuFloraGrowth.SuitableGround(
                orchidDef.GetCompProperties<CompProperties_GuSpiritFlora>(), thing.Position,
                cell => cell.InBounds(map) ? cell.GetTerrain(map) : null)),
            "The host plant grew and every new Orchid occupied suitable habitat");
        Check(spring.Reserve == stones, "Nourishment never changed the finite primeval reserve");
        File.WriteAllText(SpringCultivationState, JsonSerializer.Serialize(Snapshot(spring, cultivator)));
        if (ManagedProductionFixture) ExerciseManagedProduction(spring, cultivator);
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static SpringCultivationSnapshot Snapshot(CompGuSpiritSpring spring, Pawn cultivator) =>
        new(cultivator.ThingID, spring.BasicNourishment, spring.GuYueNourishment, spring.Reserve, spring.Resource.Nourishment.NextPulse);

    private static Pawn SpringWorker(SpringCultivationSnapshot snapshot) =>
        PawnsFinder.AllMaps_FreeColonistsSpawned.Single(pawn => pawn.ThingID == snapshot.CultivatorId);

    private static void VerifySpringCultivationReload()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        var saved = JsonSerializer.Deserialize<SpringCultivationSnapshot>(File.ReadAllText(SpringCultivationState));
        var cultivator = SpringWorker(saved);
        var spring = SpringOn(cultivator.Map);
        var table = (Building_GuSpiritSpring)spring.parent;
        Check(Snapshot(spring, cultivator) == saved && GuMoonlightStudy.Research.IsFinished &&
            Current.Game.GetComponent<GuMoonlightStudy>().Learned &&
            Find.Maps.All(map => map.listerThings.ThingsOfDef(MoonlightManual).Count == 0),
            "Fresh process retained exact spring reserves, scheduled dissipation and research without a manual");
        var bill = table.BillStack.Bills.OfType<Bill_GuSpringNourishment>().Single(b => b.recipe == NourishGuYue);
        Check(bill.repeatMode == BillRepeatModeDefOf.Forever, "The native repeat bill survived the fresh process");
        AwaitCultivationBill(cultivator, bill);
        int before = spring.GuYueNourishment;
        TickUntil(() => spring.GuYueNourishment > before, 3500, "Specialized production replenished its reserve after reload");
    }

    private static void AwaitCultivationBill(Pawn cultivator, Bill bill)
    {
        const int MaintenanceWindow = 65000;
        TickUntil(() => bill.ShouldDoNow() || cultivator.CurJob?.bill == bill, MaintenanceWindow,
            "Dissipation and habitat work brought the reserve back to its maintenance threshold");
        cultivator.needs.food.CurLevelPercentage = 1f;
        cultivator.needs.rest.CurLevelPercentage = 1f;
        if (cultivator.CurJob?.bill != bill) cultivator.jobs.StopAll();
        TickUntil(() => cultivator.CurJob?.bill == bill, 6000, "Autonomous specialized work resumed without the manual");
    }

    private static void VerifySpringCultivationUpgrade()
    {
        var spring = SpringOn(Find.Maps.Single(GuPocketSiteDef.IsSpringCavern));
        Check(spring.parent is Building_GuSpiritSpring table && table.BillStack.Count == 0,
            $"The saved {spring.parent.GetType().Name} has an empty native bill stack after migration");
        Check(spring.BasicNourishment == 0 && spring.GuYueNourishment == 0,
            "The migrated spring starts with empty nourishment reserves");
        VerifySpringDiversityLegacy();
    }

    private static IEnumerator<Func<bool>> springCultivationVisual;

    private static void UpdateSpringCultivationVisual()
    {
        if (springCultivationVisual == null) return;
        try
        {
            if (springCultivationVisual.Current?.Invoke() == false || springCultivationVisual.MoveNext()) return;
            Report("PASS visual");
        }
        catch (Exception error) { Report($"FAIL visual {error}"); }
        springCultivationVisual = null;
        Application.Quit();
    }

    private static IEnumerable<Func<bool>> SpringCultivationVisual()
    {
        var saved = JsonSerializer.Deserialize<SpringCultivationSnapshot>(File.ReadAllText(SpringCultivationState));
        var cultivator = SpringWorker(saved);
        var spring = SpringOn(cultivator.Map);
        var map = cultivator.Map;
        Current.Game.CurrentMap = map;
        Find.CameraDriver.SetRootPosAndSize(spring.parent.DrawPos, 13f);
        Find.Selector.ClearSelection();
        Find.Selector.Select(spring.parent);
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Inspect);
        ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).OpenTabType = typeof(ITab_Bills);
        yield return Frames(30);
        var bill = ((Building_GuSpiritSpring)spring.parent).BillStack.Bills.Single(b => b.recipe == NourishGuYue);
        AwaitCultivationBill(cultivator, bill);
        TickUntil(() => cultivator.CurJob?.bill == bill && cultivator.jobs.curDriver.CurToilString == "DoRecipeWork",
            4000, "Rendering the spring during native nourishment work");
        TickUntil(() => spring.parent.IsHashIntervalTick(90), 90);
        ((Building_GuSpiritSpring)spring.parent).UsedThisTick();
        yield return Frames(3);
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "spring-cultivation-visual.png");
        ScreenCapture.CaptureScreenshot(file);
        yield return Frames(12);
        Check(File.Exists(file) && new FileInfo(file).Length > 0, "Native spring and Bills tab screenshot captured");
    }
}
