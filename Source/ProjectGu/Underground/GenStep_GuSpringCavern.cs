using System;
using System.Linq;
using ProjectGu.Domain;
using ProjectGu.Springs;
using Verse;

namespace ProjectGu.Underground
{
    public sealed class GenStep_GuSpringCavern : GenStep
    {
        public TerrainDef qiSoil;
        public TerrainDef shallowWater;
        public ThingDef rock;
        public ThingDef spring;
        public ThingDef exit;

        public override int SeedPart => 840763;

        public override void Generate(Map map, GenStepParams parms)
        {
            var site = GuPocketProbeComponent.SpringGenerationSite(map);
            bool legacy = site?.SpringOrigin == GuSpringOrigin.Legacy || GuPocketProbeComponent.IsGeneratingLegacyPocketSpring(map);
            if (site == null && !legacy)
                throw new InvalidOperationException("A spring cavern requires an authorized underground site generation.");
            bool natural = site?.SpringOrigin == GuSpringOrigin.Natural;
            ThingDef bedrock = natural ? Find.World.NaturalRockTypesIn(site.Geography)
                .Where(candidate => candidate?.building?.naturalTerrain?.passability != Traversability.Impassable
                    && candidate?.building?.naturalTerrain != null)
                .OrderBy(candidate => candidate.defName, StringComparer.Ordinal).FirstOrDefault() ?? rock : rock;
            TerrainDef stone = bedrock?.building?.naturalTerrain;
            var springProps = spring?.GetCompProperties<CompProperties_GuSpiritSpring>();
            if (springProps == null || exit == null
                || new[] { qiSoil, shallowWater, stone }
                    .Any(terrain => terrain == null || terrain.passability == Traversability.Impassable))
                throw new InvalidOperationException("The spirit spring cavern requires walkable terrain and all fixture Defs.");

            // Keep the chosen footprint for a later authorized materialization of the same level.
            int layoutSeed = Rand.Int;
            var level = legacy ? null : site.Level(((GuUndergroundLevelParent)map.Parent).LevelId);
            if (level != null)
            {
                if (!level.HasSpringLayoutSeed)
                {
                    level.SpringLayoutSeed = layoutSeed;
                    level.HasSpringLayoutSeed = true;
                }
                layoutSeed = level.SpringLayoutSeed;
            }
            var layout = new GuSpringCavernLayout(map.Size, spring.size, layoutSeed);
            bool fullBasin = !natural || site.FoundingSurfaceWater;
            int waterCells = 0, qiCells = 0, roofedCells = 0;
            foreach (IntVec3 cell in map.AllCells)
            {
                GuCavernGround ground = layout.GroundAt(cell);
                TerrainDef groundDef = ground switch
                {
                    GuCavernGround.Wall or GuCavernGround.Stone => stone,
                    GuCavernGround.ShallowWater when fullBasin => shallowWater,
                    GuCavernGround.QiSoil when fullBasin => qiSoil,
                    _ => stone
                };
                map.terrainGrid.SetTerrain(cell, groundDef);
                if (ground == GuCavernGround.Wall)
                    GuPocketProbeComponent.SpawnFixture(bedrock, cell, map);
                else if (layout.Spring.DistanceToSquared(cell) <= 100)
                {
                    if (groundDef == shallowWater) waterCells++;
                    if (groundDef == qiSoil) qiCells++;
                    if (cell.Roofed(map) || map.generatorDef.roofDef != null) roofedCells++;
                }
            }

            if (level?.Springs.Count > 0)
            {
                foreach (var claim in level.Springs)
                {
                    if (claim == null || !GenAdj.OccupiedRect(claim.Cell, Rot4.North, spring.size).Cells.All(part =>
                            part.InBounds(map) && part.Standable(map) && part.GetThingList(map).Count == 0))
                        throw new InvalidOperationException("An established spring cannot bind to its saved footprint.");
                    Thing replacement = ThingMaker.MakeThing(spring);
                    replacement.TryGetComp<CompGuSpiritSpring>().BindNewResource(claim);
                    GuPocketProbeComponent.SpawnFixture(replacement, claim.Cell, map);
                }
                GuPocketProbeComponent.SpawnFixture(exit, layout.Arrival, map);
                return;
            }

            Thing core = ThingMaker.MakeThing(spring);
            var springComp = core.TryGetComp<CompGuSpiritSpring>();
            if (legacy) springComp.AuthorizeLegacyFounding();
            else
            {
                var tile = Find.WorldGrid[site.Geography];
                var environment = new GuSpringEnvironment(tile.PrimaryBiome, tile.hilliness,
                    (tile.MinTemperature + tile.MaxTemperature) / 2f, site.FoundingSurfaceWater,
                    bedrock, waterCells, qiCells, roofedCells);
                string evidence = $"{site.SiteId}/{((GuUndergroundLevelParent)map.Parent).LevelId}/primary";
                int seed = GenText.StableStringHash($"{Find.World.info.seedString}/{site.Geography}/{site.Endpoints[0].Cell}");
                var profile = GuSpringProfileDef.Select(DefDatabase<GuSpringProfileDef>.AllDefs, site.SpringOrigin, environment, seed);
                var resource = new GuSpringResource
                {
                    Id = "gu-spring/" + evidence,
                    FoundingEvidence = evidence,
                    Cell = layout.Spring,
                    Approach = layout.Arrival,
                    ProfileName = profile?.defName,
                    Reserve = profile?.initialReserve ?? 0
                };
                foreach (var cohort in profile?.initialCohorts ?? Enumerable.Empty<GuInitialCohort>())
                    GuPopulationLedger.TryAddCohort(resource.Cohorts, new GuPopulationRecord(cohort.species.defName,
                        cohort.mature, cohort.juvenile, -1));
                springComp.BindNewResource(resource);
                GuPocketProbeComponent.StageSpring(resource);
            }
            GuPocketProbeComponent.SpawnFixture(core, layout.Spring, map);
            springComp.InitializeCavernFlora(Rand.Int, layout.Arrival);
            // Keep the exit last so a swallowed GenStep failure cannot commit an incomplete level.
            GuPocketProbeComponent.SpawnFixture(exit, layout.Arrival, map);
        }
    }
}
