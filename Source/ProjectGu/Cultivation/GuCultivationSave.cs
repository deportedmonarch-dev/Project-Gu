using System;
using ProjectGu.Progression;
using Verse;

namespace ProjectGu.Cultivation
{
    /// <summary>The per-save cultivation settings and separately versioned personal progression store.</summary>
    internal sealed class GuCultivationSave : IExposable
    {
        private GuCultivationPacing pacing = new();
        private GuPersonalProgressionStore progression = new();
        private GuCultivationPolicies policies = new();
        private GuStonePolicySettings stones = new();

        public GuCultivationSave() => stones.Policies = policies;

        internal GuCultivationPacing Pacing => pacing;
        internal IGuPersonalProgressionStore Progression => progression;
        internal GuStonePolicySettings Stones => stones;
        /// <summary>CM-1: the single authority for every cultivator's cultivation settings.</summary>
        internal GuCultivationPolicies Policies => policies;

        public void ExposeData()
        {
            Scribe_Deep.Look(ref pacing, "guCultivationPacing");
            Scribe_Deep.Look(ref progression, "guProgressionStore");
            // Policies load before the stone ledger so that schema 1 stone rows can hand their preferences over for migration.
            Scribe_Deep.Look(ref policies, "guCultivationPolicies");
            if (Scribe.mode == LoadSaveMode.LoadingVars && policies == null) policies = GuCultivationPolicies.PendingMigration();
            Scribe_Deep.Look(ref stones, "guCultivationStonePolicy");
            if (Scribe.mode == LoadSaveMode.LoadingVars && stones != null) stones.Policies = policies;
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            pacing ??= new();
            progression ??= new();
            policies ??= GuCultivationPolicies.PendingMigration();
            stones ??= new();
            stones.Policies = policies;
        }
    }

    internal sealed class GuCultivationPacing : IGuCultivationPacing, IExposable
    {
        private const int CurrentVersion = 1;
        private GuCultivationPace pace;
        private int customPercent = 100;

        public GuCultivationPace Pace => pace;
        internal int CustomPercent => customPercent;

        internal bool TrySetPace(GuCultivationPace selection, int percent = 100)
        {
            if (!Enum.IsDefined(selection)) return false;
            if (selection == GuCultivationPace.Custom)
            {
                var def = GuCultivationWallDef.Current;
                if (def == null || percent < def.customMinimumPercent || percent > def.customMaximumPercent) return false;
                customPercent = percent;
            }
            pace = selection;
            return true;
        }

        public bool TryGetWallGoal(GuCultivationState state, out long nourishmentUnits)
        {
            var def = GuCultivationWallDef.Current;
            if (def == null)
            {
                nourishmentUnits = 0;
                return false;
            }
            int percent = pace switch
            {
                GuCultivationPace.CanonInspired => def.canonInspiredPercent,
                GuCultivationPace.Custom => customPercent,
                _ => 100
            };
            return def.TryGetWallGoal(state, percent, out nourishmentUnits);
        }

        public void ExposeData()
        {
            int version = CurrentVersion;
            Scribe_Values.Look(ref version, "guCultivationPacingSchema", forceSave: true);
            Scribe_Values.Look(ref pace, "guCultivationPace");
            Scribe_Values.Look(ref customPercent, "guCultivationCustomPercent", 100);
            if (Scribe.mode == LoadSaveMode.LoadingVars && (version != CurrentVersion || !Enum.IsDefined(pace) || customPercent <= 0))
                throw new InvalidOperationException("Invalid cultivation pacing schema or settings.");
        }
    }
}
