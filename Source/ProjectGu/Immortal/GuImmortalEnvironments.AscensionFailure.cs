using RimWorld;
using Verse;

namespace ProjectGu.Immortal
{
    public sealed partial class GuImmortalEnvironments
    {
        private bool TryResolveFailedAscension(GuAscensionSession session, GuIndividualRegistry registry)
        {
            if (!registry.TryReleaseAscensionCustody(session, out int released, out int stored)) return false;
            var pawn = session.Pawn;
            bool notify = pawn.Faction == Faction.OfPlayer;
            bool catastrophic = session.Outcome is AscensionOutcome.Catastrophe or AscensionOutcome.Death;
            string injury = pawn.Dead ? null : ApplyAscensionBruise(pawn, catastrophic ? 18f : 6f);
            CompleteAscension(session);
            if (session.Outcome == AscensionOutcome.Death && !pawn.Dead) pawn.Kill(null);

            if (notify)
            {
                string aftermath = pawn.Dead ? $"{pawn.LabelShortCap} died."
                    : $"{pawn.LabelShortCap} survived as a mortal without an aperture.";
                if (injury != null) aftermath += $" Injury: {injury}.";
                string custody = $"Gu released at the site: {released}.\nGu held at the site for recovery: {stored}.";
                Verse.Find.LetterStack.ReceiveLetter(catastrophic ? "Ascension catastrophe" : "Ascension failed",
                    $"{aftermath}\n\nMortal cultivation was lost. No blessed land formed.\n\n{custody}",
                    LetterDefOf.NegativeEvent, pawn.Dead ? new LookTargets(pawn.Corpse) : new LookTargets(pawn));
            }
            return true;
        }

        private static string ApplyAscensionBruise(Pawn pawn, float severity)
        {
            var core = pawn.RaceProps.body.corePart;
            var health = pawn.health;
            var bruise = DefDatabase<HediffDef>.GetNamed("Bruise");
            float safeSeverity = System.Math.Min(severity, health.hediffSet.GetPartHealth(core) - 1f);
            while (safeSeverity >= 1f)
            {
                var injury = HediffMaker.MakeHediff(bruise, pawn, core);
                injury.Severity = safeSeverity;
                bool downingCouldKill = pawn.kindDef.forceDeathOnDowned
                    || (bruise.canApplyDodChanceForCapacityChanges && pawn.Faction != Faction.OfPlayer);
                if (!health.WouldDieAfterAddingHediff(injury)
                    && (!downingCouldKill || !health.WouldBeDownedAfterAddingHediff(injury)))
                {
                    health.AddHediff(injury, core);
                    return $"{injury.Label} ({safeSeverity:0.#})";
                }
                safeSeverity *= 0.5f;
            }
            return null;
        }
    }
}
