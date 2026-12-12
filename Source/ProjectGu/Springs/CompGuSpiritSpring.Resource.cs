using System.Collections.Generic;
using System.Linq;
using ProjectGu.Domain;
using ProjectGu.Underground;
using Verse;

namespace ProjectGu.Springs
{
    public sealed partial class CompGuSpiritSpring
    {
        private string resourceId;
        private GuSpringResource resource;
        private GuSpringProfileDef boundProfile;
        private bool validResourceStock;
        private bool allowLegacyFounding;
        private bool inertSpring;

        private bool ManagedSpring => !string.IsNullOrEmpty(resourceId);
        internal GuSpringResource Resource => resource;
        internal bool HasLiveHabitatClaim => ManagedSpring && UniqueHabitat;
        private GuSpringProfileDef Profile => boundProfile;
        private static GuPocketProbeComponent Underground => Current.Game?.GetComponent<GuPocketProbeComponent>();
        private bool BoundResource => resource != null && resource.Id == resourceId && resource.Anchor == parent && validResourceStock
            && (string.IsNullOrEmpty(resource.ProfileName) || Profile != null);
        private bool ResourceActive => !inertSpring && (!ManagedSpring || BoundResource && Underground?.IsUniqueSpring(resource) == true);
        private List<GuPopulationRecord> Cohorts => ManagedSpring ? resource?.Cohorts : populations;
        private bool PopulationAvailable => !inertSpring && (ManagedSpring ? BoundResource : populationsReady);
        private ref int ActiveReserve => ref (resource == null ? ref reserve : ref resource.Reserve);
        internal ref int ProductionDeadline => ref (resource == null ? ref nextProductionTick : ref resource.NextProductionTick);
        internal ref int ProductionLifetime => ref (resource == null ? ref lifetimeProduced : ref resource.LifetimeProduced);
        internal ref int ManifestationDeadline => ref (resource == null ? ref nextManifestationTick : ref resource.NextManifestationTick);
        private ref int FloraDeadline => ref (resource == null ? ref nextFloraGrowthTick : ref resource.NextFloraTick);
        private IntVec3 ActiveApproach => resource?.Approach ?? cavernApproach;

        internal void AuthorizeLegacyFounding() => allowLegacyFounding = true;

        internal void BindNewResource(GuSpringResource claim)
        {
            resource = claim;
            resourceId = claim.Id;
            claim.Anchor = parent;
            inertSpring = false;
            boundProfile = claim.Profile;
            validResourceStock = claim.Reserve >= 0 && claim.LifetimeProduced >= 0 && claim.Cohorts != null
                && !GuPopulationLedger.HasDuplicateSpecies(claim.Cohorts)
                && claim.Cohorts.All(cohort => cohort != null && cohort.MatureCount >= 0 && cohort.JuvenileCount >= 0 && cohort.Revision >= 0);
        }

        private bool BindSavedSpring(bool respawningAfterLoad)
        {
            if (resource?.Anchor == parent) return true;
            if (respawningAfterLoad && !ManagedSpring) return false;
            if (Underground?.BindSpring(parent, resourceId) is not { } claim) return ManagedSpring;
            BindNewResource(claim);
            return true;
        }

        private bool UniqueHabitat => ResourceActive && parent?.Spawned == true && !string.IsNullOrEmpty(HabitatId)
            && (!ManagedSpring || GuPocketProbeComponent.IsLive(parent.Map))
            && parent.Map.GetComponent<GuEcologyMapComponent>()?.ContainsSpring(this) == true
            && !Find.Maps.Any(map => map.GetComponent<GuEcologyMapComponent>()?.HasOtherSpringWithId(this) == true);

        internal bool AcceptsSupport(ThingDef flora) => !inertSpring && (!ManagedSpring || BoundResource
            && Profile is { } profile && (flora == null || profile.Supports(flora)));
    }
}
