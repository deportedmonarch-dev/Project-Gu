using LudeonTK;
using ProjectGu.Sustenance;
using RimWorld;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static IEnumerable<Func<bool>> FeedingArtVisual()
    {
        DisableFixtureAutosave();
        Find.TickManager.Pause();
        Prefs.DevMode = true;
        Map map = Home;
        Current.Game.CurrentMap = map;
        map.fogGrid.ClearAllFog();
        Find.Selector.ClearSelection();
        // Frames are evidence only if nothing covers the scene. Close a log window left over from
        // loading, then fail on any error the fixture itself logs (the log auto-opens on errors and
        // draws even in screenshot mode).
        Find.WindowStack.TryRemove(typeof(EditWindow_Log), doCloseSound: false);
        EditWindow_Log.wantsToOpen = false;
        var priorErrors = ErrorTally();

        // The display area must not contain things the map cannot destroy (geysers, the spring pit
        // entrance): destroying them logs an error, and leaving them would put them under furniture.
        IntVec3 center = GenRadial.RadialCellsAround(map.Center, 40f, useCenter: true)
            .FirstOrDefault(candidate => FixtureArea(candidate).ExpandedBy(1).FullyContainedWithin(CellRect.WholeMap(map).ContractedBy(2))
                && !FixtureArea(candidate).Cells.Any(cell => cell.GetThingList(map).Any(thing => !thing.def.destroyable)));
        Check(center.IsValid && center != IntVec3.Zero, "Found a furniture display area free of non-destroyable things");
        Report($"Furniture display centre {center} (map centre {map.Center}).");
        CellRect display = FixtureArea(center);
        var soil = DefDatabase<TerrainDef>.GetNamed("Soil");
        foreach (IntVec3 cell in display.Cells)
        {
            foreach (Thing thing in cell.GetThingList(map).ToArray())
                if (thing.Spawned && thing is not Pawn && thing.def.destroyable) thing.Destroy();
            map.roofGrid.SetRoof(cell, null);
            map.terrainGrid.SetTerrain(cell, soil);
        }

        var left = (Building_GuStorageBowl)Furniture("GU_SmallStorageBowl", -3, 1);
        var right = (Building_GuStorageBowl)Furniture("GU_SmallStorageBowl", -2, 1);
        var large = (Building_GuStorageBowl)Furniture("GU_LargeStorageBowl", 0, 1);
        var altar = (Building_GuFeedingPillar)Furniture("GU_FeedingPillar", 3, 1);
        Furniture("Table2x2c", -3, -3, ThingDefOf.WoodLog);
        Furniture("Shelf", 0, -3, ThingDefOf.WoodLog);
        Furniture("PlantPot", 3, -3, ThingDefOf.WoodLog);
        Furniture("TorchLamp", 0, 4);

        // Moonlight Gu is not a development species, so dormant forms come from native capture by an
        // adjacent colonist, as in the FR-01b and managed production fixtures.
        Pawn captor = map.mapPawns.FreeColonistsSpawned.First(pawn => !pawn.Downed);
        foreach (var bowl in new[] { left, right, large })
        {
            foreach (IntVec3 slot in bowl.AllSlotCells())
            {
                var source = EmptyCargoCell(map, center, null, 8);
                captor.Position = GenAdjFast.AdjacentCellsCardinal(source)
                    .First(cell => cell.InBounds(map) && cell.Standable(map) && cell.GetFirstPawn(map) == null);
                captor.Notify_Teleported();
                Check(IndividualRegistry.TrySpawnDevelopmentGu(Species("GU_MoonlightGu"), map, source,
                    configuredSpecies: true, out var wild), "Created a registered Moonlight Gu for the render fixture");
                foreach (Hediff condition in wild.health.hediffSet.hediffs.ToArray()) wild.health.RemoveHediff(condition);
                Check(IndividualRegistry.TryCaptureWild(wild, wild.GuRevision, captor, source, out var gu, out string reason),
                    $"A colonist captured the render fixture Moonlight Gu. {reason}");
                gu.DeSpawn();
                GenSpawn.Spawn(gu, slot, map);
            }
            Check(bowl.GetSlotGroup().HeldThingsCount == bowl.AllSlotCells().Count(),
                $"{bowl.LabelCap} holds an actual dormant Gu on each occupied cell");
        }
        Check(left.Position.DistanceToSquared(right.Position) == 1 && large.OccupiedRect().Area == 4,
            "The small bowls are adjacent and the large bowl has its native 2×2 footprint");
        var feed = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidPetals"));
        feed.stackCount = 12;
        Check(altar.Accepts(feed) && altar.GetDirectlyHeldThings().TryAdd(feed) && feed.ParentHolder == altar,
            "The altar holds twelve actual Moon Orchid petals in its native ThingOwner");
        CheckNoNewErrors(priorErrors, "furniture fixture setup");

        var slate = DefDatabase<TerrainDef>.GetNamed("FlagstoneSlate");
        foreach (var (terrain, ground) in new[] { (soil, "soil"), (slate, "slate") })
        {
            foreach (var cell in display.Cells) map.terrainGrid.SetTerrain(cell, terrain);
            foreach (var (hour, light) in new[] { (0.52f, "day"), (0.02f, "lamplight") })
            {
                float delta = (hour - GenLocalDate.DayPercent(map) + 1) % 1;
                Find.TickManager.DebugSetTicksGame(Now + (int)(delta * GenDate.TicksPerDay));
                map.skyManager.SkyManagerUpdate();
                Report($"Furniture visual {ground}, {light}, local day fraction {GenLocalDate.DayPercent(map):F2}, sky glow {map.skyManager.CurSkyGlow:F2}.");
                foreach (var (size, zoom) in new[] { (23f, "ordinary"), (9.5f, "close") })
                {
                    Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted(), size);
                    foreach (var step in CaptureFurnitureScreen($"5b-art-{ground}-{light}-{zoom}")) yield return step;
                }
            }
        }
        Find.Selector.Select(altar);
        foreach (var step in CaptureFurnitureScreen("5b-art-altar-contents")) yield return step;

        IEnumerable<Func<bool>> CaptureFurnitureScreen(string name)
        {
            // Settle first so that a queued log window would have opened, then require a clear scene.
            yield return Frames(24);
            CheckNoNewErrors(priorErrors, $"frame {name}");
            Check(!EditWindow_Log.wantsToOpen && !Find.WindowStack.IsOpen(typeof(EditWindow_Log)),
                $"No log window covers frame {name}");
            foreach (var step in CaptureSpringScreen(name, settleFrames: 1)) yield return step;
        }

        Building Furniture(string name, int x, int z, ThingDef material = null)
        {
            var building = (Building)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(name), material);
            building.SetFaction(Faction.OfPlayer);
            return (Building)GenSpawn.Spawn(building, center + new IntVec3(x, 0, z), map);
        }
    }

    private static CellRect FixtureArea(IntVec3 center) => CellRect.CenteredOn(center, 10);

    // Error messages and their repeat counts, so a repeated error also counts as new.
    private static Dictionary<LogMessage, int> ErrorTally() => Log.Messages
        .Where(message => message.type == LogMessageType.Error)
        .ToDictionary(message => message, message => message.repeats);

    private static void CheckNoNewErrors(Dictionary<LogMessage, int> prior, string stage)
    {
        var fresh = Log.Messages.Where(message => message.type == LogMessageType.Error
            && (!prior.TryGetValue(message, out int repeats) || message.repeats > repeats)).ToList();
        Check(fresh.Count == 0, $"No errors were logged during {stage}"
            + (fresh.Count == 0 ? "" : ": " + string.Join(" | ", fresh.Take(3).Select(message => message.text.Split('\n')[0]))));
    }
}
