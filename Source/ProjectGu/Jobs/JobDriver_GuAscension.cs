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
        internal const int EffectInterval = 45;
        private GuAscensionSession Session => GuImmortalEnvironments.Instance?.AscensionFor(pawn);
        public override bool PlayerInterruptable => Session?.Phase != AscensionPhase.Balancing;
        public override string GetReport() => Session?.InspectLabel ?? base.GetReport();

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            Session is { Phase: not AscensionPhase.Pending } session && session.Map == pawn.Map && session.Cell == job.targetA.Cell;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddFinishAction(_ => GuImmortalEnvironments.Instance?.CancelShattering(pawn));
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            var channel = ToilMaker.MakeToil("GuChannelAscension");
            channel.defaultCompleteMode = ToilCompleteMode.Never;
            channel.socialMode = RandomSocialMode.Off;
            Effecter progress = null;
            channel.initAction = () => pawn.pather.StopDead();
            channel.AddFinishAction(() => progress?.Cleanup());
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
                if (pawn.Faction != Faction.OfPlayer || pawn.Map != Find.CurrentMap || pawn.Position.Fogged(pawn.Map)) return;
                progress ??= EffecterDefOf.ProgressBar.Spawn();
                progress.EffectTick(pawn, TargetInfo.Invalid);
                if (((SubEffecter_ProgressBar)progress.children[0]).mote is { } bar)
                {
                    bar.progress = session.Progress;
                    bar.offsetZ = 0.8f;
                    bar.alwaysShow = true;
                    bar.linearScale.x = 1.35f;
                    bar.linearScale.z = 0.2f;
                }
                if (pawn.IsHashIntervalTick(EffectInterval))
                {
                    var fleck = session.Phase == AscensionPhase.Shattering
                        ? FleckDefOf.DustPuffThick : FleckDefOf.PsycastSkipOuterRingExit;
                    FleckMaker.Static(pawn.DrawPos, pawn.Map, fleck, 1.6f);
                }
            };
            yield return channel;
        }
    }
}
