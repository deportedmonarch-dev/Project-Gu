using System;
using System.Collections.Generic;
using System.Linq;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Interface;
using ProjectGu.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Immortal
{
    public sealed partial class GuImmortalEnvironments
    {
        private List<GuAscensionSession> ascensions = new();
        private readonly Dictionary<Pawn, GuAscensionSession> ascensionByPawn = new(ReferenceEqualityComparer.Instance);
        private readonly List<GuAscensionSession> activeAscensions = new();

        internal GuAscensionSession AscensionFor(Pawn pawn) => pawn == null ? null : ascensionByPawn.GetValueOrDefault(pawn);

        internal static string AscensionRefusal(int rank, bool atPeak, bool immortal, bool ownsLand, bool breakthrough, int quality)
        {
            if (immortal || rank > GuPrimevalStock.RankCount) return "This cultivator has already become immortal.";
            if (ownsLand) return "This cultivator already owns a blessed land.";
            if (breakthrough) return "Finish or abandon the current breakthrough before ascending.";
            if (rank != GuPrimevalStock.RankCount || !atPeak) return "Ascension requires a Rank 5 Peak mortal aperture.";
            return quality < 1 ? "Ascension requires at least one point in each qi pool." : null;
        }

        internal string AscensionRefusal(AscensionContext context, AscensionAssessment assessment)
        {
            Pawn pawn = context.Pawn;
            if (AscensionFor(pawn) is { } session) return session.Label + " is already underway.";
            var aperture = GuApertureActions.FindAperture(pawn);
            string refusal = AscensionRefusal(aperture?.Rank ?? 0, aperture?.CultivationState.AtPeak == true, IsImmortal(pawn),
                FindOwnedBy(pawn) != null, aperture?.HasUnresolvedBreakthrough == true, assessment.ProjectedQuality);
            if (refusal != null) return refusal;
            if (Hediff_Aperture.InterruptionReason(pawn) is { } interruption)
                return $"The cultivator cannot channel now ({interruption}).";
            if (context.Map != pawn.Map || context.Tile != pawn.Tile || context.Cell is not { } cell
                || !cell.InBounds(pawn.Map) || !cell.Standable(pawn.Map)
                || (cell != pawn.Position && !pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some)))
                return "The chosen ascension site is no longer reachable.";
            return null;
        }

        internal bool TryCommitAscension(AscensionContext context, bool confirmedFatalRisk, out string reason)
        {
            var assessment = GuAscension.Assess(context);
            reason = AscensionRefusal(context, assessment);
            if (reason != null) return false;
            if (assessment.Risk == AscensionRiskBand.Extreme && !confirmedFatalRisk)
            {
                reason = "Conditions now carry a fatal risk. Review the warning before committing.";
                return false;
            }

            var pawn = context.Pawn;
            var aperture = GuApertureActions.FindAperture(pawn);
            var session = new GuAscensionSession
            {
                AttemptId = Guid.NewGuid().ToString("N"), Pawn = pawn, Tile = context.Tile, Map = context.Map,
                Cell = context.Cell.Value, ApertureLoadId = aperture.GetUniqueLoadID(), ApertureId = aperture.ApertureId,
                Site = GuLocation.Capture(context.Map, context.Cell.Value, null, GenTicks.TicksGame),
                Seed = Rand.Int, HumanAvailable = assessment.Human.Available,
                HeavenAvailable = assessment.Heaven.Available, EarthAvailable = assessment.Earth.Available,
                Physique = GuAscension.PhysiqueVolatility(GuAscension.Balance, aperture.HasExtremePhysique)
            };
            TrackAscension(session);
            if (pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDriver_GuAscension.Def, session.Cell))
                && pawn.CurJobDef == JobDriver_GuAscension.Def) return true;
            RemoveAscension(session);
            reason = "The cultivator could not start channeling at the chosen site.";
            return false;
        }

        internal void TrackAscension(GuAscensionSession session)
        {
            ascensions.Add(session);
            ascensionByPawn.Add(session.Pawn, session);
            if (session.Phase == AscensionPhase.Pending) pendingAscensions.Add(session);
            else activeAscensions.Add(session);
        }

        private void RemoveAscension(GuAscensionSession session)
        {
            ascensions.Remove(session);
            ascensionByPawn.Remove(session.Pawn);
            activeAscensions.Remove(session);
            pendingAscensions.Remove(session);
        }

        internal bool DiscardShattering(Pawn pawn)
        {
            if (AscensionFor(pawn) is not { Phase: AscensionPhase.Shattering } session) return false;
            RemoveAscension(session);
            return true;
        }

        internal void CancelShattering(Pawn pawn, bool playerCanceled = false)
        {
            if (!DiscardShattering(pawn)) return;
            if (playerCanceled && pawn.CurJobDef == JobDriver_GuAscension.Def)
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
            Messages.Message($"{pawn.LabelShortCap}'s ascension ended before the aperture shattered.",
                pawn, MessageTypeDefOf.NeutralEvent, false);
        }

        internal void AdvanceShattering(GuAscensionSession session)
        {
            if (session.Phase != AscensionPhase.Shattering || session.Pawn.Position != session.Cell) return;
            var aperture = GuApertureActions.FindAperture(session.Pawn);
            if (aperture?.GetUniqueLoadID() != session.ApertureLoadId || aperture.HasUnresolvedBreakthrough
                || FindOwnedBy(session.Pawn) != null || Hediff_Aperture.InterruptionReason(session.Pawn) != null)
            {
                CancelShattering(session.Pawn);
                return;
            }
            session.ShatteringTicks++;
            session.AbsorbQi();
            if (session.ShatteringTicks < GuAscensionSession.ShatteringDuration) return;

            session.LastHealth = CurrentHealth(session.Pawn);
            session.Phase = AscensionPhase.Balancing;
            FinishApertureDestruction(session);
        }

        internal void FinishApertureDestruction(GuAscensionSession session)
        {
            if (session.Phase != AscensionPhase.Balancing || session.ApertureDestroyed) return;
            var aperture = session.Pawn.health.hediffSet.hediffs.OfType<Hediff_Aperture>()
                .FirstOrDefault(hediff => hediff.GetUniqueLoadID() == session.ApertureLoadId);
            if (!session.TryDestroyAperture(() => aperture == null || aperture.RemoveForCommittedAscension())) return;
            GuAscension.ConsumeEnvironmentalQi(new(session.Pawn, session.Tile, session.Map, session.Cell),
                session.HeavenAbsorbed, session.EarthAbsorbed);
            if (session.Pawn.Faction == Faction.OfPlayer)
                Messages.Message($"{session.Pawn.LabelShortCap}'s mortal aperture has shattered. There is no turning back.",
                    session.Pawn, MessageTypeDefOf.CautionInput, historical: true);
        }

        private static float CurrentHealth(Pawn pawn) => pawn.Dead ? 0f : pawn.health.summaryHealth.SummaryHealthPercent;

        private void TickAscensions()
        {
            TickPendingAscensions();
            for (int i = activeAscensions.Count - 1; i >= 0; i--)
            {
                var session = activeAscensions[i];
                var pawn = session.Pawn;
                if (session.Phase == AscensionPhase.Shattering)
                {
                    if (pawn.Map != session.Map || pawn.CurJobDef != JobDriver_GuAscension.Def) CancelShattering(pawn);
                    continue;
                }

                FinishApertureDestruction(session);
                if (!session.ApertureDestroyed) continue;
                session.BalancingTicks++;
                if (session.BalancingTicks % 30 == 0)
                    session.SampleHealth(CurrentHealth(pawn), GuAscension.Balance);
                if (session.BalancingTicks >= GuAscensionSession.BalancingDuration)
                {
                    session.Resolve(GuAscension.Balance);
                    session.Phase = AscensionPhase.Pending;
                    activeAscensions.RemoveAt(i);
                    session.ResolveAfterTick = GenTicks.TicksGame + 60;
                    pendingAscensions.Add(session);
                }
                else if (pawn.IsHashIntervalTick(60) && pawn.Map == session.Map && pawn.CurJobDef != JobDriver_GuAscension.Def
                    && Hediff_Aperture.InterruptionReason(pawn) == null && pawn.jobs.IsCurrentJobPlayerInterruptible()
                    && session.Cell.Standable(pawn.Map) && pawn.CanReach(session.Cell, PathEndMode.OnCell, Danger.Some))
                {
                    pawn.jobs.StartJob(JobMaker.MakeJob(JobDriver_GuAscension.Def, session.Cell), JobCondition.InterruptOptional);
                }
            }
        }

        private void ExposeAscensions()
        {
            Scribe_Collections.Look(ref ascensions, "guImmortalAscensionSessions", LookMode.Deep);
            Scribe_Collections.Look(ref ascensionReceipts, "guImmortalAscensionReceipts", LookMode.Value);
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            ascensions ??= new();
            ascensionReceipts ??= new();
            ascensionByPawn.Clear();
            activeAscensions.Clear();
            pendingAscensions.Clear();
            foreach (var session in ascensions)
            {
                if (session?.Pawn == null || !ascensionByPawn.TryAdd(session.Pawn, session)) continue;
                if (session.Phase != AscensionPhase.Pending) activeAscensions.Add(session);
                else if (session.Outcome != AscensionOutcome.Unresolved) pendingAscensions.Add(session);
            }
        }
    }
}
