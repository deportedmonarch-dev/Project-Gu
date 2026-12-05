using System.Linq;
using LudeonTK;
using ProjectGu.Springs;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Underground
{
    public sealed partial class GuPocketProbeComponent
    {
        [DebugAction("Project GU", "Establish cultivated spring", actionType = DebugActionType.ToolMap,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void EstablishCultivatedSpring()
        {
            var component = Current.Game?.GetComponent<GuPocketProbeComponent>();
            if (component?.TryCultivateSpring(Find.CurrentMap, UI.MouseCell()) == null)
                Messages.Message("Choose clear, roofed ground on a spring level beside an unclaimed flowering, sown moon orchid.",
                    MessageTypeDefOf.RejectInput, false);
        }

        internal CompGuSpiritSpring TryCultivateSpring(Map map, IntVec3 cell)
        {
            if (map?.Parent is not GuUndergroundLevelParent parent || !HasPlayerEncounterRoute(map)
                || !TryGetIndependentArrival(map, out var approach)
                || !cell.InBounds(map) || cell.Fogged(map) || !cell.Roofed(map)) return null;
            var sites = independentSites.Where(site => site?.Kind == GuPocketSiteDef.SpiritSpring
                && site.Level(parent.LevelId)?.LiveMap == map).Take(2).ToArray();
            if (sites.Length != 1) return null;
            var site = sites[0];
            var level = site.Level(parent.LevelId);
            if (level.Springs.Count >= 8 || level.Springs.Any(spring => spring?.Cell == cell)) return null;

            var springDef = DefDatabase<ThingDef>.GetNamedSilentFail("GU_SpiritSpring");
            if (springDef == null || !GenAdj.OccupiedRect(cell, Rot4.North, springDef.size).Cells.All(part =>
                    part.InBounds(map) && !part.Fogged(map) && part.Standable(map) && !part.GetTerrain(map).IsWater
                    && part.GetThingList(map).Count == 0)
                || !map.reachability.CanReach(approach, cell, PathEndMode.OnCell, TraverseMode.PassDoors)) return null;

            var tile = Find.WorldGrid[site.Geography];
            var ecology = map.GetComponent<GuEcologyMapComponent>();
            var orchidDef = DefDatabase<ThingDef>.GetNamedSilentFail("GU_MoonOrchid");
            if (orchidDef == null) return null;
            var soil = orchidDef.GetCompProperties<CompProperties_GuSpiritFlora>()?.growthSoils;
            if (soil == null) return null;
            var supporter = map.listerThings.ThingsOfDef(orchidDef).OfType<Plant>()
                .Where(plant => plant.Spawned && plant.sown && plant.HarvestableNow && plant.DeliberatelyCultivated()
                    && plant.Position.InHorDistOf(cell, 5f) && !plant.Position.Fogged(map) && plant.Position.Roofed(map)
                    && soil.Contains(plant.Position.GetTerrain(map))
                    && ecology.HabitatOwnerAt(plant.Position, orchidDef) == null
                    && !level.Springs.Any(spring => spring?.FoundingEvidence == plant.GetUniqueLoadID()))
                .OrderBy(plant => plant.thingIDNumber).FirstOrDefault();
            if (supporter == null) return null;

            var environment = new GuSpringEnvironment(tile.PrimaryBiome, tile.hilliness,
                (tile.MinTemperature + tile.MaxTemperature) / 2f, site.FoundingSurfaceWater,
                Find.World.NaturalRockTypesIn(site.Geography).FirstOrDefault(), 0, 1, 1);
            string evidence = supporter.GetUniqueLoadID();
            var profile = GuSpringProfileDef.Select(DefDatabase<GuSpringProfileDef>.AllDefs, GuSpringOrigin.Cultivated,
                environment, GenText.StableStringHash(evidence));
            if (profile == null || !profile.Supports(orchidDef)) return null;

            var claim = new GuSpringResource
            {
                Id = $"gu-spring/{site.SiteId}/{level.LevelId}/cultivation/{evidence}",
                ProfileName = profile.defName,
                FoundingEvidence = evidence,
                Cell = cell,
                Approach = approach,
                Reserve = profile.initialReserve
            };
            Thing core = ThingMaker.MakeThing(springDef);
            var comp = core.TryGetComp<CompGuSpiritSpring>();
            comp.BindNewResource(claim);
            if (GenSpawn.Spawn(core, cell, map, Rot4.North) != core || core.Map != map || core.Position != cell)
                return null;
            level.Springs.Add(claim);
            return comp;
        }
    }
}
