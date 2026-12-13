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
        IntVec3 center = map.Center;
        CellRect display = CellRect.CenteredOn(center, 10);
        var soil = DefDatabase<TerrainDef>.GetNamed("Soil");
        foreach (IntVec3 cell in display.Cells)
        {
            foreach (Thing thing in cell.GetThingList(map).ToArray())
                if (thing.Spawned && thing is not Pawn) thing.Destroy();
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
                    foreach (var step in CaptureSpringScreen($"5b-art-{ground}-{light}-{zoom}")) yield return step;
                }
            }
        }
        Find.Selector.Select(altar);
        foreach (var step in CaptureSpringScreen("5b-art-altar-contents")) yield return step;

        Building Furniture(string name, int x, int z, ThingDef material = null)
        {
            var building = (Building)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(name), material);
            building.SetFaction(Faction.OfPlayer);
            return (Building)GenSpawn.Spawn(building, center + new IntVec3(x, 0, z), map);
        }
    }
}
