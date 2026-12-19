using System.Collections.Generic;
using ProjectGu.Cultivation;
using ProjectGu.Interface;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectGu.Jobs
{
    public sealed class JobDriver_GuAbsorbPrimevalStone : JobDriver
    {
        private const TargetIndex Stone = TargetIndex.A;
        private const TargetIndex Spot = TargetIndex.B;
        private bool ForBreakthrough => job.def == JobGiver_GuBreakthrough.StoneJob;
        private bool ManualAllocation => ForBreakthrough || job.playerForced;
        private bool ScheduledCultivation => job.targetC.Pawn == pawn;
        private string breakthroughAttemptId;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (ScheduledCultivation && !CanCultivateNow()) return false;
            if (ForBreakthrough)
            {
                var aperture = GuApertureActions.FindAperture(pawn);
                if (aperture?.BreakthroughStoneReady != true) return false;
                string activeAttemptId = aperture.Breakthrough?.AttemptId;
                if (breakthroughAttemptId != null && breakthroughAttemptId != activeAttemptId) return false;
                breakthroughAttemptId = activeAttemptId;
            }
            return GuStoneAbsorption.Refusal(pawn, job.GetTarget(Stone).Thing, ManualAllocation, carried: false) == null
                && pawn.Reserve(job.GetTarget(Stone), job, 1, 1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => !GuStoneAbsorption.CanHandleStones(pawn));
            if (ScheduledCultivation) this.FailOn(() => pawn.IsHashIntervalTick(30) && !CanCultivateNow());
            if (ForBreakthrough) this.FailOn(() => Hediff_Aperture.InterruptionReason(pawn) != null || BreakthroughAperture() == null);
            var approach = Toils_Goto.GotoThing(Stone, PathEndMode.Touch);
            approach.FailOnDespawnedNullOrForbidden(Stone);
            approach.FailOnBurningImmobile(Stone);
            yield return approach;

            yield return Toils_Haul.StartCarryThing(Stone, failIfStackCountLessThanJobCount: true);
            yield return Toils_General.Do(FindSeatOrSpot);
            yield return Toils_Goto.GotoCell(Spot, PathEndMode.OnCell);

            int duration = GuStoneAbsorptionDef.Current?.absorptionTicks ?? 1;
            var absorb = Toils_General.Wait(duration);
            absorb.socialMode = RandomSocialMode.Off;
            absorb.FailOn(() => !IsHoldingStone());
            absorb.WithProgressBarToilDelay(TargetIndex.None);
            absorb.AddPreTickAction(DrawAbsorptionEffect);
            yield return absorb;

            yield return Toils_General.Do(() =>
            {
                if ((ScheduledCultivation && !CanCultivateNow()) || !IsHoldingStone()
                    || !GuStoneAbsorption.TryComplete(pawn, job.GetTarget(Stone).Thing, ManualAllocation, duration))
                    EndJobWith(JobCondition.Incompletable);
                else if (ForBreakthrough) BreakthroughAperture()?.RecordBreakthroughStone();
            });
        }

        private bool CanCultivateNow() => JobGiver_GuCultivate.CanCultivateNow(pawn, GuApertureActions.FindAperture(pawn));

        private bool IsHoldingStone() =>
            job.GetTarget(Stone).Thing is { Destroyed: false } stone && pawn.carryTracker.CarriedThing == stone;

        private Hediff_Aperture BreakthroughAperture()
        {
            var aperture = GuApertureActions.FindAperture(pawn);
            return aperture is { HasUnresolvedBreakthrough: true } && aperture.Breakthrough?.AttemptId == breakthroughAttemptId
                ? aperture : null;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // The native job tracker binds job only after loading this driver.
            Scribe_Values.Look(ref breakthroughAttemptId, "guCultivationStoneJobAttempt");
        }

        private void FindSeatOrSpot()
        {
            var seat = FindNearbySeat(pawn);
            IntVec3 spot = seat?.Position ?? pawn.Position;
            if (seat != null && !pawn.ReserveSittableOrSpot(spot, job, errorOnFailed: false)) spot = pawn.Position;
            job.SetTarget(Spot, spot);
        }

        internal static Thing FindNearbySeat(Pawn pawn) =>
            GenClosest.ClosestThingReachable(pawn.Position, pawn.Map,
                ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial), PathEndMode.OnCell,
                TraverseParms.For(pawn, Danger.None), 8f, candidate =>
                    candidate.def.building?.isSittable == true && candidate.Faction == pawn.Faction
                    && !candidate.IsForbidden(pawn) && !candidate.IsBurning() && pawn.CanReserveSittableOrSpot(candidate.Position));

        private void DrawAbsorptionEffect()
        {
            if (ProjectGuMod.Settings?.cosmeticEffects == false || !pawn.IsHashIntervalTick(90)
                || pawn.Map != Find.CurrentMap || pawn.Position.Fogged(pawn.Map)
                || GuApertureActions.FindAperture(pawn) is not { } aperture) return;
            var state = aperture.CultivationState;
            var color = GuApertureRankDef.ForRank(state.Rank)?.StageColor((int)state.Stage) ?? Color.white;
            FleckMaker.ThrowDustPuffThick(pawn.DrawPos, pawn.Map, 0.55f, color);
        }
    }
}
