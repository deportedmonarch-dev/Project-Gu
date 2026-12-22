using System.Collections.Generic;
using ProjectGu.Cultivation;
using ProjectGu.Progression;
using RimWorld;
using Verse;

namespace ProjectGu
{
    public partial class GuWorldComponent
    {
        private GuCultivationSave cultivation = new();
        private bool cultivationPaceNoticePending;

        internal GuCultivationSave Cultivation => cultivation;
        public IGuCultivationPacing CultivationPacing => cultivation.Pacing;
        public IGuPersonalProgressionStore PersonalProgression => cultivation.Progression;

        /// <summary>Optional I8 authorization provider. The default allows otherwise eligible resource use.</summary>
        public IGuCultivationResourcePolicy CultivationResourcePolicy { get; set; }

        /// <summary>
        /// CM1-1 optional external authority (for example Society Core) consulted after Project GU's own rules; both must permit
        /// an action. Not saved: the providing mod registers it each session. Null applies Project GU's rules alone.
        /// </summary>
        public IGuCultivationAuthority CultivationAuthority { get; set; }

        /// <summary>
        /// CM-1 migration for saves written before cultivation policies existed: every pawn's legacy per-aperture flags and
        /// stone row become overrides of the mortal default policy, so effective settings are unchanged. Runs once per load.
        /// </summary>
        private void MigrateCultivationPolicies()
        {
            // Every aperture hediff loaded with this game (any pawn: mapped, world, caravan, dead), noted during Scribe load.
            var loaded = TakePolicyMigrationApertures(game);
            var policies = cultivation?.Policies;
            if (policies is not { MigrationPending: true }) return;
            var flags = new List<GuLegacyCultivationFlags>();
            int failed = 0;
            foreach (var aperture in loaded)
            {
                try
                {
                    // A pawn with more than one aperture has no usable aperture (FindAperture), so it keeps the defaults.
                    if (aperture?.pawn != null && Interface.GuApertureActions.FindAperture(aperture.pawn) == aperture)
                        flags.Add(aperture.LegacyCultivationFlags);
                }
                catch (System.Exception error)
                {
                    if (failed++ == 0) Log.Error($"[Project Gu] Could not read a pawn's legacy cultivation settings; it uses the defaults. {error}");
                }
            }
            // Always completes, so the save never stays in the pending state (which cannot be saved).
            int rows = policies.CompleteMigration(flags);
            Log.Message($"[Project Gu] Cultivation policies created from existing settings: {flags.Count} aperture(s), "
                + $"{rows} individual setting row(s)" + (failed > 0 ? $", {failed} unreadable pawn(s)." : "."));
        }

        /// <summary>
        /// CM-1 S4 migration: a feeding switch turned off per cultivator before S4 becomes that cultivator's individual setting, in
        /// their current category, so nobody's feeding changes. Runs once both the identity store and the policies are ready;
        /// until then the old switches keep applying. Ids without a cultivator never fed anything, so nothing is lost with them.
        /// </summary>
        private void MigrateAutoFeeding()
        {
            if (store == null || !componentLoaded || cultivation?.Policies is not { MigrationPending: false } policies
                || game?.GetComponent<Sustenance.GuSustenanceComponent>() is not { } sustenance) return;
            var disabled = sustenance.TakeLegacyAutoTendDisabled();
            if (disabled.Count == 0) return;
            int kept = 0;
            foreach (string id in disabled)
            {
                if (id == null || !store.ById.TryGetValue(id, out var record) || string.IsNullOrWhiteSpace(record.PawnLoadId)) continue;
                policies.SetIndividualAutoFeed(record.PawnLoadId, GuCultivationRules.CategoryOf(record.Pawn), false);
                kept++;
            }
            Log.Message($"[Project Gu] Automatic Gu feeding is now part of the cultivation policies: {kept} cultivator(s) keep it off as an "
                + "individual setting" + (kept < disabled.Count ? $"; {disabled.Count - kept} entry(ies) had no cultivator." : "."));
        }

        private void SendCultivationPaceNotice()
        {
            if (!cultivationPaceNoticePending || Find.LetterStack == null) return;
            Find.LetterStack.ReceiveLetter("Cultivation pacing",
                "This colony now uses Accelerated cultivation pacing. Cultivators keep their rank, stage, essence and accumulated wall nourishment. "
                + "You can change the colony's pace in the Aperture tab.", LetterDefOf.NeutralEvent);
            cultivationPaceNoticePending = false;
        }
    }
}
