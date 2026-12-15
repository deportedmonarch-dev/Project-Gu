using System;
using System.Collections.Generic;

namespace ProjectGu.Cultivation
{
    internal readonly record struct GuPawnStoneSettings(
        bool Allowed, bool Automatic, int DailyLimit, int ProtectFromSlot, GuEssenceSpendOrder SpendOrder)
    {
        internal static GuPawnStoneSettings Default => new(true, true, -1, -1, GuEssenceSpendOrder.LowestFirst);

        internal GuEssenceSpendPolicy SpendPolicy => new(SpendOrder, Maximum:
            ProtectFromSlot > 0 ? GuPrimevalStock.QualityAt(ProtectFromSlot - 1) : null);

        internal bool ProtectsAll => ProtectFromSlot == 0;

        internal bool IsValid => DailyLimit >= -1 && ProtectFromSlot is >= -1 and < GuPrimevalStock.QualityCount
            && Enum.IsDefined(SpendOrder);
    }

    internal sealed partial class GuStonePolicySettings
    {
        private readonly Dictionary<string, GuStonePolicyRow> pawns = new(StringComparer.Ordinal);

        internal int TreasuryReserve { get; set; }

        internal GuPawnStoneSettings ForPawn(string pawnId) =>
            pawns.TryGetValue(pawnId, out var row) ? row.Settings : GuPawnStoneSettings.Default;

        internal void SetForPawn(string pawnId, GuPawnStoneSettings settings)
        {
            if (string.IsNullOrWhiteSpace(pawnId) || !settings.IsValid) throw new ArgumentException("Invalid cultivation settings.");
            RowForWrite(pawnId).Settings = settings;
        }

        internal int SpentToday(string pawnId, int day) =>
            pawns.TryGetValue(pawnId, out var row) && row.Day == day ? row.Spent : 0;

        internal void RecordStone(string pawnId, int day)
        {
            var row = RowForWrite(pawnId);
            row.Spent = row.Day == day ? checked(row.Spent + 1) : 1;
            row.Day = day;
        }

        private GuStonePolicyRow RowForWrite(string pawnId)
        {
            if (!pawns.TryGetValue(pawnId, out var row))
            {
                row = new GuStonePolicyRow { PawnId = pawnId };
                pawns.Add(pawnId, row);
            }
            return row;
        }

        internal sealed partial class GuStonePolicyRow
        {
            internal string PawnId;
            internal GuPawnStoneSettings Settings = GuPawnStoneSettings.Default;
            internal int Day = -1;
            internal int Spent;
        }
    }
}
