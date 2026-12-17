using ProjectGu.Immortal;

/// <summary>Scripts I15 snapshots and receipts so a test controls storage, inputs and overflow without a native map.</summary>
internal sealed class ImmortalProductionProcessDouble(string id, GuProductionState initial) : IGuProductionProcess
{
    private readonly Queue<(GuProductionSettlement Expected, GuProductionState Next, GuProductionReceipt Receipt)> commits = new();
    private GuProductionState state = initial;

    public string Id { get; } = id;
    public GuProductionState ReadState() => state;

    internal void ExpectCommit(GuProductionSettlement expected, GuProductionState next, GuProductionReceipt receipt) =>
        commits.Enqueue((expected, next, receipt));

    public bool TryCommitSettlement(GuProductionSettlement settlement, out GuProductionReceipt receipt)
    {
        receipt = null;
        if (settlement.ExpectedRevision != state.Revision || settlement.ThroughOutsideTick <= state.SettledThroughOutsideTick)
            return false;

        if (!commits.TryPeek(out var commit) ||
            commit.Expected.ExpectedRevision != settlement.ExpectedRevision ||
            commit.Expected.ThroughOutsideTick != settlement.ThroughOutsideTick ||
            commit.Expected.FractionalCycles != settlement.FractionalCycles ||
            !commit.Expected.ConsumedInputs.SequenceEqual(settlement.ConsumedInputs) ||
            !commit.Expected.GrossOutput.SequenceEqual(settlement.GrossOutput))
            throw new InvalidOperationException("Unexpected production commit.");

        commits.Dequeue();
        state = commit.Next;
        receipt = commit.Receipt;
        return true;
    }
}

/// <summary>Scripts progress at each I12 event boundary without running an economy or advancing the game.</summary>
internal sealed class ImmortalProductionSettlementDouble : IGuProductionSettlement
{
    private readonly Queue<(IGuProductionProcess Process, int Tick, GuProductionSettlementResult Result)> calls = new();

    internal void ExpectSettlement(IGuProductionProcess process, int throughOutsideTick, GuProductionSettlementResult result) =>
        calls.Enqueue((process, throughOutsideTick, result));

    public GuProductionSettlementResult Settle(IGuProductionProcess process, int throughOutsideTick)
    {
        if (!calls.TryPeek(out var call) || call.Process != process || call.Tick != throughOutsideTick)
            throw new InvalidOperationException("Unexpected settlement request.");

        return calls.Dequeue().Result;
    }
}
