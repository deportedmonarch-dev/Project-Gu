using System;
using System.Collections.Generic;
using System.Linq;
using ProjectGu.Interface;
using ProjectGu.Springs;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    public readonly record struct AscensionContext(Pawn Pawn, PlanetTile Tile, Map Map = null, IntVec3? Cell = null);

    public enum AscensionQiCondition { Lacking, Sufficient, Abundant }
    public enum AscensionRiskBand { Low, Moderate, Extreme }

    public sealed record AscensionContributor(string Label, float Points, string Reason);
    public sealed record AscensionQi(int Available, AscensionQiCondition Condition, IReadOnlyList<AscensionContributor> Contributors);
    public sealed record AscensionAssessment(AscensionQi Human, AscensionQi Heaven, AscensionQi Earth,
        int ProjectedQuality, GuImmortalGrade? ProjectedGrade, float ProjectedInstability, AscensionRiskBand Risk);

    public static class GuAscension
    {
        public const int MaximumQi = 100;
        // Every pawn receives the midpoint of the 10-point contribution until attainment exists.
        private const float NeutralAttainment = 5f;
        internal static GuAscensionBalanceDef Balance => DefDatabase<GuAscensionBalanceDef>.GetNamed("GU_AscensionBalance");

        public static AscensionAssessment Assess(AscensionContext context)
        {
            var grid = context.Tile.Valid ? Find.World?.grid : null;
            var tile = grid != null && grid.InBounds(context.Tile) ? grid[context.Tile] : null;
            return Assess(context, Balance, tile);
        }

        /// <summary>Environmental qi is currently non-depletable. Amounts here are absorbed pools, not availability.</summary>
        public static void ConsumeEnvironmentalQi(AscensionContext context, float heavenAbsorbed, float earthAbsorbed)
        {
        }

        internal static AscensionAssessment Assess(AscensionContext context, GuAscensionBalanceDef balance, Tile tile)
        {
            Pawn pawn = context.Pawn;
            var aperture = GuApertureActions.FindAperture(pawn);
            var human = AssessHuman(balance, aperture?.Rank ?? 0, aperture == null ? 0 : (int)aperture.CultivationState.Stage,
                aperture?.Aptitude ?? 0, pawn.health?.summaryHealth?.SummaryHealthPercent ?? 0f,
                aperture?.HasExtremePhysique == true, record => pawn.records?.GetValue(record) ?? 0f);
            var (heaven, earth) = AssessSite(context, balance, tile);
            return Project(balance, human, heaven, earth, aperture?.HasExtremePhysique == true);
        }

        internal static AscensionQi AssessHuman(GuAscensionBalanceDef balance, int rank, int stage, int aptitude,
            float health, bool extremePhysique, Func<RimWorld.RecordDef, float> recordValue)
        {
            var contributors = new List<AscensionContributor>
            {
                new("Aperture foundation", Math.Min(balance.foundationCap, rank * balance.foundationPerRank
                    + stage * balance.foundationPerStage), "Advance your cultivation to strengthen the aperture foundation."),
                new("Cultivation aptitude", balance.aptitudeWeight * aptitude / MaximumQi,
                    "The aptitude of your mortal aperture."),
                new("Physical condition", balance.healthWeight * Math.Clamp(health, 0f, 1f),
                    "Recover from injuries and illness before attempting ascension."),
                new("Attainment", NeutralAttainment, "Every cultivator receives the same allowance for now."),
                new("Exceptional physique", extremePhysique ? balance.physiqueBonus : 0f, extremePhysique
                    ? "Your physique increases Human Qi and adds instability." : "Your physique adds no volatility.")
            };
            var lifestyles = balance.lifestyles.Select(group => group.records.Select(weight =>
            {
                float count = recordValue(weight.record);
                return new AscensionContributor($"{group.label} · {weight.record.label}", weight.Points(count),
                    $"Recorded {count:0.#}. Practice this activity for experience. Each record has diminishing returns.");
            }).ToArray());
            foreach (var group in lifestyles.OrderByDescending(group => group.Sum(entry => entry.Points))
                         .Take(balance.lifestyleGroupsCounted))
                contributors.AddRange(group);
            return Score(balance, contributors);
        }

        private static (AscensionQi Heaven, AscensionQi Earth) AssessSite(AscensionContext context,
            GuAscensionBalanceDef balance, Tile tile)
        {
            var biome = tile?.PrimaryBiome;
            bool harsh = biome != null && (biome.isExtremeBiome || biome.isWaterBiome);
            string biomeReason = biome == null ? "Local biome is unknown." : harsh
                ? $"Consider a milder biome than {biome.label}." : $"{biome.LabelCap} supports ascension.";
            var heaven = new List<AscensionContributor>
            {
                new("Biome", BiomePoints(balance.temperateHeaven, balance.extremeHeaven), biomeReason)
            };
            var earth = new List<AscensionContributor>
            {
                new("Biome", BiomePoints(balance.temperateEarth, balance.extremeEarth), biomeReason),
                new("Hilliness", tile?.hilliness switch
                {
                    Hilliness.SmallHills => balance.smallHills,
                    Hilliness.LargeHills => balance.largeHills,
                    Hilliness.Mountainous or Hilliness.Impassable => balance.mountains,
                    _ => balance.defaultHilliness
                }, "Hills and mountains strengthen Earth Qi.")
            };
            Map map = context.Map;
            if (context.Cell is { } cell && map != null && cell.InBounds(map))
            {
                var roof = map.roofGrid.RoofAt(cell);
                var weather = map.weatherManager.curWeather;
                var terrain = map.terrainGrid.TerrainAt(cell);
                heaven.Add(new("Sky exposure", roof == null ? balance.openSky
                    : roof.isThickRoof ? balance.thickRoof : balance.constructedRoof,
                    roof == null ? "This cell is open to the sky." : "Move to an unroofed cell for more Heaven Qi."));
                float penalty = balance.precipitationPenalty * Math.Clamp(Math.Max(weather.rainRate, weather.snowRate), 0f, 1f);
                heaven.Add(new("Weather", balance.clearWeather - penalty, penalty > 0f
                    ? $"{weather.LabelCap}. Wait for clear weather for more Heaven Qi."
                    : $"{weather.LabelCap}."));
                earth.Add(new("Terrain", terrain.IsFloor ? balance.floorTerrain : balance.fertileTerrain
                    * Math.Clamp(terrain.fertility / balance.fertilityForFullTerrain, 0f, 1f),
                    $"{terrain.LabelCap}. Fertile natural ground strengthens Earth Qi."));
                bool spring = HasNearbySpring(map, cell, balance.springRadius);
                earth.Add(new("Spirit spring", spring ? balance.nearbySpring : 0f,
                    spring ? $"A spirit spring is within {balance.springRadius:0.#} cells."
                           : $"Move within {balance.springRadius:0.#} cells of a spirit spring."));
            }
            else
            {
                heaven.Add(new("Sky exposure", balance.tileSky, "Tile estimate. Sky exposure depends on the local cell."));
                heaven.Add(new("Weather", balance.tileWeather, "Tile estimate. Check local weather before ascending."));
                earth.Add(new("Terrain", balance.tileTerrain, "Tile estimate. Look for fertile natural ground."));
                earth.Add(new("Spirit spring", 0f, "Tile estimate. Look for a spirit spring at the site."));
            }
            return (Score(balance, heaven), Score(balance, earth));

            float BiomePoints(float mild, float severe) =>
                biome == null ? mild * balance.unknownBiomeFraction : harsh ? severe : mild;
        }

        private static bool HasNearbySpring(Map map, IntVec3 cell, float radius)
        {
            float boundedRadius = Math.Min(radius, GenRadial.MaxRadialPatternRadius - 1f);
            foreach (var nearby in GenRadial.RadialCellsAround(cell, boundedRadius, useCenter: true))
            {
                if (!nearby.InBounds(map)) continue;
                foreach (var thing in map.thingGrid.ThingsListAtFast(nearby))
                    if (thing is Building_GuSpiritSpring || thing.TryGetComp<CompGuBlessedLandSpring>() != null)
                        return true;
            }
            return false;
        }

        private static AscensionQi Score(GuAscensionBalanceDef balance, List<AscensionContributor> contributors)
        {
            int score = (int)Math.Round(Math.Clamp(contributors.Sum(entry => entry.Points), 0f, MaximumQi),
                MidpointRounding.AwayFromZero);
            var condition = score >= balance.abundantAt ? AscensionQiCondition.Abundant
                : score >= balance.sufficientAt ? AscensionQiCondition.Sufficient : AscensionQiCondition.Lacking;
            return new AscensionQi(score, condition, contributors.AsReadOnly());
        }

        internal static float PhysiqueVolatility(GuAscensionBalanceDef balance, bool exceptionalPhysique) =>
            exceptionalPhysique ? balance.physiqueVolatility : 0f;

        internal static AscensionAssessment Project(GuAscensionBalanceDef balance, AscensionQi human, AscensionQi heaven,
            AscensionQi earth, bool extremePhysique)
        {
            int min = Math.Min(human.Available, Math.Min(heaven.Available, earth.Available));
            int max = Math.Max(human.Available, Math.Max(heaven.Available, earth.Available));
            var grade = GradeForQuality(balance, min);
            // Project full absorption and no Phase 2 disruptions beyond any known physique volatility.
            float instability = Math.Clamp((max - min) * balance.imbalanceWeight
                + PhysiqueVolatility(balance, extremePhysique), 0f, MaximumQi);
            return new AscensionAssessment(human, heaven, earth, min, grade?.grade, instability, RiskBand(balance, instability));
        }

        internal static AscensionGradeBand GradeForQuality(GuAscensionBalanceDef balance, float quality) =>
            quality < 1 ? null : balance.grades.OrderByDescending(band => band.minQuality)
                .FirstOrDefault(band => quality >= band.minQuality);

        internal static AscensionRiskBand RiskBand(GuAscensionBalanceDef balance, float instability) =>
            instability >= balance.extremeAt ? AscensionRiskBand.Extreme
                : instability >= balance.moderateAt ? AscensionRiskBand.Moderate : AscensionRiskBand.Low;
    }
}
