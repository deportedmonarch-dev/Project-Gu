namespace ProjectGu.Cultivation
{
    /// <summary>The saved pace selection. New and pre-selection saves default to Accelerated.</summary>
    public enum GuCultivationPace { Accelerated, CanonInspired, Custom }

    /// <summary>
    /// I9. Read-only per-save access to Def-backed pacing used by player and NPC cultivators.
    /// Changing the pace changes requirements only. A lower requirement can make a wall ready for its normal
    /// advancement action. Achieved rank, stage and all accumulated nourishment remain intact.
    /// </summary>
    public interface IGuCultivationPacing
    {
        GuCultivationPace Pace { get; }

        /// <summary>
        /// Returns the effective positive wall nourishment requirement in fixed-point billionths for the supplied
        /// rank and stage. Returns false when no wall requirement is configured for that state.
        /// </summary>
        bool TryGetWallGoal(GuCultivationState state, out long nourishmentUnits);
    }

    /// <summary>
    /// Versions of the aperture's existing essence schema. Schema zero uses the legacy scalar. Schema one keeps
    /// four Rank 1 slots. Schema two preserves their amounts and original qualities in a rank-qualified stock.
    /// Migration follows the stored version and preserves achieved state and accumulated nourishment.
    /// </summary>
    internal enum GuEssenceSaveVersion { LegacyScalar = 0, RankOne = 1, RankQualified = 2 }
}
