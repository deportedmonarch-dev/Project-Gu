using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

// Rendered evidence for the accepted Ancestral Moonlight Manual artwork (S23): closed on the ground,
// open in a reader's hands in all four facings, and upright in small bookcases in three facings,
// each beside the native Core Novel for comparison. Runs at the end of the SpringCultivation visual
// stage so it rides that acceptance campaign instead of needing a separate one. Native drawing only:
// Book.DrawAt chooses the open graphic while carried with IsOpen, and Building_Bookcase.DrawAt
// draws held books with their vertical graphic.
public sealed partial class LiveLifecycleChecks
{
    internal static readonly string[] ManualArtFrames = { "manual-art-closed-and-shelves", "manual-art-reading" };

    private static IEnumerable<Func<bool>> ManualArtVisual()
    {
        Map map = Home;
        Current.Game.CurrentMap = map;
        Find.TickManager.Pause();
        Find.Selector.ClearSelection();
        Find.WindowStack.TryRemove(typeof(EditWindow_Log), doCloseSound: false);
        EditWindow_Log.wantsToOpen = false;
        var priorErrors = ErrorTally();

        IntVec3 center = GenRadial.RadialCellsAround(map.Center, 40f, useCenter: true)
            .FirstOrDefault(candidate => FixtureArea(candidate).ExpandedBy(1).FullyContainedWithin(CellRect.WholeMap(map).ContractedBy(2))
                && !FixtureArea(candidate).Cells.Any(cell => cell.GetThingList(map).Any(thing => !thing.def.destroyable)));
        Check(center.IsValid && center != IntVec3.Zero, "Found a manual display area free of non-destroyable things");
        var soil = DefDatabase<TerrainDef>.GetNamed("Soil");
        foreach (IntVec3 cell in FixtureArea(center).Cells)
        {
            foreach (Thing thing in cell.GetThingList(map).ToArray())
                if (thing.Spawned && thing is not Pawn && thing.def.destroyable) thing.Destroy();
            map.roofGrid.SetRoof(cell, null);
            map.terrainGrid.SetTerrain(cell, soil);
            map.fogGrid.Unfog(cell);
        }

        ThingDef novel = DefDatabase<ThingDef>.GetNamed("Novel");
        Book Make(ThingDef def) => (Book)ThingMaker.MakeThing(def);

        // Closed: the manual and a native Novel on the ground.
        GenSpawn.Spawn(Make(MoonlightManual), center + new IntVec3(-3, 0, 2), map);
        GenSpawn.Spawn(Make(novel), center + new IntVec3(-2, 0, 2), map);
        // ABC-1: the techprint form beside the old book (Royalty only): same artwork, native techprint item.
        if (ProjectGu.Springs.GuYueTechprint.Techprint is { } techprintDef)
            GenSpawn.Spawn(ThingMaker.MakeThing(techprintDef), center + new IntVec3(-4, 0, 2), map);

        // Upright: one small bookcase per facing, each holding the manual between two Novels.
        var bookcaseDef = DefDatabase<ThingDef>.GetNamed("BookcaseSmall");
        int x = 0;
        foreach (var rot in new[] { Rot4.South, Rot4.North, Rot4.East })
        {
            var bookcase = (Building_Bookcase)ThingMaker.MakeThing(bookcaseDef, ThingDefOf.WoodLog);
            bookcase.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(bookcase, center + new IntVec3(x, 0, 2), map, rot);
            foreach (var def in new[] { novel, MoonlightManual, novel })
                Check(bookcase.GetDirectlyHeldThings().TryAdd(Make(def)), $"A {rot} small bookcase accepts {def.defName}");
            Check(bookcase.HeldBooks.Count(book => book.def == MoonlightManual) == 1, $"The {rot} bookcase holds the manual");
            x += 2;
        }
        Find.CameraDriver.SetRootPosAndSize((center + new IntVec3(0, 0, 2)).ToVector3Shifted(), 11f);
        foreach (var step in CaptureManualScreen(ManualArtFrames[0])) yield return step;

        // Reading: four colonists hold the open manual facing south, north, east and west, and a fifth
        // holds an open Novel facing east, exactly as JobDriver_Reading leaves a carried book.
        // Only colonists whose hands are empty after dropping their load can hold a book; a dropped load
        // can be refused (for example a carried Gu), so those colonists are skipped rather than touched.
        var readers = new List<Pawn>();
        foreach (var pawn in map.mapPawns.FreeColonistsSpawned.Where(pawn => !pawn.Downed && !pawn.Drafted && !pawn.DevelopmentalStage.Baby()).ToList())
        {
            if (readers.Count == 5) break;
            pawn.jobs.StopAll();
            pawn.pather.StopDead();
            if (pawn.carryTracker.CarriedThing != null)
                pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
            if (pawn.carryTracker.CarriedThing == null) readers.Add(pawn);
        }
        // The spring scenario can leave fewer than five free colonists on the home map; the visual stage
        // is never saved, so generate the missing readers as ordinary player colonists.
        while (readers.Count < 5)
        {
            Pawn extra = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
                developmentalStages: DevelopmentalStage.Adult));
            GenSpawn.Spawn(extra, center, map);
            readers.Add(extra);
        }
        Check(readers.Count == 5 && readers.All(r => r.Spawned && r.Map == map), "Five colonists are available to show the reading poses");
        var poses = new[] { (Rot4.South, MoonlightManual), (Rot4.North, MoonlightManual), (Rot4.East, MoonlightManual),
            (Rot4.West, MoonlightManual), (Rot4.East, novel) };
        for (int i = 0; i < readers.Count; i++)
        {
            Pawn reader = readers[i];
            reader.jobs.StopAll();
            reader.pather.StopDead();
            IntVec3 cell = center + new IntVec3(-4 + i * 2, 0, -2);
            reader.Position = cell;
            reader.Notify_Teleported();
            var (facing, def) = poses[i];
            Book book = Make(def);
            GenSpawn.Spawn(book, cell, map);
            // A spawned item belongs to the map's container in 1.7; native jobs pick it up with the
            // counted overload, which splits it off the map into the carry tracker.
            Check(reader.carryTracker.TryStartCarry(book, 1, reserve: false) == 1 && reader.carryTracker.CarriedThing == book,
                $"Reader {reader.LabelShort} picks up {def.defName} (carrying {reader.carryTracker.CarriedThing.ToStringSafe()})");
            book.IsOpen = true;
            reader.Rotation = facing;
        }
        Find.CameraDriver.SetRootPosAndSize((center + new IntVec3(0, 0, -2)).ToVector3Shifted(), 11f);
        foreach (var step in CaptureManualScreen(ManualArtFrames[1])) yield return step;

        IEnumerable<Func<bool>> CaptureManualScreen(string name)
        {
            yield return Frames(24);
            CheckNoNewErrors(priorErrors, $"frame {name}");
            Check(!EditWindow_Log.wantsToOpen && !Find.WindowStack.IsOpen(typeof(EditWindow_Log)),
                $"No log window covers frame {name}");
            foreach (var step in CaptureSpringScreen(name, settleFrames: 1)) yield return step;
        }
    }
}
