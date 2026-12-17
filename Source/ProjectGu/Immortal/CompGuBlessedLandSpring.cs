using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Immortal
{
    public sealed class CompGuBlessedLandSpring : ThingComp
    {
        private string environmentId;

        private GuBlessedLandSpring Spring
        {
            get
            {
                var land = GuImmortalEnvironments.Instance?.Record(new(environmentId));
                return land?.Spring is { } spring && spring.Anchor == parent ? spring : null;
            }
        }

        internal void Bind(string landId) => environmentId = landId;

        public override void CompTickRare()
        {
            if (parent.Spawned) Spring?.TryAdvanceNative(GenTicks.TicksGame);
        }

        public override string CompInspectStringExtra() => Spring is { } spring
            ? $"Spring reserve: {spring.Reserve}\nPrimeval stones ready: {spring.StoredStones}"
            : "The spring has no active land binding.";

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn pawn)
        {
            if (!pawn.IsColonistPlayerControlled || Spring is not { StoredStones: > 0 } || parent.IsForbidden(pawn))
                yield break;
            if (!pawn.CanReserveAndReach(parent, PathEndMode.Touch, Danger.Some))
            {
                yield return new FloatMenuOption("Cannot reach or reserve spring", null);
                yield break;
            }
            yield return new FloatMenuOption("Harvest primeval stones", () =>
                pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("GU_BlessedLandHarvestSpring"), parent),
                    JobTag.Misc));
        }

        internal bool TryHarvest(Pawn pawn) => pawn.IsColonistPlayerControlled && Spring?.TryHarvest(parent, pawn) == true;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref environmentId, "guImmortalSpringEnvironment");
        }
    }

    public sealed class JobDriver_GuBlessedLandHarvestSpring : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            pawn.Reserve(job.targetA, job, errorOnFailed: errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(90, TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A);
            yield return Toils_General.Do(() =>
            {
                if (job.targetA.Thing.TryGetComp<CompGuBlessedLandSpring>()?.TryHarvest(pawn) != true)
                    EndJobWith(JobCondition.Incompletable);
            });
        }
    }
}
