using ProjectGu;
using ProjectGu.Jobs;
using RimWorld;
using Verse;

// Deterministic cultivation eligibility for native fixtures (convention, docs/VERIFICATION-TIERS.md "Reusable fixtures").
// Generated pawns start with random injuries and illnesses. A fixture that measures what an eligible cultivator does must
// make the pawn eligible first instead of relying on the roll; the gameplay interruption rules themselves stay untouched.
// The normalization only removes what the engine's medical-rest test reads (HealthAIUtility.ShouldSeekMedicalRest) and
// resets the needs and posture that Hediff_Aperture.InterruptionReason reads, then asserts the pawn is eligible.
public sealed partial class LiveLifecycleChecks
{
    private static void EnsureCultivationEligible(Pawn pawn, Hediff_Aperture aperture, string context)
    {
        var hediffs = pawn.health.hediffSet;
        string before = Hediff_Aperture.InterruptionReason(pawn);
        bool urgent = HealthAIUtility.ShouldSeekMedicalRestUrgent(pawn);
        bool needsTend = pawn.health.HasHediffsNeedingTend();
        bool healing = hediffs.HasTendedAndHealingInjury();
        bool immunizable = hediffs.HasImmunizableNotImmuneHediff();
        bool surgery = HealthAIUtility.ShouldHaveSurgeryDoneNow(pawn);
        // Exactly the hediffs the engine's predicates count: tendable now, a healing injury, a visible illness not yet immune.
        var removed = hediffs.hediffs.Where(h => h.TendableNow()
                || h is Hediff_Injury injury && injury.CanHealFromTending() && injury.Severity > 0f
                || h is not Hediff_Injury && h is not Hediff_MissingPart && h.Visible
                    && h.def.PossibleToDevelopImmunityNaturally() && !h.FullyImmune())
            .ToList();
        if (before != null || removed.Count > 0 || surgery || urgent)
            Report($"Fixture {context}: {pawn.LabelShort} before normalization interruption={before ?? "none"} urgent={urgent}"
                + $" needsTend={needsTend} tendedHealing={healing} immunizable={immunizable} surgery={surgery}; conditions=["
                + string.Join(", ", removed.Select(h => $"{h.def.defName}({h.Label}) on {h.Part?.Label ?? "whole body"}"
                    + $" severity={h.Severity:0.###} tended={h.IsTended()}")) + "]");

        foreach (var hediff in removed) pawn.health.RemoveHediff(hediff);
        pawn.health.surgeryBills?.Clear();
        if (pawn.Drafted) pawn.drafter.Drafted = false;
        if (pawn.needs.food != null) pawn.needs.food.CurLevelPercentage = 1;
        if (pawn.needs.rest != null) pawn.needs.rest.CurLevelPercentage = 1;

        Check(Hediff_Aperture.InterruptionReason(pawn) == null && !HealthAIUtility.ShouldSeekMedicalRest(pawn)
            && JobGiver_GuCultivate.CanCultivateNow(pawn, aperture),
            $"Fixture {context}: {pawn.LabelShort} meets the health and cultivation eligibility requirements"
            + $" (interruption={Hediff_Aperture.InterruptionReason(pawn) ?? "none"}; medicalRest={HealthAIUtility.ShouldSeekMedicalRest(pawn)})");
    }
}
