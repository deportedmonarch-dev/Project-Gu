using System.Text.Json;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Domain;
using ProjectGu.Springs;
using ProjectGu.Sustenance;
using ProjectGu.Underground;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static bool ManagedProductionFixture => GenCommandLine.CommandLineArgPassed("gumanagedproduction");
    private static string ManagedProductionState => Path.Combine(GenFilePaths.SaveDataFolderPath, "managed-production.json");
    private sealed record ManagedSnapshot(string[] Founders, string Harvest, string OddMealGu, int Due, long Debits,
        int Petals, int FeedRevision, int Hunger, string PillarId);

    private static void ExerciseManagedProduction(CompGuSpiritSpring spring)
    {
        var registry = IndividualRegistry;
        var map = spring.parent.Map;
        string species = CompGuSpiritSpring.ManagedMoonlight;
        var moths = new List<GuRecord>();
        int hope = spring.MatureCountFor("GU_HopeGu");
        Check(hope > 0 && spring.ManagedSpeciesCount == 0, "Natural Hope Gu uses none of the managed capacity");
        var worker = Clan(GuClanRole.MortalWorker).Concat(Clan(GuClanRole.Disciple))
            .First(p => Apertures(p).Count == 0 && !p.WorkTypeIsDisabled(WorkTypeDefOf.PlantCutting)
                && !p.WorkTypeIsDisabled(WorkTypeDefOf.Hauling));
        if (worker.Map != map) TransferToFixture(worker, map, EmptyCargoCell(map, spring.parent.Position, null, 5));
        SetOnlyHaulingWork(worker, WorkTypeDefOf.PlantCutting);
        worker.needs.food.CurLevelPercentage = 1;
        worker.needs.rest.CurLevelPercentage = 1;

        var naturalCohort = ((IGuCohortHabitat)spring).CohortFor(species);
        var wildSpecies = DefDatabase<GuSpeciesDef>.GetNamed(species);
        int wildBefore = naturalCohort.MatureCount;
        long debitsBefore = naturalCohort.ReceiptDebits;
        int recordsBefore = registry.Records.Count(record => record.SpeciesDefName == species);
        int dormantBefore = map.listerThings.ThingsOfDef(wildSpecies.dormantProjectionDef).Count;
        Check(spring.TryManifestWildGu(wildSpecies, registry, out var encounter, out string encounterFailure), encounterFailure);
        var wildProjections = map.mapPawns.AllPawnsSpawned.OfType<Pawn_GuWildProjection>()
            .Where(pawn => pawn.def == wildSpecies.wildProjectionKind.race).ToArray();
        Report($"Natural Moonlight encounter {encounter.Id}: pawns [{string.Join(", ", wildProjections.Select(pawn => $"{pawn.ThingID}/{pawn.GuId}"))}], "
            + $"bound {registry.ProjectionOf(encounter)?.ThingID}, mature {wildBefore}->{naturalCohort.MatureCount}, "
            + $"debits {debitsBefore}->{naturalCohort.ReceiptDebits}, records {recordsBefore}->{registry.Records.Count(record => record.SpeciesDefName == species)}, "
            + $"trigger {encounter.CreationEvidence?.Trigger}, brood {spring.ManagedBroodFor(species) != null}, "
            + $"habitat members {string.Join(", ", registry.HabitatMembers(spring.HabitatId).Select(record => record.Id))}.");
        Check(wildProjections.Length == 1 && registry.Resolve(wildProjections[0]) == encounter
            && registry.ProjectionOf(encounter) == wildProjections[0]
            && encounter.CreationEvidence?.Trigger == GuSourceTriggers.SpringAmbient
            && naturalCohort.MatureCount == wildBefore - 1 && naturalCohort.ReceiptDebits == debitsBefore + 1
            && registry.Records.Count(record => record.SpeciesDefName == species) == recordsBefore + 1
            && map.listerThings.ThingsOfDef(wildSpecies.dormantProjectionDef).Count == dormantBefore
            && spring.ManagedBroodFor(species) == null && !registry.HabitatMembers(spring.HabitatId).Any(),
            "Before founding, one natural cohort debit produced one authorized wild pawn and zero managed members");
        Check(!spring.TryManifestWildGu(wildSpecies, registry, out _, out _)
            && naturalCohort.ReceiptDebits == debitsBefore + 1,
            "An immediate second manifestation was refused without another natural debit");

        for (int i = 0; i < 2; i++)
        {
            var wild = map.mapPawns.AllPawnsSpawned.OfType<Pawn_GuWildProjection>()
                .FirstOrDefault(p => registry.Resolve(p)?.SpeciesDefName == species);
            if (wild == null)
            {
                var cell = spring.ManagedOutputCell();
                Check(GuIndividualRegistry.TryPrepareMaterializationRequest(spring, species, "managed-fixture-founder-" + i, out var request),
                    "The existing wild cohort can supply a founder");
                Check(registry.TryMaterializeCohort(spring, request, map, cell, out var natural, out string drawFailure), drawFailure);
                wild = (Pawn_GuWildProjection)registry.ProjectionOf(natural);
            }
            var founderRecord = registry.Resolve(wild);
            worker.Position = GenAdjFast.AdjacentCellsCardinal(wild.Position)
                .First(c => GuIndividualRegistry.CanPlaceDormant(map, c, null));
            Check(registry.TryCaptureWild(wild, wild.GuRevision, worker, wild.Position, out var founder, out string captureFailure),
                $"A mortal captured an existing Moonlight Gu. {captureFailure}");
            moths.Add(founderRecord);
            if (i == 0)
            {
                StartFounderJob(worker, spring, founder);
                TickUntil(() => worker.carryTracker.CarriedThing == founder && worker.CurJob?.targetC.IsValid == true,
                    4500, "The founder transfer reached the ritual approach with the singleton still carried");
                worker.jobs.EndCurrentJob(JobCondition.InterruptForced, false);
                Check(registry.Resolve(founder) == founderRecord && spring.ManagedSpeciesCount == 0 && !founder.Destroyed,
                    "Interrupting the ritual approach kept the same founder and left the habitat empty");
                if (worker.carryTracker.CarriedThing == founder)
                    Check(worker.carryTracker.TryDropCarriedThing(worker.Position, ThingPlaceMode.Near, out var dropped) && dropped == founder,
                        "The interrupted founder can be recovered intact");
                Report("Interrupted a carried founder on the ritual approach. The original Gu and empty habitat were preserved.");
            }
            OrderFounder(worker, spring, founder, founderRecord);
            if (i == 0)
            {
                TickUntil(() => Now % 250 == 0, 250);
                Check(spring.ManagedBroodFor(species).Offspring.TotalCount == 0,
                    "One retained individual cannot begin reproduction");
                founder = WithdrawFounder(spring, founderRecord);
                Check(spring.ManagedSpeciesCount == 0 && registry.Resolve(founder) == founderRecord,
                    "Withdrawing immediately from a population of one produces local extinction and preserves custody identity");
                OrderFounder(worker, spring, founder, founderRecord);
            }
        }

        var brood = spring.ManagedBroodFor(species);
        TickUntil(() => brood.Offspring.JuvenileCount == 1, 2500, "Two founders plus a nourished host established one developing offspring");
        int firstDuration = brood.Due - brood.Started;
        Check(firstDuration >= GenDate.TicksPerDay && firstDuration <= 2 * GenDate.TicksPerDay &&
            spring.ManagedSpeciesCount == 1 && registry.HabitatMembers(spring.HabitatId).Count() == 2 && spring.MatureCountFor("GU_HopeGu") == hope,
            "The first brood takes one to two days, while canonical founders and Hope Gu are each counted separately");
        brood.Reserve = 3;
        Find.TickManager.DebugSetTicksGame(brood.Due);
        spring.Resource.Nourishment.NextPulse = Now + 5000;
        spring.CompTickRare();
        Check(brood.Established && brood.Offspring.MatureCount == 1 && brood.Offspring.JuvenileCount == 0 &&
            !spring.CanHarvest(species), "Three mature members are protected when the breeding reserve is three");
        // Keep the first harvest and extinction in the same production cycle without a second brood starting.
        int nourishment = spring.Resource.Nourishment.GuYue;
        spring.Resource.Nourishment.GuYue = 0;
        var nourishmentBill = ((Building_GuSpiritSpring)spring.parent).BillStack.Bills.Single(bill => bill.recipe == NourishGuYue);
        nourishmentBill.suspended = true;
        brood.Reserve = 2;
        var home = Home;
        var entrance = Pits(home).Single();
        var localCutters = map.mapPawns.FreeColonistsSpawned.Where(pawn => pawn != worker
                && pawn.workSettings?.Initialized == true && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.PlantCutting))
            .Select(pawn => (Pawn: pawn, Priority: pawn.workSettings.GetPriority(WorkTypeDefOf.PlantCutting))).ToArray();
        foreach (var cutter in localCutters) cutter.Pawn.workSettings.SetPriority(WorkTypeDefOf.PlantCutting, 0);
        for (int hour = 0; hour < 24; hour++) worker.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
        TransferToFixture(worker, home, EmptyCargoCell(home, entrance.Position, null, 4));
        Current.Game.CurrentMap = home;
        worker.workSettings.SetPriority(WorkTypeDefOf.PlantCutting, 0);
        Check(new WorkGiver_TravelForManagedGu().NonScanJob(worker) == null,
            "A worker with Plant Cut disabled was not offered an underground trip");
        worker.workSettings.SetPriority(WorkTypeDefOf.PlantCutting, 1);
        Check(home.areaManager.TryMakeNewAllowed(out var workArea), "The surface fixture created a restricted work area");
        workArea[worker.Position] = true;
        worker.playerSettings.AreaRestrictionInPawnCurrentMap = workArea;
        Check(new WorkGiver_TravelForManagedGu().NonScanJob(worker) == null,
            "A passage outside the worker's allowed area was excluded from surface harvest planning");
        worker.playerSettings.AreaRestrictionInPawnCurrentMap = null;
        TickUntil(() => worker.CurJobDef == GuSpringTravelDefOf.GU_TravelForSpringWork, 4000,
            "Native surface Plant Cut work dispatched the mortal worker to the spring");
        TickUntil(() => worker.Map == map && worker.CurJobDef == GuManagedSpringDefOf.GU_HarvestManagedGu, 4000,
            "The worker stayed underground while native local harvest work was available");
        Check(Find.CurrentMap == home, "Autonomous travel left the player camera on the surface");
        TickUntil(() => brood.Offspring.ReceiptDebits == 1, 4000, "The surface worker harvested exactly one mature offspring");
        TickUntil(() => worker.Map == home, 5000, "The worker returned autonomously when there was no local work left");
        var meal = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("MealSurvivalPack"));
        meal.stackCount = 5;
        GenSpawn.Spawn(meal, EmptyCargoCell(home, entrance.Position, null, 4), home);
        foreach (var food in worker.inventory.GetDirectlyHeldThings().Where(thing => thing.def.IsNutritionGivingIngestible).ToArray())
        {
            worker.inventory.GetDirectlyHeldThings().Remove(food);
            food.Destroy();
        }
        TransferToFixture(worker, map, EmptyCargoCell(map, spring.parent.Position, null, 5));
        worker.needs.food.CurLevelPercentage = 0.20f;
        worker.drafter.Drafted = true;
        TickUntil(() => false, 150);
        Check(worker.Map == map && GuSpringTravel.PlanReturn(worker) == null, "Drafting prevented autonomous return");
        worker.drafter.Drafted = false;
        TickUntil(() => worker.Map == home, 5000, "A hungry worker returned when the reachable food was on the surface");
        TickUntil(() => worker.needs.food.CurLevelPercentage > 0.4f, 4500, "Native eating satisfied the worker on the surface");
        TransferToFixture(worker, map, EmptyCargoCell(map, spring.parent.Position, null, 5));
        for (int hour = 0; hour < 24; hour++) worker.timetable.SetAssignment(hour, TimeAssignmentDefOf.Sleep);
        worker.needs.rest.CurLevelPercentage = 0.22f;
        TickUntil(() => worker.Map == home, 5000, "A tired worker returned at scheduled sleep time without a cavern bed");
        Report("Surface Plant Cut dispatched the mortal worker, collected once, and returned. The same worker returned for a meal and for scheduled rest, and stayed put while drafted.");
        for (int hour = 0; hour < 24; hour++) worker.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
        worker.needs.rest.CurLevelPercentage = 1f;
        TransferToFixture(worker, map, EmptyCargoCell(map, spring.parent.Position, null, 5));
        foreach (var cutter in localCutters)
            cutter.Pawn.workSettings.SetPriority(WorkTypeDefOf.PlantCutting, cutter.Priority);
        var harvested = registry.Records.Single(record => record.CreationEvidence?.Trigger == GuSourceTriggers.ManagedHarvest);
        var projection = (Thing_GuDormantProjection)registry.ProjectionOf(harvested);
        Check(registry.Resolve(projection) == harvested && projection.stackCount == 1 && brood.Offspring.MatureCount == 0
            && registry.HabitatMembers(spring.HabitatId).Count() == 2 && !spring.CanHarvest(species),
            "One cohort debit produced one dormant physical Gu and left both breeders");

        var withdrawn = moths.Select(record => WithdrawFounder(spring, record)).ToArray();
        Check(!withdrawn[0].TryAbsorbStack(withdrawn[1], true) && withdrawn.All(t => t.stackCount == 1)
            && registry.Resolve(withdrawn[0]) != registry.Resolve(withdrawn[1]),
            "Native combine refuses even two same-species Gu with distinct identities");
        Check(spring.ManagedSpeciesCount == 0 && brood.Established, "Local extinction preserves first-establishment history");
        OrderFounder(worker, spring, withdrawn[0], moths[0]);
        OrderFounder(worker, spring, withdrawn[1], moths[1]);
        spring.Resource.Nourishment.GuYue = nourishment;
        nourishmentBill.suspended = false;
        TickUntil(() => brood.Offspring.JuvenileCount == 1, 2500, "Founder reintroduction restarted production");
        Check(brood.Due - brood.Started >= 3 * GenDate.TicksPerDay && brood.Due - brood.Started <= 9 * GenDate.TicksPerDay,
            "Re-establishment uses the ordinary three-to-nine-day replacement interval");

        var large = SpawnManagedFurniture<Building_GuStorageBowl>("GU_LargeStorageBowl", map, projection.Position);
        var pillar = SpawnManagedFurniture<Building_GuFeedingPillar>("GU_FeedingPillar", map, large.Position);
        var overlap = SpawnManagedFurniture<Building_GuFeedingPillar>("GU_FeedingPillar", map, large.Position, pillar);
        overlap.GetStoreSettings().filter.SetDisallowAll();
        var small = SpawnManagedFurniture<Building_GuStorageBowl>("GU_SmallStorageBowl", map, pillar.Position);
        foreach (var furniture in new Building[] { small, large, pillar })
            Check(furniture.GetInspectString().Split('\n').All(line => !string.IsNullOrWhiteSpace(line)),
                $"{furniture.LabelCap} displays no empty inspection lines");
        Check(large.AllSlotCells().Sum(c => c.GetMaxItemsAllowedInCell(map)) == 40
            && small.Position.GetMaxItemsAllowedInCell(map) == 1
            && small.TryGetComp<CompAffectedByFacilities>().LinkedFacilitiesListForReading.Contains(pillar),
            "Native storage supplies forty separate slots, one small-bowl slot and native facility links");
        Check(large.TryGetComp<CompAffectedByFacilities>().LinkedFacilitiesListForReading.Contains(pillar)
            && large.TryGetComp<CompAffectedByFacilities>().LinkedFacilitiesListForReading.Contains(overlap),
            "Two native facilities can link to the same large bowl");
        small.GetStoreSettings().filter.SetDisallowAll();
        var petals = DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidPetals");
        var feed = FixtureStack(petals, 12, map, EmptyCargoCell(map, pillar.Position, null, 4));
        SetOnlyHaulingWork(worker, WorkTypeDefOf.Hauling);
        worker.jobs.StopAll();
        TickUntil(() => large.GetSlotGroup().HeldThings.Contains(projection) && feed.ParentHolder == pillar,
            14000, "Native hauling put the exact harvested individual and the physical feed in their filtered storage");
        var other = SpawnDormant(Species("GU_DevTestSpringGu"), map, EmptyCargoCell(map, worker.Position, null, 4));
        IntVec3 bowlCell = projection.Position;
        Check(!projection.CanStackWith(other) && projection.SplitOff(1) == projection,
            "A native full split takes the original singleton");
        GenSpawn.Spawn(projection, bowlCell, map);
        Check(registry.Resolve(projection) == harvested,
            "Withdrawing a singleton by native split preserves the same physical Gu and canonical identity");
        var liquorSpecies = Species("GU_LiquorWorm");
        var liquorCell = EmptyCargoCell(map, worker.Position, null, 4);
        Check(registry.TrySpawnDevelopmentGu(liquorSpecies, map, liquorCell, configuredSpecies: true, out var worm), "Spawned a Liquor Worm to verify odd meals");
        worker.Position = GenAdjFast.AdjacentCellsCardinal(liquorCell)
            .First(c => GuIndividualRegistry.CanPlaceDormant(map, c, null));
        Check(registry.TryCaptureWild(worm, worm.GuRevision, worker, liquorCell, out var dormantWorm, out string wormFailure), wormFailure);
        var liquor = registry.Resolve(dormantWorm);
        pillar.GetStoreSettings().filter.SetAllow(ThingDefOf.Beer, true);
        var beer = FixtureStack(ThingDefOf.Beer, 1, map, EmptyCargoCell(map, pillar.Position, null, 4));
        bool SecondDeliveryComplete() => large.GetSlotGroup().HeldThings.Contains(dormantWorm) &&
            FeedCount(pillar, ThingDefOf.Beer) == 1;
        try
        {
            TickUntil(SecondDeliveryComplete, 14000,
                "Native hauling stored a second canonical individual and one odd-meal drink");
        }
        finally
        {
            if (!SecondDeliveryComplete())
                Report($"Second delivery: Gu stored={large.GetSlotGroup().HeldThings.Contains(dormantWorm)}, " +
                    $"spawned={dormantWorm.Spawned}, forbidden={dormantWorm.IsForbidden(worker)}; " +
                    $"beer stored={FeedCount(pillar, ThingDefOf.Beer)}, spawned={beer.Spawned}, destroyed={beer.Destroyed}; " +
                    $"worker={worker.Position} job={worker.CurJob} carrying={worker.carryTracker.CarriedThing}.");
        }

        var moonState = MakeHungry(harvested);
        var liquorState = MakeHungry(liquor);
        var supply = pillar.GetDirectlyHeldThings().Single(t => t.def == petals);
        var loose = FixtureStack(petals, 1, map, EmptyCargoCell(map, pillar.Position, null, 4));
        loose.SetForbidden(true, false);
        var rotInside = supply.TryGetComp<CompRottable>();
        var rotOutside = loose.TryGetComp<CompRottable>();
        float beforeInside = rotInside.RotProgress;
        float beforeOutside = rotOutside.RotProgress;
        rotInside.CompTickRare();
        rotOutside.CompTickRare();
        float expected = GenTemperature.RotRateAtTemperature(supply.AmbientTemperature) * 250f;
        float expectedOutside = GenTemperature.RotRateAtTemperature(loose.AmbientTemperature) * 250f;
        Check(expected > 0 && Math.Abs(rotInside.RotProgress - beforeInside - expected * 0.5f) < 0.01f
            && Math.Abs(rotOutside.RotProgress - beforeOutside - expectedOutside) < 0.01f,
            "Held feed advances native rot at exactly half the ambient rate");
        GuSustenanceComponent.Instance.Visit(registry, harvested, Now);
        GuSustenanceComponent.Instance.Visit(registry, liquor, Now);
        Check(moonState.FeedRevision == 1 && moonState.lastFeedSource == "feeding altar" &&
            registry.SustenanceRateOf(harvested) == 1d && FeedCount(pillar, petals) == 11
            && FeedCount(overlap, petals) == 0 && liquorState.FeedRevision == 1 && FeedCount(pillar, ThingDefOf.Beer) == 0,
            "One pillar removes one petal for a two-petal meal and conserves the unused half of the first beer");

        var snapshot = new ManagedSnapshot(moths.Select(r => r.Id).ToArray(), harvested.Id, liquor.Id, brood.Due,
            brood.Offspring.ReceiptDebits, FeedCount(pillar, petals), moonState.FeedRevision, moonState.NourishmentTicks, pillar.ThingID);
        File.WriteAllText(ManagedProductionState, JsonSerializer.Serialize(snapshot));
    }

    private static void VerifyManagedProductionReload()
    {
        var snapshot = JsonSerializer.Deserialize<ManagedSnapshot>(File.ReadAllText(ManagedProductionState));
        var registry = IndividualRegistry;
        var harvested = registry.Resolve(snapshot.Harvest);
        var projection = (Thing_GuDormantProjection)registry.ProjectionOf(harvested);
        var spring = SpringOn(projection.Map);
        var brood = spring.ManagedBroodFor(CompGuSpiritSpring.ManagedMoonlight);
        var pillar = projection.Map.listerBuildings.AllBuildingsColonistOfDef(DefDatabase<ThingDef>.GetNamed("GU_FeedingPillar"))
            .OfType<Building_GuFeedingPillar>().Single(building => building.ThingID == snapshot.PillarId);
        var petals = DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidPetals");
        var moonState = harvested.GetState<GuNourishment>();
        Check(GuMoonlightStudy.Research.IsFinished && Find.Maps.All(map => map.listerThings.ThingsOfDef(MoonlightManual).Count == 0)
            && registry.HabitatMembers(spring.HabitatId).Select(r => r.Id).OrderBy(id => id).SequenceEqual(snapshot.Founders.OrderBy(id => id))
            && brood.Offspring.ReceiptDebits == snapshot.Debits && brood.Offspring.JuvenileCount == 1
            && brood.Due == snapshot.Due && brood.Reserve == 2 && brood.Established,
            "A fresh process resolved both founders, the replacement brood, breeding reserve and single harvest debit");
        Check(projection.Position.GetSlotGroup(projection.Map)?.parent is Building_GuStorageBowl
            && moonState.FeedRevision == snapshot.FeedRevision && moonState.NourishmentTicks == snapshot.Hunger
            && FeedCount(pillar, petals) == snapshot.Petals, "The same stored physical Gu, its nourishment and contained feed survived reload");
        var liquor = registry.Resolve(snapshot.OddMealGu);
        var state = MakeHungry(liquor);
        int revision = state.FeedRevision;
        GuSustenanceComponent.Instance.Visit(registry, liquor, Now);
        Check(FeedCount(pillar, ThingDefOf.Beer) == 0 && state.FeedRevision == revision + 1,
            "After reload the second odd meal used the saved half-unit without creating or consuming a second beer");
        MakeHungry(liquor);
        GuSustenanceComponent.Instance.Visit(registry, liquor, Now);
        Check(state.FeedRevision == revision + 1, "A third odd meal without physical feed was refused");

        AdvanceBroodToMaturity(spring, brood);
        Check(brood.Offspring.MatureCount == 1, "The saved replacement matured once");
        spring.CompTickRare();
        Check(brood.Offspring.JuvenileCount == 1, "The population continued recovering toward habitat capacity");
        AdvanceBroodToMaturity(spring, brood);
        foreach (string id in snapshot.Founders) WithdrawFounder(spring, registry.Resolve(id));
        spring.CompTickRare();
        Check(!registry.HabitatMembers(spring.HabitatId).Any() && brood.Offspring.MatureCount == 2
            && brood.Offspring.JuvenileCount == 1 && brood.Offspring.ReceiptDebits == snapshot.Debits,
            "Two anonymous mature members sustained a new brood after both original founders withdrew");
    }

    private static void AdvanceBroodToMaturity(CompGuSpiritSpring spring, GuManagedBrood brood)
    {
        Find.TickManager.DebugSetTicksGame(brood.Due);
        spring.Resource.Nourishment.NextPulse = Now + 5000;
        spring.CompTickRare();
    }

    private static IEnumerable<Func<bool>> ManagedProductionVisual()
    {
        var snapshot = JsonSerializer.Deserialize<ManagedSnapshot>(File.ReadAllText(ManagedProductionState));
        var projection = IndividualRegistry.ProjectionOf(IndividualRegistry.Resolve(snapshot.Harvest));
        var spring = SpringOn(projection.Map);
        var entrance = Pits(Home).Single();
        CameraJumper.TryJumpAndSelect(entrance);
        foreach (var step in CaptureSpringScreen("spring-view-command")) yield return step;
        entrance.GetGizmos().OfType<Command_Action>().Single(command => command.defaultLabel == "View spirit spring").action();
        Check(Find.CurrentMap == projection.Map, "The rendered view command selected the spring map");
        var bowl = projection.Position.GetSlotGroup(projection.Map).parent as Building_GuStorageBowl;
        Find.CameraDriver.SetRootPosAndSize((spring.parent.DrawPos + bowl.DrawPos) / 2, 14f);
        Find.Selector.ClearSelection();
        Find.Selector.Select(bowl);
        spring.CompTickRare();
        foreach (var step in CaptureSpringScreen("managed-production", settleFrames: 30)) yield return step;

        var worker = spring.parent.Map.mapPawns.FreeColonistsSpawned.First(pawn => !pawn.Drafted);
        var founder = WithdrawFounder(spring, IndividualRegistry.Resolve(snapshot.Founders[0]));
        StartFounderJob(worker, spring, founder);
        TickUntil(() => worker.carryTracker.CarriedThing == founder && worker.CurJob?.targetC.IsValid == true,
            4500, "The founder reached the spring approach for the rendered check");
        Find.Selector.ClearSelection();
        Find.Selector.Select(worker);
        Find.CameraDriver.SetRootPosAndSize(spring.PoolFocalCell.ToVector3Shifted(), 13f);
        foreach (var step in CaptureSpringScreen("5b-founder-walk")) yield return step;
        worker.jobs.EndCurrentJob(JobCondition.InterruptForced, false);
    }

    private static void StartFounderJob(Pawn worker, CompGuSpiritSpring spring, Thing_GuDormantProjection thing)
    {
        var job = JobMaker.MakeJob(GuManagedSpringDefOf.GU_RetainMoonlight, thing, spring.parent);
        job.count = 1;
        Check(worker.jobs.TryTakeOrderedJob(job), "A colonist accepted the founder transfer order");
    }

    private static void OrderFounder(Pawn worker, CompGuSpiritSpring spring, Thing_GuDormantProjection thing, GuRecord record)
    {
        StartFounderJob(worker, spring, thing);
        TickUntil(() => record.Placement == GuPlacementKind.Contained && record.ContainerKind == GuContainerKind.Habitat
            && record.ContainerId == spring.HabitatId, 4500, "Native work transferred the founder into FR-01b custody");
        Check(IndividualRegistry.Resolve(record.Id) == record,
            $"The retained identity resolves (spring {spring.HabitatId}, canonical anchor {record.AnchorHint}, cell {record.LastKnown?.Cell}, actionable {record.IsActionable})");
        Check(IndividualRegistry.ProjectionOf(record) == null, "The retained Gu has no bound physical projection");
        Check(thing.Destroyed, "The deposited singleton was retired");
    }

    private static Thing_GuDormantProjection WithdrawFounder(CompGuSpiritSpring spring, GuRecord record)
    {
        Check(IndividualRegistry.TryWithdrawHabitat(spring, record.Id, record.CustodyRevision, spring.ManagedOutputCell(),
            out var withdrawn, out _, out string reason, development: false), $"Immediately withdrew the same founder. {reason}");
        return withdrawn;
    }

    private static T SpawnManagedFurniture<T>(string name, Map map, IntVec3 around, Thing near = null) where T : Building
    {
        var def = DefDatabase<ThingDef>.GetNamed(name);
        var placement = GenRadial.RadialCellsAround(around, 5.5f, false).First(cell =>
            GenAdj.OccupiedRect(cell, Rot4.North, def.size).Cells.All(c => c.InBounds(map)
                && c.Standable(map) && c.GetThingList(map).Count == 0)
            && (near == null || cell.DistanceToSquared(near.Position) <= 25));
        var made = (T)ThingMaker.MakeThing(def);
        made.SetFaction(Faction.OfPlayer);
        return (T)GenSpawn.Spawn(made, placement, map);
    }

    private static int FeedCount(Building_GuFeedingPillar pillar, ThingDef def) =>
        pillar.GetDirectlyHeldThings().Where(t => t.def == def).Sum(t => t.stackCount);

    private static GuNourishment MakeHungry(GuRecord record)
    {
        var state = GuSustenance.Settle(IndividualRegistry, record, Now);
        state.nourishmentTicks = 0;
        state.starvingTicks = 0;
        return state;
    }
}
