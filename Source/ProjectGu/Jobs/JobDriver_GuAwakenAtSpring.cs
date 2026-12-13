using System.Collections.Generic;
using ProjectGu.Domain;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using ProjectGu.Springs;

namespace ProjectGu.Jobs
{
    /// <summary>Physical awakening attempt. Only the final toil commits; interruption is safe.</summary>
    public sealed class JobDriver_GuAwakenAtSpring : JobDriver
    {
        private int ceremonyStarted = -1;
        private int ceremonyDuration;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed) &&
                Current.Game.GetComponent<GuWorldComponent>().GetOrCreate(pawn)?.State == AwakeningState.Unattempted;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ceremonyStarted, "guCeremonyStarted", -1);
            Scribe_Values.Look(ref ceremonyDuration, "guCeremonyDuration");
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var ceremony = ToilMaker.MakeToil("WalkIntoSpiritSpring");
            ceremony.defaultCompleteMode = ToilCompleteMode.Never;
            ceremony.initAction = StartCeremony;
            ceremony.tickAction = () =>
            {
                if (ceremonyStarted < 0) StartCeremony(); // A pre-patch save can be in the former waiting toil.
                if (ceremonyStarted >= 0 && pawn.Position == job.targetB.Cell && Elapsed >= ceremonyDuration)
                    ReadyForNextToil();
            };
            yield return ceremony.WithProgressBar(TargetIndex.A,
                () => ceremonyDuration > 0 ? Mathf.Clamp((float)Elapsed / ceremonyDuration, 0f, 0.99f) : 0f,
                alwaysShow: true);
            Toil finish = new Toil();
            finish.initAction = () =>
            {
                CompGuSpiritSpring spring = job.targetA.Thing?.TryGetComp<CompGuSpiritSpring>();
                GuAwakeningService.TryAwakenAtSpring(pawn, spring, out string outcome);
                Messages.Message(pawn.LabelShort + ": " + outcome,
                    MessageTypeDefOf.NeutralEvent, false);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }

        private int Elapsed => Find.TickManager.TicksGame - ceremonyStarted;

        private void StartCeremony()
        {
            var record = Current.Game.GetComponent<GuWorldComponent>().GetOrCreate(pawn);
            var spring = job.targetA.Thing?.TryGetComp<CompGuSpiritSpring>();
            if (record?.State != AwakeningState.Unattempted || spring?.HopeGuAvailable <= 0 || spring == null)
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }

            var destination = spring.RitualCell(pawn, record.LatentAptitude);
            if (!destination.IsValid || !pawn.Reserve(destination, job))
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            ceremonyDuration = 300 + 6 * record.LatentAptitude;
            ceremonyStarted = Find.TickManager.TicksGame;
            job.SetTarget(TargetIndex.B, destination);
            pawn.pather.StartPath(destination, PathEndMode.OnCell);
        }
    }
}
