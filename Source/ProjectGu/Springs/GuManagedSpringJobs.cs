using System.Collections.Generic;
using ProjectGu.Contracts;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Springs
{
    [DefOf]
    public static class GuManagedSpringDefOf
    {
        public static JobDef GU_RetainMoonlight;
        public static JobDef GU_HarvestManagedGu;
        public static ThingDef GU_SpiritSpring;
        static GuManagedSpringDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GuManagedSpringDefOf));
    }

    public sealed class JobDriver_RetainMoonlight : JobDriver
    {
        private int carriedRevision = -1;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref carriedRevision, "guCarriedRevision", -1);
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            pawn.Reserve(job.targetA, job, errorOnFailed: errorOnFailed)
            && pawn.Reserve(job.targetB, job, errorOnFailed: errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Haul.StartCarryThing(TargetIndex.A, failIfStackCountLessThanJobCount: true);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);
            yield return Toils_General.Do(() =>
            {
                var carried = pawn.carryTracker.CarriedThing as Thing_GuDormantProjection;
                carriedRevision = Current.Game.GetComponent<GuIndividualRegistry>().Resolve(carried)?.CustodyRevision ?? -1;
                var spring = job.targetB.Thing.TryGetComp<CompGuSpiritSpring>();
                var cell = spring?.RitualCell(pawn) ?? IntVec3.Invalid;
                if (!cell.IsValid || !pawn.Reserve(cell, job)) EndJobWith(JobCondition.Incompletable);
                else job.SetTarget(TargetIndex.C, cell);
            });
            yield return Toils_Goto.GotoCell(TargetIndex.C, PathEndMode.OnCell);
            yield return Toils_General.Do(() =>
            {
                var registry = Current.Game.GetComponent<GuIndividualRegistry>();
                var spring = job.targetB.Thing.TryGetComp<CompGuSpiritSpring>();
                var thing = pawn.carryTracker.CarriedThing as Thing_GuDormantProjection;
                var record = registry.Resolve(thing);
                if (record?.CustodyRevision == carriedRevision && spring?.CanRetainManaged(record) == true &&
                    registry.AllowsAccess(GuAccessOperation.Collect, pawn, record)
                    && pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out var dropped)
                    && dropped == thing && registry.TryDepositHabitat(spring, thing, carriedRevision,
                        out _, out _, development: false)) return;
                EndJobWith(JobCondition.Incompletable);
            });
        }
    }

    public sealed class WorkGiver_HarvestManagedGu : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForDef(GuManagedSpringDefOf.GU_SpiritSpring);
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool HasJobOnThing(Pawn pawn, Thing thing, bool forced = false) =>
            pawn.IsColonistPlayerControlled && !thing.IsForbidden(pawn)
            && thing.TryGetComp<CompGuSpiritSpring>() is { } spring && spring.CanHarvest(CompGuSpiritSpring.ManagedMoonlight)
            && spring.ManagedOutputCell().IsValid && pawn.CanReserve(thing, ignoreOtherReservations: forced);

        public override Job JobOnThing(Pawn pawn, Thing thing, bool forced = false) =>
            JobMaker.MakeJob(GuManagedSpringDefOf.GU_HarvestManagedGu, thing);
    }

    public sealed class JobDriver_HarvestManagedGu : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            pawn.Reserve(job.targetA, job, errorOnFailed: errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(120, TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A);
            yield return Toils_General.Do(() =>
            {
                if (job.targetA.Thing.TryGetComp<CompGuSpiritSpring>()?.TryHarvestManaged(pawn) != true)
                    EndJobWith(JobCondition.Incompletable);
            });
        }
    }
}
