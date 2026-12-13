using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Sustenance
{
    /// <summary>
    /// How one stored Gu is presented. Center is the centre of its visible figure; Half its visible half extents.
    /// A hidden Gu shares its representative's figure and is not printed.
    /// </summary>
    internal readonly record struct GuBowlSprite(Vector3 Center, Vector2 Half, bool Visible, Thing_GuDormantProjection Representative)
    {
        internal bool Contains(Vector3 point) =>
            Mathf.Abs(point.x - Center.x) <= Half.x && Mathf.Abs(point.z - Center.z) <= Half.y;
    }

    public sealed partial class Building_GuStorageBowl
    {
        // One bowl-wide layout, rebuilt only after a Gu enters or leaves the bowl.
        private Dictionary<Thing_GuDormantProjection, GuBowlSprite> sprites;
        private List<Thing_GuDormantProjection> figures;

        internal static bool TryGetSprite(Thing_GuDormantProjection gu, out GuBowlSprite sprite)
        {
            sprite = default;
            return gu.Spawned && gu.Position.GetSlotGroup(gu.Map)?.parent is Building_GuStorageBowl bowl
                && bowl.Sprites() is { } layout && layout.TryGetValue(gu, out sprite);
        }

        /// <summary>Visible figures under a map point, topmost first, each followed by the hidden Gu it represents.</summary>
        internal IEnumerable<Thing_GuDormantProjection> GuUnder(Vector3 point)
        {
            var layout = Sprites();
            if (layout == null) yield break;
            foreach (var figure in figures.Where(gu => layout[gu].Contains(point)).OrderByDescending(gu => layout[gu].Center.y))
            {
                yield return figure;
                foreach (var pair in layout)
                    if (!pair.Value.Visible && pair.Value.Representative == figure) yield return pair.Key;
            }
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            Invalidate(map);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            var map = Map;
            base.DeSpawn(mode);
            Invalidate(map);
        }

        public override void Notify_ReceivedThing(Thing newItem)
        {
            base.Notify_ReceivedThing(newItem);
            if (newItem is Thing_GuDormantProjection) Invalidate(Map);
        }

        public override void Notify_LostThing(Thing newItem)
        {
            base.Notify_LostThing(newItem);
            if (newItem is Thing_GuDormantProjection) Invalidate(Map);
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (!Spawned || Find.CameraDriver.CurrentZoom > CameraZoomRange.Middle || Sprites() is not { } layout) return;
            if (GuFurnitureLayout.ShowCount(layout.Count, figures.Count)) GenMapUI.DrawThingLabel(this, layout.Count.ToStringCached());
        }

        private void Invalidate(Map map)
        {
            sprites = null;
            figures = null;
            // The layout spans the whole basin, so every bowl cell's section reprints its Gu.
            if (map != null) foreach (var cell in this.OccupiedRect()) map.mapDrawer.MapMeshDirty(cell, MapMeshFlagDefOf.Things);
        }

        private Dictionary<Thing_GuDormantProjection, GuBowlSprite> Sprites()
        {
            if (sprites != null) return sprites;
            if (!Spawned || def.GetModExtension<GuBowlBasin>() is not { } basin) return null;
            var contents = AllSlotCells().SelectMany(cell => cell.GetThingList(Map).OfType<Thing_GuDormantProjection>())
                .OrderBy(gu => gu.thingIDNumber).ToList();
            int limit = Mathf.Clamp(basin.maxDisplayed, 1, GuFurnitureLayout.MaxPattern);
            var chosen = GuFurnitureLayout.Representatives(contents, limit, gu => gu.def);
            var layout = new Dictionary<Thing_GuDormantProjection, GuBowlSprite>(contents.Count);
            var origin = this.TrueCenter();
            // Northern figures print first, so southern figures overlap them as on native shelves.
            var ranked = chosen.Select((gu, index) => (gu, figure: GuFurnitureLayout.BowlFigure(basin, chosen.Count, index,
                    GuFurnitureSpritePrinter.VisibleAspect(gu))))
                .OrderByDescending(entry => entry.figure.Center.y).ToList();
            for (int rank = 0; rank < ranked.Count; rank++)
            {
                var (gu, figure) = ranked[rank];
                var center = new Vector3(origin.x + figure.Center.x, gu.def.Altitude + rank * 0.0004f, origin.z + figure.Center.y);
                layout.Add(gu, new GuBowlSprite(center, figure.Half, true, gu));
            }
            for (int i = 0, spare = 0; i < contents.Count; i++)
            {
                var gu = contents[i];
                if (layout.ContainsKey(gu)) continue;
                var representative = chosen.Find(item => item.def == gu.def) ?? chosen[spare++ % chosen.Count];
                layout.Add(gu, layout[representative] with { Visible = false, Representative = representative });
            }
            figures = chosen;
            return sprites = layout;
        }
    }

    internal static class GuFurnitureSpritePrinter
    {
        private static (Vector2 Min, Vector2 Max) Bounds(Thing item) =>
            item.def.GetModExtension<GuItemVisibleBounds>() is { } bounds ? (bounds.min, bounds.max) : (Vector2.zero, Vector2.one);

        private static Vector2 UnitPlane(Thing item)
        {
            var size = item.Graphic.drawSize;
            return size / Mathf.Max(size.x, size.y);
        }

        /// <summary>The visible figure's proportions on the map, from the texture's visible bounds and draw size.</summary>
        internal static Vector2 VisibleAspect(Thing item)
        {
            var (min, max) = Bounds(item);
            return Vector2.Scale(max - min, UnitPlane(item));
        }

        /// <summary>Prints a Gu so that its visible figure fills the given box centred on the given point.</summary>
        internal static void PrintFigure(SectionLayer layer, Thing item, Vector3 center, Vector2 half)
        {
            var (min, max) = Bounds(item);
            var unit = UnitPlane(item);
            float scale = 2 * half.x / Mathf.Max(0.0001f, (max.x - min.x) * unit.x);
            var plane = unit * scale;
            var offset = Vector2.Scale((min + max) / 2 - new Vector2(0.5f, 0.5f), plane);
            Print(layer, item, new Vector3(center.x - offset.x, center.y, center.z - offset.y), plane);
        }

        /// <summary>Prints a thing's graphic at a given size, keeping its proportions within a square of that size.</summary>
        internal static void Print(SectionLayer layer, Thing item, Vector3 center, float size) =>
            Print(layer, item, center, UnitPlane(item) * size);

        private static void Print(SectionLayer layer, Thing item, Vector3 center, Vector2 dimensions)
        {
            var material = item.Graphic.MatAt(item.Rotation, item);
            Graphic.TryGetTextureAtlasReplacementInfo(material, item.def.category.ToAtlasGroup(), false,
                vertexColors: true, out material, out var uvs, out var color);
            Printer_Plane.PrintPlane(layer, center, dimensions, material, uvs: uvs,
                colors: new Color32[] { color, color, color, color });
        }
    }

    [StaticConstructorOnStartup]
    internal static class GuFurniturePresentationPatches
    {
        static GuFurniturePresentationPatches()
        {
            var harmony = new Harmony("projectgu.livingcultivation.furniture-presentation");
            harmony.Patch(AccessTools.Method(typeof(GenThing), nameof(GenThing.TrueCenter), new[] { typeof(Thing) }),
                postfix: new HarmonyMethod(typeof(GuFurniturePresentationPatches), nameof(BowlCenter)));
            harmony.Patch(AccessTools.Method(typeof(GenUI), "CompareThingsByDrawAltitudeOrDistToItem"),
                postfix: new HarmonyMethod(typeof(GuFurniturePresentationPatches), nameof(PreferVisibleGu)));
            harmony.Patch(AccessTools.Method(typeof(GenUI), nameof(GenUI.ThingsUnderMouse),
                    new[] { typeof(Vector3), typeof(float), typeof(TargetingParameters), typeof(ITargetingSource) }),
                postfix: new HarmonyMethod(typeof(GuFurniturePresentationPatches), nameof(BowlGuUnderMouse)));
            harmony.Patch(AccessTools.Method(typeof(Thing), nameof(Thing.SplitOff), new[] { typeof(int) }),
                postfix: new HarmonyMethod(typeof(GuFurniturePresentationPatches), nameof(PartialFeedRemoval)));
        }

        private static void BowlCenter(Thing t, ref Vector3 __result)
        {
            if (t is Thing_GuDormantProjection gu && Building_GuStorageBowl.TryGetSprite(gu, out var sprite))
                __result = sprite.Center;
        }

        private static void PreferVisibleGu(Thing A, Thing B, ref int __result)
        {
            // Hidden Gu share the drawn centre exactly. They remain in the native cycling list.
            if (__result == 0 && A is Thing_GuDormantProjection a && B is Thing_GuDormantProjection b
                && Building_GuStorageBowl.TryGetSprite(a, out var first)
                && Building_GuStorageBowl.TryGetSprite(b, out var second))
                __result = second.Visible.CompareTo(first.Visible);
        }

        // A bowl's figures can lie in a neighbouring bowl cell, because the basin is not aligned to cells. Put the
        // Gu whose drawn figure is under the pointer first, then the Gu it represents; the native list follows.
        private static void BowlGuUnderMouse(Vector3 clickPos, TargetingParameters clickParams, ITargetingSource source, List<Thing> __result)
        {
            if (__result == null || Find.CurrentMap is not { } map) return;
            var cell = IntVec3.FromVector3(clickPos);
            if (!cell.InBounds(map) || cell.GetFirstThing<Building_GuStorageBowl>(map) is not { } bowl) return;
            int insert = 0;
            foreach (var gu in bowl.GuUnder(clickPos))
            {
                if (!clickParams.CanTarget(gu, source)) continue;
                __result.Remove(gu);
                __result.Insert(insert++, gu);
            }
        }

        private static void PartialFeedRemoval(Thing __instance, Thing __result)
        {
            if (__result != __instance && __instance.holdingOwner is Building_GuFeedingPillar.FeedContainer container)
                container.NotifyQuantityChanged();
        }
    }
}
