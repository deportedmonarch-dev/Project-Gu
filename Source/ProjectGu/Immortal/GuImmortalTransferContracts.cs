using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    public enum GuImmortalPlacementKind { Carried, Placed, Unplaced }

    /// <summary>External world placement. Site is present when placed and is independent of the hidden map address.</summary>
    public readonly record struct GuImmortalPlacement(GuImmortalPlacementKind Kind, PlanetTile? Site);

    /// <summary>A return anchor with a world fallback, optionally identifying a map cell or a world holder.</summary>
    public readonly record struct GuImmortalReturnLocation(PlanetTile Tile, int? MapId, IntVec3? Cell, int? WorldHolderId);

    /// <summary>An open physical route with explicit endpoints. The operation validates live endpoints and admission.</summary>
    public readonly record struct GuImmortalEntrance(string Id, GuImmortalReturnLocation Outside, IntVec3 InsideCell);

    /// <summary>A durable idempotency key. Reuse it only for retrying the identical request.</summary>
    public readonly record struct GuImmortalOperationId(string Value);

    public enum GuImmortalCrossingDirection { Inbound, Outbound }

    public enum GuImmortalOperationStatus
    {
        /// <summary>Nothing changed and the reason explains the refusal.</summary>
        Refused,
        /// <summary>The operation committed, including a replay of an already committed result.</summary>
        Committed,
        /// <summary>The durable journal owns recovery. Retry with the same key until recovery resolves it.</summary>
        PendingRecovery
    }

    public readonly record struct GuImmortalOperationResult(GuImmortalOperationStatus Status, string Reason);

    /// <summary>I11's transactional boundary for placement, entrances and physical exchanges.</summary>
    /// <remarks>
    /// Validate the request, atomically commit or restore the prior state, and recover interruptions by operation ID.
    /// Reject conflicting reuse of an ID. Each completed operation preserves one physical location per pawn and
    /// one authoritative custodian per payload. Replay never moves, debits, credits or publishes an event twice.
    /// </remarks>
    public interface IGuImmortalTransfers
    {
        /// <summary>Opens a physical route beside the owner when carried or at the external site when placed.</summary>
        GuImmortalOperationResult OpenEntrance(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            Pawn actor, GuImmortalEntrance entrance);

        /// <summary>Closes the named physical route without moving the owner or replacing the land.</summary>
        GuImmortalOperationResult CloseEntrance(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            Pawn actor, string entranceId);

        /// <summary>Places the land at an external world site and records a safe return anchor.</summary>
        GuImmortalOperationResult Place(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            Pawn owner, GuImmortalReturnLocation outside);

        /// <summary>Returns the owner and selected companions outside, closes entrances and ends placement in one transaction.</summary>
        /// <remarks>
        /// Resolve valid outside destinations before committing. Pawns left behind keep their location inside the land.
        /// The land keeps its identity, address, terrain, infrastructure, inhabitants, items, Gu, Dao marks and time state.
        /// </remarks>
        GuImmortalOperationResult Retract(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            Pawn owner, IReadOnlyList<Pawn> companions);

        /// <summary>Crosses an open entrance with a pawn and their physically carried payload.</summary>
        /// <remarks>
        /// The owner ordinarily stays outside a carried aperture. Owner entry requires placement.
        /// Other authorized pawns and goods may cross a carried entrance. Admission and a valid arrival are checked
        /// at commit. Outbound travel resolves the participant's stored return anchor or a valid fallback.
        /// </remarks>
        GuImmortalOperationResult Cross(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            string entranceId, GuImmortalCrossingDirection direction, Pawn pawn);
    }
}
