using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Sustenance
{
    internal readonly record struct GuBowlSprite(Vector3 Center, float Size, bool Visible);

    public sealed partial class Building_GuStorageBowl
    {
        private readonly Dictionary<IntVec3, Dictionary<Thing_GuDormantProjection, GuBowlSprite>> spritesByCell = new();

        internal static bool TryGetSprite(Thing_GuDormantProjection gu, out GuBowlSprite sprite)
        {
            sprite = default;
            return gu.Spawned && gu.Position.GetSlotGroup(gu.Map)?.parent is Building_GuStorageBowl bowl
                && bowl.def.GetModExtension<GuBowlBasin>() is { } basin
                && bowl.CellSprites(gu.Position, basin).TryGetValue(gu, out sprite);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            foreach (var cell in AllSlotCells()) DirtyCell(cell, map);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            var map = Map;
            var footprint = this.OccupiedRect();
            base.DeSpawn(mode);
            foreach (var cell in footprint) DirtyCell(cell, map);
        }

        public override void Notify_ReceivedThing(Thing newItem)
        {
            base.Notify_ReceivedThing(newItem);
            if (newItem is Thing_GuDormantProjection) DirtyCell(newItem.Position, Map);
        }

        public override void Notify_LostThing(Thing newItem)
        {
            base.Notify_LostThing(newItem);
            if (newItem is Thing_GuDormantProjection) DirtyCell(newItem.Position, Map);
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (!Spawned || Find.CameraDriver.CurrentZoom > CameraZoomRange.Middle ||
                def.GetModExtension<GuBowlBasin>() is not { } basin) return;
            int count = 0;
            bool anyHidden = false;
            // At most four cached cell layouts. Only invalidated cells examine their native item list.
            foreach (var cell in AllSlotCells())
            {
                int inCell = CellSprites(cell, basin).Count;
                count += inCell;
                anyHidden |= GuFurnitureLayout.ShowCount(inCell, basin.maxDisplayedPerCell);
            }
            if (anyHidden) GenMapUI.DrawThingLabel(this, count.ToStringCached());
        }

        private void DirtyCell(IntVec3 cell, Map map)
        {
            spritesByCell.Remove(cell);
            map?.mapDrawer.MapMeshDirty(cell, MapMeshFlagDefOf.Things);
        }

        private Dictionary<Thing_GuDormantProjection, GuBowlSprite> CellSprites(IntVec3 cell, GuBowlBasin basin)
        {
            if (spritesByCell.TryGetValue(cell, out var cached)) return cached;
            var contents = cell.GetThingList(Map).OfType<Thing_GuDormantProjection>().OrderBy(gu => gu.thingIDNumber).ToArray();
            var chosen = GuFurnitureLayout.Representatives(contents, basin.maxDisplayedPerCell, gu => gu.def);
            var sprites = new Dictionary<Thing_GuDormantProjection, GuBowlSprite>(contents.Length);
            var center = this.TrueCenter();
            var cellMin = new Vector2(cell.x - center.x, cell.z - center.z);
            for (int i = 0; i < chosen.Count; i++)
            {
                var gu = chosen[i];
                var slot = GuFurnitureLayout.BowlSlot(basin, cellMin, chosen.Count, i);
                sprites.Add(gu, new GuBowlSprite(new Vector3(center.x + slot.Center.x, gu.def.Altitude,
                    center.z + slot.Center.y), slot.Size, true));
            }
            foreach (var gu in contents)
            {
                if (sprites.ContainsKey(gu)) continue;
                var representative = chosen.Find(item => item.def == gu.def) ?? chosen[0];
                sprites.Add(gu, sprites[representative] with { Visible = false });
            }
            return spritesByCell[cell] = sprites;
        }
    }

    internal static class GuFurnitureSpritePrinter
    {
        internal static void Print(SectionLayer layer, Thing item, Vector3 center, float size)
        {
            var graphic = item.Graphic;
            var dimensions = graphic.drawSize;
            dimensions *= size / Mathf.Max(dimensions.x, dimensions.y);
            var material = graphic.MatAt(item.Rotation, item);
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

        private static void PartialFeedRemoval(Thing __instance, Thing __result)
        {
            if (__result != __instance && __instance.holdingOwner is Building_GuFeedingPillar.FeedContainer container)
                container.NotifyQuantityChanged();
        }
    }
}
