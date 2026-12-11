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

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            bool autonomous = WorkGiver_GuHunter.IsHunting(job);
            this.FailOn(() => autonomous
                ? !WorkGiver_GuHunter.CanHunt(pawn) || !GuHuntingPlanner.ScoutCellAllowed(pawn, job.targetA.Cell)
                : !GuSurfaceEcology.SearchGround(pawn.Map, job.targetA.Cell));
            yield return Toils_Goto.GotoCell(TargetIndex.A, autonomous ? PathEndMode.OnCell : PathEndMode.Touch);
            yield return Toils_General.Wait(300, TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A);
            yield return Toils_General.Do(() =>
            {
                var wild = GuSurfaceEcology.FindWildGu(pawn, autonomous ? pawn.Position : job.targetA.Cell,
                    SearchRadius, directObservation: autonomous);
                if (wild != null) Current.Game.GetComponent<GuIndividualRegistry>().NoteSurfaceSearchResult(wild);
                if (autonomous) pawn.Map.GetComponent<GuHuntingPlanner>().CompleteScout(pawn, wild != null);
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
    }
}
