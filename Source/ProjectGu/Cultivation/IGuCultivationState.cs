using System;

namespace ProjectGu.Cultivation
{
    /// <summary>An immutable view of a cultivator's achieved rank and stage.</summary>
    public readonly record struct GuCultivationState(int Rank, GuMinorStage Stage)
    {
        /// <summary>Whether this is the last minor stage of the current rank.</summary>
        public bool AtPeak => Stage == GuMinorStage.Peak;
    }

    /// <summary>Kinds of committed cultivation notifications. Ascension phases belong to Track B.</summary>
    public enum GuCultivationEventKind
    {
        MinorAdvanced,
        BreakthroughSucceeded,
        BreakthroughFailed,
        IntegrityChanged,
        AscensionStarted,
        AscensionCommitted,
        AscensionCompleted,
        AscensionFailed
    }

    /// <summary>An aperture integrity change on a normalized scale from zero to one.</summary>
    public readonly record struct GuIntegrityChange(double Before, double After);

    /// <summary>
    /// A post-transition snapshot. PawnId is the pawn's stable save load ID. AttemptId correlates breakthrough or
    /// ascension notifications belonging to the same attempt. Before or After is absent only when that side has no
    /// cultivation state. Integrity is present for IntegrityChanged.
    /// </summary>
    public readonly record struct GuCultivationEvent(GuCultivationEventKind Kind, string PawnId,
        GuCultivationState? Before, GuCultivationState? After, string AttemptId = null, GuIntegrityChange? Integrity = null);

    /// <summary>I2. Read the committed state using the pawn's stable save load ID.</summary>
    public interface IGuCultivationState
    {
        /// <summary>Returns false when the pawn has no cultivation state.</summary>
        bool TryGetState(string pawnId, out GuCultivationState state);
    }

    /// <summary>
    /// I2. Events report transitions after their effects are committed on the game thread. Each transition emits
    /// its notification once, with no replay on load. Subscribers must be independent of subscription order.
    /// </summary>
    public interface IGuCultivationEvents
    {
        event Action<GuCultivationEvent> Changed;
    }
}
