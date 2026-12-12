using System.Collections.Generic;
using ProjectGu.Hunting;
using ProjectGu.Presentation;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Jobs
{
    public sealed class JobDriver_GuSearchSurface : JobDriver
    {
        internal const float SearchRadius = 6f;
        internal const int ScoutDuration = 2400;
        private const int ScoutWaypoints = 4;
        private const int ObservationInterval = 120;
        private const int WorkCheckInterval = 240;
        private IntVec3 routeOrigin = IntVec3.Invalid;
        private IntVec3 previousWaypoint = IntVec3.Invalid;
        private int reachedWaypoints;
        private int nextObservation;
        private int nextWorkCheck;
        private Pawn_GuWildProjection observedTarget;
        internal bool CheckingWork { get; private set; }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref routeOrigin, "guScoutRouteOrigin", IntVec3.Invalid);
            Scribe_Values.Look(ref previousWaypoint, "guScoutPreviousWaypoint", IntVec3.Invalid);
            Scribe_Values.Look(ref reachedWaypoints, "guScoutWaypoints");
            Scribe_Values.Look(ref nextObservation, "guScoutNextObservation");
            Scribe_Values.Look(ref nextWorkCheck, "guScoutNextWorkCheck");
        }

        // During the native priority check this job occupies its existing Work slot.
        internal Job WorkDuringScout(GuHuntingPlanner planner) =>
            observedTarget == null ? job : planner.OfferCapture(observedTarget);

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            bool autonomous = WorkGiver_GuHunter.IsHunting(job);
            this.FailOn(() => autonomous
                ? !WorkGiver_GuHunter.CanHunt(pawn) || job.targetA.Cell.IsForbidden(pawn)
                : !GuSurfaceEcology.SearchGround(pawn.Map, job.targetA.Cell));
            var travel = Toils_Goto.GotoCell(TargetIndex.A, autonomous ? PathEndMode.OnCell : PathEndMode.Touch);
            var observe = Toils_General.Wait(autonomous ? 60 : 300, TargetIndex.A);
            if (autonomous)
            {
                // Preserve the travel, wait and completion toil indices used by existing saves.
                travel.AddPreInitAction(InitializeRoute);
                travel.AddPreTickIntervalAction(_ => ScoutTick());
                observe.AddPreInitAction(() => nextObservation = GenTicks.TicksGame);
                observe.AddPreTickIntervalAction(_ => ScoutTick());
                AddFinishAction(_ => pawn.Map?.GetComponent<GuHuntingPlanner>().CompleteScout(pawn));
                yield return travel;
                yield return observe;
                yield return Toils_General.Do(() =>
                {
                    InitializeRoute();
                    if (++reachedWaypoints >= ScoutWaypoints || GenTicks.TicksGame >= job.startTick + ScoutDuration) return;
                    var cell = pawn.Map.GetComponent<GuHuntingPlanner>().FindScoutCell(pawn, routeOrigin, previousWaypoint,
                        preferInterest: reachedWaypoints % 2 == 0);
                    if (!cell.IsValid) return;
                    previousWaypoint = job.targetA.Cell;
                    job.targetA = cell;
                    JumpToToil(travel);
                });
                yield break;
            }

            yield return travel;
            yield return observe.WithProgressBarToilDelay(TargetIndex.A);
            yield return Toils_General.Do(() =>
            {
                var wild = GuSurfaceEcology.FindWildGu(pawn, job.targetA.Cell, SearchRadius);
                if (wild != null) Current.Game.GetComponent<GuIndividualRegistry>().NoteSurfaceSearchResult(wild);
                if (!job.playerForced || !pawn.IsColonistPlayerControlled) return;
                if (wild == null)
                {
                    Messages.Message("You found no signs of wild Gu here.", pawn, MessageTypeDefOf.NeutralEvent, false);
                    return;
                }

                CameraJumper.TryJump(wild, CameraJumper.MovementMode.Cut);
                wild.Map.GetComponent<GuFxMapComponent>().HighlightSearchResult(wild);
                Messages.Message($"{pawn.LabelShort} discovered a wild {wild.LabelShort}.", wild, MessageTypeDefOf.NeutralEvent, false);
            });
        }

        private void InitializeRoute()
        {
            if (routeOrigin.IsValid) return;
            routeOrigin = pawn.Position;
            // An in-progress scout saved before routes used a shorter native expiry.
            job.expiryInterval = -1;
        }

        private void ScoutTick()
        {
            InitializeRoute();
            int now = GenTicks.TicksGame;
            if (now >= job.startTick + ScoutDuration)
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }

            if (now < nextObservation && now < nextWorkCheck) return;
            if (now >= nextObservation)
            {
                if (!GuHuntingPlanner.ScoutCellAllowed(pawn, job.targetA.Cell))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                nextObservation = now + ObservationInterval;
                observedTarget = pawn.Map.GetComponent<GuHuntingPlanner>().FindCapture(pawn, now);
                if (observedTarget != null)
                    Current.Game.GetComponent<GuIndividualRegistry>().NoteSurfaceSearchResult(observedTarget);
            }

            if (observedTarget == null && now < nextWorkCheck) return;
            nextWorkCheck = now + WorkCheckInterval;
            CheckingWork = true;
            try { pawn.jobs.CheckForJobOverride(ignoreQueue: false); }
            finally
            {
                CheckingWork = false;
                observedTarget = null;
            }
        }
    }
}
