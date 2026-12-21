using ProjectGu.Interface;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Cultivation
{
    internal static class GuStoneAbsorption
    {
        internal static ThingDef StoneDef => DefDatabase<ThingDef>.GetNamedSilentFail("GU_PrimevalStone");
        internal static JobDef JobDef => DefDatabase<JobDef>.GetNamedSilentFail("GU_AbsorbPrimevalStone");
        internal static int Day => (Current.Game?.tickManager?.TicksGame ?? 0) / GenDate.TicksPerDay;
        private static GuWorldComponent World => Current.Game?.GetComponent<GuWorldComponent>();
        internal static GuStonePolicySettings Settings => World?.Cultivation.Stones;

        internal static bool CanHandleStones(Pawn pawn) =>
            pawn is { Spawned: true, IsColonistPlayerControlled: true, Drafted: false, Downed: false, InMentalState: false }
            && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

        internal static Job MakeJob(Thing stack, bool manual)
        {
            if (JobDef is not { } def) return null;
            var job = JobMaker.MakeJob(def, stack);
            job.count = 1;
            job.playerForced = manual;
            return job;
        }

        internal static string PawnRefusal(Pawn pawn, bool manual, bool carried = false)
        {
            if (!CanHandleStones(pawn)) return "requires an undrafted cultivator who can handle a stone";
            if (GuApertureActions.FindAperture(pawn) is not { } aperture) return "requires a mortal aperture";
            if (GuStoneAbsorptionDef.Current is not { } rules || Settings is not { } settings || JobDef == null)
                return "stone absorption is unavailable";

            string pawnId = pawn.GetUniqueLoadID();
            var policy = settings.ForPawn(pawnId);
            if (!policy.Allowed) return "stone use is disabled for this pawn";
            if (!manual && !policy.Automatic) return "automatic stone use is disabled for this pawn";
            if (policy.DailyLimit >= 0 && settings.SpentToday(pawnId, Day) >= policy.DailyLimit)
                return "daily stone budget reached";
            // CM1-1: Project GU's settings above, then the external authority; both must permit (the treasury reserve and the
            // per-stack I8 resource policy still apply separately).
            if (GuCultivationRules.AuthorityRefusal(World?.CultivationAuthority, pawn, GuCultivationOperation.AbsorbStones, manual) is { } authority)
                return authority;

            var stock = aperture.PrimevalEssence;
            if (stock.CapacityUnits - stock.TotalUnits < rules.YieldUnits(aperture))
                return "the sea has no room for the full yield of a stone";
            if (!manual && !carried && !rules.BelowAutomaticThreshold(stock)) return "essence is above the automatic threshold";
            return null;
        }

        internal static string StackRefusal(Pawn pawn, Thing stack, bool manual, bool carried)
        {
            if (stack == null || stack.Destroyed || stack.stackCount <= 0 || stack.def != StoneDef)
                return "the primeval stone is unavailable";
            if (carried)
            {
                if (pawn.carryTracker.CarriedThing != stack) return "the cultivator is no longer holding this stone";
            }
            else
            {
                if (!stack.Spawned || stack.Map != pawn.Map || stack.Position.Fogged(pawn.Map) || stack.IsForbidden(pawn)
                    || stack.IsBurning()) return "the stone is forbidden or inaccessible";
                if (!pawn.CanReserve(stack, 1, 1)) return "the stone is reserved";
            }
            if (World?.CultivationResourcePolicy?.Allows(GuCultivationResourceUse.AbsorbPrimevalStone, pawn, stack, manual) == false)
                return "access to this stone is restricted";
            return null;
        }

        internal static bool CanDrawFromReserve(Map map, bool carried)
        {
            int reserve = Settings?.TreasuryReserve ?? 0;
            if (reserve == 0) return true;
            if (StoneDef is not { } stoneDef || map == null) return false;
            long available = carried ? 1 : 0;
            foreach (var colonyMap in Find.Maps)
            {
                if (colonyMap != map && !colonyMap.IsPlayerHome) continue;
                foreach (var stack in colonyMap.listerThings.ThingsOfDef(stoneDef))
                {
                    if (stack.Faction != null && stack.Faction != Faction.OfPlayer) continue;
                    available += stack.stackCount;
                    if (available > reserve) return true;
                }
            }
            return false;
        }

        internal static string Refusal(Pawn pawn, Thing stack, bool manual, bool carried) =>
            PawnRefusal(pawn, manual, carried) ?? StackRefusal(pawn, stack, manual, carried)
            ?? (CanDrawFromReserve(pawn.Map, carried) ? null : "the colony treasury reserve is protected");

        internal static string OrderRefusal(Pawn pawn, Thing stack) =>
            Refusal(pawn, stack, manual: true, carried: false)
            ?? (pawn.CanReach(stack, PathEndMode.Touch, Danger.Deadly) ? null : "no path to the stone");

        internal static bool TryComplete(Pawn pawn, Thing stone, bool manual, int practiceTicks)
        {
            if (Refusal(pawn, stone, manual, carried: true) != null) return false;
            var aperture = GuApertureActions.FindAperture(pawn);
            var state = aperture.CultivationState;
            long yieldUnits = GuStoneAbsorptionDef.Current.YieldUnits(aperture);
            if (!aperture.PrimevalEssence.TryDeposit(new(state.Rank, state.Stage), yieldUnits)) return false;

            if (stone.stackCount == 1) stone.Destroy(DestroyMode.Vanish);
            else stone.stackCount--;
            Settings.RecordStone(pawn.GetUniqueLoadID(), Day);
            aperture.RecordCultivationPractice(practiceTicks);
            return true;
        }
    }
}
