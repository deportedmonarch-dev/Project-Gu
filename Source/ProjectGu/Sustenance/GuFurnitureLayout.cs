using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectGu.Sustenance
{
    /// <summary>The measured basin of a storage bowl texture, in map cells relative to the bowl's graphic centre.</summary>
    public sealed class GuBowlBasin : DefModExtension
    {
        public Vector2 centerOffset;
        public Vector2 radii;
        /// <summary>Target size of a stored Gu's visible figure (its larger dimension), in cells.</summary>
        public float visibleSize;
        /// <summary>Smallest visible figure the layout may shrink to while fitting the basin.</summary>
        public float minVisibleSize;
        /// <summary>Most individual figures drawn for the whole bowl. Further Gu share a drawn figure.</summary>
        public int maxDisplayed;
    }

    /// <summary>
    /// The visible (non-transparent) part of a captured Gu texture as UV bounds, with v pointing north.
    /// Measured from the accepted art. Without it the whole canvas counts as visible.
    /// </summary>
    public sealed class GuItemVisibleBounds : DefModExtension
    {
        public Vector2 min = Vector2.zero;
        public Vector2 max = Vector2.one;
    }

    internal static class GuFurnitureLayout
    {
        // Normalised positions in a unit disc. The disc is scaled to the basin less half a figure, so the
        // figures spread over the whole basin. Slight overlap between neighbours reads as a natural pile.
        private static readonly Vector2[][] Patterns =
        {
            new Vector2[0],
            new[] { new Vector2(0, 0) },
            new[] { new Vector2(-0.6f, 0.1f), new Vector2(0.6f, -0.1f) },
            new[] { new Vector2(-0.62f, 0.35f), new Vector2(0.62f, 0.35f), new Vector2(0, -0.6f) },
            new[] { new Vector2(-0.6f, 0.5f), new Vector2(0.6f, 0.5f), new Vector2(-0.6f, -0.5f), new Vector2(0.6f, -0.5f) },
            new[] { new Vector2(-0.72f, 0.45f), new Vector2(0.72f, 0.45f), new Vector2(0, 0.05f), new Vector2(-0.62f, -0.55f), new Vector2(0.62f, -0.55f) },
            new[] { new Vector2(-0.78f, 0.3f), new Vector2(0, 0.72f), new Vector2(0.78f, 0.3f), new Vector2(-0.5f, -0.62f), new Vector2(0.5f, -0.62f), new Vector2(0, -0.05f) },
        };

        internal static int MaxPattern => Patterns.Length - 1;

        /// <summary>
        /// Centre and half extents of one visible figure, relative to the bowl's graphic centre. The figure keeps
        /// its species' proportions and shrinks only as far as needed to keep its outline inside the basin.
        /// </summary>
        internal static (Vector2 Center, Vector2 Half) BowlFigure(GuBowlBasin basin, int count, int index, Vector2 visibleAspect)
        {
            count = Math.Clamp(count, 1, MaxPattern);
            var point = Patterns[count][index];
            float nominal = basin.visibleSize;
            var center = basin.centerOffset + new Vector2(point.x * Math.Max(0, basin.radii.x - nominal / 2),
                point.y * Math.Max(0, basin.radii.y - nominal / 2));
            var unit = visibleAspect / Math.Max(visibleAspect.x, visibleAspect.y);
            float size = nominal;
            while (size > basin.minVisibleSize && !OutlineInside(basin, center, unit * (size / 2))) size -= 0.005f;
            return (center, unit * (Math.Max(size, basin.minVisibleSize) / 2));
        }

        /// <summary>The four outline extremes of a figure (left, right, top and bottom) lie inside the basin ellipse.</summary>
        internal static bool OutlineInside(GuBowlBasin basin, Vector2 center, Vector2 half) =>
            InEllipse(basin, center + new Vector2(half.x, 0)) && InEllipse(basin, center - new Vector2(half.x, 0))
            && InEllipse(basin, center + new Vector2(0, half.y)) && InEllipse(basin, center - new Vector2(0, half.y));

        private static bool InEllipse(GuBowlBasin basin, Vector2 point)
        {
            float u = (point.x - basin.centerOffset.x) / basin.radii.x;
            float v = (point.y - basin.centerOffset.y) / basin.radii.y;
            return u * u + v * v <= 1.0001f;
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
