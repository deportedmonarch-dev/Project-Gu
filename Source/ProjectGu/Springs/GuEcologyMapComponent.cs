using System.Collections.Generic;
using System.Linq;
using ProjectGu.Domain;
using Verse;

namespace ProjectGu.Springs
{
    /// <summary>Map-local, transient subscriber list. Never serialized; comps re-register on spawn/load.</summary>
    public sealed class GuEcologyMapComponent : MapComponent, IGuPopulationSourceDirectory
    {
        private readonly HashSet<CompGuSpiritSpring> springs = new HashSet<CompGuSpiritSpring>();
        public GuEcologyMapComponent(Map map) : base(map)
        {
            map.events.TerrainChanged += cell =>
            {
                foreach (var spring in springs) spring.NotifyHabitatTerrainChanged(cell);
            };
            map.events.BuildingSpawned += NotifyObstructionChanged;
            map.events.BuildingDespawned += NotifyObstructionChanged;
        }

        private void NotifyObstructionChanged(Building building)
        {
            if (building.def.passability != Traversability.Impassable) return;
            foreach (var cell in building.OccupiedRect().Cells) NotifyFloraChanged(cell);
        }

        /// <summary>Alpha 5B: draws each registered spring's ambient spirits (current map only; see GuSpringAmbience).</summary>
        public override void MapComponentDraw()
        {
            ProjectGu.Presentation.GuSpringAmbience.BeginFrame();
            foreach (var spring in springs)
            {
                spring.DrawPoolSurface();
                spring.DrawManagedBrood();
                ProjectGu.Presentation.GuSpringAmbience.Draw(spring);
            }
        }

        /// <summary>Alpha 6: the registry resolves a spring source through the component that registers the spring (RFC-0007).</summary>
        void IGuPopulationSourceDirectory.CollectSources(string ownerKind, string sourceId, List<IGuPopulationSource> into) =>
            GuIndividualRegistry.CollectSpringSources(springs, ownerKind, sourceId, into);

        internal bool ContainsSpring(CompGuSpiritSpring spring) => springs.Contains(spring);

        internal CompGuSpiritSpring[] SpringsInRange(IntVec3 cell, float radius) => springs
            .Where(spring => spring.parent.Spawned && spring.parent.Position.DistanceToSquared(cell) <= radius * radius)
            .OrderBy(spring => spring.parent.Position.DistanceToSquared(cell)).ThenBy(spring => spring.parent.thingIDNumber).ToArray();

        internal bool HasOtherSpringWithId(CompGuSpiritSpring spring) => springs.Any(other =>
            other != spring && other.parent.Spawned && other.parent.Map == map && other.HabitatId == spring.HabitatId);

        public void Register(CompGuSpiritSpring spring)
        {
            if (spring == null || !springs.Add(spring)) return;
            // Never merge cohorts by ID: spring ThingComps remain authoritative.
            foreach (CompGuSpiritSpring other in springs)
            {
                if (other == null || ReferenceEquals(other, spring)) continue;
                if (!string.IsNullOrEmpty(spring.HabitatId) &&
                    spring.HabitatId == other.HabitatId)
                    Log.ErrorOnce("[Project GU] Duplicate spring habitat ID detected: " + spring.HabitatId,
                        spring.HabitatId.GetHashCode());
                other.NotifySpringChanged(spring);
            }
        }
        public void Unregister(CompGuSpiritSpring spring)
        {
            if (!springs.Remove(spring)) return;
            NotifyHabitatRangeChanged(spring);
        }

        internal void NotifyHabitatRangeChanged(CompGuSpiritSpring spring)
        {
            foreach (CompGuSpiritSpring other in springs)
                if (other != spring) other.NotifySpringChanged(spring);
        }

        internal CompGuSpiritSpring HabitatOwnerAt(IntVec3 cell, ThingDef flora = null)
        {
            CompGuSpiritSpring owner = null;
            int distance = int.MaxValue;
            foreach (CompGuSpiritSpring spring in springs)
            {
                if (!spring.parent.Spawned || spring.parent.Map != map || !spring.HabitatContains(cell) || !spring.AcceptsSupport(flora))
                    continue;
                int candidate = (spring.parent.Position - cell).LengthHorizontalSquared;
                if (owner == null || candidate < distance
                    || (candidate == distance && EarlierTie(spring, owner)))
                {
                    owner = spring;
                    distance = candidate;
                }
            }
            return owner;
        }

        private static bool EarlierTie(CompGuSpiritSpring candidate, CompGuSpiritSpring owner)
        {
            if (candidate.Resource == null || owner.Resource == null)
                return candidate.Resource == null && (owner.Resource != null || candidate.parent.thingIDNumber < owner.parent.thingIDNumber);
            return string.CompareOrdinal(candidate.HabitatId, owner.HabitatId) < 0;
        }

        public void NotifyFloraChanged(IntVec3 cell)
        {
            // Batch invalidation until a nearby spring needs its support or ticks.
            foreach (var spring in springs)
                spring.NotifyNearbyFloraChanged(cell);
        }
    }
}
