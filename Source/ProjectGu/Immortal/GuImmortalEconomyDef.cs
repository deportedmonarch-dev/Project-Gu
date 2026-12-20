using System;
using Verse;

namespace ProjectGu.Immortal
{
    public sealed class GuImmortalEconomyDef : Def
    {
        public double lowEssencePerInternalDay;
        public double mediumEssencePerInternalDay;
        public double highEssencePerInternalDay;
        /// <summary>
        /// ABC-14 (provisional balance): how many units of mortal (primeval) essence expenditure one Rank 6 immortal essence
        /// bead pays for when an immortal uses a mortal Gu. Expenditure only; there is no conversion back to primeval essence.
        /// </summary>
        public double primevalExpenditurePerBead = 10000;
        public int lowSpringReserve;
        public int mediumSpringReserve;
        public int highSpringReserve;
        public int springOutputCapacity;
        public int springTicksPerStone = 60000;

        internal static GuImmortalEconomyDef Current => DefDatabase<GuImmortalEconomyDef>.GetNamedSilentFail("GU_ImmortalEconomy");

        public override System.Collections.Generic.IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (!double.IsFinite(primevalExpenditurePerBead) || primevalExpenditurePerBead < 1 || primevalExpenditurePerBead > 1_000_000_000)
                yield return "primevalExpenditurePerBead must be between 1 and 1,000,000,000.";
        }

        internal double EssencePerInternalDay(GuImmortalGrade grade) => grade switch
        {
            GuImmortalGrade.Low => lowEssencePerInternalDay,
            GuImmortalGrade.Medium => mediumEssencePerInternalDay,
            GuImmortalGrade.High => highEssencePerInternalDay,
            _ => throw new ArgumentOutOfRangeException(nameof(grade))
        };

        internal int ProvisionalSpringReserve(GuImmortalGrade grade) => grade switch
        {
            GuImmortalGrade.Low => lowSpringReserve,
            GuImmortalGrade.Medium => mediumSpringReserve,
            GuImmortalGrade.High => highSpringReserve,
            _ => throw new ArgumentOutOfRangeException(nameof(grade))
        };
    }
}
