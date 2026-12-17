using LudeonTK;
using RimWorld;
using Verse;

namespace ProjectGu.Immortal
{
    internal static class GuImmortalDevelopment
    {
        [DebugAction("Project GU", "Development only: give pawn a blessed land", actionType = DebugActionType.ToolMapForPawns,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        internal static void GiveBlessedLand(Pawn pawn)
        {
            if (!Prefs.DevMode || pawn == null) return;
            var environments = GuImmortalEnvironments.Instance;
            if (environments == null) return;

            int seed = Gen.HashCombineInt(Find.World.info.Seed, pawn.thingIDNumber);
            var formation = new GuImmortalFormation(seed, GuImmortalGrade.Low, 1, 1);
            var economy = DefDatabase<GuImmortalEconomyDef>.GetNamed("GU_ImmortalEconomy");
            if (!environments.TryCreate(pawn, formation, economy.ProvisionalSpringReserve, out var land, out var reason))
            {
                Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                return;
            }

            string message = land.Representation == GuImmortalRepresentation.Loaded
                ? $"{pawn.LabelShort} received a blessed land."
                : $"{pawn.LabelShort} received an abstract blessed land. Physical access requires a free loaded-land slot.";
            Messages.Message(message, MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction("Project GU", "Development only: set loaded blessed land allowance", allowedGameStates = AllowedGameStates.Playing)]
        private static void SetLoadedAllowance()
        {
            if (!Prefs.DevMode || GuImmortalEnvironments.Instance is not { } environments) return;
            Find.WindowStack.Add(new Dialog_Slider("Experimental loaded blessed land allowance ({0})", 1, 32, value =>
            {
                environments.LoadedAllowance = value;
                Messages.Message("Allowance saved. Raising it increases loaded-map cost. Existing lands remain intact.",
                    MessageTypeDefOf.NeutralEvent, false);
            }, environments.LoadedAllowance));
        }
    }
}
