using System.Collections.Generic;
using ProjectGu.Hunting;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Jobs
{
    /// <summary>Physically converts one available unrefined wild Gu into its dormant ground manifestation.</summary>
    public sealed class JobDriver_GuCaptureWild : JobDriver
    {
        private int expectedRevision = -1;
        private int pursuitDeadline = -1;
        private bool Autonomous => WorkGiver_GuHunter.IsHunting(job);

        public override void Notify_Starting()
        {
            base.Notify_Starting();
            if (pursuitDeadline < 0 && (Autonomous || job.targetA.Thing is Pawn_GuWildProjection { UsesSurfaceEncounter: true }))
                pursuitDeadline = Find.TickManager.TicksGame + GuHuntingPlanner.PursuitTicks;
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (job.targetA.Thing is not Pawn_GuWildProjection wild
                || Current.Game?.GetComponent<GuIndividualRegistry>() is not { } registry) return false;
            int now = Find.TickManager.TicksGame;
            if (Autonomous && (!WorkGiver_GuHunter.CanHunt(pawn) || !WorkGiver_GuHunter.CanApproach(pawn, wild)
                || !WorkGiver_GuHunter.IsSupportedTarget(wild)
                || expectedRevision < 0 && (wild.AutomaticPursuitAfter > now
                    || !GenSight.LineOfSight(pawn.Position, wild.Position, pawn.Map, true)))) return false;
            int revision = expectedRevision < 0 ? wild.GuRevision : expectedRevision;
            if (wild.GuRevision != revision || !registry.CanOrderWildCapture(wild, pawn)
                || !pawn.Reserve(wild, job, 1, -1, null, errorOnFailed)) return false;
            if (Autonomous && expectedRevision < 0)
            {
                wild.AutomaticPursuitAfter = now + GuHuntingPlanner.TargetRetryTicks;
                pawn.Map.GetComponent<GuHuntingPlanner>().HunterStartedPursuit();
            }
            expectedRevision = revision;
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            if (Autonomous)
                this.FailOn(() => !WorkGiver_GuHunter.CanHunt(pawn)
                    || job.targetA.Thing is not Pawn_GuWildProjection wild || !WorkGiver_GuHunter.CanApproach(pawn, wild));
            var pursuit = Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            pursuit.AddPreTickIntervalAction(_ =>
            {
                if (job.targetA.Thing is not Pawn_GuWildProjection wild || !Autonomous && !wild.UsesSurfaceEncounter) return;
                if (pursuitDeadline < 0) pursuitDeadline = Find.TickManager.TicksGame + GuHuntingPlanner.PursuitTicks;
                if (Find.TickManager.TicksGame >= pursuitDeadline)
                {
                    if (!Autonomous) Messages.Message($"{pawn.LabelShort} gave up pursuing {wild.LabelShort}.", pawn, MessageTypeDefOf.NeutralEvent, false);
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                wild.EvadeCapture(pawn);
            });
            yield return pursuit;
            yield return new Toil
            {
                defaultCompleteMode = ToilCompleteMode.Instant,
                initAction = () =>
                {
                    string reason = "The wild Gu is unavailable.";
                    // The dormant Gu rests in the wild Gu's cell, or the open neighbouring cell nearest the captor (Alpha 5B).
                    var destination = job.targetA.Thing is Pawn_GuWildProjection target && (!Autonomous || WorkGiver_GuHunter.IsSupportedTarget(target))
                        ? GuIndividualRegistry.CaptureDestination(target, pawn, respectAllowedArea: Autonomous) : IntVec3.Invalid;
                    if (!destination.IsValid && job.targetA.Thing is Pawn_GuWildProjection blocked)
                        reason = $"There is no open ground beside the wild {blocked.LabelShort} to hold it in dormant form. Clear items or buildings around it, or wait for it to move.";
                    else if (job.targetA.Thing is Pawn_GuWildProjection wild
                        && Current.Game?.GetComponent<GuIndividualRegistry>()?.TryCaptureWild(wild, expectedRevision, pawn,
                            destination, out var dormant, out reason) == true)
                    {
                        if (Autonomous) pawn.Map.GetComponent<GuHuntingPlanner>().HunterCaptured();
                        else Messages.Message("Captured Gu in dormant form. It remains unrefined on the ground; pick it up to carry it.",
                            new LookTargets(dormant), MessageTypeDefOf.NeutralEvent, false);
                        return;
                    }
                    if (!Autonomous) Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                    EndJobWith(JobCondition.Incompletable);
                }
            };
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref expectedRevision, "guExpectedRevision", -1);
            Scribe_Values.Look(ref pursuitDeadline, "guPursuitDeadline", -1);
        }
    }
}
