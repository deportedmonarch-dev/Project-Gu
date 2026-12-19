using System.Collections.Generic;
using System.Linq;
using ProjectGu.Domain;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Springs
{
    /// <summary>
    /// ABC-3: a colonist deliberately catches one wild Gu at a spirit spring. The colonist walks to the spring and searches the
    /// water's edge; only then is one individual drawn from the spring's population and materialized beside them, and the
    /// existing capture job takes it into custody. The species rides on the job as its dormant ThingDef (saved by the native
    /// Job), so a reloaded job resumes for the same species.
    /// </summary>
    public sealed class GuCatchSpringGu : JobDriver
    {
        private const int SearchTicks = 300;

        internal static void SetSpecies(Job job, GuSpeciesDef species) => job.thingDefToCarry = species.dormantProjectionDef;

        private GuSpeciesDef Species => job.thingDefToCarry == null ? null
            : DefDatabase<GuSpeciesDef>.AllDefsListForReading.FirstOrDefault(def => def.dormantProjectionDef == job.thingDefToCarry);

        private CompGuSpiritSpring Spring => job.targetA.Thing?.TryGetComp<CompGuSpiritSpring>();

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override string GetReport() => Species is { } species ? $"looking for a wild {species.label} at the spring." : base.GetReport();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Spring == null || Species == null);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var search = Toils_General.Wait(SearchTicks, TargetIndex.A);
            search.WithProgressBarToilDelay(TargetIndex.A);
            search.FailOn(() => Spring.ManifestationRefusal(Species) is { } refusal && Spring.ManifestedGu(Species) == null);
            yield return search;
            yield return Toils_General.Do(() =>
            {
                var species = Species;
                var spring = Spring;
                var registry = Current.Game?.GetComponent<GuIndividualRegistry>();
                var wild = spring.ManifestedGu(species);
                if (wild == null)
                {
                    if (!spring.TryCatchWildGu(species, registry, pawn, job, out var individual, out string reason))
                    {
                        Messages.Message($"{pawn.LabelShort} found no {species.label} to catch: {reason}", pawn, MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    wild = registry.ProjectionOf(individual) as Pawn_GuWildProjection;
                }
                var capture = DefDatabase<JobDef>.GetNamedSilentFail("GU_CaptureWildGu");
                if (wild == null || capture == null) return;
                pawn.jobs.jobQueue.EnqueueFirst(JobMaker.MakeJob(capture, wild), JobTag.Misc);
            });
        }
    }
}
