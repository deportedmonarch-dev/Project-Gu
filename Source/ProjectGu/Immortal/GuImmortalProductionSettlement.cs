using System;
using System.Collections.Generic;

namespace ProjectGu.Immortal
{
    internal sealed class GuImmortalProductionSettlement : IGuProductionSettlement
    {
        private const int MaxRatioSegmentsPerCall = 32;

        public GuProductionSettlementResult Settle(IGuProductionProcess process, int throughOutsideTick)
        {
            ArgumentNullException.ThrowIfNull(process);
            var state = process.ReadState();
            int watermark = state.SettledThroughOutsideTick;
            if (throughOutsideTick <= watermark)
                return new(GuProductionSettlementStatus.Current, watermark);

            GuProductionSettlement settlement;
            try
            {
                settlement = state.Path switch
                {
                    GuProductionPath.Native => new(state.Revision, throughOutsideTick, state.FractionalCycles, [], []),
                    GuProductionPath.Settlement => Plan(state, throughOutsideTick),
                    _ => throw new InvalidOperationException("The production path is invalid.")
                };
            }
            catch (Exception error) when (error is InvalidOperationException or OverflowException)
            {
                return new(GuProductionSettlementStatus.Blocked, watermark, error.Message);
            }

            if (!process.TryCommitSettlement(settlement, out _))
                return new(GuProductionSettlementStatus.Blocked, process.ReadState().SettledThroughOutsideTick,
                    "The producer changed before settlement could commit.");

            return new(settlement.ThroughOutsideTick == throughOutsideTick
                ? GuProductionSettlementStatus.Current : GuProductionSettlementStatus.Partial,
                settlement.ThroughOutsideTick);
        }

        private static GuProductionSettlement Plan(GuProductionState state, int target)
        {
            var recipe = state.Recipe;
            if (recipe == null || !double.IsFinite(recipe.CyclesPerTick) || recipe.CyclesPerTick < 0
                || !double.IsFinite(state.FractionalCycles) || state.FractionalCycles is < 0 or >= 1)
                throw new InvalidOperationException("The production rate or progress is invalid.");

            int through = state.SettledThroughOutsideTick;
            double internalTicks = AdvanceClock(state.Ratios, target, ref through);
            double cycles = state.FractionalCycles + internalTicks * recipe.CyclesPerTick;
            if (recipe.CyclesPerTick == 0)
                return new(state.Revision, through, state.FractionalCycles, [], []);

            long? funded = FundedCycles(recipe.Inputs, state.InputStorage);
            // Once the last funded cycle completes, any excess time passes without a backlog.
            bool exhausted = funded is long limit && cycles >= limit;
            long completed = exhausted ? funded.Value : checked((long)Math.Floor(cycles));
            double progress = exhausted ? 0 : cycles - completed;
            return new(state.Revision, through, progress, Scale(recipe.Inputs, completed), Scale(recipe.Outputs, completed));
        }

        private static double AdvanceClock(IReadOnlyList<GuProductionRatioSegment> ratios, int target, ref int through)
        {
            if (ratios.Count == 0 || ratios[0].FromOutsideTick > through)
                throw new InvalidOperationException("The ratio history does not cover the production watermark.");

            double ticks = 0;
            int settledSegments = 0;
            for (int index = 0; index < ratios.Count && settledSegments < MaxRatioSegmentsPerCall && through < target; index++)
            {
                var segment = ratios[index];
                if (!double.IsFinite(segment.Ratio) || segment.Ratio <= 0)
                    throw new InvalidOperationException("The production ratio history is invalid or out of order.");
                int end = target;
                if (index + 1 < ratios.Count)
                {
                    int successor = ratios[index + 1].FromOutsideTick;
                    if (successor <= segment.FromOutsideTick)
                        throw new InvalidOperationException("The production ratio history is invalid or out of order.");
                    if (successor <= through) continue;
                    end = Math.Min(target, successor);
                }

                ticks += ((long)end - through) * segment.Ratio;
                through = end;
                settledSegments++;
            }
            if (!double.IsFinite(ticks))
                throw new InvalidOperationException("The production interval exceeds the supported range.");
            return ticks;
        }

        private static long? FundedCycles(IReadOnlyList<GuProductionAmount> inputs, IReadOnlyList<GuProductionInput> storage)
        {
            if (inputs.Count == 0) return null;

            var available = new Dictionary<GuProductionResource, long>();
            foreach (var stock in storage)
                if (stock.Available.Resource == null || stock.Available.Units < 0
                    || !available.TryAdd(stock.Available.Resource, stock.Available.Units))
                    throw new InvalidOperationException("The production input stock is invalid or duplicated.");

            long funded = long.MaxValue;
            var resources = new HashSet<GuProductionResource>();
            foreach (var input in inputs)
            {
                if (input.Resource == null || input.Units <= 0 || !resources.Add(input.Resource))
                    throw new InvalidOperationException("The production input requirements are invalid or duplicated.");
                funded = Math.Min(funded, available.GetValueOrDefault(input.Resource) / input.Units);
            }
            return funded;
        }

        private static IReadOnlyList<GuProductionAmount> Scale(IReadOnlyList<GuProductionAmount> amounts, long completed)
        {
            if (completed == 0) return [];
            var quantities = new GuProductionAmount[amounts.Count];
            var resources = new HashSet<GuProductionResource>();
            for (int i = 0; i < amounts.Count; i++)
            {
                var amount = amounts[i];
                if (amount.Resource == null || amount.Units <= 0 || !resources.Add(amount.Resource))
                    throw new InvalidOperationException("The production recipe amounts are invalid or duplicated.");
                quantities[i] = amount with { Units = checked(amount.Units * completed) };
            }
            return quantities;
        }
    }
}
