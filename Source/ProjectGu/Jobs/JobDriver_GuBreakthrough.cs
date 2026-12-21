using System.Collections.Generic;
using ProjectGu.Cultivation;
using ProjectGu.Interface;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectGu.Jobs
{
    public sealed class JobGiver_GuBreakthrough : ThinkNode_JobGiver
    {
        internal static JobDef AssaultJob => DefDatabase<JobDef>.GetNamedSilentFail("GU_AssaultRankWall");
        internal static JobDef StoneJob => DefDatabase<JobDef>.GetNamedSilentFail("GU_BreakthroughStone");

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!pawn.IsColonistPlayerControlled
                || GuApertureActions.FindAperture(pawn) is not { HasUnresolvedBreakthrough: true } aperture
                || AssaultJob == null || Hediff_Aperture.InterruptionReason(pawn) != null) return null;
            if (aperture.BreakthroughStoneReady && FindStone(pawn) is { } stone && StoneJob is { } stoneJob)
            {
                var absorption = JobMaker.MakeJob(stoneJob, stone);
                absorption.count = 1;
                return absorption;
            }
            return JobMaker.MakeJob(AssaultJob);
        }

        internal static Thing FindStone(Pawn pawn)
        {
            if (GuStoneAbsorption.StoneDef is not { } def || !GuStoneAbsorption.CanDrawFromReserve(pawn.Map, carried: false)) return null;
            return GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(def), PathEndMode.Touch,
                TraverseParms.For(pawn, Danger.Some), 60, stone => GuStoneAbsorption.StackRefusal(pawn, stone, manual: true, carried: false) == null);
        }
    }

    public sealed class JobDriver_GuBreakthrough : JobDriver
    {
        private string attemptId;
        private Hediff_Aperture aperture;

        private bool TryBind()
        {
            aperture ??= GuApertureActions.FindAperture(pawn);
            if (aperture?.Breakthrough is not { Status: GuCultivationSessionStatus.Active or GuCultivationSessionStatus.Paused } session
                || (attemptId != null && attemptId != session.AttemptId) || !pawn.health.hediffSet.hediffs.Contains(aperture)) return false;
            attemptId = session.AttemptId;
            return true;
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // Only the autonomous job giver targets the cultivator when proposing a new attempt.
            return job.targetA.Pawn == pawn ? CanStartAutonomousAssault() : TryBind();
        }

        private bool CanStartAutonomousAssault()
        {
            aperture = GuApertureActions.FindAperture(pawn);
            return JobGiver_GuCultivate.CanCultivateNow(pawn, aperture)
                && Cultivation.GuCultivationRules.Permits(pawn, Cultivation.GuCultivationOperation.Breakthrough, aperture: aperture)
                && aperture.AutonomousBreakthroughRefusal() == null;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddFinishAction(_ =>
            {
                if (job.targetA.Pawn != pawn && TryBind()) aperture.InterruptAssault(Hediff_Aperture.InterruptionReason(pawn) ?? "interrupted");
            });
            var assault = ToilMaker.MakeToil("GuAssaultRankWall");
            assault.defaultCompleteMode = ToilCompleteMode.Never;
            assault.socialMode = RandomSocialMode.Off;
            assault.initAction = () =>
            {
                if (job.targetA.Pawn == pawn)
                {
                    if (!CanStartAutonomousAssault() || !aperture.TryStartBreakthrough(allowStones: false))
                    {
                        EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    job.SetTarget(TargetIndex.A, LocalTargetInfo.Invalid);
                    TryBind();
                }
                pawn.pather.StopDead();
            };
            assault.tickAction = () =>
            {
                if (!TryBind() || !aperture.TickAssault())
                {
                    EndJobWith(JobCondition.Succeeded);
                    return;
                }
                if (!pawn.IsHashIntervalTick(85) || pawn.Map != Find.CurrentMap || pawn.Position.Fogged(pawn.Map)) return;
                float cracks = CrackFraction();
                FleckMaker.ThrowDustPuffThick(pawn.DrawPos, pawn.Map, 0.45f + cracks * 0.45f,
                    Color.Lerp(new Color(0.5f, 0.85f, 0.94f), new Color(1f, 0.75f, 0.35f), cracks));
                FleckMaker.ThrowMicroSparks(pawn.DrawPos, pawn.Map);
            };
            assault.WithProgressBar(TargetIndex.None, CrackFraction, offsetZ: 0.95f, alwaysShow: true);
            yield return assault;
        }

        private float CrackFraction() => aperture?.Breakthrough is { RequiredProgress: > 0 } session
            ? Mathf.Clamp01((float)(session.Progress / session.RequiredProgress)) : 0;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref attemptId, "guCultivationAssaultJobAttempt");
        }
    }
}
