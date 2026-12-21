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
            aperture != null && GuCultivationSchedule.AllowsCultivation(pawn)
            && GuCultivationRules.Permits(pawn, GuCultivationOperation.Cultivate, aperture: aperture)
            && Hediff_Aperture.InterruptionReason(pawn) == null && pawn.Map.dangerWatcher.DangerRating != StoryDanger.High;

        protected override Job TryGiveJob(Pawn pawn)
        {
            var aperture = GuApertureActions.FindAperture(pawn);
            if (!CanCultivateNow(pawn, aperture) || aperture.HasUnresolvedBreakthrough) return null;

            if (GuCultivationRules.Permits(pawn, GuCultivationOperation.Breakthrough, aperture: aperture)
                && JobGiver_GuBreakthrough.AssaultJob is { } assault
                && aperture.AutonomousBreakthroughRefusal() == null)
                return JobMaker.MakeJob(assault, pawn);

            if (aperture.WallNourishmentRequired > 0 && !aperture.CanAdvanceMinorStage
                && WorkGiver_GuAbsorbPrimevalStone.FindAutomaticJob(pawn, maxDistance: 60f) is { } absorb)
            {
                absorb.SetTarget(TargetIndex.C, pawn);
                return absorb;
            }

            // Offer the job only when the driver will accept it (F7): the same registered aperture and a destination this pawn
            // can reserve now. Otherwise the think tree would reissue a job the driver refuses on every pass.
            if ((aperture.CanAdvanceMinorStage || aperture.CanNourishWalls) && JobDriver_GuNourishAperture.NourishJob is { } nourish
                && JobDriver_GuNourishAperture.FindCultivatingAperture(pawn) == aperture
                && FindCultivationSpot(pawn) is { IsValid: true } spot)
                return JobMaker.MakeJob(nourish, spot);
            return null;
        }

        /// <summary>A nearby seat, the pawn's own cell, or another nearby standable cell that the pawn can reserve now.</summary>
        internal static IntVec3 FindCultivationSpot(Pawn pawn)
        {
            if (JobDriver_GuAbsorbPrimevalStone.FindNearbySeat(pawn) is { } seat) return seat.Position;
            if (pawn.CanReserveSittableOrSpot(pawn.Position)) return pawn.Position;
            var map = pawn.Map;
            foreach (var cell in GenRadial.RadialCellsAround(pawn.Position, 6f, false))
                if (cell.InBounds(map) && cell.Standable(map) && !cell.IsForbidden(pawn) && cell.GetDangerFor(pawn, map) == Danger.None
                    && pawn.CanReserveSittableOrSpot(cell) && pawn.CanReach(cell, PathEndMode.OnCell, Danger.None))
                    return cell;
            return IntVec3.Invalid;
        }
    }
}
