using Verse;

namespace ProjectGu.Cultivation
{
    /// <summary>
    /// A cultivation action that an external authority may restrict (CM1-1). Immortal ascension is deliberately absent:
    /// it is never an autonomous or policy-controlled action.
    /// </summary>
    public enum GuCultivationOperation
    {
        /// <summary>Nourishing walls and advancing minor stages.</summary>
        Cultivate,
        /// <summary>Absorbing a primeval stone (manual orders and automatic use).</summary>
        AbsorbStones,
        /// <summary>A mortal rank breakthrough below the final mortal rank.</summary>
        Breakthrough,
        /// <summary>Consuming rare cultivation aids.</summary>
        RareAids
    }

    /// <summary>
    /// CM1-1. Optional restrictions from another authority, such as Society Core, without any compile-time dependency on it.
    /// Project GU first applies its own eligibility, resource rules and player policies; an action goes ahead only if this
    /// authority also permits it. A game without an authority applies Project GU's rules alone.
    /// </summary>
    public interface IGuCultivationAuthority
    {
        /// <summary>
        /// Read-only check. Returns null to permit, or a short player-facing reason to refuse. Called during native job
        /// selection, so implementations must be fast, must not mutate game state and must not throw.
        /// </summary>
        string Refusal(GuCultivationOperation operation, Pawn pawn, bool manual);
    }
}
