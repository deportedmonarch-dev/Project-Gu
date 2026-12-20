using ProjectGu.Immortal;
using ProjectGu.Cultivation;
using ProjectGu.Interface;
using Verse;

internal static class ImmortalProductionSettlementChecks
{
    private static readonly GuProductionResource Input = new GuProductionResource.Item(new ThingDef { defName = "Input" });
    private static readonly GuProductionResource Output = new GuProductionResource.Item(new ThingDef { defName = "Output" });
    private static readonly GuImmortalProductionSettlement Settlement = new();

    internal static void Run()
    {
        CheckRatioHistoryAndReplay();
        CheckRetainedRatioHistory();
        CheckExhaustionAndResupply();
        CheckBoundedCatchUp();
        CheckNativeSpanAndRejectedCommit();
        CheckImmortalEssenceStock();
        CheckBlessedSpringReserve();
        CheckBeadExpenditure();
        Console.WriteLine("PASS immortal production settlement, ratio history, conservation, bounded catch-up and replay.");
    }

    /// <summary>ABC-14: primeval-denominated costs paid exactly in billionths of a Rank 6 bead, rounded up, never free.</summary>
    private static void CheckBeadExpenditure()
    {
        const long unit = IGuEssenceStock.UnitsPerEssence;
        static long Units(double cost, double perBead = 10000) =>
            ProjectGu.Combat.GuAbilityHost.TryBeadUnits(cost, perBead, out long units) ? units : -1;
        if (Units(3) != 300_000 || Units(2) != 200_000 || Units(0) != 0 || Units(10000) != unit || Units(0.5) != 50_000)
            throw new InvalidOperationException("Bead expenditure does not follow 1 bead = 10,000 primeval essence exactly.");
        if (Units(0.000001) != 1 || Units(0.1) != 10_000)
            throw new InvalidOperationException("A tiny cost was free or a decimal cost picked up float error.");
        if (Units(-1) != -1 || Units(double.NaN) != -1 || Units(3, 0) != -1 || Units(3, double.PositiveInfinity) != -1)
            throw new InvalidOperationException("An invalid cost or ratio was accepted.");

        var beads = new GuImmortalEssenceProduction(now: 0, ratio: 1, cyclesPerTick: 0, capacity: GuImmortalEssenceProduction.Uncapped);
        if (!beads.TryDeposit(GuImmortalEssenceProduction.GreenGrape, 3 * unit))
            throw new InvalidOperationException("Could not seed the bead reserve.");
        for (int i = 0; i < 10_000; i++)
            if (!beads.TrySpend(Units(3), default)) throw new InvalidOperationException($"Spend {i} of a 3-essence cost failed.");
        if (beads.TotalUnits != 0 || beads.TrySpend(1, default))
            throw new InvalidOperationException("10,000 casts of 3 primeval essence did not cost exactly 3 beads.");
        if (!beads.TryDeposit(GuImmortalEssenceProduction.GreenGrape, long.MaxValue - 5) || beads.TryDeposit(GuImmortalEssenceProduction.GreenGrape, 10))
            throw new InvalidOperationException("The uncapped reserve rejected a large deposit or overflowed.");
    }

    private static void CheckBlessedSpringReserve()
    {
        var spring = new GuBlessedLandSpring(new("fixture"), reserve: 20, capacity: 12);
        spring.InitializeProduction(10, 2, 0.125, GuProductionPath.Settlement, ((GuProductionResource.Item)Output).Def);
        var initial = spring.ReadState();
        if (initial.InputStorage.Single() != new GuProductionInput(new(new GuProductionResource.Reserve("guImmortalSpringQi"), 20), null)
            || initial.Recipe.Inputs.Single() != new GuProductionAmount(initial.InputStorage.Single().Available.Resource, 1)
            || spring.TryAdvanceNative(70))
            throw new InvalidOperationException("The abstract spring did not expose its finite non-haulable reserve.");

        Expect(spring.SettleAbstract(70), GuProductionSettlementStatus.Current, 70);
        if (spring.Reserve != 5 || spring.StoredStones != 12
            || spring.LostStones != 3 || spring.LifetimeProduced != 15)
            throw new InvalidOperationException("The spring failed to conserve its provisional reserve and overflow.");

        if (!spring.TryActivateNative(71) || spring.ReadState().FractionalCycles != 0.25
            || !spring.TryAdvanceNative(76) || !spring.TryAdvanceNative(76)
            || spring.ReadState().FractionalCycles != 0.5 || spring.LifetimeProduced != 16)
            throw new InvalidOperationException("The spring did not preserve partial progress across the path switch.");

        var native = spring.ReadState();
        if (spring.TryCommitSettlement(new(initial.Revision, 77, 0.5, [], []), out _)
            || spring.TryCommitSettlement(new(native.Revision, 77, 0.5, native.Recipe.Inputs, native.Recipe.Outputs), out _))
            throw new InvalidOperationException("The native spring accepted a stale commit or abstract output.");
        Expect(Settlement.Settle(spring, 80), GuProductionSettlementStatus.Current, 80);
        if (spring.LifetimeProduced != 16 || spring.ReadState().FractionalCycles != 0.5
            || !spring.TryAdvanceNative(94) || !spring.TryAdvanceNative(400_000_000)
            || spring.Reserve != 0 || spring.StoredStones != 12 || spring.LifetimeProduced != 20
            || spring.LostStones != 8 || spring.ReadState().FractionalCycles != 0)
            throw new InvalidOperationException("The native spring did not preserve conservation and discard time after exhaustion.");
    }

    private static void CheckImmortalEssenceStock()
    {
        const long unit = IGuEssenceStock.UnitsPerEssence;
        var production = new GuImmortalEssenceProduction(now: 10, ratio: 2, cyclesPerTick: 0.125, capacity: 2 * unit);
        IGuEssenceStock stock = production;
        var quality = GuImmortalEssenceProduction.GreenGrape;

        Expect(production.Settle(11), GuProductionSettlementStatus.Current, 11);
        if (stock.TotalUnits != 0 || production.ReadState().FractionalCycles != 0.25)
            throw new InvalidOperationException("A partial essence cycle credited stock or lost progress.");

        Expect(production.Settle(26), GuProductionSettlementStatus.Current, 26);
        Expect(production.Settle(26), GuProductionSettlementStatus.Current, 26);
        if (stock.Kind != GuEssenceKind.Immortal || stock.TotalUnits != 2 * unit
            || production.LifetimeAccrued != 2 * unit || production.LifetimeOverflow != 2 * unit)
            throw new InvalidOperationException("The immortal stock did not conserve accrual and overflow.");

        var mortalQuality = new GuEssenceQuality(5, GuMinorStage.Peak);
        if (stock.TryDeposit(mortalQuality, 1) || stock.TrySpend(1, new(Maximum: mortalQuality))
            || !stock.TryReserve("held", unit, default) || stock.TrySpend(unit + 1, default)
            || stock.UnitsAt(quality, includeReserved: false) != unit || !stock.TryCommitReservation("held")
            || stock.TryCommitReservation("held") || stock.TotalUnits != unit)
            throw new InvalidOperationException("Immortal essence quality or reservation accounting was violated.");

        Expect(production.Settle(30), GuProductionSettlementStatus.Current, 30);
        if (stock.TotalUnits != 2 * unit || production.LifetimeAccrued != 3 * unit || production.LifetimeOverflow != 2 * unit)
            throw new InvalidOperationException("Clearing storage credited past overflow again.");
    }

    private static void CheckRetainedRatioHistory()
    {
        GuProductionRatioSegment[] history = [new(100, 2), new(102, 4), new(105, 2)];
        var initial = new GuProductionState(1, 100, 0.25, GuProductionPath.Settlement,
            new([new(Input, 2)], [new(Output, 3)], 0.25), history, [new(new(Input, 12), null)], []);
        var afterFirst = initial with
        {
            Revision = 2, SettledThroughOutsideTick = 104, InputStorage = [new(new(Input, 6), null)],
            OutputStorage = [new(new(Output, 9), null)]
        };
        var afterSecond = afterFirst with
        {
            Revision = 3, SettledThroughOutsideTick = 107, InputStorage = [new(new(Input, 2), null)],
            OutputStorage = [new(new(Output, 13), null)]
        };

        foreach (bool prune in new[] { false, true })
        {
            var process = new ImmortalProductionProcessDouble("retained-history", initial);
            process.ExpectCommit(new(1, 104, 0.25, [new(Input, 6)], [new(Output, 9)]),
                afterFirst with { Ratios = prune ? history[1..] : history }, new([new(Output, 9)], []));
            Expect(Settlement.Settle(process, 104), GuProductionSettlementStatus.Current, 104);
            process.ExpectCommit(new(2, 107, 0.25, [new(Input, 4)], [new(Output, 6)]),
                afterSecond with { Ratios = prune ? history[2..] : history }, new([new(Output, 4)], [new(Output, 2)]));
            Expect(Settlement.Settle(process, 107), GuProductionSettlementStatus.Current, 107);
        }
    }

    private static void CheckRatioHistoryAndReplay()
    {
        var initial = new GuProductionState(1, 100, 0.25, GuProductionPath.Settlement,
            new([new(Input, 2)], [new(Output, 3)], 0.25), [new(100, 2), new(102, 4)],
            [new(new(Input, 10), null)], []);
        var process = new ImmortalProductionProcessDouble("ratio", initial);
        var next = initial with
        {
            Revision = 2, SettledThroughOutsideTick = 104, InputStorage = [new(new(Input, 4), null)],
            OutputStorage = [new(new(Output, 5), null)], Ratios = [new(102, 4)]
        };
        process.ExpectCommit(new(1, 104, 0.25, [new(Input, 6)], [new(Output, 9)]),
            next, new([new(Output, 5)], [new(Output, 4)]));
        Expect(Settlement.Settle(process, 104), GuProductionSettlementStatus.Current, 104);
        Expect(Settlement.Settle(process, 104), GuProductionSettlementStatus.Current, 104);
        Expect(Settlement.Settle(process, 101), GuProductionSettlementStatus.Current, 104);
        if (process.ReadState() != next)
            throw new InvalidOperationException("Replaying settlement modified the process.");
    }

    private static void CheckExhaustionAndResupply()
    {
        var initial = new GuProductionState(1, 0, 0, GuProductionPath.Settlement,
            new([new(Input, 2)], [new(Output, 1)], 0.5), [new(0, 1)], [new(new(Input, 3), null)], []);
        var process = new ImmortalProductionProcessDouble("exhaustion", initial);
        var exhausted = initial with
        {
            Revision = 2, SettledThroughOutsideTick = 100, InputStorage = [new(new(Input, 1), null)],
            OutputStorage = [new(new(Output, 1), null)]
        };
        process.ExpectCommit(new(1, 100, 0, [new(Input, 2)], [new(Output, 1)]), exhausted, new([new(Output, 1)], []));
        Expect(Settlement.Settle(process, 100), GuProductionSettlementStatus.Current, 100);
        var resupplied = exhausted with { Revision = 3, InputStorage = [new(new(Input, 5), null)] };
        var funded = new ImmortalProductionProcessDouble("exhaustion", resupplied);
        var next = resupplied with
        {
            Revision = 4, SettledThroughOutsideTick = 102, InputStorage = [new(new(Input, 3), null)],
            OutputStorage = [new(new(Output, 2), null)]
        };
        funded.ExpectCommit(new(3, 102, 0, [new(Input, 2)], [new(Output, 1)]), next, new([new(Output, 1)], []));
        Expect(Settlement.Settle(funded, 102), GuProductionSettlementStatus.Current, 102);
    }

    private static void CheckBoundedCatchUp()
    {
        // One ratio segment can cover a very long gap. The bound is on segments, never on elapsed ticks.
        var ratios = Enumerable.Range(0, 40).Select(index => new GuProductionRatioSegment(index * 10000000, 1)).ToArray();
        var initial = new GuProductionState(1, 0, 0, GuProductionPath.Settlement,
            new([], [new(Output, 1)], 0.125), ratios, [], []);
        var process = new ImmortalProductionProcessDouble("bounded", initial);
        var partial = initial with
        {
            Revision = 2, SettledThroughOutsideTick = 320000000,
            OutputStorage = [new(new(Output, 40000000), null)]
        };
        process.ExpectCommit(new(1, 320000000, 0, [], [new(Output, 40000000)]), partial,
            new([new(Output, 40000000)], []));
        Expect(Settlement.Settle(process, 400000000), GuProductionSettlementStatus.Partial, 320000000);
        var next = partial with
        {
            Revision = 3, SettledThroughOutsideTick = 400000000,
            OutputStorage = [new(new(Output, 50000000), null)]
        };
        process.ExpectCommit(new(2, 400000000, 0, [], [new(Output, 10000000)]), next,
            new([new(Output, 10000000)], []));
        Expect(Settlement.Settle(process, 400000000), GuProductionSettlementStatus.Current, 400000000);
    }

    private static void CheckNativeSpanAndRejectedCommit()
    {
        var initial = new GuProductionState(1, 10, 0.5, GuProductionPath.Native,
            new([], [new(Output, 1)], 5), [new(10, 3)], [], []);
        var process = new ImmortalProductionProcessDouble("native", initial);
        var next = initial with { Revision = 2, SettledThroughOutsideTick = 20 };
        process.ExpectCommit(new(1, 20, 0.5, [], []), next, new([], []));
        Expect(Settlement.Settle(process, 20), GuProductionSettlementStatus.Current, 20);

        GuProductionRatioSegment[][] invalidHistories =
        [
            [new(10, 0)],
            [new(11, 1)],
            [new(1, 1), new(5, 2), new(4, 3), new(10, 4)]
        ];
        foreach (var ratios in invalidHistories)
        {
            var invalid = initial with { Path = GuProductionPath.Settlement, Ratios = ratios };
            process = new ImmortalProductionProcessDouble("invalid", invalid);
            Expect(Settlement.Settle(process, 20), GuProductionSettlementStatus.Blocked, 10);
            if (process.ReadState() != invalid)
                throw new InvalidOperationException("An invalid ratio history modified the process.");
        }
    }

    private static void Expect(GuProductionSettlementResult actual, GuProductionSettlementStatus status, int through)
    {
        if (actual.Status != status || actual.SettledThroughOutsideTick != through)
            throw new InvalidOperationException($"Expected {status} through {through}, got {actual}.");
    }
}
