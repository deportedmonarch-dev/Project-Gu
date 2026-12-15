using System;

namespace ProjectGu.Cultivation
{
    /// <summary>The lifecycle of a durable, multi-phase activity.</summary>
    public enum GuCultivationSessionStatus { Active = 1, Paused = 2, Resolved = 3 }

    /// <summary>The single terminal disposition of an attempt. None is used before resolution.</summary>
    public enum GuCultivationSessionOutcome
    {
        None = 0,
        Succeeded = 1,
        Abandoned = 2,
        OrdinaryFailure = 3,
        DamagingFailure = 4,
        CatastrophicFailure = 5
    }

    /// <summary>
    /// Immutable I4 state. PawnId is Pawn.GetUniqueLoadID(). AttemptId stays stable across phases and reloads and
    /// correlates with I2 notifications. ProcessId and PhaseId are stable producer-defined identifiers. Progress and
    /// RequiredProgress are finite, nonnegative work in that phase's units, independent of paid resources and any
    /// persistent damage to the pawn. StartedTick and SettledThroughTick use the save's absolute TicksGame timeline.
    /// Phase changes can reset progress and its requirement. Active state has no reason, paused state has an
    /// interruption reason, and resolved state has a terminal outcome and reason. Reasons are stable codes.
    /// </summary>
    public readonly record struct GuCultivationSessionSnapshot(
        string PawnId, string AttemptId, string ProcessId, string PhaseId,
        GuCultivationSessionStatus Status, double Progress, double RequiredProgress,
        int StartedTick, int SettledThroughTick, GuCultivationSessionOutcome Outcome = GuCultivationSessionOutcome.None,
        string Reason = null);

    /// <summary>Committed lifecycle notifications. Routine progress is available through the snapshot.</summary>
    public enum GuCultivationSessionEventKind { Started, PhaseChanged, Paused, Resumed, Resolved }

    /// <summary>Before is absent for Started. After always describes the committed session.</summary>
    public readonly record struct GuCultivationSessionEvent(GuCultivationSessionEventKind Kind,
        GuCultivationSessionSnapshot? Before, GuCultivationSessionSnapshot After);

    /// <summary>
    /// I4. The producer owns eligibility, authored phases, paid preparation inputs, and settlement of elapsed work
    /// and decay. Native jobs act on this state and can be interrupted independently of the session. The session and
    /// process-specific inputs are saved together. All operations run on the game thread. Rejected operations leave
    /// state and resources unchanged. A resolved attempt never transitions again. Lifecycle events fire after commit,
    /// with no replay on load or dependency on subscriber order.
    /// </summary>
    public interface IGuCultivationSession
    {
        GuCultivationSessionSnapshot Snapshot { get; }

        event Action<GuCultivationSessionEvent> Changed;

        /// <summary>Settles work to the interruption and pauses an active attempt with a stable reason code.</summary>
        bool TryPause(string reason);

        /// <summary>Resumes an eligible paused attempt after settling its elapsed decay.</summary>
        bool TryResume();

        /// <summary>Resolves an ongoing attempt once. Releases unpaid commitments. Committed costs stay paid.</summary>
        bool TryAbandon(string reason);
    }
}
