using System;
using System.Collections.Generic;
using ProjectGu.Interface;

namespace ProjectGu.Cultivation
{
    internal sealed class GuPrimevalStock : IGuEssenceStock
    {
        internal const int RankCount = 5;
        internal const int StageCount = 4;
        internal const int QualityCount = RankCount * StageCount;

        private readonly long[] stock = new long[QualityCount];
        private readonly Func<long> capacity;
        private Dictionary<string, long[]> holds;
        private long[] reserved;

        internal GuPrimevalStock(Func<long> capacity) => this.capacity = capacity;

        public GuEssenceKind Kind => GuEssenceKind.Primeval;
        public long CapacityUnits => capacity();
        public long TotalUnits { get; private set; }
        internal bool Committing { get; private set; }

        internal static int Index(GuEssenceQuality quality) => quality.Rank is >= 1 and <= RankCount
            && quality.Stage is >= GuMinorStage.Initial and <= GuMinorStage.Peak
                ? (quality.Rank - 1) * StageCount + (int)quality.Stage : -1;

        internal static GuEssenceQuality QualityAt(int index) => new(index / StageCount + 1, (GuMinorStage)(index % StageCount));

        public long UnitsAt(GuEssenceQuality quality, bool includeReserved = true)
        {
            int slot = Index(quality);
            if (slot < 0) return 0;
            return includeReserved ? stock[slot] : Available(slot);
        }

        public bool TryDeposit(GuEssenceQuality quality, long units)
        {
            int slot = Index(quality);
            if (Committing || slot < 0 || units <= 0 || units > CapacityUnits - TotalUnits) return false;
            stock[slot] += units;
            TotalUnits += units;
            return true;
        }

        public bool TrySpend(long units, GuEssenceSpendPolicy policy)
        {
            if (Committing || !TryPlan(units, policy, out int first, out int last, out int step)) return false;
            for (int slot = first; slot != last && units > 0; slot += step)
            {
                long debit = Math.Min(units, Available(slot));
                stock[slot] -= debit;
                TotalUnits -= debit;
                units -= debit;
            }
            return true;
        }

        public bool TryReserve(string reservationId, long units, GuEssenceSpendPolicy policy)
        {
            if (Committing || string.IsNullOrWhiteSpace(reservationId) || holds?.ContainsKey(reservationId) == true
                || !TryPlan(units, policy, out int first, out int last, out int step)) return false;

            var portion = new long[QualityCount];
            reserved ??= new long[QualityCount];
            for (int slot = first; slot != last && units > 0; slot += step)
            {
                long debit = Math.Min(units, Available(slot));
                reserved[slot] += debit;
                portion[slot] = debit;
                units -= debit;
            }
            (holds ??= new()).Add(reservationId, portion);
            return true;
        }

        public bool TryCommitReservation(string reservationId) => CloseHold(reservationId, commit: true);
        public bool TryReleaseReservation(string reservationId) => CloseHold(reservationId, commit: false);

        private bool CloseHold(string id, bool commit)
        {
            if (Committing || id == null || holds == null || !holds.Remove(id, out var portion)) return false;
            for (int slot = 0; slot < QualityCount; slot++)
            {
                reserved[slot] -= portion[slot];
                if (!commit) continue;
                stock[slot] -= portion[slot];
                TotalUnits -= portion[slot];
            }
            return true;
        }

        internal bool CanSpend(long units, GuEssenceSpendPolicy policy = default) =>
            !Committing && (units == 0 || TryPlan(units, policy, out _, out _, out _));

        internal bool TrySpendForCast(long units, Func<bool> launch, GuEssenceSpendPolicy policy = default)
        {
            if (!CanSpend(units, policy)) return false;
            var before = (long[])stock.Clone();
            long oldTotal = TotalUnits;
            if (units != 0 && !TrySpend(units, policy)) return false;
            Committing = true;
            bool launched = false;
            try
            {
                launched = launch();
                return launched;
            }
            finally
            {
                if (!launched)
                {
                    before.CopyTo(stock, 0);
                    TotalUnits = oldTotal;
                }
                Committing = false;
            }
        }

        internal bool TryConvert(GuEssenceQuality source, GuEssenceQuality output, long units)
        {
            int sourceSlot = Index(source);
            int outputSlot = Index(output);
            if (Committing || sourceSlot < 0 || outputSlot < 0 || units <= 0 || Available(sourceSlot) < units) return false;
            stock[sourceSlot] -= units;
            stock[outputSlot] += units;
            return true;
        }

        internal List<long> CaptureStock() => new(stock);

        internal void RestoreStock(IReadOnlyList<long> amounts)
        {
            if (amounts == null || amounts.Count != QualityCount)
                throw new InvalidOperationException("A primeval essence stock requires all 20 quality slots.");
            long total = 0;
            for (int slot = 0; slot < QualityCount; slot++)
            {
                if (amounts[slot] < 0) throw new InvalidOperationException("A primeval essence amount cannot be negative.");
                total = checked(total + amounts[slot]);
            }
            for (int slot = 0; slot < QualityCount; slot++) stock[slot] = amounts[slot];
            TotalUnits = total;
            holds?.Clear();
            if (reserved != null) Array.Clear(reserved);
        }

        private long Available(int slot) => stock[slot] - (reserved?[slot] ?? 0);

        private bool TryPlan(long units, GuEssenceSpendPolicy policy, out int first, out int last, out int step)
        {
            int min = policy.Minimum is { } minimum ? Index(minimum) : 0;
            int max = policy.Maximum is { } maximum ? Index(maximum) : QualityCount - 1;
            bool lowestFirst = policy.Order == GuEssenceSpendOrder.LowestFirst;
            first = lowestFirst ? min : max;
            step = lowestFirst ? 1 : -1;
            last = (lowestFirst ? max : min) + step;
            if (units <= 0 || units > TotalUnits || min < 0 || max < min
                || policy.Order is not (GuEssenceSpendOrder.LowestFirst or GuEssenceSpendOrder.HighestFirst)) return false;
            for (int slot = first; slot != last; slot += step)
            {
                units -= Available(slot);
                if (units <= 0) return true;
            }
            return false;
        }
    }
}
