using System;
using Verse;

namespace ProjectGu.Cultivation
{
    /// <summary>
    /// Additive mortal aperture child guCultivationBreakthrough. An absent child represents full integrity and no
    /// attempt. The aperture retains authority over aptitude, stock and wall nourishment through its existing keys.
    /// </summary>
    internal sealed class GuBreakthroughSave : IExposable
    {
        internal const string ScribeKey = "guCultivationBreakthrough";
        internal const int CurrentVersion = 1;
        internal double Integrity = 1;
        internal GuBreakthroughAttemptSave Attempt;

        public void ExposeData()
        {
            int version = CurrentVersion;
            Scribe_Values.Look(ref version, "guCultivationBreakthroughSchema", forceSave: true);
            Scribe_Values.Look(ref Integrity, "guCultivationApertureIntegrity", 1);
            if (Scribe.mode == LoadSaveMode.LoadingVars && (version != CurrentVersion
                || !double.IsFinite(Integrity) || Integrity is < 0 or > 1))
                throw new InvalidOperationException("Invalid breakthrough save schema or aperture integrity.");
            Scribe_Deep.Look(ref Attempt, "guCultivationBreakthroughAttempt");
        }
    }

    /// <summary>
    /// One attempt with its settled phase, preparation and debit ledger. Raw essence spent is in I1 units. The source
    /// rank and stage identify the wall being assaulted. Preparation allows stone use subject to the live I8 policy.
    /// Native job reservations remain job data. The terminal outcome guards against committing an attempt twice.
    /// </summary>
    internal sealed class GuBreakthroughAttemptSave : IExposable
    {
        internal GuCultivationSessionSnapshot Session;
        internal int SourceRank;
        internal GuMinorStage SourceStage;
        internal string MethodId;
        internal bool AllowStones;
        internal long EssenceSpentUnits;
        internal int StonesSpent;
        internal double BestProgress;
        internal int LastImprovementTick;
        internal double StoneEssenceAllowance;

        internal bool Unresolved => Session.Status is GuCultivationSessionStatus.Active or GuCultivationSessionStatus.Paused;

        internal static bool CanStart(GuBreakthroughAttemptSave previous) => previous?.Unresolved != true;

        public void ExposeData()
        {
            var (pawnId, attemptId, processId, phaseId, status, progress, required, started, settled, outcome, reason) = Session;
            Scribe_Values.Look(ref pawnId, "guCultivationSessionPawn");
            Scribe_Values.Look(ref attemptId, "guCultivationSessionAttempt");
            Scribe_Values.Look(ref processId, "guCultivationSessionProcess");
            Scribe_Values.Look(ref phaseId, "guCultivationSessionPhase");
            Scribe_Values.Look(ref status, "guCultivationSessionStatus");
            Scribe_Values.Look(ref progress, "guCultivationSessionProgress");
            Scribe_Values.Look(ref required, "guCultivationSessionRequired");
            Scribe_Values.Look(ref started, "guCultivationSessionStartedTick");
            Scribe_Values.Look(ref settled, "guCultivationSessionSettledTick");
            Scribe_Values.Look(ref outcome, "guCultivationSessionOutcome");
            Scribe_Values.Look(ref reason, "guCultivationSessionReason");
            Scribe_Values.Look(ref SourceRank, "guCultivationBreakthroughSourceRank");
            Scribe_Values.Look(ref SourceStage, "guCultivationBreakthroughSourceStage");
            Scribe_Values.Look(ref MethodId, "guCultivationBreakthroughMethod");
            Scribe_Values.Look(ref AllowStones, "guCultivationBreakthroughAllowStones");
            Scribe_Values.Look(ref EssenceSpentUnits, "guCultivationBreakthroughEssenceSpent");
            Scribe_Values.Look(ref StonesSpent, "guCultivationBreakthroughStonesSpent");
            Scribe_Values.Look(ref BestProgress, "guCultivationBreakthroughBestProgress");
            Scribe_Values.Look(ref LastImprovementTick, "guCultivationBreakthroughLastImprovementTick");
            Scribe_Values.Look(ref StoneEssenceAllowance, "guCultivationBreakthroughStoneAllowance");
            if (Scribe.mode == LoadSaveMode.LoadingVars)
                Session = new(pawnId, attemptId, processId, phaseId, status, progress, required, started, settled, outcome, reason);
        }
    }
}
