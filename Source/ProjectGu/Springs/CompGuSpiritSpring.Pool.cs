using System.Collections.Generic;
using ProjectGu.Underground;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectGu.Springs
{
    public sealed partial class CompGuSpiritSpring
    {
        internal const float PoolLightRadius = 11f;
        private const int BasinSearchRadius = 18;
        private IntVec3 poolCell = IntVec3.Invalid;
        private int? poolLight;
        private bool poolDirty;

        internal IntVec3 PoolFocalCell => poolCell.IsValid ? poolCell : parent.Position;
        internal CellRect? PoolSelectionRect => parent.Spawned && poolCell.IsValid
            && !poolCell.Fogged(parent.Map) && poolCell.GetTerrain(parent.Map).IsWater
                ? CellRect.CenteredOn(poolCell, 0) : null;

        private bool IsWaterAt(IntVec3 cell) => cell.InBounds(parent.Map) && cell.GetTerrain(parent.Map).IsWater;

        internal IntVec3 RitualCell(Pawn pawn, int? aptitude = null)
        {
            RefreshPoolLight();
            var center = PoolFocalCell;
            var desired = center;
            if (aptitude is int grade && center != pawn.Position)
            {
                var direction = (center - pawn.Position).ToVector3().normalized;
                var offset = direction * Mathf.Lerp(-2f, 3f, grade / 100f);
                desired += new IntVec3(Mathf.RoundToInt(offset.x), 0, Mathf.RoundToInt(offset.z));
            }

            foreach (var cell in GenRadial.RadialCellsAround(desired, 4f, true))
                if (cell.InBounds(parent.Map) && cell.Standable(parent.Map) && !cell.Fogged(parent.Map)
                    && cell.DistanceToSquared(center) <= 25 && pawn.CanReserveAndReach(cell, PathEndMode.OnCell, Danger.Some))
                    return cell;
            return IntVec3.Invalid;
        }

        private IntVec3 NearbyPoolSeed()
        {
            var footprint = parent.OccupiedRect();
            foreach (var cell in GuSpringCavernLayout.SouthernOutputs(footprint))
                if (IsWaterAt(cell)) return cell;
            foreach (var cell in BasinWaterOutputs(footprint))
                if (IsWaterAt(cell)) return cell;
            foreach (var cell in footprint.ExpandedBy(3).Cells)
                if (IsWaterAt(cell)) return cell;
            return IntVec3.Invalid;
        }

        private IntVec3 FindPoolCenter(Map map)
        {
            var seed = NearbyPoolSeed();
            if (!seed.IsValid) return seed;
            var bounds = CellRect.CenteredOn(parent.Position, BasinSearchRadius).ClipInsideMap(map);
            var water = new List<IntVec3> { seed };
            var seen = new HashSet<IntVec3> { seed };
            int sumX = 0, sumZ = 0;
            for (int i = 0; i < water.Count; i++)
            {
                var cell = water[i];
                sumX += cell.x;
                sumZ += cell.z;
                foreach (var offset in GenAdj.CardinalDirections)
                {
                    var next = cell + offset;
                    if (bounds.Contains(next) && IsWaterAt(next) && seen.Add(next))
                        water.Add(next);
                }
            }
            var center = new IntVec3(Mathf.RoundToInt((float)sumX / water.Count), 0,
                Mathf.RoundToInt((float)sumZ / water.Count));
            var best = seed;
            foreach (var cell in water)
                if (cell.DistanceToSquared(center) < best.DistanceToSquared(center))
                    best = cell;
            return best;
        }

        private void RegisterPoolLight()
        {
            if (!GuPocketSiteDef.IsSpringCavern(parent.Map))
            {
                poolLight = parent.Map.glowGrid.RegisterCustomGlower(parent.Position, 3.5f, new ColorInt(54, 75, 83));
                return;
            }
            parent.Map.events.TerrainChanged += InvalidatePool;
            poolDirty = true;
            RefreshPoolLight();
        }

        private void InvalidatePool(IntVec3 cell)
        {
            if (CellRect.CenteredOn(parent.Position, BasinSearchRadius).Contains(cell))
                poolDirty = true;
        }

        private void RefreshPoolLight()
        {
            if (!poolDirty) return;
            var map = parent.Map;
            poolDirty = false;
            var center = FindPoolCenter(map);
            if (poolLight.HasValue && center == poolCell) return;
            if (poolLight is int old) map.glowGrid.DeregisterCustomGlower(old);
            poolCell = center;
            // Anima Tree uses (110,116,125). Keep that hue and use a longer, restrained falloff.
            poolLight = map.glowGrid.RegisterCustomGlower(PoolFocalCell, PoolLightRadius, new ColorInt(110, 116, 125));
        }

        private void ClearPoolLight(Map map)
        {
            map.events.TerrainChanged -= InvalidatePool;
            if (poolLight is int old) map.glowGrid.DeregisterCustomGlower(old);
            poolLight = null;
            poolCell = IntVec3.Invalid;
            poolDirty = false;
        }

        internal void DrawPoolSurface()
        {
            var map = parent.Map;
            if (map == null || map != Find.CurrentMap) return;
            RefreshPoolLight();
            var cell = PoolFocalCell;
            if (cell.Fogged(map) || !Find.CameraDriver.CurrentViewRect.ExpandedBy(3).Contains(cell)) return;
            var pos = poolCell.IsValid ? cell.ToVector3Shifted() : parent.TrueCenter();
            pos.y = AltitudeLayer.MoteLow.AltitudeFor();
            var size = parent.def.graphicData.drawSize * (poolCell.IsValid ? 1f : 0.45f);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity,
                new Vector3(size.x, 1f, size.y)), parent.Graphic.MatSingle, 0);
        }
    }
}
