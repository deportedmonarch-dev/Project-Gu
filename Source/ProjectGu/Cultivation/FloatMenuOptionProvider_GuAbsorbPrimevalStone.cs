using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Cultivation
{
    public sealed class FloatMenuOptionProvider_GuAbsorbPrimevalStone : FloatMenuOptionProvider
    {
        protected override bool Drafted => false;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;
        protected override bool RequiresManipulation => false;

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
        {
            if (clickedThing.def != GuStoneAbsorption.StoneDef || context.FirstSelectedPawn is not { IsColonistPlayerControlled: true } pawn)
                yield break;

            string reason = GuStoneAbsorption.OrderRefusal(pawn, clickedThing);
            if (reason != null)
            {
                yield return new FloatMenuOption($"Cannot absorb primeval stone: {reason}", null);
                yield break;
            }

            yield return new FloatMenuOption("Absorb one primeval stone", () =>
            {
                string refusal = GuStoneAbsorption.OrderRefusal(pawn, clickedThing);
                if (refusal == null && GuStoneAbsorption.MakeJob(clickedThing, manual: true) is { } job
                    && pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc)) return;
                Messages.Message(refusal ?? "Could not start absorbing the stone.", pawn, MessageTypeDefOf.RejectInput, false);
            });
        }
    }
}
