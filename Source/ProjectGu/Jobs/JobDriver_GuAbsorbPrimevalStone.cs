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

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            GuStoneAbsorption.Refusal(pawn, job.GetTarget(Stone).Thing, job.playerForced, carried: false) == null
            && pawn.Reserve(job.GetTarget(Stone), job, 1, 1, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => !GuStoneAbsorption.CanHandleStones(pawn));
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
                if (!IsHoldingStone() || !GuStoneAbsorption.TryComplete(pawn, job.GetTarget(Stone).Thing, job.playerForced, duration))
                    EndJobWith(JobCondition.Incompletable);
            });
        }

        private bool IsHoldingStone() =>
            job.GetTarget(Stone).Thing is { Destroyed: false } stone && pawn.carryTracker.CarriedThing == stone;

        private void FindSeatOrSpot()
        {
            var seat = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map,
                ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial), PathEndMode.OnCell,
                TraverseParms.For(pawn, Danger.None), 8f, candidate =>
                    candidate.def.building?.isSittable == true && candidate.Faction == pawn.Faction
                    && !candidate.IsForbidden(pawn) && !candidate.IsBurning() && pawn.CanReserveSittableOrSpot(candidate.Position));
            IntVec3 spot = seat?.Position ?? pawn.Position;
            if (seat != null && !pawn.ReserveSittableOrSpot(spot, job, errorOnFailed: false)) spot = pawn.Position;
            job.SetTarget(Spot, spot);
        }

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
