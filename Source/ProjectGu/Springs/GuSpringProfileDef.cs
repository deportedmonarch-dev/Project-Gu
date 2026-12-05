using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Springs
{
    public enum GuSpringOrigin { Legacy, Natural, Authored, Cultivated }

    internal readonly record struct GuSpringEnvironment(BiomeDef Biome, Hilliness Hilliness, float Temperature,
        bool SurfaceWater, ThingDef Bedrock, int WaterCells, int QiSoilCells, int RoofedCells);

    public sealed class GuSpringProfileDef : Def
    {
        public GuSpringOrigin origin;
        public int weight = 1;
        public List<BiomeDef> biomes = new();
        public List<Hilliness> hills = new();
        public List<ThingDef> bedrock = new();
        public float minTemperature = -273f;
        public float maxTemperature = 100f;
        public bool needsSurfaceWater;
        public int minWaterCells;
        public int minQiSoilCells;
        public int minRoofedCells;
        public int initialReserve;
        public int purityPercent;
        public bool authoredComposition;
        public List<GuCavernFloraTarget> flora = new();
        public List<ThingDef> additionalSupport = new();
        public List<GuInitialCohort> initialCohorts = new();

        internal bool Supports(ThingDef plant) => flora.Any(target => target.flora == plant) || additionalSupport.Contains(plant);

        internal bool Allows(GuSpringOrigin requested, GuSpringEnvironment environment) => origin == requested
            && weight > 0 && environment.Biome != null && environment.Bedrock != null
            && (biomes.Count == 0 || biomes.Contains(environment.Biome))
            && (hills.Count == 0 || hills.Contains(environment.Hilliness))
            && (bedrock.Count == 0 || bedrock.Contains(environment.Bedrock))
            && environment.Temperature >= minTemperature && environment.Temperature <= maxTemperature
            && (!needsSurfaceWater || environment.SurfaceWater) && environment.WaterCells >= minWaterCells
            && environment.QiSoilCells >= minQiSoilCells && environment.RoofedCells >= minRoofedCells;

        internal static GuSpringProfileDef Select(IEnumerable<GuSpringProfileDef> profiles, GuSpringOrigin origin,
            GuSpringEnvironment environment, int seed)
        {
            var eligible = profiles.Where(profile => profile.Allows(origin, environment))
                .OrderBy(profile => profile.defName, StringComparer.Ordinal).ToArray();
            int total = eligible.Sum(profile => Math.Clamp(profile.weight, 1, 10000));
            if (total == 0) return null;
            int roll = Rand.RangeSeeded(0, total, seed);
            foreach (var profile in eligible)
            {
                roll -= Math.Clamp(profile.weight, 1, 10000);
                if (roll < 0) return profile;
            }
            return null;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (origin == GuSpringOrigin.Legacy || weight is < 1 or > 10000 || float.IsNaN(minTemperature)
                || float.IsNaN(maxTemperature) || minTemperature > maxTemperature || minWaterCells < 0
                || minQiSoilCells < 0 || minRoofedCells < 0 || initialReserve < 0 || purityPercent is < 0 or > 100)
                yield return "Invalid spring origin, eligibility, or reserve settings.";
            if (authoredComposition && origin == GuSpringOrigin.Natural)
                yield return "Natural springs cannot use the authored cavern composition.";
            if (origin == GuSpringOrigin.Cultivated && initialCohorts.Count > 0)
                yield return "Cultivation cannot create founding Gu without an existing source.";
            if (flora.Any(target => target?.flora?.plant == null || target.targetPatches < 1)
                || flora.Select(target => target?.flora).Distinct().Count() != flora.Count)
                yield return "Spring flora must consist of unique native plants and positive targets.";
            if (initialCohorts.Any(stock => stock?.species == null || stock.mature < 0 || stock.juvenile < 0
                    || (long)stock.mature + stock.juvenile == 0)
                || initialCohorts.Select(stock => stock?.species).Distinct().Count() != initialCohorts.Count)
                yield return "Spring founding cohorts must be unique and have positive stock.";
        }
    }
}
