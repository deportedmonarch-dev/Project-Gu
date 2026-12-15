using ProjectGu.Cultivation;
using Verse;

internal sealed class StubCultivationSession(GuCultivationSessionSnapshot initial) : IGuCultivationSession
{
    public GuCultivationSessionSnapshot Snapshot { get; private set; } = initial;

    public event Action<GuCultivationSessionEvent> Changed;

    public bool TryPause(string reason) => Snapshot.Status == GuCultivationSessionStatus.Active
        && !string.IsNullOrWhiteSpace(reason)
        && Publish(GuCultivationSessionEventKind.Paused, Snapshot with
        {
            Status = GuCultivationSessionStatus.Paused,
            Reason = reason
        });

    public bool TryResume() => Snapshot.Status == GuCultivationSessionStatus.Paused
        && Publish(GuCultivationSessionEventKind.Resumed, Snapshot with
        {
            Status = GuCultivationSessionStatus.Active,
            Reason = null
        });

    public bool TryAbandon(string reason) => TryResolve(GuCultivationSessionOutcome.Abandoned, reason);

    internal bool TryChangePhase(string phase, double requiredProgress) => Snapshot.Status == GuCultivationSessionStatus.Active
        && !string.IsNullOrWhiteSpace(phase) && phase != Snapshot.PhaseId
        && double.IsFinite(requiredProgress) && requiredProgress >= 0
        && Publish(GuCultivationSessionEventKind.PhaseChanged, Snapshot with
        {
            PhaseId = phase,
            Progress = 0,
            RequiredProgress = requiredProgress
        });

    internal bool TryResolve(GuCultivationSessionOutcome outcome, string reason) =>
        (Snapshot.Status is GuCultivationSessionStatus.Active or GuCultivationSessionStatus.Paused)
        && Enum.IsDefined(outcome) && outcome != GuCultivationSessionOutcome.None && !string.IsNullOrWhiteSpace(reason)
        && Publish(GuCultivationSessionEventKind.Resolved, Snapshot with
        {
            Status = GuCultivationSessionStatus.Resolved,
            Outcome = outcome,
            Reason = reason
        });

    private bool Publish(GuCultivationSessionEventKind kind, GuCultivationSessionSnapshot after)
    {
        var before = Snapshot;
        Snapshot = after;
        Changed?.Invoke(new(kind, before, after));
        return true;
    }
}

internal static class CultivationSessionContractChecks
{
    internal static void Run(string directory)
    {
        var start = new GuCultivationSessionSnapshot("Thing_Human1", "attempt-1", "breakthrough", "assault",
            GuCultivationSessionStatus.Active, 2.5, 55, 100, 250);
        var session = new StubCultivationSession(start);
        var changes = new List<GuCultivationSessionEvent>();
        session.Changed += change =>
        {
            Require(change.After == session.Snapshot, "Events observe committed state.");
            changes.Add(change);
        };
        Require(!session.TryPause(" ") && !session.TryResume()
            && !session.TryResolve((GuCultivationSessionOutcome)99, "invalid")
            && session.Snapshot == start && changes.Count == 0, "Rejected commands leave state and events untouched.");
        Require(session.TryPause("hunger") && session.Snapshot.Progress == start.Progress
            && !session.TryPause("drafted"), "A paused attempt keeps its identity and progress.");
        var paused = session.Snapshot;
        Require(GuBreakthroughAttemptSave.CanStart(null)
            && !GuBreakthroughAttemptSave.CanStart(new() { Session = start })
            && !GuBreakthroughAttemptSave.CanStart(new() { Session = paused }),
            "A pawn cannot start a second attempt while its current one is active or paused.");
        Require(changes.SequenceEqual([new(GuCultivationSessionEventKind.Paused, start, paused)]),
            "The pause event identifies both snapshots.");

        string path = Path.Combine(directory, "breakthrough-contract.xml");
        try
        {
            Scribe.saver.InitSaving(path, "verification");
            Scribe.saver.FinalizeSaving();
            Require(Load(path) == null, "A legacy save may omit the breakthrough child entirely.");

            var restored = new StubCultivationSession(RoundTrip(path, paused));
            changes.Clear();
            restored.Changed += change =>
            {
                Require(change.After == restored.Snapshot, "Restored events observe committed state.");
                changes.Add(change);
            };
            Require(!restored.TryChangePhase("stabilize", 10) && restored.TryResume()
                && restored.Snapshot == start && restored.TryChangePhase("stabilize", 10)
                && restored.Snapshot == start with { PhaseId = "stabilize", Progress = 0, RequiredProgress = 10 },
                "A restored attempt resumes and enters a new phase with the same identity.");
            Require(restored.TryAbandon("cancelled") && !restored.TryResume() && !restored.TryAbandon("again")
                && !restored.TryResolve(GuCultivationSessionOutcome.Succeeded, "completed")
                && changes.Select(change => change.Kind).SequenceEqual([
                    GuCultivationSessionEventKind.Resumed, GuCultivationSessionEventKind.PhaseChanged,
                    GuCultivationSessionEventKind.Resolved])
                && changes[^1].After.Outcome == GuCultivationSessionOutcome.Abandoned, "The attempt resolves exactly once.");
            var terminal = new StubCultivationSession(RoundTrip(path, restored.Snapshot));
            Require(!terminal.TryAbandon("again") && !terminal.TryResume(), "Reload cannot reopen a terminal attempt.");
            Require(GuBreakthroughAttemptSave.CanStart(new() { Session = terminal.Snapshot }),
                "A pawn may start a new attempt after its prior attempt resolves.");
        }
        finally { File.Delete(path); }
        Console.WriteLine("PASS K-C stub lifecycle and standalone paused and terminal breakthrough save envelopes.");
    }

    private static GuCultivationSessionSnapshot RoundTrip(string path, GuCultivationSessionSnapshot snapshot)
    {
        var save = new GuBreakthroughSave
        {
            Integrity = 0.75,
            Attempt = new()
            {
                Session = snapshot,
                SourceRank = 2,
                SourceStage = GuMinorStage.Peak,
                MethodId = "ordinary",
                AllowStones = true,
                EssenceSpentUnits = 2000000001,
                StonesSpent = 1,
                BestProgress = 3.5,
                LastImprovementTick = 240
            }
        };
        Scribe.saver.InitSaving(path, "verification");
        Scribe_Deep.Look(ref save, GuBreakthroughSave.ScribeKey);
        Scribe.saver.FinalizeSaving();

        var loaded = Load(path);
        Require(loaded is { Integrity: 0.75, Attempt: not null }
            && loaded.Attempt.Session == snapshot && loaded.Attempt.SourceRank == 2
            && loaded.Attempt.SourceStage == GuMinorStage.Peak && loaded.Attempt.MethodId == "ordinary"
            && loaded.Attempt.AllowStones && loaded.Attempt.EssenceSpentUnits == 2000000001 && loaded.Attempt.StonesSpent == 1
            && loaded.Attempt.BestProgress == 3.5 && loaded.Attempt.LastImprovementTick == 240,
            "The additive child preserves lifecycle, integrity, preparation, and settled debits.");
        return loaded.Attempt.Session;
    }

    private static GuBreakthroughSave Load(string path)
    {
        GuBreakthroughSave loaded = null;
        Scribe.loader.InitLoading(path);
        Scribe_Deep.Look(ref loaded, GuBreakthroughSave.ScribeKey);
        Scribe.loader.FinalizeLoading();
        return loaded;
    }

    private static void Require(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }
}
