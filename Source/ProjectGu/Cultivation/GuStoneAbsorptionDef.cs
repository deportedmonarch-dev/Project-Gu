using System;
using System.Collections.Generic;
using Verse;

namespace ProjectGu.Cultivation
{
    public sealed class GuStoneAbsorptionDef : Def
    {
        public int baseEssence;
        public int aptitudeOffsetPercent;
        public int absorptionTicks;
        public int automaticBelowPercent;

        internal static GuStoneAbsorptionDef Current =>
            DefDatabase<GuStoneAbsorptionDef>.GetNamedSilentFail("GU_StoneAbsorption");

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (baseEssence is <= 0 or > 100)
                yield return "Base stone yield must be a whole essence amount between 1 and 100.";
            if (aptitudeOffsetPercent is < 0 or > 100)
                yield return "The aptitude offset must be a percentage from 0 to 100.";
            if (absorptionTicks is <= 0 or > 60000)
                yield return "Stone absorption must take between 1 and 60,000 ticks.";
            if (automaticBelowPercent is < 1 or > 100)
                yield return "The threshold for automatic stone absorption must be a percentage from 1 to 100.";
        }

        internal long YieldUnits(Hediff_Aperture aperture) =>
            Math.Max(1L, (long)baseEssence * (aptitudeOffsetPercent + (int)aperture.MaxEssence) / 100)
                * IGuEssenceStock.UnitsPerEssence;

        internal bool BelowAutomaticThreshold(IGuEssenceStock stock) =>
            stock.TotalUnits * 100L < stock.CapacityUnits * automaticBelowPercent;
    }
}
