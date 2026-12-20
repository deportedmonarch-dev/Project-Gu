using System.Text.Json;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Domain;
using ProjectGu.Springs;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

/// <summary>
/// F3 (ABC-2, ABC-3 as clarified 2026-12-19). In the Gu Yue cavern:
/// - a full in-game day with colonists present materializes no wild Hope or Moonlight Gu: the populations stay counts;
/// - a colonist deliberately catches Hope Gu from the spring's right-click menu; each catch draws exactly one adult and
///   creates one individual (spring-catch) that the existing capture job takes into custody;
/// - the last mature Hope Gu is refused and stays available for awakening;
/// - the cavern's finite wild Moonlight pair can be caught the same way, then is exhausted;
/// - a fresh-process reload keeps every caught identity and the counts, and materializes nothing.
/// </summary>
public sealed partial class LiveLifecycleChecks
{
    private sealed record AbcEcologyState(string[] Caught, int Hope, int Moon, long HopeDebits, long MoonDebits);
    private static string AbcEcologyPath => Path.Combine(GenFilePaths.SaveDataFolderPath, "abc-ecology.json");

    private static IEnumerable<GuRecord> SpringCreations(CompGuSpiritSpring spring) => IndividualRegistry.Records.Where(record =>
        record.OriginId == spring.HabitatId && record.CreationEvidence?.Trigger is GuSourceTriggers.SpringAmbient or GuSourceTriggers.SpringCatch);

    private static IEnumerable<Func<bool>> AbcEcology()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        var home = Home;
        TickUntil(() => FoundingDone, 600, "The scenario founded the clan");
        var catcher = Clan(GuClanRole.Disciple).First();
        var watcher = Clan(GuClanRole.Disciple).Skip(1).First();
        EnterFixtureSpring(catcher, Pits(home).Single());
        var cave = catcher.Map;
        var spring = SpringOn(cave);
        TransferToFixture(watcher, cave, CellFinder.StandableCellNear(spring.parent.Position, cave, 5f));
        var hopeDef = DefDatabase<GuSpeciesDef>.GetNamed("GU_HopeGu");
        var moonDef = DefDatabase<GuSpeciesDef>.GetNamed("GU_MoonlightGu");
        var source = GuIndividualRegistry.ForSpring(spring);
        int moonStart = spring.MatureCountFor(moonDef.defName);
        Check(spring.HopeGuAvailable >= 3 && moonStart == 2, $"The cavern starts with Hope Gu {spring.HopeGuAvailable} and a wild Moonlight pair {moonStart}");

        // A full day with colonists beside the spring: nothing materializes, the populations stay counts.
        int wildBefore = cave.mapPawns.AllPawnsSpawned.OfType<Pawn_GuWildProjection>().Count();
        long hopeDebits = source.CohortFor(hopeDef.defName).ReceiptDebits, moonDebits = source.CohortFor(moonDef.defName).ReceiptDebits;
        TickUntil(() => false, (int)(GenDate.TicksPerDay * 1.15f));
        Check(!SpringCreations(spring).Any() && cave.mapPawns.AllPawnsSpawned.OfType<Pawn_GuWildProjection>().Count() == wildBefore
            && source.CohortFor(hopeDef.defName).ReceiptDebits == hopeDebits && source.CohortFor(moonDef.defName).ReceiptDebits == moonDebits
            && spring.MatureCountFor(moonDef.defName) == moonStart,
            $"A full day beside the spring materialized no wild Hope or Moonlight Gu (Hope {spring.HopeGuAvailable}, Moonlight {spring.MatureCountFor(moonDef.defName)})");
        Check(spring.CompInspectStringExtra().Contains($"Mature Hope Gu: {spring.HopeGuAvailable}"), "The spring shows the Hope Gu population as a count");

        // Deliberate catches.
        var caught = new List<string>();
        Current.Game.CurrentMap = cave;
        Find.CameraDriver.SetRootPosAndSize(spring.parent.Position.ToVector3Shifted(), 12f);
        bool menuCaptured = false;
        foreach (var species in new[] { hopeDef, hopeDef, moonDef, moonDef })
        {
            while (spring.HopeGuAvailable > 3 && species == hopeDef && caught.Count == 0)
                Check(spring.TryConsumePopulation(hopeDef.defName, 1), "Fixture trims the Hope population to three for a short test");
            int matureBefore = spring.MatureCountFor(species.defName);
            long debitsBefore = source.CohortFor(species.defName).ReceiptDebits;
            int recordsBefore = IndividualRegistry.Records.Count();
            catcher.jobs.StopAll();
            var options = RightClick(catcher, spring.parent);
            var option = options.FirstOrDefault(o => o.action != null && o.Label.StartsWith($"Catch a {species.label} ("));
            Check(option != null, $"Right-clicking the spring offers to catch a {species.label}: {string.Join(" | ", options.Select(o => o.Label))}");
            if (!menuCaptured)
            {
                Find.Selector.ClearSelection();
                Find.Selector.Select(catcher);
                Current.Game.CurrentMap = cave;
                Find.CameraDriver.SetRootPosAndSize(spring.parent.Position.ToVector3Shifted(), 12f);
                yield return Frames(45);
                var menu = new FloatMenu(options) { vanishIfMouseDistant = false };
                Find.WindowStack.Add(menu);
                yield return Frames(2);
                // The test window has no real mouse: pin the menu beside the spring on screen.
                var screen = spring.parent.Position.ToVector3Shifted().MapToUIPosition();
                menu.windowRect.position = new Vector2(screen.x + 40f, screen.y - menu.windowRect.height / 2f);
                yield return Frames(10);
                Check(Find.WindowStack.IsOpen(menu), "The catch menu is open for the screenshot");
                yield return Capture("abc-f3-catch-menu");
                Find.WindowStack.WindowOfType<FloatMenu>()?.Close(false);
                menuCaptured = true;
            }
            option.action();
            Check(catcher.CurJobDef?.defName == "GU_CatchSpringGu", $"The catch order started the catch job ({catcher.CurJobDef?.defName})");
            Check(IndividualRegistry.Records.Count() == recordsBefore && spring.MatureCountFor(species.defName) == matureBefore,
                "Nothing is materialized or drawn before the colonist has searched the spring");
            GuRecord record = null;
            TickUntil(() => (record = SpringCreations(spring).FirstOrDefault(r => r.SpeciesDefName == species.defName && !caught.Contains(r.Id))) != null
                && IndividualRegistry.ProjectionOf(record) is Thing_GuDormantProjection, 4000,
                $"The colonist searched, caught one wild {species.label} and left it captured on the ground");
            Check(record.CreationEvidence.Trigger == GuSourceTriggers.SpringCatch && spring.MatureCountFor(species.defName) == matureBefore - 1
                && source.CohortFor(species.defName).ReceiptDebits == debitsBefore + 1 && IndividualRegistry.Records.Count() == recordsBefore + 1,
                $"Exactly one adult was drawn and one individual created ({matureBefore}->{spring.MatureCountFor(species.defName)})");
            caught.Add(record.Id);
            if (caught.Count == 1)
            {
                Find.Selector.ClearSelection();
                Find.Selector.Select(IndividualRegistry.ProjectionOf(record));
                yield return Capture("abc-f3-caught-hope");
            }
        }

        // Refusals: the last Hope Gu for awakening, an exhausted wild Moonlight pair.
        var refusals = RightClick(catcher, spring.parent).Select(o => o.Label).ToList();
        Check(spring.HopeGuAvailable == 1 && refusals.Contains("Cannot catch a Hope Gu: only one mature Hope Gu remains, and it is kept for awakening"),
            $"The last mature Hope Gu is kept for awakening: {string.Join(" | ", refusals)}");
        Check(spring.MatureCountFor(moonDef.defName) == 0 && refusals.Contains("Cannot catch a Moonlight Gu: no mature Moonlight Gu lives here"),
            "The finite wild Moonlight pair is exhausted, and no more appear");
        var unawakened = Clan(GuClanRole.Disciple).FirstOrDefault(p => Cultivators.GetOrCreate(p).State == AwakeningState.Unattempted && p.Map == cave)
            ?? watcher;
        Check(RightClick(unawakened, spring.parent).Any(o => o.action != null && o.Label == "Attempt awakening at spirit spring"),
            "Awakening is still offered with the kept Hope Gu");
        Find.Selector.ClearSelection();
        Find.Selector.Select(spring.parent);
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Inspect);
        yield return Capture("abc-f3-spring-inspect");

        // F2: a wild moon orchid explains how to make its harvest automatic; covered by a moon orchid growing zone, a grower
        // harvests its petals with no order, and the orchid stays to regrow.
        var orchidDef = DefDatabase<ThingDef>.GetNamed("GU_MoonOrchid");
        var petalDef = DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidPetals");
        var orchid = cave.listerThings.ThingsOfDef(orchidDef).OfType<Plant>()
            .Where(p => !p.Position.Fogged(cave) && cave.zoneManager.ZoneAt(p.Position) == null && catcher.CanReach(p, PathEndMode.Touch, Danger.Deadly))
            .OrderBy(p => p.Position.DistanceToSquared(catcher.Position)).First();
        orchid.Growth = 1f;
        orchid.DirtyMapMesh(cave);
        Check(orchid.HarvestableNow && orchid.LifeStage == PlantLifeStage.Mature, "A wild moon orchid is in flower");
        Check(orchid.GetInspectString().Contains("Not in a moon orchid growing zone: cover it with one for automatic moon orchid petals harvests"),
            $"Outside a growing zone the orchid says how to make its harvest automatic: {orchid.GetInspectString()}");
        Current.Game.CurrentMap = cave;
        Find.CameraDriver.SetRootPosAndSize(orchid.Position.ToVector3Shifted(), 9f);
        Find.Selector.ClearSelection();
        Find.Selector.Select(orchid);
        yield return Frames(30);
        yield return Capture("abc-f2-wild-orchid");
        var zone = new Zone_Growing(cave.zoneManager);
        cave.zoneManager.RegisterZone(zone);
        zone.AddCell(orchid.Position);
        zone.SetPlantDefToGrow(orchidDef);
        Check(orchid.GetInspectString().Contains("Growers harvest its moon orchid petals automatically in this growing zone"),
            $"In the zone the orchid says growers harvest it automatically: {orchid.GetInspectString()}");
        int petalsBefore = cave.listerThings.ThingsOfDef(petalDef).Sum(t => t.stackCount);
        foreach (var grower in new[] { catcher, watcher })
        {
            grower.workSettings.EnableAndInitialize();
            // A grower assigned to growing alone, on a work schedule, so other chores cannot take the whole window.
            foreach (var work in DefDatabase<WorkTypeDef>.AllDefs)
                if (!grower.WorkTypeIsDisabled(work)) grower.workSettings.SetPriority(work, work == WorkTypeDefOf.Growing ? 1 : 0);
            for (int hour = 0; hour < 24; hour++) grower.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
            grower.needs.food.CurLevelPercentage = 1f;
            grower.needs.rest.CurLevelPercentage = 1f;
            grower.jobs.StopAll();
        }
        Current.Game.playSettings.useWorkPriorities = true;
        // Grazing animals eat part of a plant and set it back to growing without a harvest (vanilla). As a player would, keep
        // the colony's animals out of the orchid with an allowed area; wild grazers nearby are reported if the harvest is missed.
        var grazers = cave.mapPawns.AllPawnsSpawned.Where(p => p.RaceProps.Animal && p.RaceProps.Eats(FoodTypeFlags.Plant)).ToList();
        if (grazers.Any(p => p.Faction == Faction.OfPlayer))
        {
            Check(cave.areaManager.TryMakeNewAllowed(out var pasture), "Native allowed-area controls are available");
            foreach (var cell in cave.AllCells) pasture[cell] = cell.DistanceTo(orchid.Position) > 12f;
            foreach (var animal in grazers.Where(p => p.Faction == Faction.OfPlayer))
            {
                animal.playerSettings.AreaRestrictionInPawnCurrentMap = pasture;
                animal.jobs.StopAll();
            }
        }
        string grazerReport = string.Join(", ", grazers.Select(p => $"{p.LabelShort} ({(p.Faction == Faction.OfPlayer ? "colony" : "wild")}, {p.Position.DistanceTo(orchid.Position):F0} cells)"));
        for (int tick = 0; tick < 6000 && cave.listerThings.ThingsOfDef(petalDef).Sum(t => t.stackCount) <= petalsBefore; tick++)
            Find.TickManager.DoSingleTick();
        Check(cave.listerThings.ThingsOfDef(petalDef).Sum(t => t.stackCount) > petalsBefore,
            $"A grower harvested the zone's orchid on its own, with no order ({string.Join("; ", new[] { catcher, watcher }.Select(g => $"{g.LabelShort}: {g.CurJobDef?.defName} growing disabled {g.WorkTypeIsDisabled(WorkTypeDefOf.Growing)} reach {g.CanReach(orchid, PathEndMode.Touch, Danger.Deadly)} map {g.Map == cave}"))}; designated {cave.designationManager.DesignationOn(orchid) != null}, {HarvestDiagnosis(catcher, orchid)}, growth {orchid.Growth:P0}, grazers [{grazerReport}], reserved by {cave.reservationManager.FirstRespectedReserver(orchid, catcher)?.LabelShort})");
        Check(!orchid.Destroyed && orchid.Spawned && !orchid.HarvestableNow && orchid.def.plant.harvestAfterGrowth > 0f
            && Math.Abs(orchid.Growth - orchid.def.plant.harvestAfterGrowth) < 0.05f,
            $"The orchid stays and regrows after the harvest (growth {orchid.Growth:P0})");
        var petals = cave.listerThings.ThingsOfDef(petalDef).OrderBy(t => t.Position.DistanceToSquared(orchid.Position)).First();
        Find.Selector.ClearSelection();
        Find.Selector.Select(petals);
        Find.CameraDriver.SetRootPosAndSize(orchid.Position.ToVector3Shifted(), 9f);
        yield return Frames(30);
        yield return Capture("abc-f2-zone-harvest");

        File.WriteAllText(AbcEcologyPath, JsonSerializer.Serialize(new AbcEcologyState(caught.ToArray(), spring.HopeGuAvailable,
            spring.MatureCountFor(moonDef.defName), source.CohortFor(hopeDef.defName).ReceiptDebits, source.CohortFor(moonDef.defName).ReceiptDebits)));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void AbcEcologyReload()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        var saved = JsonSerializer.Deserialize<AbcEcologyState>(File.ReadAllText(AbcEcologyPath));
        var spring = Find.Maps.Select(map => map.listerThings.ThingsOfDef(SpringAnchorDef).FirstOrDefault()).First(t => t != null).TryGetComp<CompGuSpiritSpring>();
        var source = GuIndividualRegistry.ForSpring(spring);
        Check(saved.Caught.All(id => IndividualRegistry.FindRecord(id) is { } record && IndividualRegistry.ProjectionOf(record) is Thing_GuDormantProjection),
            "Every caught Gu keeps its identity and stays captured after a fresh process");
        Check(spring.HopeGuAvailable == saved.Hope && spring.MatureCountFor("GU_MoonlightGu") == saved.Moon
            && source.CohortFor("GU_HopeGu").ReceiptDebits == saved.HopeDebits && source.CohortFor("GU_MoonlightGu").ReceiptDebits == saved.MoonDebits,
            "Population counts and debits are exact after reload: no duplicate credit or draw");
        int created = SpringCreations(spring).Count();
        TickUntil(() => false, (int)(GenDate.TicksPerDay * 1.15f));
        Check(SpringCreations(spring).Count() == created && spring.MatureCountFor("GU_MoonlightGu") == saved.Moon,
            "Another day after reload materializes nothing");
    }
}

public sealed partial class LiveLifecycleChecks
{
    /// <summary>What the native grower-harvest work giver reports for this plant, for failure messages.</summary>
    private static string HarvestDiagnosis(Pawn pawn, Plant plant)
    {
        var giver = (WorkGiver_Scanner)DefDatabase<WorkGiverDef>.GetNamed("GrowerHarvest").Worker;
        bool listed = giver.PotentialWorkCellsGlobal(pawn).Contains(plant.Position);
        return $"harvestable {plant.HarvestableNow} stage {plant.LifeStage} yield {plant.CanYieldNow()} auto {plant.def.plant.autoHarvestable}, "
            + $"lord {Verse.AI.Group.LordUtility.GetLord(pawn)?.LordJob?.GetType().Name ?? "none"}, skip {giver.ShouldSkip(pawn)}, cell listed {listed}, "
            + $"job on cell {giver.HasJobOnCell(pawn, plant.Position)}, timetable {pawn.timetable?.CurrentAssignment?.defName}, "
            + $"growing priority {pawn.workSettings.GetPriority(WorkTypeDefOf.Growing)}";
    }
}
