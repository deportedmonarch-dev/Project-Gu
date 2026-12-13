using System;
using System.Collections.Generic;
using System.Linq;
using ProjectGu.Domain;
using ProjectGu.Springs;
using ProjectGu.Sustenance;
using Verse;

namespace ProjectGu
{
    internal readonly record struct GuHabitatTransferReceipt(string GuId, string SpringId, GuLifecycleEventKind Direction,
        int RevisionBefore, int RevisionAfter, string ProjectionId, int Tick);

    public sealed partial class GuIndividualRegistry
    {
        internal IEnumerable<GuRecord> HabitatMembers(string springId) => records.Where(record =>
            record is { IsLiving: true, IsQuarantined: false, Placement: GuPlacementKind.Contained,
                ContainerKind: GuContainerKind.Habitat } && springId != null && record.ContainerId == springId);

        private static CompGuSpiritSpring HabitatOf(GuRecord record)
        {
            if (record.LastKnown is not { } location) return null;
            var map = Find.Maps.FirstOrDefault(candidate => !candidate.Disposed && candidate.GetUniqueLoadID() == record.AnchorHint);
            if (map == null || !location.Cell.InBounds(map)) return null;
            foreach (var thing in location.Cell.GetThingList(map))
                if (thing.TryGetComp<CompGuSpiritSpring>() is { HasLiveHabitatClaim: true } spring
                    && spring.HabitatId == record.ContainerId) return spring;
            return null;
        }

        internal bool TryDepositHabitat(CompGuSpiritSpring spring, Thing_GuDormantProjection thing, int expectedRevision,
            out GuHabitatTransferReceipt receipt, out string reason, bool development = true)
        {
            receipt = default;
            reason = "Choose a live managed spring and an authorized captured Gu on the same map.";
            if (!(development ? CanUseDevelopmentCustody : CanUseCustody) || spring is not { HasLiveHabitatClaim: true } || !IsMapOwned(thing)
                || thing.Map != spring.parent.Map || Resolve(thing) is not { } record || record.RefinementProcess != null
                || record.CustodyRevision != expectedRevision || expectedRevision == int.MaxValue) return false;
            if (!development && !spring.CanRetainManaged(record)) return false;

            var map = thing.Map;
            var origin = thing.Position;
            var springId = spring.HabitatId;
            int tick = Find.TickManager.TicksGame;
            var location = GuLocation.Capture(map, spring.parent.Position, springId, tick);
            if (!location.HasTile) return false;
            var projectionId = thing.GetUniqueLoadID();
            GuSustenance.Settle(this, record, tick);
            bool committed = false;
            CustodyTransitionInProgress = true;
            try
            {
                reason = "Habitat deposit could not stage the original Gu.";
                try
                {
                    thing.DeSpawnOrDeselect(DestroyMode.Vanish);
                    GuTransactionProbe.Reach(GuTransactionPoint.HabitatStaged, record.Id);
                    if (!IsDetached(thing) || !MatchesManifestation(record, thing) || !spring.HasLiveHabitatClaim
                        || spring.HabitatId != springId || spring.parent.Map != map || spring.parent.Position != location.Cell
                        || !development && !spring.CanRetainManaged(record)) return false;
                }
                catch (Exception exception)
                {
                    Log.Warning($"[Project GU] Habitat deposit staging was interrupted. {exception}");
                    return false;
                }

                record.CommitContainment(GuContainerKind.Habitat, springId, location.MapId);
                record.NoteLocation(location);
                UnbindAll(record);
                receipt = RecordHabitatTransfer(record, springId, GuLifecycleEventKind.HabitatDeposit, expectedRevision, projectionId, location);
                committed = true;
                if (!development) spring.NotifyManagedDeposit(record);
                RetireNativeObject(thing, record);
                reason = null;
                return true;
            }
            finally
            {
                try { if (!committed) RestorePhysicalMove(record, thing, null, null, map, origin, taking: true); }
                finally { CustodyTransitionInProgress = false; }
            }
        }

        internal bool TryWithdrawHabitat(CompGuSpiritSpring spring, string id, int expectedRevision, IntVec3 cell,
            out Thing_GuDormantProjection withdrawn, out GuHabitatTransferReceipt receipt, out string reason, bool development = true)
        {
            withdrawn = null;
            receipt = default;
            reason = "The Gu's habitat containment or revision is unavailable.";
            if (!(development ? CanUseDevelopmentCustody : CanUseCustody) || Resolve(id) is not { Placement: GuPlacementKind.Contained,
                    ContainerKind: GuContainerKind.Habitat, Condition: GuCondition.Dormant } record
                || HabitatOf(record) != spring || spring == null || record.CustodyRevision != expectedRevision
                || expectedRevision == int.MaxValue || !Thing_GuDormantProjection.IsConfigured(record.Species?.dormantProjectionDef)) return false;

            var map = spring.parent.Map;
            reason = "Choose a clear cell within six tiles of the spring.";
            if (cell.DistanceToSquared(spring.parent.Position) > 36 || !CanPlaceDormant(map, cell, null)) return false;
            string springId = spring.HabitatId;
            int tick = Find.TickManager.TicksGame;
            GuSustenance.Settle(this, record, tick);
            Thing_GuDormantProjection staged = null;
            bool committed = false;
            CustodyTransitionInProgress = true;
            try
            {
                reason = "Habitat withdrawal could not place the captured Gu.";
                try
                {
                    staged = (Thing_GuDormantProjection)ThingMaker.MakeThing(record.Species.dormantProjectionDef);
                    staged.InitializeBinding(record);
                    if (!GenPlace.TryPlaceThing(staged, cell, map, ThingPlaceMode.Direct, out var placed) || placed != staged)
                        return false;
                    GuTransactionProbe.Reach(GuTransactionPoint.HabitatStaged, record.Id);
                    if (!IsOnCell(staged, map, cell) || HabitatOf(record) != spring || staged.GuId != id
                        || staged.GuRevision != expectedRevision || staged.stackCount != 1 || staged.def != record.Species.dormantProjectionDef)
                        return false;
                }
                catch (Exception exception)
                {
                    Log.Warning($"[Project GU] Habitat withdrawal staging was interrupted. {exception}");
                    return false;
                }

                string projectionId = staged.GetUniqueLoadID();
                var location = GuLocation.Capture(map, cell, null, tick);
                record.CommitManifestation(GuManifestationKind.Thing, projectionId);
                staged.InitializeBinding(record);
                BindProjection(record, staged);
                record.NoteLocation(location);
                receipt = RecordHabitatTransfer(record, springId, GuLifecycleEventKind.HabitatWithdrawal, expectedRevision, projectionId, location);
                committed = true;
                withdrawn = staged;
                reason = null;
                return true;
            }
            finally
            {
                try { if (!committed) RetireNativeObject(staged, record); }
                finally { CustodyTransitionInProgress = false; }
            }
        }

        private static GuHabitatTransferReceipt RecordHabitatTransfer(GuRecord record, string springId, GuLifecycleEventKind direction,
            int before, string projectionId, GuLocation location)
        {
            int after = record.CustodyRevision;
            string key = $"habitat:{record.Id}:{after}";
            record.AddHistory(new(location.Tick, direction, direction.ToString(), key, null, location,
                $"Spring {springId}, projection {projectionId}, custody revision {before} to {after}."));
            return new(record.Id, springId, direction, before, after, projectionId, location.Tick);
        }
    }
}
