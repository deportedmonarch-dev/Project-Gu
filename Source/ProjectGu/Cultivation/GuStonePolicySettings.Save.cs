using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ProjectGu.Cultivation
{
    internal sealed partial class GuStonePolicySettings : IExposable
    {
        /// <summary>Schema 2 (CM-1): rows hold only the daily ledger. Schema 1 rows also held preferences, now migrated.</summary>
        private const int CurrentVersion = 2;
        private const int LegacyVersion = 1;
        private List<GuStonePolicyRow> rowsToLoad;
        private int loadedVersion = CurrentVersion;

        public void ExposeData()
        {
            int version = CurrentVersion;
            int reserve = TreasuryReserve;
            Scribe_Values.Look(ref version, "guCultivationStonePolicySchema", forceSave: true);
            Scribe_Values.Look(ref reserve, "guCultivationTreasuryReserve");
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                int day = GuStoneAbsorption.Day;
                var rows = pawns.Values.Where(row => row.Day == day && row.Spent > 0)
                    .OrderBy(row => row.PawnId, StringComparer.Ordinal).ToList();
                if (rows.Count != 0) Scribe_Collections.Look(ref rows, "guCultivationStonePolicyRows", LookMode.Deep);
                return;
            }

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (version is not (CurrentVersion or LegacyVersion) || reserve < 0)
                    throw new InvalidOperationException("Invalid cultivation resource policy save.");
                loadedVersion = version;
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
                if (row == null || string.IsNullOrWhiteSpace(row.PawnId) || row.LegacySettings is { IsValid: false }
                    || row.Day < -1 || row.Spent < 0)
                    throw new InvalidOperationException("Invalid cultivation resource policy row.");
                if (!pawnIds.Contains(row.PawnId))
                {
                    unresolved++;
                    continue;
                }
                if (!pawns.TryAdd(row.PawnId, row))
                    throw new InvalidOperationException("Duplicate cultivation resource policy row.");
                if (loadedVersion == LegacyVersion && row.LegacySettings is { } legacy) policies.NoteLegacyStone(row.PawnId, legacy);
                row.LegacySettings = null;
            }
            if (unresolved > 0) Log.Message($"[Project Gu] Dropped {unresolved} cultivation stone policy row(s) for unresolved pawns.");
            rowsToLoad = null;
        }

        internal sealed partial class GuStonePolicyRow : IExposable
        {
            public void ExposeData()
            {
                Scribe_Values.Look(ref PawnId, "guCultivationPolicyPawn");
                Scribe_Values.Look(ref Day, "guCultivationLastStoneDay", -1);
                Scribe_Values.Look(ref Spent, "guCultivationStonesSpent");
                if (Scribe.mode != LoadSaveMode.LoadingVars) return;
                // Schema 1 preference keys stay readable for migration; schema 2 never writes them.
                var defaults = GuPawnStoneSettings.Default;
                bool allowed = defaults.Allowed, automatic = defaults.Automatic;
                int budget = defaults.DailyLimit, protect = defaults.ProtectFromSlot;
                var order = defaults.SpendOrder;
                Scribe_Values.Look(ref allowed, "guCultivationStoneAllowed", true);
                Scribe_Values.Look(ref automatic, "guCultivationStoneAutomatic", true);
                Scribe_Values.Look(ref budget, "guCultivationStoneDailyBudget", -1);
                Scribe_Values.Look(ref protect, "guCultivationProtectQuality", -1);
                Scribe_Values.Look(ref order, "guCultivationSpendOrder");
                LegacySettings = new(allowed, automatic, budget, protect, order);
            }
        }
    }
}
