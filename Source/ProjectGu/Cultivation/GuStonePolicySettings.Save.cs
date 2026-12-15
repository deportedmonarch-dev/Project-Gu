using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ProjectGu.Cultivation
{
    internal sealed partial class GuStonePolicySettings : IExposable
    {
        private const int CurrentVersion = 1;
        private List<GuStonePolicyRow> rowsToLoad;

        public void ExposeData()
        {
            int version = CurrentVersion;
            int reserve = TreasuryReserve;
            Scribe_Values.Look(ref version, "guCultivationStonePolicySchema", forceSave: true);
            Scribe_Values.Look(ref reserve, "guCultivationTreasuryReserve");
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                int day = GuStoneAbsorption.Day;
                var rows = pawns.Values.Where(row => row.Settings != GuPawnStoneSettings.Default || row.Day == day)
                    .OrderBy(row => row.PawnId, StringComparer.Ordinal).ToList();
                if (rows.Count != 0) Scribe_Collections.Look(ref rows, "guCultivationStonePolicyRows", LookMode.Deep);
                return;
            }

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (version != CurrentVersion || reserve < 0) throw new InvalidOperationException("Invalid cultivation resource policy save.");
                TreasuryReserve = reserve;
            }
            Scribe_Collections.Look(ref rowsToLoad, "guCultivationStonePolicyRows", LookMode.Deep);
            if (Scribe.mode != LoadSaveMode.ResolvingCrossRefs || rowsToLoad is not { Count: > 0 }) return;
            // The engine has loaded every Pawn here, including pawns inside holders that are not map-indexed yet.
            var pawnIds = Scribe.loader.crossRefs.crossReferencingExposables.OfType<Pawn>()
                .Select(pawn => pawn.GetUniqueLoadID()).ToHashSet(StringComparer.Ordinal);
            int unresolved = 0;
            foreach (var row in rowsToLoad)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.PawnId) || !row.Settings.IsValid
                    || row.Day < -1 || row.Spent < 0)
                    throw new InvalidOperationException("Invalid cultivation resource policy row.");
                if (!pawnIds.Contains(row.PawnId))
                {
                    unresolved++;
                    continue;
                }
                if (!pawns.TryAdd(row.PawnId, row))
                    throw new InvalidOperationException("Duplicate cultivation resource policy row.");
            }
            if (unresolved > 0) Log.Message($"[Project Gu] Dropped {unresolved} cultivation stone policy row(s) for unresolved pawns.");
            rowsToLoad = null;
        }

        internal sealed partial class GuStonePolicyRow : IExposable
        {
            public void ExposeData()
            {
                bool allowed = Settings.Allowed, automatic = Settings.Automatic;
                int budget = Settings.DailyLimit, protect = Settings.ProtectFromSlot;
                var order = Settings.SpendOrder;
                Scribe_Values.Look(ref PawnId, "guCultivationPolicyPawn");
                Scribe_Values.Look(ref allowed, "guCultivationStoneAllowed", true);
                Scribe_Values.Look(ref automatic, "guCultivationStoneAutomatic", true);
                Scribe_Values.Look(ref budget, "guCultivationStoneDailyBudget", -1);
                Scribe_Values.Look(ref protect, "guCultivationProtectQuality", -1);
                Scribe_Values.Look(ref order, "guCultivationSpendOrder");
                Scribe_Values.Look(ref Day, "guCultivationLastStoneDay", -1);
                Scribe_Values.Look(ref Spent, "guCultivationStonesSpent");
                if (Scribe.mode == LoadSaveMode.LoadingVars) Settings = new(allowed, automatic, budget, protect, order);
            }
        }
    }
}
