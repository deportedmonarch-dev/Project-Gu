using System.Diagnostics;
using HarmonyLib;
using ProjectGu;
using ProjectGu.Hunting;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static bool HuntingZones => GenCommandLine.CommandLineArgPassed("guhuntingzones");
    private static GuHuntingPlanner Planner(Map map) => map.GetComponent<GuHuntingPlanner>();
    private static Zone_GuHunting[] Zones(Map map) => map.zoneManager.AllZones.OfType<Zone_GuHunting>().ToArray();

    private static Zone_GuHunting MakeZone(IEnumerable<IntVec3> cells)
    {
        var designator = new Designator_GuHuntingZone();
        var ground = cells.ToArray();
        int before = Zones(Find.CurrentMap).Length;
        Check(ground.All(cell => designator.CanDesignateCell(cell).Accepted), "Native designation accepts the fixture ground");
        Find.Selector.ClearSelection();
        designator.DesignateMultiCell(ground);
        var zone = Find.Selector.SelectedZone as Zone_GuHunting;
        Check(zone?.CellCount == ground.Length && Zones(Find.CurrentMap).Length == before + 1,
            $"Native designation creates one contiguous zone ({ground.Length} cells, {zone?.CellCount} selected)");
        return zone;
    }

    private static void ZonePolicy(Zone_GuHunting zone, int target, int reserve = 0,
        bool once = false, bool paused = false, bool renew = false) =>
        Check(Planner(zone.Map).TryConfigure(zone, GuLureDeployment.Stock, target, reserve, once, paused, renew),
            "The planner accepts the zone policy");

    private static IntVec3[] ZoneGround(Map map, Pawn actor, int width, int height)
    {
        var ground = CellRect.CenteredOn(actor.Position, 100, 100).Cells
            .Where(cell => cell.InBounds(map) && !cell.InNoZoneEdgeArea(map))
            .OrderBy(cell => cell.DistanceToSquared(actor.Position))
            .Select(cell => new CellRect(cell.x, cell.z, width, height).Cells.ToArray())
            .First(cells => actor.CanReach(cells[0], PathEndMode.OnCell, Danger.None)
                && cells.All(cell => cell.InBounds(map) && !cell.InNoZoneEdgeArea(map) && map.zoneManager.ZoneAt(cell) == null
                    && !cell.GetThingList(map).Any(thing => thing is not Pawn && (!thing.def.destroyable
                        || thing is Building_GuDeployedLure || thing.def == GuLureDeployment.Stock))));
        foreach (var cell in ground)
        {
            foreach (var thing in cell.GetThingList(map).ToArray())
                if (thing is not Pawn) thing.Destroy();
            map.roofGrid.SetRoof(cell, null);
            map.fogGrid.Unfog(cell);
            map.terrainGrid.SetTerrain(cell, TerrainDefOf.Soil);
        }
        return ground;
    }

    private static void ExerciseHuntingZones()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        var map = Find.CurrentMap;
        var workers = map.mapPawns.FreeColonistsSpawned.Take(2).ToArray();
        var actor = workers[0];
        var rival = workers[1];
        foreach (var pawn in map.mapPawns.FreeColonistsSpawned) pawn.drafter.Drafted = true;
        var designator = new Designator_GuHuntingZone();
        var research = DefDatabase<ResearchProjectDef>.GetNamed("GU_BasicGuHunting");
        Check(!designator.Visible && !designator.CanDesignateCell(actor.Position).Accepted, "Research gates hunting zones");
        Find.ResearchManager.FinishProject(research, doCompletionDialog: false);
        Check(designator.Visible && DefDatabase<DesignationCategoryDef>.GetNamed("Zone").AllResolvedDesignators
            .OfType<Designator_GuHuntingZone>().Any(), "Research unlocks the native Architect Zone designation");

        var ground = ZoneGround(map, actor, 16, 7);
        SpawnAwakeningSpring(map, ground[0] + new IntVec3(8, 0, 3));
        var first = MakeZone(ground.Where(cell => cell.x <= ground[0].x + 6));
        var second = MakeZone(ground.Where(cell => cell.x >= ground[0].x + 9));
        Check(first.label != second.label && first.GetZoneAddGizmos().Any()
            && first.GetGizmos().OfType<Designator_ZoneDelete_Shrink>().Any(), "Native naming, expansion and shrink commands are available");
        Find.Selector.ClearSelection();
        Find.Selector.Select(first);
        var extension = ground.Where(cell => cell.x == ground[0].x + 7).ToArray();
        int originalSize = first.CellCount;
        designator.DesignateMultiCell(extension);
        Check(first.CellCount == originalSize + extension.Length && Zones(map).Length == 2, "Expansion extends the selected native zone");

        var water = DefDatabase<TerrainDef>.GetNamed("WaterDeep");
        var inaccessible = ground[0] + new IntVec3(3, 0, 3);
        foreach (var cell in GenAdjFast.AdjacentCells8Way(inaccessible)) map.terrainGrid.SetTerrain(cell, water);
        Check(!actor.CanReach(inaccessible, PathEndMode.OnCell, Danger.None), "The natural island is suitable but unreachable");
        Check(map.areaManager.TryMakeNewAllowed(out var allowed), "Native allowed-area controls are available");
        allowed[actor.Position] = true;
        foreach (var pawn in map.mapPawns.FreeColonistsSpawned) pawn.playerSettings.AreaRestrictionInPawnCurrentMap = allowed;
        ZonePolicy(first, 2, 2);
        ZonePolicy(second, 2, 1);
        var stock = FixtureStack(GuLureDeployment.Stock, 3, map, EmptyCargoCell(map, actor.Position, actor, 5));
        for (int i = 0; i < 30; i++) Find.TickManager.DoSingleTick();
        Check(Planner(map).Metrics.Pending == 0, "Forbidden work areas prevent authorization");
        foreach (var pawn in map.mapPawns.FreeColonistsSpawned) pawn.playerSettings.AreaRestrictionInPawnCurrentMap = null;
        TickUntil(() => Planner(map).Metrics.Pending == 1, 650, "Competing zones claim only one unit above the shared reserve");
        for (int i = 0; i < 620; i++) Find.TickManager.DoSingleTick();
        Check(Planner(map).Metrics.Pending == 1, "The shared stock floor holds through fallback reconciliation");
        var owner = new[] { first, second }.Single(zone => zone.Policy.Owned.Count == 1);
        var marker = owner.Policy.Owned.Single();
        Check(owner == map.zoneManager.ZoneAt(marker.Position) && marker.Position != inaccessible,
            "Planner chooses reachable ground inside its owner's zone");
        var job = HuntingGiver.JobOnCell(actor, marker.Position);
        Check(job != null, "A mortal can take the existing native deployment job");
        stock.SetForbidden(true);
        Check(HuntingGiver.JobOnCell(actor, marker.Position) == null && !job.TryMakePreToilReservations(actor, false),
            "An automated order respects forbidden stock even when its worker is drafted");
        stock.SetForbidden(false);
        stock.stackCount = 2;
        Check(!job.TryMakePreToilReservations(actor, false), "Reservation revalidates a late stock decrease");
        stock.stackCount = 3;
        Check(actor.jobs.TryTakeOrderedJob(job) && HuntingGiver.JobOnCell(rival, marker.Position) == null,
            "Native reservations prevent two workers claiming one position");
        TickUntil(() => LureAt(map, marker.Position) != null || actor.CurJob != job, 3500);
        Check(LureAt(map, marker.Position) != null,
            $"Native hauling sets out the physical lure (worker {actor.Position}, target {marker.Position}, job {actor.CurJob}, "
            + $"order {marker.Spawned}, carried {actor.carryTracker.CarriedThing}, stock {stock.stackCount})");
        var physical = LureAt(map, marker.Position);
        Check(stock.stackCount == 2 && owner.Policy.Live.Contains(physical), "Physical deployment preserves exact stock and protected reserve");
        ZonePolicy(owner, 0);
        Check(physical.Spawned, "Reducing the target preserves placed lures");

        var other = owner == first ? second : first;
        ZonePolicy(other, 1, 2, once: true, paused: true);
        var extra = FixtureStack(GuLureDeployment.Stock, 5, map, EmptyCargoCell(map, actor.Position, actor, 5));
        for (int i = 0; i < 10; i++) Find.TickManager.DoSingleTick();
        Check(other.Policy.Owned.Count == 0, "Pausing prevents new deployment");
        ZonePolicy(other, 1, 2, once: true);
        TickUntil(() => other.Policy.Owned.Count == 1, 60, "Resuming issues the finite batch");
        var batchMarker = other.Policy.Owned.Single();
        Check(other.Policy.Remaining == 0, "A one-time batch spends its authorization at issuance");
        new Designator_Cancel().DesignateSingleCell(batchMarker.Position);
        for (int i = 0; i < 650; i++) Find.TickManager.DoSingleTick();
        Check(other.Policy.Owned.Count == 0 && other.Policy.Canceled == 1, "Cancel never silently renews a one-time batch");
        ZonePolicy(other, 1, 2, once: true, renew: true);
        TickUntil(() => other.Policy.Owned.Count == 1, 60, "Explicit renewal releases the canceled batch");
        var reducedMarker = other.Policy.Owned.Single();
        other.RemoveCell(reducedMarker.Position);
        Check(reducedMarker.Destroyed, "Shrinking the zone synchronously cancels a removed position");

        ZonePolicy(other, 2, 2, renew: true);
        TickUntil(() => other.Policy.Owned.Count == 2, 60, "Automatic mode authorizes two concurrent destinations");
        var canceled = other.Policy.Owned.OrderBy(mark => mark.thingIDNumber).First();
        new Designator_Cancel().DesignateSingleCell(canceled.Position);
        for (int i = 0; i < 650; i++) Find.TickManager.DoSingleTick();
        Check(other.Policy.Owned.Count == 1 && other.Policy.EffectiveTarget == 1, "Automatic cancellation leaves one slot dormant until renewed");
        ZonePolicy(other, 2, 2, renew: true);
        TickUntil(() => other.Policy.Owned.Count == 2, 60, "Renewal restores the original automatic target");

        // Keep two stacks reservable so both workers can claim in the same tick.
        var orders = other.Policy.Owned.OrderBy(mark => mark.thingIDNumber).ToArray();
        var active = HuntingGiver.JobOnCell(actor, orders[0].Position);
        Check(active != null && actor.jobs.TryTakeOrderedJob(active), "The first worker takes a managed order");
        var queued = HuntingGiver.JobOnCell(rival, orders[1].Position);
        Check(queued != null && queued.TryMakePreToilReservations(rival, false), "A second worker simultaneously reserves the other order");
        rival.jobs.jobQueue.EnqueueLast(queued);
        TickUntil(() => actor.carryTracker.CarriedThing?.def == GuLureDeployment.Stock, 2000,
            "An automatically authorized job reaches physical pickup before saving");
        Check(extra.Spawned && other.Policy.Owned.Count == 2, "Active and queued work count once each against the same target");
        AssertNoErrors("hunting zones new");
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyHuntingZonesReload()
    {
        var map = Find.CurrentMap;
        var zone = Zones(map).Single(zone => zone.Policy.Owned.Count == 2);
        var previous = Zones(map).Single(other => other != zone);
        var workers = map.mapPawns.FreeColonistsSpawned;
        Check(previous.Policy.Target == 0 && previous.Policy.Live.Count == 1 && zone.Policy.Reserve == 2,
            "Fresh-process reload restores zone settings and indexes physical lures");
        Check(workers.Any(pawn => IsDeploying(pawn) && pawn.carryTracker.CarriedThing != null)
            && workers.Any(pawn => zone.Policy.Owned.Any(marker => map.reservationManager.IsReserved(marker.Position)
                && pawn.jobs.jobQueue.Any(queued => queued.job.targetC.Thing == marker))),
            "Fresh-process reload retains active pickup and queued reservations");
        var activeWorker = workers.Single(pawn => IsDeploying(pawn) && pawn.carryTracker.CarriedThing != null);
        TickUntil(() => zone.Policy.Live.Count == 1, 2500, "The active managed job completes after loading");
        zone.Delete(playSound: false);
        Check(zone.Policy.Owned.Count == 0 && map.listerThings.ThingsOfDef(GuLureDeployment.Deployed).Count == 2,
            "Native deletion cancels queued work and preserves both physical lures");

        var spot = EmptyCargoCell(map, activeWorker.Position, activeWorker, 6);
        OrderHuntingLure(activeWorker, spot);
        GuLureDeployment.MarkerAt(map, spot).GetGizmos().OfType<Command_Toggle>()
            .Single(gizmo => gizmo.defaultLabel == "Replace lure").toggleAction();
        TickUntil(() => LureAt(map, spot) != null, 2500, "Manual placement stays independent of zone quotas");
        var old = LureAt(map, spot);
        old.ResolveDue(Find.TickManager.TicksGame + HuntingProps.activeDurationTicks);
        TickUntil(() => GuLureDeployment.MarkerAt(map, spot) != null, 60, "An expired lure at an individual position is replaced");
        new Designator_Cancel().DesignateSingleCell(spot);
        Check(!Planner(map).HasSpot(spot), "Canceling an individually tended order removes its replacement policy");
        ZonePolicy(previous, 2, 2, paused: true);
        var reviewOrder = previous.cells.First(cell => GuLureDeployment.CanSetOut(map, cell) && cell != previous.Policy.Live.Single().Position);
        new Designator_GuDeployLure().DesignateSingleCell(reviewOrder);
        AssertNoErrors("hunting zones gameplay");
        GameDataSaveLoader.SaveGame("hunting-zones-review");
        new Designator_Cancel().DesignateSingleCell(reviewOrder);
        MeasureHuntingZones(map, activeWorker);
    }

    private static int pathRequests;

    private static bool IsDeploying(Pawn pawn) => pawn.CurJob?.def.driverClass == typeof(JobDriver_GuDeployLure);

    private static void CountHuntingPath(Pawn ___pawn)
    {
        if (IsDeploying(___pawn)) pathRequests++;
    }

    private static void MeasureHuntingZones(Map map, Pawn actor)
    {
        var planner = Planner(map);
        var ground = ZoneGround(map, actor, 24, 12);
        SpawnAwakeningSpring(map, ground[0] + new IntVec3(6, 0, 7));
        SpawnAwakeningSpring(map, ground[0] + new IntVec3(17, 0, 7));
        var zones = new List<Zone_GuHunting>();
        for (int z = 0; z < 3; z++)
            for (int x = 0; x < 6; x++)
            {
                int left = ground[0].x + x * 4, bottom = ground[0].z + z * 4;
                var zone = MakeZone(new CellRect(left, bottom, 3, 3).Cells);
                zones.Add(zone);
                ZonePolicy(zone, 3, 4, paused: true);
            }
        foreach (var zone in zones.Take(6))
            foreach (var cell in zone.cells.ToArray())
                FixtureStack(ThingDefOf.WoodLog, 1, map, cell).SetForbidden(true);

        var stockCell = EmptyCargoCell(map, actor.Position, actor, 5);
        FixtureStack(GuLureDeployment.Stock, 18, map, stockCell);
        var forbidden = FixtureStack(GuLureDeployment.Stock, 10, map, EmptyCargoCell(map, actor.Position, actor, 5));
        forbidden.SetForbidden(true);
        var harmony = new Harmony("projectgu.priority0test.huntingpaths");
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Pawn_PathFollower), "GenerateNewPathRequest"),
            prefix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(CountHuntingPath)));
        foreach (var pawn in map.mapPawns.FreeColonistsSpawned.ToArray())
        {
            pawn.drafter.Drafted = false;
            pawn.workSettings.EnableAndInitialize();
            foreach (var work in DefDatabase<WorkTypeDef>.AllDefsListForReading) pawn.workSettings.SetPriority(work, 0);
            if (!pawn.WorkTypeIsDisabled(WorkTypeDefOf.Hauling))
                pawn.workSettings.SetPriority(WorkTypeDefOf.Hauling, 1);
        }
        var properties = HuntingProps;
        int duration = properties.activeDurationTicks;
        float chance = properties.attractionChance;
        try
        {
            properties.activeDurationTicks = 350;
            properties.attractionChance = 0;
            Window("paused", 1700);
            foreach (var zone in zones) ZonePolicy(zone, 3, 4);
            var start = planner.Metrics;
            Window("contention", 1700);
            Check(planner.Metrics.Orders > start.Orders && planner.Metrics.PeakPending <= GuHuntingPlanner.MaxPending
                && zones.Take(6).All(zone => zone.Policy.Owned.Count == 0 && zone.Policy.Live.Count == 0),
                "Contended multi-zone workload issues bounded requests only on suitable ground");
            Check(map.listerThings.ThingsOfDef(GuLureDeployment.Stock).Where(item => !item.IsForbidden(Faction.OfPlayer))
                .Sum(item => item.stackCount) >= 4 && forbidden.stackCount == 10,
                "Sustained work preserves the shared reserve and forbidden stock");
            FixtureStack(GuLureDeployment.Stock, 35, map, EmptyCargoCell(map, actor.Position, actor, 5));
            Window("replacement", 3500);
            int initialCapacity = zones.Skip(6).Sum(zone => zone.Policy.Target);
            Check(planner.Metrics.Orders - start.Orders > initialCapacity && planner.Metrics.Placements - start.Placements > 6,
                "The stress window exercises sustained replacement through native hauling");
            Check(planner.Metrics.Due <= Zones(map).Length && planner.Metrics.PeakPending <= GuHuntingPlanner.MaxPending,
                "Due and pending queues stay within their independent bounds");
        }
        finally
        {
            properties.activeDurationTicks = duration;
            properties.attractionChance = chance;
        }
        AssertNoErrors("hunting zones stress");

        void Window(string label, int ticks)
        {
            var before = planner.Metrics;
            int paths = pathRequests;
            var timer = Stopwatch.StartNew();
            for (int i = 0; i < ticks; i++) Find.TickManager.DoSingleTick();
            var after = planner.Metrics;
            Report($"zones {label} zones={Zones(map).Length} ticks={ticks} elapsedMs={timer.Elapsed.TotalMilliseconds:F0} pending={after.Pending} "
                + $"peakPending={after.PeakPending} due={after.Due} reconciles={after.Reconciliations - before.Reconciliations} "
                + $"candidates={after.Candidates - before.Candidates} reachChecks={after.ReachChecks - before.ReachChecks} "
                + $"orders={after.Orders - before.Orders} jobs={after.Jobs - before.Jobs} "
                + $"placed={after.Placements - before.Placements} pathRequests={pathRequests - paths}");
        }
    }

    private static IEnumerable<Func<bool>> HuntingZonesVisual()
    {
        Find.TickManager.Pause();
        Prefs.DevMode = false;
        var map = Find.CurrentMap;
        var zone = Zones(map).Single();
        var lure = zone.Policy.Live.Single();
        Find.CameraDriver.SetRootPosAndSize(lure.DrawPos, 16f);
        Find.Selector.ClearSelection();
        Find.Selector.Select(zone);
        yield return Frames(20);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, "hunting-zone-inspector.png"));
        yield return Frames(10);
        zone.GetGizmos().OfType<Command_Action>().Single(command => command.defaultLabel == "Lure target").action();
        yield return Frames(12);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, "hunting-zone-target.png"));
        yield return Frames(10);
        Find.WindowStack.TryRemove(typeof(Dialog_Slider), doCloseSound: false);
        Find.Selector.ClearSelection();
        Find.Selector.Select(lure);
        yield return Frames(12);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, "hunting-zone-gameplay.png"));
        yield return Frames(10);
    }
}
