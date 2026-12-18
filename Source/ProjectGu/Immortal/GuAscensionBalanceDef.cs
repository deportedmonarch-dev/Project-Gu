using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ProjectGu.Immortal
{
    public sealed class GuAscensionBalanceDef : Def
    {
        public float sufficientAt;
        public float abundantAt;
        public float foundationPerRank;
        public float foundationPerStage;
        public float foundationCap;
        public float aptitudeWeight;
        public float healthWeight;
        public float neutralAttainment;
        public float physiqueBonus;
        public int lifestyleGroupsCounted;
        public List<AscensionLifestyle> lifestyles;

        public float openSky;
        public float constructedRoof;
        public float thickRoof;
        public float tileSky;
        public float tileWeather;
        public float clearWeather;
        public float precipitationPenalty;
        public float temperateHeaven;
        public float extremeHeaven;
        public float temperateEarth;
        public float extremeEarth;
        public float unknownBiomeFraction;
        public float tileTerrain;
        public float fertilityForFullTerrain;
        public float fertileTerrain;
        public float floorTerrain;
        public float defaultHilliness;
        public float smallHills;
        public float largeHills;
        public float mountains;
        public float springRadius;
        public float nearbySpring;

        public float imbalanceWeight;
        public float moderateAt;
        public float extremeAt;
        public float moderateMaxFailureChance;
        public float extremeMaxFailureChance;
        public float extremeMaxDeathChanceOnFailure;
        public float damageHealthPercentPerPoint;
        public float damageCap;
        public float mentalBreakPoints;
        public float mentalBreakCap;
        public float physiqueVolatility;
        public List<AscensionGradeBand> grades;
    }

    public sealed class AscensionLifestyle
    {
        public string label;
        public List<AscensionRecordWeight> records;
    }

    public sealed class AscensionRecordWeight
    {
        public RecordDef record;
        public float halfSaturation;
        public float cap;

        internal float Points(float count)
        {
            count = System.Math.Max(0f, count);
            return cap * (count / (count + halfSaturation));
        }
    }

    public sealed class AscensionGradeBand
    {
        public GuImmortalGrade grade;
        public int minQuality;
        public int mapSize;
        public int springReserve;
        public float baseTimeFlow;
        public int essencePerInternalDay;
        public int startingGreenGrapeEssence;
    }
}
