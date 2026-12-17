using System;
using Verse;

namespace ProjectGu.Immortal
{
    public sealed class GuImmortalEconomyDef : Def
    {
        public double lowEssencePerInternalDay;
        public double mediumEssencePerInternalDay;
        public double highEssencePerInternalDay;
        public int essenceCapacity;
        public int lowSpringReserve;
        public int mediumSpringReserve;
        public int highSpringReserve;
        public int springOutputCapacity;
        public int springTicksPerStone = 60000;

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
