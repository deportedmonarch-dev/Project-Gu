using System.Collections.Generic;
using Verse;

namespace ProjectGu.Domain
{
    /// <summary>Deployment data for a physical lure.</summary>
    public sealed class GuLureProperties : DefModExtension
    {
        public float scentRadius;
        public int activeDurationTicks;
        public float attractionChance;
        public int successfulLingerTicks;
        public bool consumeEntireLure;
        public List<GuSpeciesDef> compatibleSpecies = new();

        internal bool Attracts(GuSpeciesDef species) => species is { wildPopulationEnabled: true }
            && species.capabilityTags?.Contains("development_test") != true && compatibleSpecies.Contains(species);

        public override IEnumerable<string> ConfigErrors()
        {
            if (!float.IsFinite(scentRadius) || scentRadius <= 0 || scentRadius > GenRadial.MaxRadialPatternRadius)
                yield return "Lure scent radius must fit the native radial cell pattern.";
            if (activeDurationTicks <= 0 || successfulLingerTicks <= 0)
                yield return "Lure active and successful linger durations must be positive.";
            if (!float.IsFinite(attractionChance) || attractionChance < 0 || attractionChance > 1)
                yield return "Lure attraction chance must be between zero and one.";
            if (!consumeEntireLure || compatibleSpecies.NullOrEmpty())
                yield return "A deployable lure needs whole-item consumption and at least one compatible species.";
        }
    }
}
