using System.Text.Json;
using ProjectGu;
using ProjectGu.Domain;
using ProjectGu.Springs;
using ProjectGu.Underground;
using RimWorld;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static TerrainDef QiSoil => DefDatabase<TerrainDef>.GetNamed("GU_PrimevalQiRichSoil");
    private static ThingDef NativeGrass => DefDatabase<ThingDef>.GetNamed("GU_SpiritGrass");
    private static ThingDef NativeOrchid => DefDatabase<ThingDef>.GetNamed("GU_MoonOrchid");

    private static void ExerciseBotanical()
    {
        Map home = Find.CurrentMap;
        Pawn pawn = home.mapPawns.FreeColonistsSpawned.First();
        var site = OpenIndependentSite(pawn, home, exerciseRejection: true);
        Map cave = site.Levels.Single().LiveMap;
        var spring = BotanicalSpring(cave);
        AssertBotanicalHabitat(cave, spring);
        int reserve = spring.Reserve;
        int juvenile = spring.HopeGuJuvenile;
        var grass = cave.listerThings.ThingsOfDef(NativeGrass).Cast<Plant>().ToArray();
        Check(grass.All(plant => plant.Growth >= 0.84f && plant.GrowthRateFactor_Light == 1f),
            "Seeded grass has mature coverage and can grow on the roofed bank");

        var step = spring.CompGetGizmosExtra().OfType<Command_Action>()
            .Single(action => action.defaultLabel == "GU: Simulate flora growth step");
        var harmed = grass[0];
        harmed.HitPoints -= 12;
        int damaged = harmed.HitPoints;
        step.action();
        Check(harmed.HitPoints > damaged && harmed.HitPoints <= harmed.MaxHitPoints, "A native grass patch partly recovers");
        harmed.Destroy();
        step.action();
        Plant replacement = cave.listerThings.ThingsOfDef(NativeGrass).Cast<Plant>().Single(plant => !grass.Contains(plant));
        Check(replacement.Growth < 0.84f && spring.Reserve == reserve && spring.HopeGuAvailable == 3
            && spring.HopeGuJuvenile == juvenile, "One juvenile grass patch replaces one vacancy with unchanged cohorts and reserve");
        AssertBotanicalHabitat(cave, spring);

        var exit = site.Endpoints.Single(end => !end.IsSurface).Anchor;
        TransferToFixture(pawn, cave, exit.Position + East);
        var garden = CellRect.CenteredOn(exit.Position + new IntVec3(4, 0, 0), 1);
        IntVec3 cell = garden.Cells
            .First(candidate => candidate.GetTerrain(cave) == QiSoil
            && PlantUtility.CanNowPlantAt(NativeOrchid, candidate, cave, false)
            && !candidate.GetThingList(cave).Any(thing => thing is Plant)
            && pawn.CanReach(candidate, PathEndMode.OnCell, Danger.None));
        var zone = new Zone_Growing(cave.zoneManager);
        cave.zoneManager.RegisterZone(zone);
        zone.AddCell(cell);
        zone.SetPlantDefToGrow(NativeOrchid);
        var grower = (WorkGiver_Scanner)DefDatabase<WorkGiverDef>.GetNamed("GrowerSow").Worker;
        // Alpha 5B: moon orchids are seed-gated. With one seed at hand the native work giver issues the seed-carrying sow job.
        var seed = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidSeeds"));
        Check(pawn.inventory.innerContainer.TryAdd(seed, false), "The grower carries one moon orchid seed");
        Job job = grower.JobOnCell(pawn, cell);
        Check(job?.def?.defName == "GU_SowWithMaterial", $"The native growing-zone work giver assigns a seed-gated sowing job ({job?.def?.defName})");
        pawn.jobs.StartJob(job, JobCondition.InterruptForced);
        // A low-skill founder can need over 4,000 ticks for the Alpha 5B orchid's 400 sow work.
        TickUntil(() => cell.GetPlant(cave) is { Growth: > 0f }, 12000);
        var sown = cell.GetPlant(cave);
        Check(sown?.def == NativeOrchid && sown.Growth > 0f && sown.DeliberatelyCultivated()
            && sown.GrowthRateFactor_Light == 1f, $"The native sowing job completed and left a cultivated seedling on Qi soil. "
            + $"Plant work speed={pawn.GetStatValue(StatDefOf.PlantWorkSpeed):F2}, job={pawn.CurJobDef?.defName}, growth={sown?.Growth}");
        Check(pawn.inventory.innerContainer.All(thing => thing.def.defName != "GU_MoonOrchidSeeds"), "The sowing spent the seed");
        VerifyNativeGrowth(replacement, sown);

        IntVec3 surfaceCell = CellRect.CenteredOn(home.Center, 12).Cells.First(candidate => candidate.Standable(home)
            && candidate.GetThingList(home).Count == 0);
        home.terrainGrid.SetTerrain(surfaceCell, TerrainDefOf.Soil);
        Check(!PlantUtility.CanNowPlantAt(NativeOrchid, surfaceCell, home, false),
            "The same empty surface cell rejects Moon Orchid on standard soil");
        home.terrainGrid.SetTerrain(surfaceCell, QiSoil);
        Check(PlantUtility.CanNowPlantAt(NativeOrchid, surfaceCell, home, false),
            "The same empty surface cell accepts Moon Orchid on Qi soil without a spring");
        Check(GuPocketProbeComponent.TryGetIndependentEndpoint(exit, out _, out _), "Cave route remains registered");
        VerifyShoreProduction(spring, pawn);
        Current.Game.CurrentMap = cave;
        var selection = new TargetingParameters
        {
            mustBeSelectable = true,
            canTargetBuildings = true,
            mapObjectTargetsMustBeAutoAttackable = false
        };
        var focus = spring.PoolFocalCell;
        Check(!focus.Fogged(cave) && GenUI.ThingsUnderMouse(focus.ToVector3Shifted(), 1f, selection).Contains(spring.parent),
            "The normal native selector finds the saved spring building when clicking its visible water focus");
        ExerciseExhaustedSpring(spring);
        GameDataSaveLoader.SaveGame(SaveName);
        Report("Native flora, garden sowing, pool lighting, dry shore outputs and blocked-output conservation passed.");
    }

    private sealed record ExhaustedSpringProof(int Deadline, int Lifetime, string HopeId, string MoonId);

    private static string ExhaustedSpringProofPath => Path.Combine(GenFilePaths.SaveDataFolderPath, "exhausted-spring.json");

    private static void ExerciseExhaustedSpring(CompGuSpiritSpring spring)
    {
        Map cave = spring.parent.Map;
        var produce = spring.CompGetGizmosExtra().OfType<Command_Action>()
            .Single(action => action.defaultLabel == "GU: Produce stone now");
        spring.Resource.Reserve = 1;
        int lifetime = spring.ProductionLifetime;
        produce.action();
        Check(spring.Reserve == 0 && spring.ProductionLifetime == lifetime + 1
            && cave.listerThings.ThingsOfDef(StoneDef).Sum(thing => thing.stackCount) == 202,
            "The last reserve unit produces one final dry shore stone");
        int juveniles = spring.HopeGuJuvenile;
        for (int day = 0; day < 3; day++) spring.DebugSimulateEcologyDay();
        spring.ProductionDeadline = Now;
        spring.ManifestationDeadline = Now;
        int hopeBefore = spring.HopeGuAvailable;
        int moonBefore = spring.MatureCountFor("GU_MoonlightGu");
        spring.CompTickRare();

        // ABC-3: an old daily manifestation deadline no longer materializes anything.
        var registry = IndividualRegistry;
        Check(!registry.Records.Any(record => record.OriginId == spring.HabitatId && record.CreationEvidence?.Trigger == GuSourceTriggers.SpringAmbient)
            && spring.HopeGuAvailable == hopeBefore && spring.MatureCountFor("GU_MoonlightGu") == moonBefore,
            "A due ecology tick no longer materializes wild Hope or Moonlight Gu: the populations stay as counts");

        // Fixture route to one wild Hope and Moonlight Gu for the exhausted-spring custody checks below.
        bool hopeMade = spring.TryManifestWildGu(DefDatabase<GuSpeciesDef>.GetNamed("GU_HopeGu"), registry, out var hope, out string hopeReason);
        bool moonMade = spring.TryManifestWildGu(DefDatabase<GuSpeciesDef>.GetNamed("GU_MoonlightGu"), registry, out var moon, out string moonReason);
        Check(hopeMade && moonMade,
            $"Fixture materialized one wild Hope and Moonlight Gu ({hopeReason} {moonReason})");
        AssertExhaustedSpring(spring, hope, moon, lifetime + 1);
        Check(spring.HopeGuJuvenile == juveniles && spring.MatureCountFor("GU_LiquorWorm") == 2
            && !spring.CompGetGizmosExtra().OfType<Command_Action>().Any(command => command.defaultLabel.StartsWith("Search for ")),
            "Lure stock is untouched and no search gizmo is offered");

        spring.ManifestationDeadline = Now;
        spring.CompTickRare();
        AssertExhaustedSpring(spring, hope, moon, lifetime + 1);
        File.WriteAllText(ExhaustedSpringProofPath,
            JsonSerializer.Serialize(new ExhaustedSpringProof(spring.ManifestationDeadline, lifetime + 1, hope.Id, moon.Id)));
    }

    private static void AssertExhaustedSpring(CompGuSpiritSpring spring, GuRecord hope, GuRecord moon, int lifetime)
    {
        var source = GuIndividualRegistry.ForSpring(spring);
        Check(spring.Reserve == 0 && spring.ProductionLifetime == lifetime
            && spring.CompInspectStringExtra().Contains("Reserve exhausted: Hope Gu reproduction suspended"),
            "An exhausted spring keeps zero reserve and produces no further stone or Hope Gu births");
        Check(spring.HopeGuAvailable == 2 && spring.MatureCountFor("GU_MoonlightGu") == 1
            && new[] { hope, moon }.All(record => record is { CohortDebitCommitted: true, IsActionable: true }
                && source.CohortFor(record.SpeciesDefName).ReceiptDebits == 1
                && IndividualRegistry.ProjectionOf(record) is Pawn_GuWildProjection { Spawned: true, Dead: false } wild
                && wild.Map == spring.parent.Map),
            "Each existing wild projection survives at the exhausted spring with exactly one corresponding adult debit");
    }

    private static void VerifyExhaustedSpringReload(CompGuSpiritSpring spring, Pawn pawn)
    {
        var saved = JsonSerializer.Deserialize<ExhaustedSpringProof>(File.ReadAllText(ExhaustedSpringProofPath));
        var registry = IndividualRegistry;
        var hope = registry.FindRecord(saved.HopeId);
        var moon = registry.FindRecord(saved.MoonId);
        AssertExhaustedSpring(spring, hope, moon, saved.Lifetime);
        Check(spring.ManifestationDeadline == saved.Deadline, "The natural manifestation deadline survives a fresh process");
        var wild = (Pawn_GuWildProjection)registry.ProjectionOf(moon);
        PositionBeside(pawn, wild);
        wild.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait, 3000), JobCondition.InterruptForced);
        Check(pawn.health.hediffSet.GetFirstHediffOfDef(DefDatabase<HediffDef>.GetNamed("GU_Aperture")) == null,
            "An unawakened colonist can capture at the exhausted spring");
        Order(pawn, wild, "Capture Moonlight Gu (unrefined)");
        TickUntil(() => registry.ProjectionOf(moon) is Thing_GuDormantProjection dormant && dormant.GuId == saved.MoonId,
            1800, "Native capture preserves the exhausted spring Gu's individual identity");
        var approach = GenAdj.CellsAdjacent8Way(spring.parent).First(cell => cell.InBounds(pawn.Map) && cell.Standable(pawn.Map));
        pawn.Position = approach;
        pawn.Notify_Teleported();
        Order(pawn, spring.parent, "Attempt awakening at spirit spring");
        TickUntil(() => spring.HopeGuAvailable == 1, 4500, "Native awakening still spends one mature Hope Gu after exhaustion");
        spring.DebugSimulateEcologyDay();
        Check(spring.HopeGuAvailable == 1 && spring.Reserve == 0 && spring.ProductionLifetime == saved.Lifetime,
            "Awakening spends its adult without recharging the exhausted spring");
    }

    private static void VerifyNativeGrowth(Plant grass, Plant orchid)
    {
        var clock = Find.TickManager;
        int originalTick = clock.TicksGame;
        int noon = originalTick + (12 - GenLocalDate.HourOfDay(grass)) * GenDate.TicksPerHour;
        try
        {
            clock.DebugSetTicksGame(noon);
            float grassGrowth = grass.Growth;
            float flowerGrowth = orchid.Growth;
            grass.TickLong();
            orchid.TickLong();
            Check(grass.Growth > grassGrowth && orchid.Growth > flowerGrowth,
                $"Both species gain native growth on the roofed bank. Grass {grassGrowth:F3} to {grass.Growth:F3}, " +
                $"orchid {flowerGrowth:F3} to {orchid.Growth:F3}, hour {GenLocalDate.HourOfDay(grass)}, " +
                $"temperatures {grass.Position.GetTemperature(grass.Map):F1} and {orchid.Position.GetTemperature(orchid.Map):F1}.");
        }
        finally
        {
            clock.DebugSetTicksGame(originalTick);
        }
    }

    private static void VerifyBotanicalReload()
    {
        Map cave = Find.WorldObjects.MapParents.OfType<GuUndergroundLevelParent>().Single().Map;
        AssertNativeAddress(cave);
        var spring = BotanicalSpring(cave);
        AssertBotanicalHabitat(cave, spring, expectedOrchids: 6);
        Check(spring.HopeGuAvailable == 2 && cave.listerThings.ThingsOfDef(NativeOrchid).Cast<Plant>()
            .Count(plant => plant.DeliberatelyCultivated()) == 1, "Cohort and native sown plant survived reload");
        var outlets = spring.CavernOutputs().ToArray();
        var stones = cave.listerThings.ThingsOfDef(StoneDef);
        Check(stones.Any(thing => thing.Position == outlets[0] && thing.stackCount == 200)
            && stones.All(thing => !thing.Position.GetTerrain(cave).IsWater)
            && stones.Sum(thing => thing.stackCount) == 202,
            "Both dry shoreline stacks survived reload");
        var pawn = cave.mapPawns.FreeColonistsSpawned.First();
        VerifyExhaustedSpringReload(spring, pawn);
        var exit = cave.listerThings.ThingsOfDef(GuPocketSiteDef.SpiritSpring.ExitDef)
            .OfType<Building_GuPocketProbeEndpoint>().Single();
        Check(JobDriver_GuPocketProbeTravel.TryTravel(pawn, exit, out string reason) && pawn.Map.IsPlayerHome,
            $"Travel away from the saved botanical cavern works. {reason}");
    }

    private static CompGuSpiritSpring BotanicalSpring(Map cave) => cave.listerThings.AllThings
        .Select(thing => thing.TryGetComp<CompGuSpiritSpring>()).Single(comp => comp != null);

    private static void AssertBotanicalHabitat(Map cave, CompGuSpiritSpring spring, int expectedOrchids = 5)
    {
        var grass = cave.listerThings.ThingsOfDef(NativeGrass);
        var orchids = cave.listerThings.ThingsOfDef(NativeOrchid);
        Check(grass.Count == 110 && grass.All(plant => plant is Plant) && NativeGrass.pathCost == 0,
            "The new cavern keeps 110 standable native Spirit Grass plants");
        Check(NativeGrass.plant.maxMeshCount == 9 && NativeGrass.plant.visualSizeRange.min == 0.35f
            && NativeGrass.plant.visualSizeRange.max == 0.47f
            && grass.All(plant => plant.Graphic is Graphic_Random { SubGraphicsCount: 4 }),
            "Native section rendering uses four tuft variants with the approved scatter and scale");
        Check(orchids.Count == expectedOrchids && orchids.All(plant => plant is Plant && plant.Position.GetTerrain(cave) == QiSoil),
            "The native orchids are rooted in Qi-rich soil");
        Check(spring.HabitatSupport == 7, "The botanical field preserves the seven-support baseline");
        Check(spring.UsesCavernComposition && cave.AllCells.All(cell => cell.GetTerrain(cave) == QiSoil
            || cell.GetTerrain(cave).IsWater || cell.GetTerrain(cave).IsRock),
            "The fresh cavern floor contains Qi soil, actual water, and stone");
        var exit = cave.listerThings.ThingsOfDef(GuPocketSiteDef.SpiritSpring.ExitDef).Single();
        var approach = GuSpringCavernLayout.MakeDryApproach(exit.Position, spring.parent.OccupiedRect());
        Check(approach.All(cell => cell.GetTerrain(cave) == QiSoil) && grass.All(plant => !approach.Contains(plant.Position)),
            "Plantable Qi soil keeps the approach free of wild Spirit Grass");
        cave.glowGrid.GlowGridUpdate_First();
        var focus = spring.PoolFocalCell;
        var core = cave.glowGrid.VisualGlowAt(focus);
        var reflection = cave.glowGrid.VisualGlowAt(exit.Position + new IntVec3(4, 0, 0));
        Check(focus.GetTerrain(cave).IsWater && core.b > core.r && core.b > 95,
            "The neutral-cool spring focal point lights real water");
        Check(cave.listerThings.ThingsInGroup(ThingRequestGroup.WithCustomRectForSelector).Contains(spring.parent)
            && (focus.Fogged(cave) || spring.parent.CustomRectForSelector?.Contains(focus) == true),
            "The native click target uses the same existing spring anchor at the visible water focus");
        Check(reflection.g > 40 && reflection.b < core.b, "The open garden has soft reflected light below the spring focal point");
    }

    private static void VerifyShoreProduction(CompGuSpiritSpring spring, Pawn pawn)
    {
        Map cave = spring.parent.Map;
        var outlets = spring.CavernOutputs().Where(cell => cell.Standable(cave)).ToArray();
        var produce = spring.CompGetGizmosExtra().OfType<Command_Action>()
            .Single(action => action.defaultLabel == "GU: Produce stone now");
        int support = spring.HabitatSupport;
        int reserve = spring.Reserve;
        int lifetime = spring.ProductionLifetime;
        int deadline = spring.ProductionDeadline;

        produce.action();
        Thing first = cave.listerThings.ThingsOfDef(StoneDef).Single();
        Check(first.Position == outlets[0] && first.Position.GetTerrain(cave) == QiSoil
            && GenAdj.CardinalDirections.Any(offset => (first.Position + offset).GetTerrain(cave).IsWater)
            && pawn.CanReach(first, PathEndMode.ClosestTouch, Danger.None)
            && pawn.CanReserve(first) && first.def.selectable && first.def.EverHaulable,
            "First emergence is a selectable, reachable and haulable stack on the dry shore");
        first.stackCount = 199;
        produce.action();
        Check(first.stackCount == 200, "Shore output merges to the native stack limit");
        produce.action();
        Thing second = cave.listerThings.ThingsOfDef(StoneDef).Single(thing => thing != first);
        Check(second.Position == outlets[1] && !second.Position.GetTerrain(cave).IsWater,
            "A full first shore stack sends production to another dry shore cell");
        second.stackCount = 200;
        var blockers = outlets.Skip(2).Select(cell => GenSpawn.Spawn(ThingDefOf.WoodLog, cell, cave)).ToArray();
        int count = cave.listerThings.ThingsOfDef(StoneDef).Sum(thing => thing.stackCount);
        produce.action();
        Check(spring.Reserve == reserve - 3 && spring.ProductionLifetime == lifetime + 3
            && spring.ProductionDeadline == deadline && cave.listerThings.ThingsOfDef(StoneDef).Sum(thing => thing.stackCount) == count,
            "Three actual products debit three reserve; blocking every dry output leaves reserve and schedule intact");
        foreach (var blocker in blockers) blocker.Destroy();
        second.stackCount = 1;
        Check(spring.HabitatSupport == support, "Shore stone and other loose items impose no habitat penalty");

        var grass = cave.listerThings.ThingsOfDef(NativeGrass).Where(plant => plant.Position.GetTerrain(cave) == QiSoil)
            .Take(40).ToArray();
        foreach (var plant in grass) cave.terrainGrid.SetTerrain(plant.Position, TerrainDefOf.Soil);
        Check(grass.Length == 40 && grass.All(plant => plant.Spawned) && spring.HabitatSupport < support,
            "A change to unsuitable soil reduces support even while the physical plants survive");
        foreach (var plant in grass) cave.terrainGrid.SetTerrain(plant.Position, QiSoil);
        Check(QiSoil.fertility == 1.4f && spring.HabitatSupport == support,
            "Restoring enriched ground restores habitat, with qi-rich soil at 140% fertility");
    }
}
