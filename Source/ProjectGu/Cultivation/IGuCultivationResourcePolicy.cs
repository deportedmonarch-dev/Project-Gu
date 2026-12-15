using Verse;

namespace ProjectGu.Cultivation
{
    /// <summary>The cultivation use for which an external authority is consulted.</summary>
    public enum GuCultivationResourceUse { AbsorbPrimevalStone }

    /// <summary>
    /// I8. Optional social authorization for a physical cultivation resource. A game without a policy allows
    /// the request. Project GU separately enforces physical availability, pawn settings, budgets and the reserve.
    /// </summary>
    public interface IGuCultivationResourcePolicy
    {
        /// <summary>
        /// Read-only check for one unit from the specified stack. Called during native job selection and again
        /// before committing a stone. Implementations should be fast and may distinguish manual orders from work.
        /// </summary>
        bool Allows(GuCultivationResourceUse use, Pawn actor, Thing stack, bool manual);
    }
}
