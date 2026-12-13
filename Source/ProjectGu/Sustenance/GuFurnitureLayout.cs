using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectGu.Sustenance
{
    public sealed class GuBowlBasin : DefModExtension
    {
        public Vector2 centerOffset;
        public Vector2 radii;
        public float itemScale;
        public int maxDisplayedPerCell;
    }

    internal static class GuFurnitureLayout
    {
        // Positions are relative to the bowl's graphic centre. The entire square sprite fits
        // in the ellipse and the native cell, even for a non-square source graphic.
        internal static (Vector2 Center, float Size) BowlSlot(GuBowlBasin basin, Vector2 cellMin, int count, int index)
        {
            const float margin = 0.012f;
            float half = basin.itemScale / 2;
            float z = Math.Clamp(basin.centerOffset.y, cellMin.y + half + margin, cellMin.y + 1 - half - margin);
            float zExtent = (Math.Abs(z - basin.centerOffset.y) + half) / basin.radii.y;
            float reach = basin.radii.x * MathF.Sqrt(Math.Max(0, 1 - zExtent * zExtent));
            float left = Math.Max(cellMin.x + margin, basin.centerOffset.x - reach);
            float right = Math.Min(cellMin.x + 1 - margin, basin.centerOffset.x + reach);
            float pitch = (right - left) / count;
            return (new Vector2(left + (index + 0.5f) * pitch, z), Math.Min(basin.itemScale, pitch * 0.86f));
        }

        // Input is in ascending Thing ID order. Keep one per species before filling spare slots.
        internal static List<T> Representatives<T, TSpecies>(IReadOnlyList<T> ordered, int limit, Func<T, TSpecies> species)
        {
            var choices = new List<T>(Math.Min(ordered.Count, limit));
            var seen = new HashSet<TSpecies>();
            foreach (var item in ordered)
            {
                if (choices.Count == limit) return choices;
                if (seen.Add(species(item))) choices.Add(item);
            }
            foreach (var item in ordered)
            {
                if (choices.Count == limit) break;
                if (!choices.Contains(item)) choices.Add(item);
            }
            return choices;
        }

        internal static bool ShowCount(int actual, int displayed) => actual > displayed;

        // Capacity is eight stacks. Each unit contributes 1 / its own Def's stack limit.
        internal static GuAltarFill AltarFill(double occupiedStackEquivalents, int capacity) =>
            occupiedStackEquivalents <= 0 ? GuAltarFill.Empty :
            occupiedStackEquivalents >= capacity / 2d ? GuAltarFill.Heavy : GuAltarFill.Partial;
    }

    internal enum GuAltarFill { Empty, Partial, Heavy }
}
