using ProjectGu.Interface;

namespace ProjectGu.Cultivation
{
    /// <summary>The four minor stages shared by mortal ranks, in ascending order.</summary>
    public enum GuMinorStage { Initial, Middle, Upper, Peak }

    /// <summary>
    /// A quality within a single essence kind, ordered first by rank and then by stage.
    /// Mortal qualities have ranks 1 through 5. The default value (rank zero) is not a quality.
    /// </summary>
    public readonly record struct GuEssenceQuality(int Rank, GuMinorStage Stage);

    /// <summary>The order in which eligible, unreserved portions are drawn.</summary>
    public enum GuEssenceSpendOrder { LowestFirst, HighestFirst }

    /// <summary>
    /// Inclusive quality bounds and a draw order. A missing bound allows any quality at that end.
    /// LowestFirst preserves higher qualities where possible. A maximum explicitly protects all qualities above it.
    /// </summary>
    public readonly record struct GuEssenceSpendPolicy(
        GuEssenceSpendOrder Order = GuEssenceSpendOrder.LowestFirst,
        GuEssenceQuality? Minimum = null,
        GuEssenceQuality? Maximum = null);

    /// <summary>
    /// I1. Raw amounts are fixed-point billionths of one unit of the stock's essence kind.
    /// All qualities share capacity. Advancement leaves each portion at its original quality.
    /// Primeval and immortal stocks are separate. Immortal is reserved here for its own implementation.
    /// Operations run on the game thread. A rejected transaction leaves the stock and its reservations unchanged.
    /// </summary>
    public interface IGuEssenceStock
    {
        public const long UnitsPerEssence = 1_000_000_000L;

        GuEssenceKind Kind { get; }
        long CapacityUnits { get; }

        /// <summary>Includes reserved units, which still occupy capacity.</summary>
        long TotalUnits { get; }

        /// <summary>Returns the units of a quality, optionally excluding reserved units.</summary>
        long UnitsAt(GuEssenceQuality quality, bool includeReserved = true);

        /// <summary>Adds the full positive amount only if it fits and its quality belongs to this kind.</summary>
        bool TryDeposit(GuEssenceQuality quality, long units);

        /// <summary>Pays the full positive raw cost from eligible, unreserved units in policy order.</summary>
        bool TrySpend(long units, GuEssenceSpendPolicy policy);

        /// <summary>
        /// Holds the exact eligible mixture for a positive raw cost without debiting it. The caller supplies a
        /// nonempty ID unique to this stock and operation. An active ID cannot be reused to book another hold.
        /// </summary>
        bool TryReserve(string reservationId, long units, GuEssenceSpendPolicy policy);

        /// <summary>Debits the mixture held by this ID and closes the hold. An unknown or closed ID returns false.</summary>
        bool TryCommitReservation(string reservationId);

        /// <summary>Releases the original mixture without a debit. An unknown or closed ID returns false.</summary>
        bool TryReleaseReservation(string reservationId);
    }

    /// <summary>I1. Relative effectiveness of one raw unit for a target quality under the caller's rules.</summary>
    public interface IGuEssencePotency
    {
        /// <summary>
        /// Returns a finite nonnegative multiplier. Zero means the source is ineffective for this target.
        /// Queries have no stock side effects. Any cross-rank effectiveness is supplied by the rules, from data.
        /// </summary>
        double Multiplier(GuEssenceKind kind, GuEssenceQuality source, GuEssenceQuality target);
    }
}
