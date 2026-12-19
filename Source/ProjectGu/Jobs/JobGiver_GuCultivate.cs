using ProjectGu.Cultivation;
using ProjectGu.Interface;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Jobs
{
    public sealed class JobGiver_GuCultivate : ThinkNode_JobGiver
    {
        public override float GetPriority(Pawn pawn)
        {
            if (!GuCultivationSchedule.AllowsCultivation(pawn) || !pawn.IsColonistPlayerControlled) return 0f;
            return GuCultivationSchedule.IsCultivate(pawn.timetable.CurrentAssignment) ? 7.5f : 5f;
        }

        internal static bool CanCultivateNow(Pawn pawn, Hediff_Aperture aperture) =>
            aperture is { AutonomousCultivationAllowed: true } && GuCultivationSchedule.AllowsCultivation(pawn)
            && Hediff_Aperture.InterruptionReason(pawn) == null && pawn.Map.dangerWatcher.DangerRating != StoryDanger.High;

        protected override Job TryGiveJob(Pawn pawn)
        {
            var aperture = GuApertureActions.FindAperture(pawn);
            if (!CanCultivateNow(pawn, aperture) || aperture.HasUnresolvedBreakthrough) return null;

            if (aperture.AutonomousBreakthroughAllowed && JobGiver_GuBreakthrough.AssaultJob is { } assault
                && aperture.AutonomousBreakthroughRefusal() == null)
                return JobMaker.MakeJob(assault, pawn);

            if (aperture.WallNourishmentRequired > 0 && !aperture.CanAdvanceMinorStage
                && WorkGiver_GuAbsorbPrimevalStone.FindAutomaticJob(pawn, maxDistance: 60f) is { } absorb)
            {
                absorb.SetTarget(TargetIndex.C, pawn);
                return absorb;
            }

            if ((aperture.CanAdvanceMinorStage || aperture.CanNourishWalls) && JobDriver_GuNourishAperture.NourishJob is { } nourish)
                return JobMaker.MakeJob(nourish, JobDriver_GuAbsorbPrimevalStone.FindNearbySeat(pawn)?.Position ?? pawn.Position);
            return null;
        }
    }
}
