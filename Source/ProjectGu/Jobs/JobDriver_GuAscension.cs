using System.Collections.Generic;
using ProjectGu.Immortal;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Jobs
{
    public sealed class JobDriver_GuAscension : JobDriver
    {
        internal static JobDef Def => DefDatabase<JobDef>.GetNamed("GU_ChannelAscension");
        private GuAscensionSession Session => GuImmortalEnvironments.Instance?.AscensionFor(pawn);
        public override bool PlayerInterruptable => Session?.Phase != AscensionPhase.Balancing;
        public override string GetReport() => Session?.Label ?? base.GetReport();

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            Session is { Phase: not AscensionPhase.Pending } session && session.Map == pawn.Map && session.Cell == job.targetA.Cell;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddFinishAction(_ => GuImmortalEnvironments.Instance?.CancelShattering(pawn));
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            var channel = ToilMaker.MakeToil("GuChannelAscension");
            channel.defaultCompleteMode = ToilCompleteMode.Never;
            channel.socialMode = RandomSocialMode.Off;
            channel.initAction = () => pawn.pather.StopDead();
            channel.tickAction = () =>
            {
                if (Session is not { Phase: not AscensionPhase.Pending } session)
                {
                    EndJobWith(JobCondition.Succeeded);
                    return;
                }
                if (Hediff_Aperture.InterruptionReason(pawn) != null || pawn.Position != session.Cell || pawn.Map != session.Map)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                if (session.Phase == AscensionPhase.Shattering)
                    GuImmortalEnvironments.Instance.AdvanceShattering(session);
                if (pawn.IsHashIntervalTick(85) && pawn.Map == Find.CurrentMap && !pawn.Position.Fogged(pawn.Map))
                    FleckMaker.ThrowMicroSparks(pawn.DrawPos, pawn.Map);
            };
            channel.WithProgressBar(TargetIndex.None, () => Session?.Progress ?? 0f, offsetZ: 0.95f, alwaysShow: true);
            yield return channel;
        }
    }
}
