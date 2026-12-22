using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ProjectGu.Immortal
{
    public sealed partial class GuImmortalEnvironments
    {
        private const int AscensionReceiptLimit = 64;
        private List<string> ascensionReceipts = new();
        private readonly List<GuAscensionSession> pendingAscensions = new();
        private bool resolvingAscension;

        private static HediffDef ImmortalCultivatorDef => DefDatabase<HediffDef>.GetNamed("GU_ImmortalCultivator");

        internal static bool IsImmortal(Pawn pawn) =>
            pawn?.health.hediffSet.HasHediff(ImmortalCultivatorDef) == true;

        internal bool TryPrepareAscensionLand(GuAscensionSession session, out GuImmortalEnvironmentRecord land)
        {
            land = null;
            if (AscensionFor(session?.Pawn) != session || session is not
                { Phase: AscensionPhase.Pending, Outcome: AscensionOutcome.Success, ApertureDestroyed: true }) return false;
            land = Record(new(session.AttemptId));
            if (land != null) return land.Owner == session.Pawn;
            var grade = GuAscension.GradeForQuality(GuAscension.Balance, session.Quality);
            if (grade == null) return false;

            var formation = new GuImmortalFormation(session.Seed, grade.grade, 1d, grade.baseTimeFlow);
            bool created = TryCreate(session.Pawn, formation, _ => grade.springReserve, out var environment, out _, session.AttemptId, grade);
            land = environment as GuImmortalEnvironmentRecord;
            return created;
        }

        internal bool TryResolveSuccessfulAscension(GuAscensionSession session)
            => session?.Outcome == AscensionOutcome.Success && TryResolveAscension(session);

        internal bool TryResolveAscension(GuAscensionSession session)
        {
            if (session?.AttemptId == null || resolvingAscension) return false;
            if (ascensionReceipts.Contains(session.AttemptId) || (session.Outcome == AscensionOutcome.Success && AscensionFor(session.Pawn) == null
                && Record(new(session.AttemptId)) is { AscensionCustodyCommitted: true })) return true;
            if (AscensionFor(session.Pawn) != session || session is not
                { Phase: AscensionPhase.Pending, ApertureDestroyed: true, Outcome: not AscensionOutcome.Unresolved }) return false;
            var registry = Current.Game?.GetComponent<GuIndividualRegistry>();
            if (registry == null) return false;

            resolvingAscension = true;
            try
            {
                if (session.Outcome != AscensionOutcome.Success)
                    return TryResolveFailedAscension(session, registry);
                if (!TryPrepareAscensionLand(session, out var land) || !registry.TryTransferAscensionCustody(session, land)) return false;
                if (!IsImmortal(session.Pawn)) session.Pawn.health.AddHediff(ImmortalCultivatorDef);
                Current.Game.GetComponent<GuWorldComponent>()?.Cultivation?.Policies?.CarryFeedingChoiceToImmortal(session.Pawn.GetUniqueLoadID());
                CompleteAscension(session);
                if (session.Pawn.Faction == Faction.OfPlayer)
                {
                    Verse.Find.LetterStack.ReceiveLetter("Ascension succeeded", $"{session.Pawn.LabelShortCap} has become an immortal.\n\n"
                        + $"Blessed land grade: {land.Grade}\nSize: {land.MapSize} × {land.MapSize}\n"
                        + $"Time flow: {land.EffectiveTimeFlow:0.##}×\nStarting green grape essence: {land.StartingGreenGrapeEssence}",
                        LetterDefOf.PositiveEvent, session.Pawn);
                }
                return true;
            }
            finally { resolvingAscension = false; }
        }

        private void CompleteAscension(GuAscensionSession session)
        {
            RemoveAscension(session);
            ascensionReceipts.Add(session.AttemptId);
            if (ascensionReceipts.Count > AscensionReceiptLimit) ascensionReceipts.RemoveAt(0);
        }

        private void TickPendingAscensions()
        {
            foreach (var session in pendingAscensions)
            {
                if (!session.Pawn.IsHashIntervalTick(60) || GenTicks.TicksGame < session.ResolveAfterTick) continue;
                TryResolveAscension(session);
                break;
            }
        }
    }
}
