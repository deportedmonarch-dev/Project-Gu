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

        internal double EssencePerInternalDay(GuImmortalGrade grade) => grade switch
        {
            GuImmortalGrade.Low => lowEssencePerInternalDay,
            GuImmortalGrade.Medium => mediumEssencePerInternalDay,
            GuImmortalGrade.High => highEssencePerInternalDay,
            _ => throw new ArgumentOutOfRangeException(nameof(grade))
        };
    }
}
