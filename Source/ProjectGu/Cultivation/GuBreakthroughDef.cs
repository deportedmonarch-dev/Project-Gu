using System;
using RimWorld;
using Verse;

namespace ProjectGu.Cultivation
{
    public sealed class GuBreakthroughDef : Def
    {
        public double wallAtRankOne = 55;
        public double wallGrowth = 1.3;
        public double repairAtRankOne = 2.7;
        public double repairGrowth = 1.5;
        public double stoneEssencePerHour = 3.6;
        public double nourishmentPerWall = 2;
        public double minimumNourishment = 0.25;
        public double fullSeaPourHours = 4;
        public double integrityRecoveryPerHour = 0.01;
        public double leakagePerHour = 3;
        public double injuryIntegrityLoss = 0.2;

        internal static GuBreakthroughDef Current => DefDatabase<GuBreakthroughDef>.GetNamedSilentFail("GU_MortalBreakthrough");
        internal double Wall(int rank) => wallAtRankOne * Math.Pow(wallGrowth, rank - 1);
        internal double Repair(int rank, int ticks) => repairAtRankOne * Math.Pow(repairGrowth, rank - 1) * ticks / GenDate.TicksPerHour;
        internal long Nourishment(int rank) => (long)Math.Ceiling(Wall(rank) * nourishmentPerWall * IGuEssenceStock.UnitsPerEssence);
    }
}
