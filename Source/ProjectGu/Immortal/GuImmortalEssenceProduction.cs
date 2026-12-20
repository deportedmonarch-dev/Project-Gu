using System;
using System.Collections.Generic;
using ProjectGu.Cultivation;
using ProjectGu.Interface;
using Verse;

namespace ProjectGu.Immortal
{
    /// <summary>
    /// The land ledger owns the immortal's Rank 6 (green grape) bead reserve and its production accounting. Settle before
    /// mutating stock. Amounts are fixed-point billionths of one bead, so fractional production and expenditure are exact
    /// across save and load. ABC-14: gameplay storage is uncapped (<see cref="Uncapped"/>); a constructor capacity remains
    /// only for the settlement contract.
    /// </summary>
    internal sealed class GuImmortalEssenceProduction : IGuProductionProcess, IGuEssenceStock, IExposable
    {
        internal static readonly GuEssenceQuality GreenGrape = new(6, GuMinorStage.Initial);
        private const long UnitsPerEssence = IGuEssenceStock.UnitsPerEssence;
        /// <summary>ABC-14: bead reserves have no gameplay cap. A saved capacity from an older build is replaced on load.</summary>
        internal const long Uncapped = long.MaxValue;
        private static readonly GuProductionResource Essence = new GuProductionResource.Essence(GuEssenceKind.Immortal, GreenGrape);
        private static readonly GuImmortalProductionSettlement Settlement = new();

        private int watermark;
        private long revision;
        private double progress;
        private double ratio;
        private double rate;
        private long capacity;
        private long stock;
        private long lifetimeAccrued;
        private long lifetimeOverflow;
        private Dictionary<string, long> holds = new(StringComparer.Ordinal);
        private long reserved;

        public GuImmortalEssenceProduction() { }

        internal GuImmortalEssenceProduction(int now, double ratio, double cyclesPerTick, long capacity)
        {
            if (!double.IsFinite(ratio) || ratio <= 0) throw new ArgumentOutOfRangeException(nameof(ratio));
            if (!double.IsFinite(cyclesPerTick) || cyclesPerTick < 0) throw new ArgumentOutOfRangeException(nameof(cyclesPerTick));
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            watermark = now;
            this.ratio = ratio;
            rate = cyclesPerTick;
            this.capacity = capacity;
        }

        public string Id => "immortal-essence";
        public GuEssenceKind Kind => GuEssenceKind.Immortal;
        public long CapacityUnits => capacity;
        public long TotalUnits => stock;
        internal long LifetimeAccrued => lifetimeAccrued;
        internal long LifetimeOverflow => lifetimeOverflow;

        internal GuProductionSettlementResult Settle(int now) => Settlement.Settle(this, now);

        public GuProductionState ReadState() => new(revision, watermark, progress, GuProductionPath.Settlement,
            new([], [new(Essence, UnitsPerEssence)], rate), [new(watermark, ratio)], [], [new(new(Essence, stock), null)]);

        public bool TryCommitSettlement(GuProductionSettlement settlement, out GuProductionReceipt receipt)
        {
            receipt = null;
            if (settlement.ExpectedRevision != revision || settlement.ThroughOutsideTick <= watermark
                || !double.IsFinite(settlement.FractionalCycles) || settlement.FractionalCycles is < 0 or >= 1
                || settlement.ConsumedInputs.Count != 0 || settlement.GrossOutput.Count > 1)
                return false;

            long gross = 0;
            if (settlement.GrossOutput.Count == 1)
            {
                var output = settlement.GrossOutput[0];
                if (output.Resource != Essence || output.Units <= 0 || output.Units % UnitsPerEssence != 0) return false;
                gross = output.Units;
            }
            long available = Math.Max(0, capacity - stock) / UnitsPerEssence * UnitsPerEssence;
            long accrued = Math.Min(gross, available);
            long overflow = gross - accrued;
            if (accrued > long.MaxValue - lifetimeAccrued || overflow > long.MaxValue - lifetimeOverflow) return false;

            receipt = new(Amounts(accrued), Amounts(overflow));
            lifetimeAccrued += accrued;
            lifetimeOverflow += overflow;
            stock += accrued;
            progress = settlement.FractionalCycles;
            watermark = settlement.ThroughOutsideTick;
            revision++;
            return true;
        }

        public long UnitsAt(GuEssenceQuality quality, bool includeReserved = true) =>
            quality == GreenGrape ? stock - (includeReserved ? 0 : reserved) : 0;

        public bool TryDeposit(GuEssenceQuality quality, long units)
        {
            if (quality != GreenGrape || units <= 0 || units > capacity - stock || units > long.MaxValue - stock)
                return false;
            stock += units;
            revision++;
            return true;
        }

        public bool TrySpend(long units, GuEssenceSpendPolicy policy)
        {
            if (!CanDraw(units, policy)) return false;
            stock -= units;
            revision++;
            return true;
        }

        public bool TryReserve(string reservationId, long units, GuEssenceSpendPolicy policy)
        {
            if (string.IsNullOrWhiteSpace(reservationId) || holds.ContainsKey(reservationId) || !CanDraw(units, policy))
                return false;
            holds.Add(reservationId, units);
            reserved += units;
            revision++;
            return true;
        }

        public bool TryCommitReservation(string reservationId) => CloseHold(reservationId, commit: true);
        public bool TryReleaseReservation(string reservationId) => CloseHold(reservationId, commit: false);

        private bool CloseHold(string id, bool commit)
        {
            if (id == null || !holds.Remove(id, out long units)) return false;
            reserved -= units;
            if (commit) stock -= units;
            revision++;
            return true;
        }

        private bool CanDraw(long units, GuEssenceSpendPolicy policy) =>
            units > 0 && policy.Order is GuEssenceSpendOrder.LowestFirst or GuEssenceSpendOrder.HighestFirst
            && (policy.Minimum is not { } minimum || Compare(GreenGrape, minimum) >= 0)
            && (policy.Maximum is not { } maximum || Compare(GreenGrape, maximum) <= 0)
            && units <= stock - reserved;

        private static int Compare(GuEssenceQuality left, GuEssenceQuality right) =>
            left.Rank == right.Rank ? left.Stage.CompareTo(right.Stage) : left.Rank.CompareTo(right.Rank);

        private static IReadOnlyList<GuProductionAmount> Amounts(long units) => units == 0 ? [] : [new(Essence, units)];

        public void ExposeData()
        {
            Scribe_Values.Look(ref watermark, "guImmortalEssenceWatermark");
            Scribe_Values.Look(ref revision, "guImmortalEssenceRevision");
            Scribe_Values.Look(ref progress, "guImmortalEssenceProgress");
            Scribe_Values.Look(ref ratio, "guImmortalEssenceRatio", 1);
            Scribe_Values.Look(ref rate, "guImmortalEssenceRate");
            Scribe_Values.Look(ref capacity, "guImmortalEssenceCapacity");
            Scribe_Values.Look(ref stock, "guImmortalEssenceStock");
            Scribe_Values.Look(ref lifetimeAccrued, "guImmortalEssenceAccrued");
            Scribe_Values.Look(ref lifetimeOverflow, "guImmortalEssenceOverflow");
            Scribe_Collections.Look(ref holds, "guImmortalEssenceHolds", LookMode.Value, LookMode.Value);
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            holds ??= new(StringComparer.Ordinal);
            // ABC-14 migration: stock, fractional progress and history carry over unchanged; the old cap no longer applies.
            capacity = Uncapped;
            reserved = 0;
            foreach (long units in holds.Values) reserved = checked(reserved + units);
        }
    }
}
