using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Immortal
{
    public sealed class JobDriver_GuImmortalCrossEntrance : JobDriver
    {
        private Building_GuImmortalEntrance Entrance => job.targetA.Thing as Building_GuImmortalEntrance;

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            !job.targetB.IsValid || pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            if (job.targetB.IsValid)
            {
                yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch)
                    .FailOnDespawnedNullOrForbidden(TargetIndex.B);
                yield return Toils_General.Do(() =>
                {
                    var goods = job.targetB.Thing;
                    int count = Math.Min(job.count, pawn.carryTracker.MaxStackSpaceEver(goods.def));
                    if (count <= 0 || pawn.carryTracker.TryStartCarry(goods, count, false) <= 0)
                        EndJobWith(JobCondition.Incompletable);
                });
            }
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Do(() =>
            {
                var portal = Entrance;
                var cargo = job.targetB.IsValid ? pawn.carryTracker.CarriedThing : null;
                var operation = new GuImmortalOperationId($"travel-{pawn.thingIDNumber}-{job.loadID}");
                var result = GuImmortalEnvironments.Instance.Cross(operation, portal.EnvironmentId, portal.EntranceId,
                    portal.Direction, pawn);
                string arrived = portal.Direction == GuImmortalCrossingDirection.Inbound ? "entered the blessed land" : "exited the blessed land";
                if (!GuImmortalLandCommands.Report(result, $"{pawn.LabelShortCap} {arrived}.", pawn))
                {
                    if (pawn.CurJob == job) EndJobWith(JobCondition.Incompletable);
                    return;
                }
                if (cargo != null && pawn.inventory.innerContainer.Contains(cargo))
                    pawn.inventory.innerContainer.TryDrop(cargo, pawn.Position, pawn.Map, ThingPlaceMode.Near, out _);
                CameraJumper.TryJumpAndSelect(pawn);
            });
        }
    }
}
