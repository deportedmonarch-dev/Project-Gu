using System.Collections.Generic;
using Verse;

namespace ProjectGu.Domain
{
    /// <summary>Deployment data for a physical lure. Slice 5A-1 only crafts and stores the item.</summary>
    public sealed class GuLureProperties : DefModExtension
    {
        public float scentRadius;
        public int activeDurationTicks;
        public float attractionChance;
        public int successfulLingerTicks;
        public bool consumeEntireLure;

        public override IEnumerable<string> ConfigErrors()
        {
            if (!float.IsFinite(scentRadius) || scentRadius <= 0)
                yield return "Lure scent radius must be finite and positive.";
            if (activeDurationTicks <= 0 || successfulLingerTicks <= 0)
                yield return "Lure active and successful linger durations must be positive.";
            if (!float.IsFinite(attractionChance) || attractionChance < 0 || attractionChance > 1)
                yield return "Lure attraction chance must be between zero and one.";
        }
    }
}
