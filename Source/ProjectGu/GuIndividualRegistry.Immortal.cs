using System.Linq;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using Verse;

namespace ProjectGu
{
    public sealed partial class GuIndividualRegistry
    {
        internal bool TryTransferAscensionCustody(GuAscensionSession session, GuImmortalEnvironmentRecord land)
        {
            if (session is not { ApertureDestroyed: true, Phase: AscensionPhase.Pending, Outcome: AscensionOutcome.Success }
                || land == null || land.Id.Value != session.AttemptId || land.Owner != session.Pawn) return false;
            if (land.AscensionCustodyCommitted) return true;
            if (!CanUseCustody) return false;

            // Use canonical claims because the mortal Hediff no longer exists and its bindings are rebuilt on load.
            var held = byId.Values.Where(record => record.IsLiving && record.Placement == GuPlacementKind.Contained
                && record.ContainerKind == GuContainerKind.MortalAperture && record.ContainerId == session.ApertureId
                && record.AnchorHint == land.OwnerId).ToArray();
            if (held.Any(record => !record.IsActionable || record.CustodyRevision == int.MaxValue || ProjectionOf(record) != null))
                return false;

            CustodyTransitionInProgress = true;
            try
            {
                return land.TryCommitAscensionCustody(session.AttemptId, () =>
                {
                    foreach (var record in held)
                    {
                        UnbindAll(record);
                        record.CommitContainment(GuContainerKind.ImmortalAperture, land.Id.Value, land.OwnerId);
                    }
                    return true;
                });
            }
            finally { CustodyTransitionInProgress = false; }
        }

        private static Pawn ImmortalApertureHost(GuRecord record)
        {
            if (record?.ContainerKind != GuContainerKind.ImmortalAperture || record.Placement != GuPlacementKind.Contained)
                return null;
            var land = GuImmortalEnvironments.Instance?.Record(new(record.ContainerId));
            return land?.OwnerId == record.AnchorHint ? land?.Owner : null;
        }
    }
}
