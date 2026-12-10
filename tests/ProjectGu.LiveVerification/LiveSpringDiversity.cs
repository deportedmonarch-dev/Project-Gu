using System.Text.Json;
using System.Xml.Linq;
using HarmonyLib;
using ProjectGu.Domain;
using ProjectGu.Presentation;
using ProjectGu.Springs;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static bool SpringDiversity => GenCommandLine.CommandLineArgPassed("guspringdiversity");
    private static string DiversityStatePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "spring-diversity.json");
    private static ThingDef SpringAnchorDef => DefDatabase<ThingDef>.GetNamed("GU_SpiritSpring");

    private sealed record SpringProof(string Id, string Profile, int Reserve, int TestAdults, int Support, string ReceiptId,
        int HopeAdults, int HopeJuveniles, int HopeSpirits, int MoonlightAdults, int Orchids);

    private static void ExerciseSpringDiversity()
    {
        Map home = Find.CurrentMap;
        Pawn pawn = home.mapPawns.FreeColonistsSpawned.First();
        var authored = OpenIndependentSite(pawn, home);
        var featured = SpringOn(authored.Levels.Single().LiveMap);
        Check(featured.Resource?.ProfileName == "GU_AuthoredMoonOrchidSpring"
            && featured.MatureCountFor("GU_MoonlightGu") == 2 && featured.MatureCountFor("GU_LiquorWorm") == 2
            && featured.parent.Map.listerThings.ThingsOfDef(NativeOrchid).Count == 5,
            "Explicit authorship retains the authored stock and flora");

        var wet = OpenNaturalSpring(pawn, home, wet: true, Hilliness.Flat);
        var rock = OpenNaturalSpring(pawn, home, wet: false, Hilliness.LargeHills);
        var empty = OpenNaturalSpring(pawn, home, wet: false, Hilliness.Flat);
        var natural = SpringOn(wet.Levels.Single().LiveMap);
        var rocky = SpringOn(rock.Levels.Single().LiveMap);
        var noMatch = SpringOn(empty.Levels.Single().LiveMap);
        Check(natural.Resource?.ProfileName == "GU_NaturalSpringBank" && natural.HopeGuAvailable == 2
            && natural.MatureCountFor("GU_MoonlightGu") == 0 && natural.MatureCountFor("GU_LiquorWorm") == 0
            && natural.parent.Map.listerThings.ThingsOfDef(NativeOrchid).Count == 0 && natural.HabitatSupport > 0,
            $"A wet ordinary spring selects supported grass and Hope Gu without the authored ecology. "
            + $"Profile {natural.Resource?.ProfileName}, adults {natural.HopeGuAvailable}, support {natural.HabitatSupport}.");
        Check(rocky.Resource?.ProfileName == "GU_NaturalStoneSpring" && rocky.Reserve > 0 && rocky.HopeGuAvailable == 0
            && rocky.parent.Map.listerThings.ThingsOfDef(NativeGrass).Count == 0,
            "A dry rocky spring owns a separate mineral reserve and no unsupported stock");
        Check(noMatch.Resource is { ProfileName: null } && noMatch.Reserve == 0 && noMatch.HopeGuAvailable == 0,
            "A flat dry site records an established empty spring when no profile qualifies");
        foreach (var spring in new[] { featured, natural, rocky, noMatch })
            VerifySpringHabitatSoil(spring);
        rocky = RegenerateRockyFixture(pawn, home, rock, rocky);
        foreach (var ordinary in new[] { natural, rocky, noMatch })
        {
            Map map = ordinary.parent.Map;
            Check(!map.wildPlantSpawner.AllWildPlants.Contains(NativeOrchid)
                && !map.wildPlantSpawner.MutatorWildPlants.Contains(NativeOrchid) && !NativeOrchid.plant.cavePlant
                && !map.Biome.AllWildPlants.Contains(NativeOrchid), "Native biome, mutator and cave plant pools exclude Moon Orchid");
            Check(ordinary.MatureCountFor("GU_MoonlightGu") == 0 && ordinary.JuvenileCountFor("GU_MoonlightGu") == 0
                && map.listerThings.ThingsOfDef(NativeOrchid).Count == 0, "Ordinary founding has no orchids or Moonlight Gu at any age");
        }
        var naturalGrass = natural.parent.Map.listerThings.ThingsOfDef(NativeGrass);
        int grassCount = naturalGrass.Count;
        naturalGrass[0].Destroy();
        natural.CompGetGizmosExtra().OfType<Command_Action>().Single(action => action.defaultLabel == "GU: Simulate flora growth step").action();
        Check(naturalGrass.Count == grassCount && natural.parent.Map.listerThings.ThingsOfDef(NativeOrchid).Count == 0
            && natural.MatureCountFor("GU_MoonlightGu") == 0, "An ordinary flora growth step replenishes grass alone");

        Map cave = natural.parent.Map;
        var exit = wet.Endpoints.Single(end => !end.IsSurface);
        TransferToFixture(pawn, cave, exit.Cell + East);
        VerifyProfileDryOutput(natural, pawn, hasPool: true);
        VerifyAmbientHabitat(natural);
        var ecology = cave.GetComponent<GuEcologyMapComponent>();
        var candidate = (from cell in CellRect.CenteredOn(natural.parent.Position, 11).Cells
            where cell.DistanceToSquared(natural.parent.Position) is >= 16 and <= 121 && OpenFootprint(cave, cell)
                && cave.reachability.CanReach(exit.Cell, cell, PathEndMode.OnCell, TraverseMode.PassDoors)
            from plantCell in GenRadial.RadialCellsAround(cell, 5f, false)
            where !GenAdj.OccupiedRect(cell, Rot4.North, SpringAnchorDef.size).Contains(plantCell)
                && plantCell.InBounds(cave) && !plantCell.Fogged(cave) && plantCell.Roofed(cave)
                && plantCell.GetTerrain(cave) == QiSoil && plantCell.GetThingList(cave).Count == 0
                && pawn.CanReach(plantCell, PathEndMode.Touch, Danger.None)
            select (Cell: cell, Plant: plantCell)).First();
        Check(Registry.TryCultivateSpring(cave, candidate.Cell) == null, "An empty slot cannot establish a spring");
        var loose = GenSpawn.Spawn(SpringAnchorDef, candidate.Cell, cave).TryGetComp<CompGuSpiritSpring>();
        Check(loose.Resource == null && loose.Reserve == 0 && loose.HopeGuAvailable == 0,
            "A bare native anchor creates no spring entitlement or stock");
        loose.parent.Destroy();

        var orchid = (Plant)GenSpawn.Spawn(NativeOrchid, candidate.Plant, cave);
        orchid.Growth = 1f;
        Check(Registry.TryCultivateSpring(cave, candidate.Cell) == null, "An unsown orchid cannot found a cultivated spring");
        var orchard = new Zone_Growing(cave.zoneManager);
        cave.zoneManager.RegisterZone(orchard);
        orchard.AddCell(candidate.Plant);
        orchard.SetPlantDefToGrow(NativeOrchid);
        Check(Registry.TryCultivateSpring(cave, candidate.Cell) == null, "Painting a growing zone around a wild orchid grants no claim");
        orchid.Destroy();
        var grower = (WorkGiver_Scanner)DefDatabase<WorkGiverDef>.GetNamed("GrowerSow").Worker;
        var seed = ThingMaker.MakeThing(SeedDef);
        Check(grower.JobOnCell(pawn, candidate.Plant) == null && candidate.Plant.GetPlant(cave) == null,
            "A suitable growing zone cannot sow Moon Orchid without seeds");
        Check(pawn.inventory.innerContainer.TryAdd(seed, false), "The grower carries exactly one seed");
        cave.terrainGrid.SetTerrain(candidate.Plant, TerrainDefOf.Soil);
        Check(grower.JobOnCell(pawn, candidate.Plant) == null, "A seed cannot authorize sowing Moon Orchid on ordinary soil");
        cave.terrainGrid.SetTerrain(candidate.Plant, QiSoil);
        var sow = grower.JobOnCell(pawn, candidate.Plant);
        Check(sow?.def.defName == "GU_SowWithMaterial", "The native grower can sow on qi-rich soil with a seed");
        pawn.jobs.StartJob(sow, JobCondition.InterruptForced);
        TickUntil(() => candidate.Plant.GetPlant(cave) is { Growth: > 0f }, 12000, "Seed-gated sowing completed");
        orchid = candidate.Plant.GetPlant(cave);
        Check(orchid.def == NativeOrchid && orchid.DeliberatelyCultivated() && orchid.GrowthRateFactor_Light == 1f
            && seed.Destroyed && natural.MatureCountFor("GU_MoonlightGu") == 0,
            "The sown orchid spent the seed, grows in darkness and establishes no Moonlight Gu cohort");
        orchid.Growth = 1f;
        var savedExit = exit.Anchor;
        try
        {
            exit.Anchor = null;
            Check(Registry.TryCultivateSpring(cave, candidate.Cell) == null,
                "A saved landing cell without its live route cannot authorize founding");
        }
        finally { exit.Anchor = savedExit; }
        var cultivated = Registry.TryCultivateSpring(cave, candidate.Cell);
        Check(cultivated != null, $"The mature sown orchid at {orchid.Position} supported founding at {candidate.Cell}");
        Check(cultivated?.Resource?.ProfileName == "GU_CultivatedMoonOrchidSpring" && cultivated.Reserve == 0
            && cultivated.HopeGuAvailable == 0 && cultivated.HabitatId != natural.HabitatId
            && cultivated.MatureCountFor("GU_MoonlightGu") == 0 && cultivated.JuvenileCountFor("GU_MoonlightGu") == 0
            && wet.Levels.Single().Springs.Count == 2 && Registry.TryCultivateSpring(cave, candidate.Cell) == null,
            "A flowering sown orchid establishes one separately owned spring without crediting free Gu or reserve");
        var grass = cave.listerThings.ThingsOfDef(NativeGrass).First(thing => natural.HabitatContains(thing.Position));
        Check(natural.HabitatContains(orchid.Position) && cultivated.HabitatContains(orchid.Position)
            && ecology.HabitatOwnerAt(orchid.Position, NativeOrchid) == cultivated
            && ecology.HabitatOwnerAt(grass.Position, NativeGrass) == natural,
            "Overlapping catchments credit each compatible plant once");
        // Make the same live orchid compatible with both claims for this allocation control.
        var additionalSupport = natural.Resource.Profile.additionalSupport;
        additionalSupport.Add(NativeOrchid);
        try
        {
            var preferred = new[] { natural, cultivated }.OrderBy(spring => spring.parent.Position.DistanceToSquared(orchid.Position))
                .ThenBy(spring => spring.HabitatId, StringComparer.Ordinal).First();
            Check(natural.AcceptsSupport(NativeOrchid) && cultivated.AcceptsSupport(NativeOrchid)
                && ecology.HabitatOwnerAt(orchid.Position, NativeOrchid) == preferred,
                "One shared compatible plant is assigned by distance and then spring ID");
        }
        finally { additionalSupport.Remove(NativeOrchid); }

        string firstReceipt = DrawSpringProof(natural);
        string secondReceipt = DrawSpringProof(cultivated);
        string cultivatedId = cultivated.HabitatId;
        var originalClaim = cultivated.Resource;
        originalClaim.Id = natural.HabitatId;
        Check(!natural.TryConsumePopulation(CompGuSpiritSpring.TestSpecies, 1)
            && !cultivated.TryConsumePopulation(CompGuSpiritSpring.TestSpecies, 1), "Duplicate resource claims refuse both mutations");
        originalClaim.Id = cultivatedId;
        Check(cultivated.TryConsumePopulation(CompGuSpiritSpring.TestSpecies, 1)
            && natural.MatureCountFor(CompGuSpiritSpring.TestSpecies) == 1, "Exhausting one spring leaves its neighbor's adults intact");
        cultivated.parent.Destroy();
        Check(originalClaim.Anchor == null, "Removing an anchor leaves its ledger with the level");
        cultivated = GenSpawn.Spawn(SpringAnchorDef, candidate.Cell, cave).TryGetComp<CompGuSpiritSpring>();
        Check(cultivated.Resource == originalClaim && cultivated.HabitatId == cultivatedId
            && cultivated.MatureCountFor(CompGuSpiritSpring.TestSpecies) == 0 && cultivated.Reserve == 0,
            "A rebuilt anchor restores the exhausted claim without reseeding");

        var outside = wet.Endpoints.Single(end => end.IsSurface);
        outside.Anchor.DeSpawn();
        Check(outside.Anchor == null, "Native entrance despawn left its saved route available for rebinding");
        string obstruction = string.Join(", ", CellRect.CenteredOn(outside.Cell, 1).Cells.SelectMany(cell => cell.GetThingList(home))
            .Select(thing => thing.def.defName));
        Check(Building_GuPocketProbeEndpoint.CanPlaceEntrance(GuPocketSiteDef.SpiritSpring, home, outside.Cell),
            $"The old entrance cell is suitable for rebuilding. Cell {outside.Cell}, Things [{obstruction}]");
        var rebuilt = Building_GuPocketProbeEndpoint.TrySpawnEntrance(GuPocketSiteDef.SpiritSpring, home, outside.Cell);
        Check(rebuilt != null && GuPocketProbeComponent.TryGetIndependentEndpoint(rebuilt, out var restored, out _)
            && restored == wet && outside.Anchor == rebuilt && wet.Levels.Single().LiveMap == cave,
            "Rebuilding the surface route preserves the original site, level and spring claims");

        var proof = new[] { Proof(featured), Proof(natural, firstReceipt), Proof(rocky), Proof(noMatch), Proof(cultivated, secondReceipt) };
        File.WriteAllText(DiversityStatePath, JsonSerializer.Serialize(proof));
        GameDataSaveLoader.SaveGame(SaveName);
        Report("Authored, wet ordinary, rocky ordinary, empty and cultivated spring claims verified with separate receipts and an exhausted rebuild.");
    }

    private static void VerifyAmbientHabitat(CompGuSpiritSpring spring)
    {
        Map map = spring.parent.Map;
        var cells = GuSpringAmbience.HabitatCells(spring, 0f);
        var footprint = spring.parent.OccupiedRect();
        Check(cells.Count == 14 && cells.Distinct().Count() == cells.Count
            && cells.All(cell => !footprint.Contains(cell) && spring.HabitatContains(cell) && GuSpringAmbience.CanShowAt(cell, map)),
            "The cached slots are distinct, within the habitat, outside the anchor and clear of fog and obstacles");
        Check(cells[0].GetTerrain(map).IsWater && !cells[1].GetTerrain(map).IsWater
            && GenRadial.RadialCellsAround(cells[1], 2f, false).Any(cell => cell.InBounds(map) && cell.GetTerrain(map).IsWater)
            && cells[0].DistanceToSquared(cells[1]) > 36 && DisplayedAdults(spring) == 2,
            "The two adults occupy separated water and bank slots");
        Check(ReferenceEquals(cells, GuSpringAmbience.HabitatCells(spring, 1f)), "Presentation reuses the sampled habitat between refreshes");
        map.fogGrid.Refog(CellRect.CenteredOn(cells[0], 0));
        Check(!GuSpringAmbience.CanShowAt(cells[0], map) && !GuSpringAmbience.HabitatCells(spring, 6f).Contains(cells[0]),
            "A refogged slot is rejected immediately and removed from the next sample");
        map.fogGrid.Unfog(cells[0]);
        GuSpringAmbience.ForgetHabitat(spring);
    }

    private static CompGuSpiritSpring RegenerateRockyFixture(Pawn pawn, Map home, GuIndependentSite site, CompGuSpiritSpring spring)
    {
        var level = site.Levels.Single();
        var claim = spring.Resource;
        var oldMap = level.LiveMap;
        var oldParent = level.Parent;
        Check(oldMap.mapPawns.AllPawns.Count == 0 && oldMap.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).Count == 0,
            "The regeneration control owns only disposable native terrain and fixture buildings");
        claim.Reserve -= 7;
        claim.LifetimeProduced += 7;
        claim.NextProductionTick = Now + 1200;
        var outside = site.Endpoints.Single(end => end.IsSurface);
        GuUndergroundLifecycleGuards.CleanupRejectedLevel(oldParent);
        Check(oldParent.Destroyed && oldMap.Disposed, "Native fixture cleanup completed");
        level.Parent = null;
        level.GenerationStarted = false;
        TransferToFixture(pawn, home, outside.Cell + East);
        Check(JobDriver_GuPocketProbeTravel.TryTravel(pawn, outside.Anchor, out string reason), $"The existing level regenerated. {reason}");
        var rebound = SpringOn(level.LiveMap);
        Check(level.LiveMap != oldMap && rebound.Resource == claim && rebound.Reserve == 99993
            && rebound.ProductionLifetime == 7 && rebound.ProductionDeadline == Now + 1200 && level.Springs.Count == 1,
            "Regeneration rebound the existing reserve, production history and clock without rerolling");
        VerifyProfileDryOutput(rebound, pawn, hasPool: false);
        var exit = site.Endpoints.Single(end => !end.IsSurface).Anchor;
        Check(JobDriver_GuPocketProbeTravel.TryTravel(pawn, exit, out reason), $"The regenerated level return route works. {reason}");
        return rebound;
    }

    private static void VerifyProfileDryOutput(CompGuSpiritSpring spring, Pawn pawn, bool hasPool)
    {
        Map map = spring.parent.Map;
        int reserve = spring.Reserve;
        spring.CompGetGizmosExtra().OfType<Command_Action>()
            .Single(command => command.defaultLabel == "GU: Produce stone now").action();
        var stone = map.listerThings.ThingsOfDef(StoneDef).Single();
        Check(spring.PoolFocalCell.GetTerrain(map).IsWater == hasPool
            && !stone.Position.GetTerrain(map).IsWater && spring.Reserve == reserve - 1
            && pawn.CanReach(stone, PathEndMode.ClosestTouch, Danger.None)
            && (!hasPool || GenAdj.CardinalDirections.Any(offset => (stone.Position + offset).InBounds(map)
                && (stone.Position + offset).GetTerrain(map).IsWater)),
            "The natural wet spring or rock seep produces one reachable dry stone at the cost of one reserve");
    }

    private static GuIndependentSite OpenNaturalSpring(Pawn pawn, Map home, bool wet, Hilliness hills)
    {
        var tile = Find.WorldGrid[home.Tile];
        Hilliness previous = tile.hilliness;
        ref float? cachedMin = ref AccessTools.FieldRefAccess<Tile, float?>(tile, "cachedMinTemp");
        ref float? cachedMax = ref AccessTools.FieldRefAccess<Tile, float?>(tile, "cachedMaxTemp");
        float? previousMin = cachedMin, previousMax = cachedMax;
        try
        {
            tile.hilliness = hills;
            // Quicktest can start in any climate. The wet fixture represents a temperate source tile.
            if (wet) { cachedMin = 8f; cachedMax = 24f; }
            var entranceCell = CellRect.CenteredOn(home.Center, 20).Cells.First(cell =>
                Building_GuPocketProbeEndpoint.CanPlaceEntrance(GuPocketSiteDef.SpiritSpring, home, cell)
                && JobDriver_GuPocketProbeTravel.CanLand(home, cell + East, null));
            IntVec3 sample = entranceCell + new IntVec3(3, 0, 0);
            TerrainDef oldTerrain = sample.GetTerrain(home);
            if (wet) home.terrainGrid.SetTerrain(sample, TerrainDefOf.WaterShallow);
            var entrance = Building_GuPocketProbeEndpoint.TrySpawnEntrance(GuPocketSiteDef.SpiritSpring, home, entranceCell);
            if (wet) home.terrainGrid.SetTerrain(sample, oldTerrain);
            Check(entrance != null, "A fresh ordinary entrance was registered");
            Check(GuPocketProbeComponent.TryGetIndependentEndpoint(entrance, out var site, out _), "Ordinary entrance owns a site");
            if (!wet) site.FoundingSurfaceWater = false; // Controlled dry world evidence for the rock and no-match cases.
            Check(site.FoundingSurfaceWater == wet, "Founding water evidence is sampled once");
            TransferToFixture(pawn, home, entrance.Position + East);
            Check(JobDriver_GuPocketProbeTravel.TryTravel(pawn, entrance, out string reason), $"The ordinary spring opens. {reason}");
            var exit = site.Endpoints.Single(end => !end.IsSurface).Anchor;
            Check(JobDriver_GuPocketProbeTravel.TryTravel(pawn, exit, out reason), $"The ordinary spring has a return route. {reason}");
            return site;
        }
        finally
        {
            tile.hilliness = previous;
            cachedMin = previousMin;
            cachedMax = previousMax;
        }
    }

    private static bool OpenFootprint(Map map, IntVec3 cell) => GenAdj.OccupiedRect(cell, Rot4.North, SpringAnchorDef.size).Cells.All(part =>
        part.InBounds(map) && !part.Fogged(map) && part.Roofed(map) && part.Standable(map) && !part.GetTerrain(map).IsWater
        && part.GetThingList(map).Count == 0);

    private static CompGuSpiritSpring SpringOn(Map map) => map.listerThings.ThingsOfDef(SpringAnchorDef).Single().TryGetComp<CompGuSpiritSpring>();

    private static string DrawSpringProof(CompGuSpiritSpring spring)
    {
        spring.DebugSeedSecondaryCohort();
        Map map = spring.parent.Map;
        IntVec3 cell = GenRadial.RadialCellsAround(spring.parent.Position, 6f, false).First(cell => IsEmptyInventoryCell(map, cell));
        var request = CaptureCohort(spring, "spring-diversity/" + spring.HabitatId);
        Check(IndividualRegistry.TryMaterializeCohort(spring, request, map, cell, out var record, out string reason)
            && record.OriginId == spring.HabitatId && spring.MatureCountFor(CompGuSpiritSpring.TestSpecies) == 1,
            $"The exact spring owns its receipt and debit. {reason}");
        return record.Id;
    }

    private static SpringProof Proof(CompGuSpiritSpring spring, string receipt = null) => new(spring.HabitatId,
        spring.Resource?.ProfileName, spring.Reserve, spring.MatureCountFor(CompGuSpiritSpring.TestSpecies), spring.HabitatSupport, receipt,
        spring.HopeGuAvailable, spring.HopeGuJuvenile, DisplayedAdults(spring), spring.MatureCountFor("GU_MoonlightGu"),
        spring.parent.Map.listerThings.ThingsOfDef(NativeOrchid).Count);

    private static void VerifySpringHabitatSoil(CompGuSpiritSpring spring)
    {
        Map cave = spring.parent.Map;
        var habitat = cave.AllCells.Where(spring.HabitatContains).Select(cell => cell.GetTerrain(cave)).ToArray();
        int soil = habitat.Count(terrain => terrain.categoryType == TerrainDef.TerrainCategoryType.Soil);
        int qiRich = habitat.Count(terrain => terrain == QiSoil);
        Check(soil == qiRich, $"All {soil} soil cells in {spring.HabitatId} are qi-rich ({qiRich} found)");
    }

    private static void VerifySpringDiversityReload()
    {
        var expected = JsonSerializer.Deserialize<SpringProof[]>(File.ReadAllText(DiversityStatePath));
        var springs = Find.Maps.SelectMany(map => map.listerThings.ThingsOfDef(SpringAnchorDef))
            .Select(thing => thing.TryGetComp<CompGuSpiritSpring>()).ToDictionary(spring => spring.HabitatId);
        Check(springs.Count == expected.Length, "Exactly the established anchors loaded");
        foreach (var proof in expected)
        {
            var spring = springs[proof.Id];
            Check(Proof(spring, proof.ReceiptId) == proof && spring.Resource?.Anchor == spring.parent,
                $"Fresh load restored stock, ownership and support at {proof.Id}");
            VerifySpringHabitatSoil(spring);
            if (proof.ReceiptId is { } id)
                Check(IndividualRegistry.FindRecord(id)?.OriginId == proof.Id, "The issued Gu still resolves to its exact spring claim");
        }
        Report("Fresh process restored each authored, ordinary and cultivated claim, including empty and exhausted cohorts.");
    }

    private static void VerifySpringDiversityLegacy()
    {
        var save = XDocument.Load(Path.Combine(GenFilePaths.SaveDataFolderPath, "Saves", SaveName + ".rws"));
        var springNode = save.Descendants("thing").Single(node => (string)node.Element("def") == SpringAnchorDef.defName);
        Map cave = Find.Maps.Single(GuPocketSiteDef.IsSpringCavern);
        var spring = SpringOn(cave);
        Check(spring.Resource == null && spring.HabitatId == (string)springNode.Element("guHabitatId025")
            && spring.Reserve == (int)springNode.Element("guReserve024")
            && spring.ProductionLifetime == ((int?)springNode.Element("guLifetimeProduced") ?? 0)
            && spring.ProductionDeadline == ((int?)springNode.Element("guNextProductionTick") ?? -1),
            "Established Alpha 5B spring kept its anchor-owned ID, reserve, production history and tick");
        foreach (var saved in springNode.Element("guPopulationRecords025").Elements("li"))
        {
            string species = (string)saved.Element("speciesDefName");
            var cohort = ((IGuCohortHabitat)spring).CohortFor(species);
            Check(cohort != null && cohort.MatureCount == ((int?)saved.Element("mature") ?? 0)
                && cohort.JuvenileCount == ((int?)saved.Element("juveniles") ?? 0)
                && cohort.Revision == ((int?)saved.Element("revision") ?? 0)
                && cohort.NextEcologyTick == ((int?)saved.Element("nextEcologyTick") ?? -1)
                && cohort.ReceiptDebits == ((long?)saved.Element("receiptDebits") ?? 0)
                && cohort.ReceiptDigest == ((long?)saved.Element("receiptDigest") ?? 0),
                $"Legacy {species} counts, clock, revision and receipt history are unchanged");
        }
        foreach (var plant in new[] { NativeOrchid, NativeGrass })
        {
            int savedCount = save.Descendants("thing").Count(node => (string)node.Element("def") == plant.defName);
            Check(savedCount > 0 && cave.listerThings.ThingsOfDef(plant).Count == savedCount, $"Legacy {plant.defName} count is unchanged");
        }
        var orchids = cave.listerThings.ThingsOfDef(NativeOrchid);
        int survivors = orchids.Count - 1;
        orchids[0].Destroy();
        spring.CompGetGizmosExtra().OfType<Command_Action>().Single(action => action.defaultLabel == "GU: Simulate flora growth step").action();
        Check(orchids.Count == survivors, "The copied legacy cavern retains existing orchids but no longer reseeds a vacancy");
        var exit = cave.listerThings.ThingsOfDef(GuPocketSiteDef.SpiritSpring.ExitDef).OfType<Building_GuPocketProbeEndpoint>().Single();
        Check(GuPocketProbeComponent.TryGetIndependentEndpoint(exit, out var site, out var endpoint)
            && site.DestinationFor(endpoint.EndpointId)?.HasAnchor(site) == true && site.Level(endpoint.LevelId).Springs.Count == 0,
            "The existing spring retained its saved route without claiming a new resource row");
        Report("A pre-Slice 4 spring loaded with its original stock owner, reserve, clock, flora and route.");
    }
}
