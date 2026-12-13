using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Sustenance
{
    public sealed partial class Building_GuFeedingPillar
    {
        private static readonly Vector2[] HeavyOffsets =
        {
            new(-0.106f, 0.032f), new(0.106f, 0.032f), new(0, 0.045f),
            new(-0.053f, -0.041f), new(0.053f, -0.041f)
        };

        private Thing[] displayedFeed;
        private GuAltarFill fill;

        internal GuAltarFill DisplayFill
        {
            get { RefreshFeedDisplay(); return fill; }
        }

        internal void InvalidateFeedDisplay()
        {
            displayedFeed = null;
            if (Spawned) Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
        }

        private void RefreshFeedDisplay()
        {
            if (displayedFeed != null) return;
            fill = GuFurnitureLayout.AltarFill(feed.Sum(item => item.stackCount / (double)item.def.stackLimit),
                FeedContainer.StackCapacity);
            displayedFeed = feed.OrderBy(item => item.def.defName, StringComparer.Ordinal)
                .ThenBy(item => item.thingIDNumber).DistinctBy(item => item.def).Take(3).ToArray();
        }

        public override void Print(SectionLayer layer)
        {
            base.Print(layer);
            RefreshFeedDisplay();
            if (displayedFeed.Length == 0) return;

            // The ellipse in FeedingAltar.png is centred roughly 0.086 cells north of the graphic centre.
            var center = DrawPos + new Vector3(0, 0, 0.086f);
            center.y = AltitudeLayer.Item.AltitudeFor();
            bool heavy = fill == GuAltarFill.Heavy;
            int count = heavy ? HeavyOffsets.Length : displayedFeed.Length;
            for (int i = 0; i < count; i++)
            {
                var offset = heavy ? HeavyOffsets[i] : new Vector2((i - (count - 1) * 0.5f) * 0.104f, 0);
                GuFurnitureSpritePrinter.Print(layer, displayedFeed[i % displayedFeed.Length],
                    center + new Vector3(offset.x, i * 0.001f, offset.y), heavy ? 0.134f : 0.102f);
            }
        }
    }
}
