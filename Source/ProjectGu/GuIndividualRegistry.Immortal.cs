using System;
using System.Collections.Generic;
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
            if (!TryGetAscensionCustody(session, out var held)) return false;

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

        internal bool TryReleaseAscensionCustody(GuAscensionSession session, out int released, out int stored)
        {
            released = stored = 0;
            if (session is not { ApertureDestroyed: true, Phase: AscensionPhase.Pending,
                Outcome: AscensionOutcome.Failure or AscensionOutcome.Catastrophe or AscensionOutcome.Death }
                || !CanUseCustody) return false;
            string cultivator = Current.Game.GetComponent<GuWorldComponent>()?.FindCultivator(session.Pawn)?.CultivatorId;
            var held = FailedAscensionClaims(byId.Values, session.ApertureId, session.Pawn.GetUniqueLoadID(), cultivator).ToArray();
            if (held.Any(record => record.CustodyRevision == int.MaxValue)) return false;
            if (held.Length == 0) return true;

            int tick = GenTicks.TicksGame;
            var location = session.Site ?? GuLocation.Capture(session.Map, session.Cell, null, tick);
            if (!location.HasTile)
                location = GuLocation.FromTile(session.Tile.tileId, session.Tile.Valid ? session.Tile.Layer.LayerID : -1,
                    session.Cell, location.MapId, null, tick);

            CustodyTransitionInProgress = true;
            try
            {
                foreach (var record in held)
                {
                    var projection = ProjectionOf(record);
                    UnbindAll(record);
                    record.ReleaseRefinement();
                    record.ChangeCondition(GuCondition.Active);
                    record.NoteEncounterInteraction(tick, historical: true);
                    if (!record.IsUnresolved && TryManifestEscapedGu(record, location) && record.IsActionable)
                    {
                        record.AddHistory(new(tick, GuLifecycleEventKind.Escaped, "FailedAscension",
                            session.AttemptId, null, location, "Released when the mortal aperture shattered."));
                        record.RecordEscapePlacement();
                        released++;
                    }
                    else
                    {
                        record.CommitWorldSite(location, "FailedAscension", "Held for recovery at the ascension site.", tick);
                        record.RecordEscapePlacement();
                        stored++;
                    }
                    // A moved claim changes revision before the old native carrier is retired.
                    bool retired = projection switch
                    {
                        Thing_GuDormantProjection dormant => DestroyApertureTransferThing(dormant),
                        Pawn_GuWildProjection wild => DiscardProvisionalWildPawn(wild),
                        _ => true
                    };
                    if (!retired) MarkRogue(projection.GuTag(), "The former carrier of a released ascension Gu could not be retired.");
                }
                return true;
            }
            finally { CustodyTransitionInProgress = false; }
        }

        internal static IEnumerable<GuRecord> FailedAscensionClaims(IEnumerable<GuRecord> records, string apertureId,
            string host, string cultivator) => records.Where(record => record.IsLiving && !record.IsQuarantined
                && ((apertureId != null && record.Placement == GuPlacementKind.Contained
                    && record.ContainerKind == GuContainerKind.MortalAperture
                    && record.ContainerId == apertureId && record.AnchorHint == host)
                    || (cultivator != null && string.Equals(record.Refinement?.CultivatorId, cultivator,
                        StringComparison.OrdinalIgnoreCase))));

        private bool TryGetAscensionCustody(GuAscensionSession session, out GuRecord[] held)
        {
            string host = session.Pawn.GetUniqueLoadID();
            held = byId.Values.Where(record => record.IsLiving && record.Placement == GuPlacementKind.Contained
                && record.ContainerKind == GuContainerKind.MortalAperture && record.ContainerId == session.ApertureId
                && record.AnchorHint == host).ToArray();
            return held.All(record => record.IsActionable && record.CustodyRevision < int.MaxValue && ProjectionOf(record) == null);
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
