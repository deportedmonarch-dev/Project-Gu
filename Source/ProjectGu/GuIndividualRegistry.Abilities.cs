using System;
using System.Collections.Generic;
using System.Linq;
using ProjectGu.Combat;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using Verse;

namespace ProjectGu
{
    /// <summary>
    /// Read-only ability authorization. A Gu grants its species abilities only while it is a living, resolved individual
    /// contained in its recognized cultivator's live ability host: the registered mortal aperture or, after ascension, the
    /// immortal's own aperture (ABC-14, <see cref="GuAbilityHost"/>). Every other placement (inventory, ground, wild, another
    /// aperture, unresolved, quarantined or ended) grants nothing. No ability state is stored here.
    /// A withering (long-starved) Gu stays listed so its command can explain itself, but <see cref="IsAbilityGrantedBy"/>,
    /// which every cast, channel start, channel tick and sustained upkeep uses, refuses it (Alpha 5A).
    /// </summary>
    public sealed partial class GuIndividualRegistry
    {
        /// <summary>The caster's single live mortal aperture when the pawn may act as an awakened Gu Master.</summary>
        internal bool TryGetAbilityCaster(Pawn pawn, out GuCultivatorRecord cultivator, out Hediff_Aperture aperture)
        {
            if (pawn is { Spawned: true, Downed: false } && pawn.Map?.Disposed == false)
                return TryGetRegisteredAperture(pawn, out cultivator, out aperture);
            cultivator = null;
            aperture = null;
            return false;
        }

        internal bool TryGetRegisteredAperture(Pawn pawn, out GuCultivatorRecord cultivator, out Hediff_Aperture aperture)
        {
            cultivator = null;
            aperture = null;
            if (!ready || CustodyTransitionInProgress || pawn == null || pawn.Dead) return false;
            var world = Current.Game?.GetComponent<GuWorldComponent>();
            if (world?.FindCultivator(pawn) is not { State: AwakeningState.Awakened } found) return false;
            var matches = pawn.health?.hediffSet?.hediffs
                .OfType<Hediff_Aperture>().Where(hediff => hediff.def == GuWorldComponent.ApertureDef).Take(2).ToArray();
            if (matches is not { Length: 1 } || string.IsNullOrWhiteSpace(matches[0].ApertureId)
                || !found.ApertureIds.Contains(matches[0].ApertureId, StringComparer.OrdinalIgnoreCase)) return false;
            cultivator = found;
            aperture = matches[0];
            return true;
        }

        /// <summary>The caster's live ability host when the pawn may act as an awakened Gu Master or immortal (ABC-14).</summary>
        internal bool TryGetAbilityHost(Pawn pawn, out GuAbilityHost host)
        {
            if (pawn is { Spawned: true, Downed: false } && pawn.Map?.Disposed == false) return TryGetRegisteredHost(pawn, out host);
            host = null;
            return false;
        }

        /// <summary>
        /// The registered mortal aperture, or the immortal aperture of the land this pawn owns. A pawn with any mortal aperture
        /// hediff is never treated as an immortal, so an unregistered mortal aperture grants nothing either way.
        /// </summary>
        internal bool TryGetRegisteredHost(Pawn pawn, out GuAbilityHost host)
        {
            host = null;
            if (TryGetRegisteredAperture(pawn, out var mortal, out var aperture))
            {
                host = GuAbilityHost.Mortal(pawn, mortal, aperture);
                return true;
            }
            if (!ready || CustodyTransitionInProgress || pawn == null || pawn.Dead) return false;
            if (Current.Game?.GetComponent<GuWorldComponent>()?.FindCultivator(pawn) is not { State: AwakeningState.Awakened } found) return false;
            if (pawn.health?.hediffSet?.hediffs.Any(hediff => hediff is Hediff_Aperture && hediff.def == GuWorldComponent.ApertureDef) != false)
                return false;
            if (GuImmortalEnvironments.Instance?.FindOwnedBy(pawn) is not GuImmortalEnvironmentRecord land || ImmortalManager(land) != pawn)
                return false;
            host = GuAbilityHost.Immortal(pawn, found, land);
            return true;
        }

        /// <summary>Whether this record is contained by exactly this host, by the container's own authority.</summary>
        private bool IsHeldBy(GuRecord record, GuAbilityHost host)
        {
            if (record == null || host == null) return false;
            if (!host.IsImmortal) return apertureOf.TryGetValue(record.Id, out var bound) && bound == host.Aperture && IsLiveAperture(host.Aperture, record);
            return record.Placement == GuPlacementKind.Contained && record.ContainerKind == GuContainerKind.ImmortalAperture
                && string.Equals(record.ContainerId, host.Land.Id.Value, StringComparison.Ordinal) && ImmortalApertureHost(record) == host.Caster;
        }

        private IEnumerable<GuRecord> HostOccupants(GuAbilityHost host) =>
            host.IsImmortal ? ImmortalApertureOccupants(host.Land) : ApertureOccupants(host.Aperture);

        /// <summary>Host occupants that currently authorize their species abilities for this exact pawn.</summary>
        internal IEnumerable<GuRecord> AbilityGrantingOccupants(Pawn pawn, out GuAbilityHost host)
        {
            if (!TryGetAbilityHost(pawn, out host)) return Enumerable.Empty<GuRecord>();
            var live = host;
            return HostOccupants(live).Where(record => GrantsAbilities(record, live))
                .OrderBy(record => record.Id, StringComparer.Ordinal).ToArray();
        }

        /// <summary>Revalidates one exact individual for one exact caster. Used before every irreversible commitment.</summary>
        internal bool IsAbilityGrantedBy(string guId, Pawn pawn, out GuRecord record, out GuAbilityHost host)
        {
            record = null;
            host = null;
            if (!TryGetAbilityHost(pawn, out var live) || Resolve(guId) is not { } found
                || !GrantsAbilities(found, live)
                // A withering Gu stays listed (its command shows why) but cannot act: every commitment path checks here.
                || StarvationImpairment(found) != null) return false;
            record = found;
            host = live;
            return true;
        }

        /// <summary>
        /// Why this exact Gu's techniques cannot be used by this pawn right now, or null when they can. Uses the same checks as
        /// <see cref="IsAbilityGrantedBy"/>, so the Techniques page never promises a command the pawn does not have (F4).
        /// </summary>
        internal string AbilityRefusal(GuRecord record, Pawn pawn)
        {
            if (record?.Species?.abilities is not { Count: > 0 }) return "This Gu grants no technique.";
            if (pawn is not { Spawned: true } || pawn.Map?.Disposed != false) return "The cultivator must be present on a map.";
            if (pawn.Downed) return "The cultivator is downed.";
            if (!TryGetRegisteredHost(pawn, out var live))
                return "This aperture is not registered to its cultivator, so its Gu cannot act for them.";
            if (!IsHeldBy(record, live)) return "Store it in the aperture to use its techniques.";
            if (record.RefinementProcess != null) return "Will-enforcement is still in progress.";
            if (!GrantsAbilities(record, live)) return "This Gu does not recognize this cultivator as its master.";
            return StarvationImpairment(record);
        }

        private bool GrantsAbilities(GuRecord record, GuAbilityHost host) =>
            record is { IsActionable: true, RefinementProcess: null } && IsHeldBy(record, host)
            && record.Species?.abilities is { Count: > 0 }
            && !string.IsNullOrEmpty(host.Cultivator?.CultivatorId)
            && string.Equals(record.Refinement?.CultivatorId, host.Cultivator.CultivatorId, StringComparison.OrdinalIgnoreCase);
    }
}
