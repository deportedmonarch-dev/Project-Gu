using System;
using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    /// <summary>A durable land identity independent of its owner, map, and address.</summary>
    public readonly record struct GuImmortalEnvironmentId(string Value);

    public enum GuImmortalGrade { Low, Medium, High }

    /// <summary>The last committed representation. A durable transition retains one contents authority until commit.</summary>
    public enum GuImmortalRepresentation
    {
        /// <summary>The live map owns physical contents. The ledger must never duplicate them.</summary>
        Loaded,
        /// <summary>A previously generated land whose retained state owns its contents while its map is absent.</summary>
        PersistentUnloaded,
        /// <summary>The land has never been generated. Its seed, ledger and development credits define its contents.</summary>
        Abstract
    }

    /// <summary>Initial land parameters. Condition is in [0, 1] and the internal time ratio is positive.</summary>
    public readonly record struct GuImmortalFormation(int Seed, GuImmortalGrade Grade, double Condition, double TimeRatio);

    /// <summary>The land's internal clock at its last synchronized outside game tick.</summary>
    public readonly record struct GuImmortalClock(double TimeRatio, double InternalElapsedTicks, int LastOutsideTick);

    /// <summary>A structure credited to the land before it exists on a native map.</summary>
    public readonly record struct GuImmortalStructureCredit(string DefName, IntVec3 Cell, Rot4 Rotation, string StuffDefName);

    /// <summary>Read-only land credits. Materialization applies credits to the seeded map once and retains accounting history.</summary>
    /// <remarks>
    /// Each accelerated process owns a persisted outside-tick watermark, accrued output and ratio history.
    /// Settle at the old state before changing a rate, input, ratio, condition, representation or owner.
    /// Settle at most once per tick, conserve inputs, record storage overflow and bound catch-up work.
    /// Each process uses one production path while loaded. A journaled transition settles and applies once after recovery.
    /// </remarks>
    public interface IGuImmortalLedger
    {
        IReadOnlyDictionary<string, long> ResourceCredits { get; }
        IReadOnlyList<GuImmortalStructureCredit> StructureCredits { get; }
    }

    /// <summary>I10's read-only environment record. World placement, open entrances, pawn location and representation are independent.</summary>
    public interface IGuImmortalEnvironment
    {
        GuImmortalEnvironmentId Id { get; }

        /// <summary>The current owner, or null after an ownership transition that leaves the land unclaimed.</summary>
        Pawn Owner { get; }

        int Seed { get; }
        GuImmortalGrade Grade { get; }
        double Condition { get; }
        GuImmortalClock Clock { get; }
        IGuImmortalLedger Ledger { get; }
        IReadOnlyDictionary<string, long> DaoMarks { get; }
        GuImmortalRepresentation Representation { get; }

        /// <summary>The hidden address, if allocated. An abstract land needs no address to exist.</summary>
        PlanetTile? Address { get; }

        GuImmortalPlacement Placement { get; }

        /// <summary>The currently open entrances. A closed land has an empty list.</summary>
        IReadOnlyList<GuImmortalEntrance> OpenEntrances { get; }
    }

    public enum GuImmortalEnvironmentChangeKind { Created, OwnerChanged, RepresentationChanged, PlacementChanged, EntrancesChanged, TransferCompleted }

    /// <summary>A committed change, with the operation key when it came from an I11 transaction.</summary>
    public readonly record struct GuImmortalEnvironmentChange(
        GuImmortalEnvironmentId Environment, GuImmortalEnvironmentChangeKind Kind, GuImmortalOperationId? Operation = null);

    /// <summary>I10's lookup and creation boundary for the development action and later ascension.</summary>
    public interface IGuImmortalEnvironments
    {
        /// <summary>Reports committed changes only. Subscribers may requery state and cannot rely on notification order.</summary>
        event Action<GuImmortalEnvironmentChange> Changed;

        /// <summary>Returns null when the identity is unknown.</summary>
        IGuImmortalEnvironment Find(GuImmortalEnvironmentId environment);

        /// <summary>Returns null when the pawn owns no land.</summary>
        IGuImmortalEnvironment FindOwnedBy(Pawn owner);

        /// <summary>Creates one land for a pawn. Duplicate ownership is refused with an explanation.</summary>
        /// <remarks>
        /// The experimental loaded-land allowance defaults to two and is configurable. When full, any new record
        /// starts abstract. Entry, placement and hauling from that land are refused until it can materialize.
        /// Materialization applies seed and credits, keeps the ledger and refuses conflicts with developed maps.
        /// The allowance never deletes existing land or limits the number of owners. Inhabited unloading remains unresolved.
        /// </remarks>
        bool TryCreate(Pawn owner, GuImmortalFormation formation, out IGuImmortalEnvironment environment, out string reason);
    }

    /// <summary>The allocation contract to be provided by GuUndergroundAddressLayer for immortal environments.</summary>
    public interface IGuImmortalAddressAllocator
    {
        /// <summary>Looks up an existing claim without creating an address or allocating a map.</summary>
        bool TryGetClaim(GuImmortalEnvironmentId environment, out PlanetTile address);

        /// <summary>Claims a hidden address for an environment or returns its existing claim on retry.</summary>
        /// <remarks>
        /// The immortal pool must coexist with the underground allocator. No existing address is moved or reused.
        /// A successful claim has durable occupancy recognized by both allocators, with no gap between checking
        /// availability and claiming. The claim survives unloading, placement and retraction. Exhaustion returns a
        /// reason without disturbing any claim or deleting the environment. A claim conveys no travel permission.
        /// </remarks>
        bool TryClaim(GuImmortalEnvironmentId environment, out PlanetTile address, out string reason);
    }
}
