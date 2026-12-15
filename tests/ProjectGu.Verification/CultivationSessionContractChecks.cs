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

    internal bool TryResolve(GuCultivationSessionOutcome outcome, string reason) =>
        (Snapshot.Status is GuCultivationSessionStatus.Active or GuCultivationSessionStatus.Paused)
        && outcome != GuCultivationSessionOutcome.None && !string.IsNullOrWhiteSpace(reason)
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
        Require(session.TryPause("hunger") && session.Snapshot.Progress == start.Progress
            && !session.TryPause("drafted"), "A paused attempt keeps its identity and progress.");
        var paused = session.Snapshot;
        Require(session.TryResume() && session.TryAbandon("cancelled") && !session.TryResume()
            && !session.TryResolve(GuCultivationSessionOutcome.Succeeded, "completed") && changes.Count == 3
            && changes[^1].After.Outcome == GuCultivationSessionOutcome.Abandoned, "The attempt resolves exactly once.");

        string path = Path.Combine(directory, "breakthrough-contract.xml");
        try
        {
            RoundTrip(path, paused);
            RoundTrip(path, session.Snapshot);
        }
        finally { File.Delete(path); }
        Console.WriteLine("PASS K-C stub lifecycle and standalone paused and terminal breakthrough save envelopes.");
    }

    private static void RoundTrip(string path, GuCultivationSessionSnapshot snapshot)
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
        Scribe_Deep.Look(ref save, "guCultivationBreakthrough");
        Scribe.saver.FinalizeSaving();

        GuBreakthroughSave loaded = null;
        Scribe.loader.InitLoading(path);
        Scribe_Deep.Look(ref loaded, "guCultivationBreakthrough");
        Scribe.loader.FinalizeLoading();
        Require(loaded is { Version: GuBreakthroughSave.CurrentVersion, Integrity: 0.75, Attempt: not null }
            && loaded.Attempt.Session == snapshot && loaded.Attempt.SourceRank == 2
            && loaded.Attempt.SourceStage == GuMinorStage.Peak && loaded.Attempt.MethodId == "ordinary"
            && loaded.Attempt.AllowStones && loaded.Attempt.EssenceSpentUnits == 2000000001 && loaded.Attempt.StonesSpent == 1
            && loaded.Attempt.BestProgress == 3.5 && loaded.Attempt.LastImprovementTick == 240,
            "The additive child preserves lifecycle, integrity, preparation, and settled debits.");
    }

    private static void Require(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }
}
