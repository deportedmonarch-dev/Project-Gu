using System;
using ProjectGu.Underground;
using RimWorld;
using Verse;
using Verse.Noise;

namespace ProjectGu.Immortal
{
    public sealed class GenStep_GuImmortalLand : GenStep
    {
        [ThreadStatic] private static Generation current;

        private sealed class Generation(GuUndergroundLevelParent parent, int seed)
        {
            internal GuUndergroundLevelParent Parent { get; } = parent;
            internal int Seed { get; } = seed;
            internal bool Complete { get; set; }
        }

        public override int SeedPart => 210584193;

        internal static Map GenerateLand(GuUndergroundLevelParent parent, int seed, int size)
        {
            if (current != null || parent.HasMap)
                throw new InvalidOperationException("A blessed land can only be generated into a vacant parent.");

            var previousMap = Find.CurrentMap;
            current = new Generation(parent, seed);
            try
            {
                var map = MapGenerator.GenerateMap(new IntVec3(size, 1, size), parent, parent.MapGeneratorDef);
                // Waylith logs GenStep failures and can return an incomplete map.
                if (!current.Complete || map == null || parent.Map != map)
                    throw new InvalidOperationException("The blessed land's terrain did not finish generating.");
                return map;
            }
            finally
            {
                current = null;
                if (previousMap != null) Current.Game.CurrentMap = previousMap;
            }
        }

        public override void Generate(Map map, GenStepParams parms)
        {
            var generation = current;
            if (generation == null || generation.Parent != map.Parent)
                throw new InvalidOperationException("Blessed land generation requires its saved seed and parent.");

            using var ground = new Perlin(0.055, 2, 0.5, 3, generation.Seed, QualityMode.Medium);
            foreach (var cell in map.AllCells)
            {
                float fertility = ground.GetValue(cell);
                var terrain = fertility < -0.35f ? TerrainDefOf.Gravel
                    : fertility > 0.35f ? TerrainDefOf.SoilRich : TerrainDefOf.Soil;
                map.terrainGrid.SetTerrain(cell, terrain);
            }
            generation.Complete = true;
        }
    }
}
