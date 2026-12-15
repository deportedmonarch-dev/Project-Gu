using System.Collections.Generic;
using Verse;

namespace ProjectGu.Cultivation
{
    public sealed class GuCultivationWallDef : Def
    {
        internal const string DefinitionName = "GU_CultivationWalls";
        internal static GuCultivationWallDef Current => DefDatabase<GuCultivationWallDef>.GetNamedSilentFail(DefinitionName);

        public List<GuCultivationRankWalls> ranks = new();
        public int canonInspiredPercent;
        public int customMinimumPercent;
        public int customMaximumPercent;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (ranks == null || ranks.Count != GuPrimevalStock.RankCount)
                yield return "Supply wall requirements for all five mortal ranks in rank order.";
            else
                foreach (var rank in ranks)
                    if (rank == null || !IsPositive(rank.initial) || !IsPositive(rank.middle) || !IsPositive(rank.upper))
                        yield return "Each mortal rank needs positive Initial, Middle and Upper requirements.";
            if (canonInspiredPercent <= 100) yield return "Canon-inspired pacing must require more nourishment than accelerated pacing.";
            if (customMinimumPercent <= 0 || customMinimumPercent > 100 || customMaximumPercent < 100)
                yield return "Custom pacing must allow a positive range including 100 percent.";
        }

        internal bool TryGetWallGoal(GuCultivationState state, int percent, out long units)
        {
            units = 0;
            if (ranks == null || state.Rank < 1 || state.Rank > ranks.Count || percent <= 0) return false;
            var walls = ranks[state.Rank - 1];
            if (walls == null) return false;
            double goal = state.Stage switch
            {
                GuMinorStage.Initial => walls.initial,
                GuMinorStage.Middle => walls.middle,
                GuMinorStage.Upper => walls.upper,
                _ => 0
            };
            double scaled = goal * percent * (IGuEssenceStock.UnitsPerEssence / 100);
            if (!IsPositive(scaled) || scaled >= long.MaxValue) return false;
            units = (long)System.Math.Round(scaled, System.MidpointRounding.AwayFromZero);
            if (units == 0) return false;
            return true;
        }

        private static bool IsPositive(double value) => double.IsFinite(value) && value > 0;
    }

    public sealed class GuCultivationRankWalls
    {
        public double initial;
        public double middle;
        public double upper;
    }
}
