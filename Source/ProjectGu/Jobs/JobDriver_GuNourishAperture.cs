using System.Collections.Generic;
using ProjectGu.Cultivation;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Jobs
{
    public sealed class JobDriver_GuNourishAperture : JobDriver
    {
        internal static JobDef NourishJob => DefDatabase<JobDef>.GetNamedSilentFail("GU_NourishAperture");

        private string apertureId;
        private Hediff_Aperture aperture;

        internal static Hediff_Aperture FindCultivatingAperture(Pawn host) =>
            host is { IsColonistPlayerControlled: true, Drafted: false }
            && Current.Game?.GetComponent<GuIndividualRegistry>() is { } registry
            && registry.TryGetAbilityCaster(host, out _, out var aperture) && aperture.Rank is >= 1 and <= GuPrimevalStock.RankCount ? aperture : null;

        private bool Autonomous => job.targetA.IsValid;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!TryBind()) return false;
            if (!Autonomous) return aperture.CanNourishWalls;
            return JobGiver_GuCultivate.CanCultivateNow(pawn, aperture) && (aperture.CanNourishWalls || aperture.CanAdvanceMinorStage)
                && pawn.ReserveSittableOrSpot(job.targetA.Cell, job, errorOnFailed);
        }

        private bool TryBind()
        {
            aperture = FindCultivatingAperture(pawn);
            if (aperture == null || (apertureId != null && aperture.ApertureId != apertureId)) return false;
            apertureId = aperture.ApertureId;
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            if (Autonomous)
            {
                this.FailOn(() => pawn.IsHashIntervalTick(30) && !CanKeepCultivating());
                yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            }
            var cultivate = ToilMaker.MakeToil("GuNourishAperture");
            cultivate.defaultCompleteMode = ToilCompleteMode.Never;
            cultivate.initAction = () =>
            {
                if (Autonomous && !CanKeepCultivating()) EndJobWith(JobCondition.Incompletable);
                else pawn.pather?.StopDead();
            };
            cultivate.tickAction = () =>
            {
                if ((aperture == null && !TryBind()) || aperture.ApertureId != apertureId
                    || !pawn.Spawned || !pawn.IsColonistPlayerControlled || pawn.Drafted || pawn.Downed
                    || !pawn.health.hediffSet.hediffs.Contains(aperture))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                if (!aperture.CanAdvanceMinorStage && !aperture.TickWallNourishment())
                {
                    if (Autonomous)
                    {
                        EndJobWith(JobCondition.Succeeded);
                        return;
                    }
                    if (aperture.CultivationState.AtPeak && aperture.WallNourishment >= aperture.WallNourishmentRequired)
                    {
                        Messages.Message($"{pawn.LabelShort}'s rank wall is fully nourished.", pawn, MessageTypeDefOf.PositiveEvent, false);
                        EndJobWith(JobCondition.Succeeded);
                        return;
                    }
                    Messages.Message("The aperture needs to recover essence. Choose Nourish aperture walls to resume.",
                        new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, false);
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                if (Autonomous && pawn.IsHashIntervalTick(100) && pawn.Map == Find.CurrentMap && !pawn.Position.Fogged(pawn.Map))
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Meditating);

                if (!aperture.CanAdvanceMinorStage) return;
                if (Autonomous)
                {
                    aperture.TryAdvanceMinorStage(aperture.CultivationState);
                    EndJobWith(JobCondition.Succeeded);
                    return;
                }
                Messages.Message($"{pawn.LabelShort}'s aperture is ready. Advance to {aperture.CultivationState.Stage + 1} from the Aperture tab or Manage aperture Gu.",
                    new LookTargets(pawn), MessageTypeDefOf.PositiveEvent, false);
                EndJobWith(JobCondition.Succeeded);
            };
            cultivate.WithProgressBar(TargetIndex.None, () => aperture == null || aperture.WallNourishmentRequired == 0
                ? 0f : (float)(aperture.WallNourishment / aperture.WallNourishmentRequired));
            yield return cultivate;
        }

        private bool CanKeepCultivating() => (aperture != null || TryBind()) && JobGiver_GuCultivate.CanCultivateNow(pawn, aperture);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref apertureId, "guNourishmentApertureId");
        }
    }
}
