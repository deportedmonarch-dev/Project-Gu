using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Cultivation
{
    public sealed class WorkGiver_GuAbsorbPrimevalStone : WorkGiver
    {
        public override bool ShouldSkip(Pawn pawn, bool forced = false) =>
            GuStoneAbsorption.PawnRefusal(pawn, manual: false) != null;

        public override Job NonScanJob(Pawn pawn)
        {
            if (GuStoneAbsorption.StoneDef is not { } stoneDef || !GuStoneAbsorption.CanDrawFromReserve(pawn.Map, carried: false))
                return null;
            var stack = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(stoneDef),
                PathEndMode.Touch, TraverseParms.For(pawn, Danger.Some), validator: candidate =>
                    GuStoneAbsorption.StackRefusal(pawn, candidate, manual: false, carried: false) == null);
            return stack == null ? null : GuStoneAbsorption.MakeJob(stack, manual: false);
        }
    }
}
