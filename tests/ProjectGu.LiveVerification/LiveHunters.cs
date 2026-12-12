using System.Diagnostics;
using System.Text.Json;
using HarmonyLib;
using ProjectGu;
using ProjectGu.Domain;
using ProjectGu.Hunting;
using ProjectGu.Jobs;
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
    private record HunterState(string Worker, int ScoutX, int ScoutZ, int ScoutId, string Target = null, string NativeId = null, int Revision = -1,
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
        var actor = workers.First(pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Hauling)
            && pawn.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("GU_Aperture")) == null);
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
        var planner = map.GetComponent<GuHuntingPlanner>();
        var before = planner.HunterMetrics;
        StartHunterPathMeasurement();
        int duration = 0;
        double distance = 0;
        var last = origin;
        int scoutId = -1;
        var reached = new HashSet<IntVec3>();
        while (duration++ < JobDriver_GuSearchSurface.ScoutDuration && reached.Count < 2)
        {
            Find.TickManager.DoSingleTick();
            if (actor.CurJobDef != GuHunterDefOf.GU_SearchSurface) continue;
            scoutId = scoutId < 0 ? actor.CurJob.loadID : scoutId;
            Check(actor.CurJob.loadID == scoutId, "One native work assignment owns the exploratory route");
            distance += Math.Sqrt(last.DistanceToSquared(actor.Position));
            last = actor.Position;
            if (actor.Position == actor.CurJob.targetA.Cell && actor.jobs.curDriver.CurToilIndex == 1)
                reached.Add(actor.Position);
        }
        Check(reached.Count == 2 && distance >= 12 && Zones(map).Length == 0
            && map.listerThings.ThingsOfDef(GuLureDeployment.Deployed).Count == 0,
            "One wilderness assignment physically reaches two distinct waypoints without zones or lures");
        var after = planner.HunterMetrics;
        Report($"Wilderness route reached {reached.Count} waypoints in {Now - actor.CurJob.startTick} ticks, walked {distance:F1} cells, "
            + $"candidate checks={after.Candidates - before.Candidates}, planner reach requests={after.ReachChecks - before.ReachChecks}, "
            + $"native path requests={hunterPathRequests}, waypoints={string.Join(", ", reached)}");
        GameDataSaveLoader.SaveGame("hunters-review");
        SaveHunters(new HunterState(actor.GetUniqueLoadID(), actor.Position.x, actor.Position.z, scoutId));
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
        Check(scout.def == GuHunterDefOf.GU_SearchSurface && scout.loadID == state.ScoutId && WorkGiver_GuHunter.IsHunting(scout)
            && actor.Position == new IntVec3(state.ScoutX, 0, state.ScoutZ) && actor.workSettings.GetPriority(HunterWork) == 2,
            "Fresh process restored the scouting job, its physical position and native priority");
        var scoutDriver = actor.jobs.curDriver;
        Check((int)AccessTools.Field(typeof(JobDriver_GuSearchSurface), "reachedWaypoints").GetValue(scoutDriver) == 1,
            "Fresh process restored the already completed first waypoint");
        Check(Cultivation.GetOrCreate(actor).State != AwakeningState.Awakened, "The natural Gu hunter is still mortal");
        var second = scout.targetA.Cell;
        var first = (IntVec3)AccessTools.Field(typeof(JobDriver_GuSearchSurface), "previousWaypoint").GetValue(scoutDriver);
        var origin = (IntVec3)AccessTools.Field(typeof(JobDriver_GuSearchSurface), "routeOrigin").GetValue(scoutDriver);
        var waypoint = GenRadial.RadialCellsAround(second, 14f, false).First(candidate =>
            candidate.DistanceToSquared(second) >= 81 && candidate.DistanceToSquared(first) >= 36
            && Math.Abs(candidate.x - origin.x) <= 32 && Math.Abs(candidate.z - origin.z) <= 32
            && GuHuntingPlanner.ScoutCellAllowed(actor, candidate) && map.zoneManager.ZoneAt(candidate) == null
            && candidate.GetThingList(map).Count == 0
            && GenSight.PointsOnLineOfSight(second, candidate).All(cell => cell.Standable(map)));
        var zone = MakeZone(new[] { waypoint });
        var planner = map.GetComponent<GuHuntingPlanner>();
        Check(planner.TryConfigure(zone, GuLureDeployment.Stock, 1, 0, oneTime: false, paused: true),
            "The route fixture uses an accessible nearby zone with no automatic lure deployment");
        var (wild, cohort) = AmbientHunterTarget(map);
        var record = IndividualRegistry.Resolve(wild);
        var cell = GenRadial.RadialCellsAround(waypoint, 5f, false).First(candidate =>
            candidate.InBounds(map) && !candidate.Fogged(map) && candidate.DistanceToSquared(actor.Position) > 36
            && GuSurfaceEcology.PublicHabitat(map, candidate, GuSurfaceHabitat.Forest)
            && GuIndividualRegistry.CanPlaceSurfaceWild(map, candidate, null)
            && GenSight.LineOfSight(waypoint, candidate, map, true)
            && actor.CanReach(candidate, PathEndMode.Touch, Danger.None));
        // Place the already manifested fixture Gu ahead of the moving scout, outside immediate observation range.
        wild.Position = cell;
        wild.Notify_Teleported();
        HoldHunterTarget(wild);
        var revision = cohort.Revision;
        int records = IndividualRegistry.Records.Count;
        Check(planner.FindCapture(actor, Now) != wild, "The scout cannot detect the encounter from beyond its local search radius");
        StartHunterPathMeasurement();
        var before = planner.HunterMetrics;
        int routeStart = scout.startTick;
        TickUntil(() => actor.CurJob?.loadID == state.ScoutId && actor.CurJob.targetA.Cell == waypoint,
            350, "The saved assignment resumes and selects the third waypoint inside the nearby zone");
        TickUntil(() => actor.CurJob?.loadID != state.ScoutId, routeStart + JobDriver_GuSearchSurface.ScoutDuration - Now + 20);
        Check(actor.CurJobDef == GuHunterDefOf.GU_CaptureWildGu && actor.CurJob.targetA.Thing == wild,
            $"Physical scout hands off from route {state.ScoutId} to pursuit of the existing Gu. "
            + $"Ended on {actor.CurJobDef} after {Now - routeStart} ticks at {actor.Position}; waypoint {waypoint}; target {wild.Position}.");
        var after = planner.HunterMetrics;
        Check(actor.Position != second && map.reservationManager.IsReserved(wild) && cohort.Revision == revision
            && IndividualRegistry.Records.Count == records, "Observation and pursuit keep the existing individual and cohort intact");
        StationHunter(rival, wild, 4);
        HunterPriorities(rival, 1);
        Check(!rival.CanReserve(wild) && NativeHunterOffer(rival)?.targetA.Thing != wild,
            "A competing hunter cannot claim the individual already pursued by the scout");
        HunterPriorities(rival, 0);
        zone.Delete(playSound: false);
        Report($"Natural discovery at route tick {Now - routeStart}, candidate checks={after.Candidates - before.Candidates}, "
            + $"planner reach requests={after.ReachChecks - before.ReachChecks}, native path requests={hunterPathRequests}");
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
        var hauler = hunter;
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
            "The same hunter returns to higher-priority Hauling and carries the recovered Gu toward valid storage");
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
        VerifyZoneScoutInterruption(map, zone);
        ExerciseHunterWorkload(map);
        VerifyHunterDeadline(map);
        VerifyHunterPersonalPickup(dormant);
        AssertNoErrors("hunters finish");
    }

    private static void VerifyZoneScoutInterruption(Map map, Zone_Stockpile storage)
    {
        foreach (var pawn in HunterWorkers) HunterPriorities(pawn, 0);
        var hunter = HunterWorkers.First(pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Hauling));
        var ground = GenRadial.RadialCellsAround(hunter.Position, 15f, false).First(cell =>
            cell.DistanceToSquared(hunter.Position) >= 100 && GuHuntingPlanner.ScoutCellAllowed(hunter, cell)
            && map.zoneManager.ZoneAt(cell) == null && cell.GetThingList(map).Count == 0
            && hunter.CanReach(cell, PathEndMode.OnCell, Danger.None));
        var zone = MakeZone(new[] { ground });
        var planner = map.GetComponent<GuHuntingPlanner>();
        Check(planner.TryConfigure(zone, GuLureDeployment.Stock, 1, 0, oneTime: false, paused: true),
            "A hunting zone can guide scouting with automatic lure replacement paused");
        HunterPriorities(hunter, 2, haul: 1);
        TickUntil(() => hunter.CurJobDef == GuHunterDefOf.GU_SearchSurface, 1800, "The scout accepts its next native Work assignment");
        Check(hunter.CurJob.targetA.Cell == ground, "A nearby one-cell hunting zone takes precedence for the first waypoint");
        int scoutId = hunter.CurJob.loadID;
        storage.AddCell(EmptyCargoCell(map, hunter.Position, hunter, 5));
        storage.GetStoreSettings().filter.SetAllow(ThingDefOf.Steel, true);
        var cargo = FixtureStack(ThingDefOf.Steel, 1, map, EmptyCargoCell(map, hunter.Position, hunter, 2));
        TickUntil(() => hunter.CurJob?.loadID != scoutId && hunter.CurJob?.targetA.Thing == cargo, 300,
            "Work re-evaluation interrupts the route when higher-priority native Hauling becomes available");
        TickUntil(() => cargo.Destroyed || cargo.Spawned && storage.ContainsCell(cargo.Position), 1500,
            "The work that interrupted scouting finishes normally");
        zone.Delete(playSound: false);
        HunterPriorities(hunter, 0);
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
        var lureApproach = GenRadial.RadialCellsAround(bait, 16f, false).First(cell =>
            cell.DistanceToSquared(bait) >= 144 && cell.DistanceToSquared(natural.Position) > 144
            && GuHuntingPlanner.ScoutCellAllowed(master, cell) && map.reachability.CanReach(cell, bait, PathEndMode.Touch, TraverseMode.PassDoors));
        TransferToFixture(master, map, lureApproach);
        StationHunter(naturalHunter, natural, 3);
        foreach (var wild in new[] { natural, blocked, unsafeWild }) HoldHunterTarget(wild);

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
        bool masterScoutedLure = false, masterPursued = false, hauled = false;
        GuRecord attracted = null;
        Pawn_GuWildProjection liquor = null;
        StartHunterPathMeasurement();
        for (int tick = 0; tick < samples.Length; tick++)
        {
            long stamp = Stopwatch.GetTimestamp();
            Find.TickManager.DoSingleTick();
            samples[tick] = Stopwatch.GetElapsedTime(stamp).TotalMilliseconds;
            if (!masterScoutedLure && master.CurJobDef == GuHunterDefOf.GU_SearchSurface)
            {
                Check(master.CurJob.targetA.Cell.DistanceToSquared(bait) == 16,
                    "The native scout heads to the surroundings of a deployed lure outside the observation radius");
                masterScoutedLure = true;
                var properties = lure.Properties;
                float chance = properties.attractionChance;
                try
                {
                    properties.attractionChance = 1f;
                    map.GetComponent<GuLureSchedule>().Schedule(lure, Now);
                    map.GetComponent<GuLureSchedule>().MapComponentTick();
                }
                finally { properties.attractionChance = chance; }
                attracted = IndividualRegistry.Records.Single(record => record.CreationEventKey == eventKey);
                liquor = (Pawn_GuWildProjection)IndividualRegistry.ProjectionOf(attracted);
                Check(liquor.HasLureLinger(map, Now) && liquorCohort.MatureCount == adults - 1,
                    "Native attraction settles one spring debit while the hunter scouts");
            }
            masterPursued |= liquor != null && master.CurJob?.targetA.Thing == liquor && master.CurJobDef == GuHunterDefOf.GU_CaptureWildGu;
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
        Check(masterScoutedLure && masterPursued && hauled && end.Captures - start.Captures >= 2
            && IndividualRegistry.ProjectionOf(attracted) is Thing_GuDormantProjection
            && IndividualRegistry.ProjectionOf(naturalRecord) is Thing_GuDormantProjection
            && liquorCohort.MatureCount == adults - 1 && blocked.Spawned && unsafeWild.Spawned,
            "Awakened hunter captures the lured identity while natural capture, competing hauling and blocked exclusions coexist");
    }

    private static void CountHunterPath(Pawn ___pawn, PathRequest __result)
    {
        if (__result != null && ___pawn.CurJob is { } job && WorkGiver_GuHunter.IsHunting(job)) hunterPathRequests++;
    }

    private static void StartHunterPathMeasurement()
    {
        hunterPathRequests = 0;
        var path = AccessTools.DeclaredMethod(typeof(Pawn_PathFollower), "GenerateNewPathRequest");
        const string patchId = "projectgu.priority0test.hunterpaths";
        if (Harmony.GetPatchInfo(path)?.Owners.Contains(patchId) == true) return;
        new Harmony(patchId).Patch(path, postfix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(CountHunterPath)));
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
