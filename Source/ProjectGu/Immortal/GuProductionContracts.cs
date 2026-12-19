using System.Collections.Generic;
using ProjectGu.Cultivation;
using ProjectGu.Interface;
using Verse;

namespace ProjectGu.Immortal
{
    public enum GuProductionPath { Settlement, Native }

    /// <summary>The resource fixes the unit of account.</summary>
    public abstract record GuProductionResource
    {
        private GuProductionResource() { }

        /// <summary>Amounts count whole items of the given Def.</summary>
        public sealed record Item(ThingDef Def) : GuProductionResource;

        /// <summary>Amounts use <see cref="IGuEssenceStock.UnitsPerEssence"/> raw units per unit of essence.</summary>
        public sealed record Essence(GuEssenceKind Kind, GuEssenceQuality Quality) : GuProductionResource;

        /// <summary>A finite, producer-owned reserve measured in the producer's own units (for example a land spring's qi reserve).
        /// Not physical, not transferable, never essence. Depletion stops output without backlog (I12).</summary>
        public sealed record Reserve(string Key) : GuProductionResource;
    }

    /// <summary>A nonnegative quantity in the resource's units. A list contains each resource at most once.</summary>
    public readonly record struct GuProductionAmount(GuProductionResource Resource, long Units);

    /// <summary>
    /// A producer's input and output quantities per cycle and its finite nonnegative cycle rate per active tick.
    /// The owner of the producer supplies these values. Settlement uses internal ticks and native production uses game ticks.
    /// </summary>
    public sealed record GuProductionRecipe(
        IReadOnlyList<GuProductionAmount> Inputs,
        IReadOnlyList<GuProductionAmount> Outputs,
        double CyclesPerTick);

    /// <summary>Usable input stock, with a live delivery destination when physical hauling is available.</summary>
    public readonly record struct GuProductionInput(GuProductionAmount Available, Thing HaulDestination);

    /// <summary>Accrued undelivered output, with a live pickup source when physical hauling is available.</summary>
    public readonly record struct GuProductionOutput(GuProductionAmount Accrued, Thing HaulSource);

    /// <summary>A positive, finite ratio that applies from its outside tick, inclusive.</summary>
    public readonly record struct GuProductionRatioSegment(int FromOutsideTick, double Ratio);

    /// <summary>
    /// A detached snapshot of the authoritative process. The saved accounting state includes the outside watermark,
    /// fractional cycle progress, undelivered output and the ordered ratio history needed after the watermark.
    /// The first ratio covers the watermark. Changes to live inputs, storage or configuration invalidate the revision.
    /// </summary>
    public sealed record GuProductionState(
        long Revision,
        int SettledThroughOutsideTick,
        double FractionalCycles,
        GuProductionPath Path,
        GuProductionRecipe Recipe,
        IReadOnlyList<GuProductionRatioSegment> Ratios,
        IReadOnlyList<GuProductionInput> InputStorage,
        IReadOnlyList<GuProductionOutput> OutputStorage);

    /// <summary>
    /// One proposed advancement from a snapshot revision. Inputs and output are deltas for the newly settled interval.
    /// Gross output includes units that may overflow storage. Fractional progress is in [0, 1).
    /// </summary>
    public sealed record GuProductionSettlement(
        long ExpectedRevision,
        int ThroughOutsideTick,
        double FractionalCycles,
        IReadOnlyList<GuProductionAmount> ConsumedInputs,
        IReadOnlyList<GuProductionAmount> GrossOutput);

    /// <summary>For each resource, accrued output plus explicit overflow equals the committed gross output.</summary>
    public sealed record GuProductionReceipt(
        IReadOnlyList<GuProductionAmount> AccruedOutput,
        IReadOnlyList<GuProductionAmount> Overflow);

    /// <summary>
    /// I15. A mod-owned producer with stable identity within its owning land or workshop. The producer owns input
    /// custody, output capacity and delivery. An accelerated producer can operate with its physical targets absent.
    /// </summary>
    public interface IGuProductionProcess
    {
        string Id { get; }
        GuProductionState ReadState();

        /// <summary>
        /// On the game thread, compare the revision and advance the watermark while applying the input debit, progress,
        /// output accrual and overflow receipt atomically. A stale revision, invalid request or failed debit rejects the
        /// whole commit. A native span advances only the watermark and preserves progress. Every successful settlement
        /// is accounted for in the owning ledger. Harvest or projection must debit accrued output exactly once when
        /// making it physical. Haul targets are transient references; durable storage uses its owner's saved identity.
        /// </summary>
        bool TryCommitSettlement(GuProductionSettlement settlement, out GuProductionReceipt receipt);
    }

    public enum GuProductionSettlementStatus { Current, Partial, Blocked }

    /// <summary>
    /// Current covers the requested tick, including a repeated call with zero work. Partial records bounded progress
    /// short of the request. Blocked describes a refusal. The watermark is the actual committed tick in every case.
    /// </summary>
    public readonly record struct GuProductionSettlementResult(
        GuProductionSettlementStatus Status, int SettledThroughOutsideTick, string Reason = null);

    /// <summary>
    /// I12. Settle each process from its durable watermark to the requested outside game tick. Apply elapsed time
    /// times the saved ratio for each interval and debit inputs in proportion to production. Time after exhaustion is
    /// settled without requiring future inputs or owing output for that interval. Native production has exclusive
    /// authority in native spans, so settlement advances time there without producing output or consuming inputs.
    /// </summary>
    public interface IGuProductionSettlement
    {
        /// <summary>
        /// Bound each call independently of elapsed game ticks, by closed-form accounting or a work cap. Before
        /// changing ratio, rate, inputs, condition, representation, path or owner, settle through the change tick
        /// under the old state. A caller waits for Current before applying a change. Ownership changes leave output
        /// in the environment. On recovery the caller retries settlement to the journaled change tick and applies the
        /// transition once. Repeated calls through an already settled tick have no effects.
        /// </summary>
        GuProductionSettlementResult Settle(IGuProductionProcess process, int throughOutsideTick);
    }
}
