using System;
using System.Collections.Generic;
using System.Linq;
using ProjectGu.Contracts;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using Verse;

namespace ProjectGu
{
    /// <summary>
    /// Lawful custody between an immortal's own aperture (I1B-14, <see cref="GuContainerKind.ImmortalAperture"/>) and the
    /// immortal's inventory (ABC-4). Mirrors the mortal store and withdraw transactions: one identity, one authoritative
    /// placement, a revision check and a staged native move that is undone when the commit does not happen.
    /// Interim capacity: the mortal aperture capacity, until an immortal capacity rule is approved.
    /// </summary>
    public sealed partial class GuIndividualRegistry
    {
        internal static int ImmortalApertureCapacity => MortalApertureCapacity;

        /// <summary>The living immortal who owns this land and may manage its aperture, or null.</summary>
        internal static Pawn ImmortalManager(GuImmortalEnvironmentRecord land) =>
            land?.Owner is { Dead: false, Destroyed: false } owner && land.OwnerId == owner.GetUniqueLoadID() ? owner : null;

        internal IEnumerable<GuRecord> ImmortalApertureOccupants(GuImmortalEnvironmentRecord land)
        {
            if (!ready || CustodyTransitionInProgress || land == null) return Enumerable.Empty<GuRecord>();
            string id = land.Id.Value;
            return byId.Values.Where(record => record.IsActionable && record.Placement == GuPlacementKind.Contained
                    && record.ContainerKind == GuContainerKind.ImmortalAperture
                    && string.Equals(record.ContainerId, id, StringComparison.Ordinal) && ImmortalApertureHost(record) == land.Owner)
                .OrderBy(record => record.Id, StringComparer.Ordinal).ToArray();
        }

        internal int ImmortalClaimCount(GuImmortalEnvironmentRecord land) => ImmortalApertureOccupants(land).Count();

        internal bool TryStoreImmortal(Thing_GuDormantProjection thing, int expectedRevision, Pawn host, GuImmortalEnvironmentRecord land,
            out string reason)
        {
            reason = "The Gu is not an authorized captured Gu, or the request is stale.";
            if (!CanUseCustody || Resolve(thing) is not { } record || record.Condition != GuCondition.Dormant
                || record.RefinementProcess != null || record.CustodyRevision != expectedRevision || expectedRevision == int.MaxValue)
                return false;
            reason = "Only the living owner of this immortal aperture can store Gu in it.";
            if (ImmortalManager(land) != host || !host.IsColonistPlayerControlled || InventoryOf(host) is not { } inventory
                || !IsMapOwned(host) || !IsInInventory(thing, inventory)) return false;
            reason = "This Gu has not been refined by this cultivator and will not enter their aperture.";
            if (!IsRecognizedByCultivator(record, host)) return false;
            reason = "This aperture has no free capacity.";
            if (ImmortalClaimCount(land) >= ImmortalApertureCapacity) return false;
            reason = "The Gu access policy does not allow aperture storage.";
            if (!AllowsAccess(GuAccessOperation.ApertureStore, host, record)) return false;

            Map map = host.Map;
            IntVec3 position = host.Position;
            bool committed = false;
            CustodyTransitionInProgress = true;
            try
            {
                reason = "Aperture storage could not stage the original Gu.";
                try
                {
                    if (!inventory.Remove(thing) || !IsDetached(thing) || inventory.Any(item => item == thing)
                        || !MatchesManifestation(record, thing) || InventoryOf(host) != inventory || !IsMapOwned(host)
                        || host.Map != map || ImmortalManager(land) != host || !IsRecognizedByCultivator(record, host)) return false;
                }
                catch (Exception exception)
                {
                    Log.Warning($"[Project GU] A native callback interrupted immortal aperture storage. {exception}");
                    return false;
                }

                UnbindAll(record);
                record.CommitContainment(GuContainerKind.ImmortalAperture, land.Id.Value, land.OwnerId);
                committed = true;
                if (!DestroyApertureTransferThing(thing))
                {
                    MarkRogue(thing.GuTag(), "Immortal aperture storage committed but the former Thing could not be retired.");
                    reason = "Aperture custody committed. The former Thing could not be retired and is recorded as a rogue projection.";
                }
                else reason = null;
                return true;
            }
            finally
            {
                try
                {
                    if (!committed) RestorePhysicalMove(record, thing, host, inventory, map, position, false);
                }
                finally { CustodyTransitionInProgress = false; }
            }
        }

        internal bool TryWithdrawImmortal(string id, int expectedRevision, Pawn host, GuImmortalEnvironmentRecord land,
            out Thing_GuDormantProjection withdrawn, out string reason)
        {
            withdrawn = null;
            reason = "The Gu's aperture containment or revision is unavailable.";
            if (!CanUseCustody || Resolve(id) is not { } record || record.Placement != GuPlacementKind.Contained
                || record.ContainerKind != GuContainerKind.ImmortalAperture || land == null
                || !string.Equals(record.ContainerId, land.Id.Value, StringComparison.Ordinal)
                || record.CustodyRevision != expectedRevision || expectedRevision == int.MaxValue
                || ImmortalManager(land) != host || ImmortalApertureHost(record) != host)
                return false;
            reason = "This Gu does not recognize this cultivator as its refiner.";
            if (!IsRecognizedByCultivator(record, host)) return false;
            reason = "The aperture owner must be a free colonist with a native inventory on a loaded map.";
            if (!host.IsColonistPlayerControlled || InventoryOf(host) is not { } inventory || !IsMapOwned(host)) return false;
            var def = record.Species?.dormantProjectionDef;
            reason = "This species has no physical item form for inventory.";
            if (!Thing_GuDormantProjection.IsConfigured(def) || record.Condition != GuCondition.Dormant) return false;

            Map map = host.Map;
            Thing_GuDormantProjection staged = null;
            bool committed = false;
            CustodyTransitionInProgress = true;
            try
            {
                try
                {
                    staged = (Thing_GuDormantProjection)ThingMaker.MakeThing(def);
                    staged.InitializeBinding(record);
                    reason = "The owner's inventory has no room for the Gu.";
                    if (InventoryOf(host) != inventory || !CanPack(host, inventory, staged)) return false;
                    reason = "Native withdrawal did not establish the expected inventory placement.";
                    if (!inventory.TryAdd(staged, false) || !IsInInventory(staged, inventory) || InventoryOf(host) != inventory
                        || !IsMapOwned(host) || host.Map != map || staged.Destroyed || staged.def != def || staged.stackCount != 1
                        || staged.GuId != record.Id || staged.GuRevision != expectedRevision
                        || record.ContainerKind != GuContainerKind.ImmortalAperture) return false;
                }
                catch (Exception exception)
                {
                    reason = "A native callback interrupted immortal aperture withdrawal.";
                    Log.Warning($"[Project GU] {reason} {exception}");
                    return false;
                }

                record.CommitManifestation(GuManifestationKind.Thing, staged.GetUniqueLoadID());
                staged.InitializeBinding(record);
                BindProjection(record, staged);
                committed = true;
                withdrawn = staged;
                reason = null;
                return true;
            }
            finally
            {
                try
                {
                    if (!committed && staged != null && !DestroyApertureTransferThing(staged))
                        MarkRogue(staged.GuTag(), "A failed immortal withdrawal could not retire its provisional Thing.");
                }
                finally { CustodyTransitionInProgress = false; }
            }
        }
    }
}
