using System;
using System.Collections.Generic;
using System.Linq;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace ProjectGu.Immortal
{
    public sealed partial class GuImmortalEnvironments : IGuImmortalTransfers
    {
        private const string NoMap = "Physical access requires a loaded blessed land. Free a loaded-land slot to materialize an abstract land.";
        private Dictionary<string, string> completedTransfers = new(StringComparer.Ordinal);
        private GuImmortalTransferRecovery transferRecovery;
        private bool transferring;

        private void ExposeTransfers()
        {
            Scribe_Collections.Look(ref completedTransfers, "guImmortalCompletedTransfers", LookMode.Value, LookMode.Value);
            Scribe_Deep.Look(ref transferRecovery, "guImmortalTransferRecovery");
            if (Scribe.mode == LoadSaveMode.PostLoadInit) completedTransfers ??= new(StringComparer.Ordinal);
        }

        internal static GuImmortalOperationId NewOperation() => new(Guid.NewGuid().ToString("N"));

        public GuImmortalOperationResult Place(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            Pawn owner, GuImmortalReturnLocation outside) =>
            Transfer(operation, environment, GuImmortalEnvironmentChangeKind.PlacementChanged, $"place|{PawnId(owner)}|{outside}", () =>
            {
                var land = Record(environment);
                var refusal = PlaceRefusal(land, owner);
                if (refusal != null) return refusal;
                if (!TryGetSurfaceAnchor(outside, out var anchor) || !IsBeside(owner, anchor.Map, anchor.Cell))
                    return "Place the blessed land on clear ground beside its owner.";

                var site = (GuImmortalPlacedSite)WorldObjectMaker.MakeWorldObject(
                    DefDatabase<WorldObjectDef>.GetNamed("GU_ImmortalPlacedSite"));
                site.EnvironmentId = land.Id;
                site.Tile = outside.Tile;
                site.SetFaction(owner.Faction);
                Verse.Find.WorldObjects.Add(site);
                land.PlacedSite = site;
                land.PlacementAnchor = anchor;
                return null;
            });

        public GuImmortalOperationResult OpenEntrance(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            Pawn actor, GuImmortalEntrance entrance) =>
            Transfer(operation, environment, GuImmortalEnvironmentChangeKind.EntrancesChanged, $"open|{PawnId(actor)}|{entrance}", () =>
            {
                var land = Record(environment);
                var map = land?.LiveMap;
                var refusal = OpenEntranceRefusal(land, actor);
                if (refusal != null) return refusal;
                if (!ValidKey(entrance.Id) || land.Routes.Any(route => route.Id == entrance.Id))
                    return "Choose an unused entrance identifier.";
                if (!TryGetSurfaceAnchor(entrance.Outside, out var anchor) || !CanBuildEndpoint(map, entrance.InsideCell))
                    return "Clear both entrance cells.";
                if (!IsEntranceCellInRange(land, actor, anchor.Map, anchor.Cell))
                    return "Open the entrance beside the owner or at the placed site.";

                var route = new GuImmortalRoute { Id = entrance.Id, Anchor = anchor };
                var def = DefDatabase<ThingDef>.GetNamed("GU_ImmortalEntrance");
                route.Outside = (Building_GuImmortalEntrance)ThingMaker.MakeThing(def);
                route.Inside = (Building_GuImmortalEntrance)ThingMaker.MakeThing(def);
                route.Outside.Bind(land, route.Id, inbound: true);
                route.Inside.Bind(land, route.Id, inbound: false);
                try
                {
                    GenSpawn.Spawn(route.Outside, anchor.Cell, anchor.Map);
                    if (CanBuildEndpoint(map, entrance.InsideCell))
                        GenSpawn.Spawn(route.Inside, entrance.InsideCell, map);
                    if (route.IsOpen(land))
                    {
                        land.Routes.Add(route);
                        return null;
                    }
                }
                catch (Exception error)
                {
                    Log.Error($"[Project GU] Blessed land entrance creation failed. {error}");
                }
                RemoveEndpoints(route);
                return "The entrance could not open. The land and its contents remain in place.";
            });

        public GuImmortalOperationResult CloseEntrance(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            Pawn actor, string entranceId) =>
            Transfer(operation, environment, GuImmortalEnvironmentChangeKind.EntrancesChanged, $"close|{PawnId(actor)}|{entranceId}", () =>
            {
                var land = Record(environment);
                var refusal = CloseEntranceRefusal(land, actor, entranceId, out var route);
                if (refusal != null) return refusal;
                RemoveEndpoints(route);
                land.Routes.Remove(route);
                return null;
            });

        public GuImmortalOperationResult Cross(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            string entranceId, GuImmortalCrossingDirection direction, Pawn pawn) =>
            Transfer(operation, environment, GuImmortalEnvironmentChangeKind.TransferCompleted, $"cross|{entranceId}|{direction}|{PawnId(pawn)}", () =>
            {
                var land = Record(environment);
                string refusal = CrossingRefusal(land, entranceId, direction, pawn, out var route);
                if (refusal != null) return refusal;
                bool inbound = direction == GuImmortalCrossingDirection.Inbound;
                var source = inbound ? route.Outside : route.Inside;
                if (!pawn.Position.AdjacentTo8WayOrInside(source.Position)) return "Walk to the entrance to cross.";
                var point = inbound ? new GuImmortalMapAnchor(route.Inside.Map, route.Inside.Position)
                    : land.Returns.GetValueOrDefault(PawnId(pawn));
                if (!TryArrival(pawn, point, null, out var map, out var cell)
                    && (inbound || !TryArrival(pawn, route.Anchor, null, out map, out cell)))
                    return "Clear the landing area on the other side.";
                var origin = new GuImmortalMapAnchor(pawn.Map, pawn.Position);
                var move = new GuImmortalPawnMove(pawn, origin, new GuImmortalMapAnchor(map, cell));
                if (!TryMoves(operation, new() { move }, () => route.IsOpen(land), out refusal)) return refusal;
                if (inbound) land.Returns[PawnId(pawn)] = route.Anchor;
                else land.Returns.Remove(PawnId(pawn));
                return null;
            });

        public GuImmortalOperationResult Retract(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            Pawn owner, IReadOnlyList<Pawn> companions) =>
            Transfer(operation, environment, GuImmortalEnvironmentChangeKind.PlacementChanged,
                $"retract|{PawnId(owner)}|{string.Join(",", companions?.Select(PawnId) ?? Enumerable.Empty<string>())}",
                () =>
                {
                    var land = Record(environment);
                    var refusal = RetractRefusal(land, owner, companions);
                    if (refusal != null) return refusal;
                    var map = land.LiveMap;

                    var travelers = new List<Pawn>(companions ?? Array.Empty<Pawn>());
                    if (owner.Map == map) travelers.Insert(0, owner);
                    var reserved = new HashSet<IntVec3>();
                    var moves = new List<GuImmortalPawnMove>();
                    foreach (var pawn in travelers)
                    {
                        if (!TryArrival(pawn, land.PlacementAnchor, reserved, out var target, out var cell))
                            return "There is no safe return space beside the placed site.";
                        reserved.Add(cell);
                        moves.Add(new(pawn, new(map, pawn.Position), new(target, cell)));
                    }

                    var site = land.PlacedSite;
                    if (!TryMoves(operation, moves, () => site.Spawned, out refusal)) return refusal;
                    foreach (var route in land.Routes) RemoveEndpoints(route);
                    land.Routes.Clear();
                    foreach (var pawn in travelers) land.Returns.Remove(PawnId(pawn));
                    site.Destroy();
                    land.PlacementAnchor = null;
                    land.PlacedSite = null;
                    return null;
                });

        internal static string PlaceRefusal(GuImmortalEnvironmentRecord land, Pawn owner)
        {
            if (land?.LiveMap == null) return NoMap;
            if (!IsOwner(land, owner) || !CanAct(owner)) return "The owner must be standing on the surface.";
            if (land.Placement.Kind == GuImmortalPlacementKind.Placed) return "This blessed land is already placed.";
            return land.Routes.Count != 0 ? "Close its open entrances before placing this blessed land." : null;
        }

        internal static string OpenEntranceRefusal(GuImmortalEnvironmentRecord land, Pawn actor)
        {
            if (land?.LiveMap == null) return NoMap;
            return !IsOwner(land, actor) || !CanAct(actor) ? "The owner must be standing to open an entrance." : null;
        }

        internal static bool IsBeside(Pawn pawn, Map map, IntVec3 cell) =>
            pawn.Map == map && pawn.Position.AdjacentTo8WayOrInside(cell);

        internal static bool IsEntranceCellInRange(GuImmortalEnvironmentRecord land, Pawn actor, Map map, IntVec3 cell)
        {
            if (land.Placement.Kind == GuImmortalPlacementKind.Carried) return IsBeside(actor, map, cell);
            var anchor = land.PlacementAnchor;
            return anchor?.Map == map && anchor.Cell.AdjacentTo8WayOrInside(cell)
                && (actor.Map == land.LiveMap || IsBeside(actor, map, cell));
        }

        internal static string CloseEntranceRefusal(GuImmortalEnvironmentRecord land, Pawn actor, string entranceId,
            out GuImmortalRoute route)
        {
            route = null;
            if (!IsOwner(land, actor) || !CanAct(actor)) return "Only the standing owner can close the entrance.";
            route = land.Routes.Find(entry => entry.Id == entranceId);
            return route == null ? "That entrance is already closed." : null;
        }

        internal static string RetractRefusal(GuImmortalEnvironmentRecord land, Pawn owner, IReadOnlyList<Pawn> companions)
        {
            if (land?.LiveMap is not { } map) return NoMap;
            if (!IsOwner(land, owner) || !CanAct(owner) || land.Placement.Kind != GuImmortalPlacementKind.Placed)
                return "The standing owner can retract a placed blessed land.";
            if (owner.Map != map && (land.PlacementAnchor?.Map is not { } outside
                || !IsBeside(owner, outside, land.PlacementAnchor.Cell)))
                return "Retract from the blessed land or beside its placed site.";
            if (companions != null && (companions.Distinct().Count() != companions.Count
                || companions.Any(pawn => !CanAct(pawn) || pawn.Map != map || pawn.Faction != owner.Faction || pawn == owner)))
                return "Choose distinct standing companions inside the blessed land.";
            return null;
        }

        internal string CrossingRefusal(GuImmortalEnvironmentRecord land, string entranceId,
            GuImmortalCrossingDirection direction, Pawn pawn, out GuImmortalRoute route)
        {
            route = null;
            if (land?.LiveMap == null) return NoMap;
            route = land.Routes.Find(entry => entry.Id == entranceId);
            if (route?.IsOpen(land) != true) return "This blessed land entrance is closed.";
            if (!CanAct(pawn) || pawn.Faction != land.Owner?.Faction || !pawn.IsColonistPlayerControlled)
                return "Only standing, authorized colonists may cross.";
            switch (direction)
            {
                case GuImmortalCrossingDirection.Inbound:
                    if (pawn.Map != route.Outside.Map) return "The colonist must be on the entrance map.";
                    if (IsOwner(land, pawn) && land.Placement.Kind != GuImmortalPlacementKind.Placed)
                        return "Place the blessed land before its owner can enter.";
                    break;
                case GuImmortalCrossingDirection.Outbound:
                    if (pawn.Map != route.Inside.Map) return "The colonist must be inside the blessed land.";
                    break;
                default: return "Unknown travel direction.";
            }
            if (pawn.carryTracker?.CarriedThing is Pawn or Corpse)
                return "Put down the carried pawn or corpse before crossing.";
            return null;
        }

        private GuImmortalOperationResult Transfer(GuImmortalOperationId operation, GuImmortalEnvironmentId environment,
            GuImmortalEnvironmentChangeKind change, string request, Func<string> execute)
        {
            if (!UnityData.IsInMainThread || transferring)
                return new(GuImmortalOperationStatus.Refused, "Wait for the current transfer to finish.");
            if (!ValidKey(operation.Value))
                return new(GuImmortalOperationStatus.Refused, "The transfer identifier is invalid.");
            string signature = $"{environment.Value}|{request}";
            if (completedTransfers.TryGetValue(operation.Value, out var receipt))
                return receipt == signature
                    ? new(GuImmortalOperationStatus.Committed, null)
                    : new(GuImmortalOperationStatus.Refused, "This identifier already belongs to another transfer.");

            transferring = true;
            try
            {
                if (transferRecovery != null)
                {
                    if (transferRecovery.Operation == operation.Value && transferRecovery.Signature != signature)
                        return new(GuImmortalOperationStatus.Refused, "This identifier belongs to another transfer awaiting recovery.");
                    if (!transferRecovery.Restore()) return Pending();
                    transferRecovery = null;
                }
                var refusal = execute();
                if (transferRecovery != null)
                {
                    transferRecovery.Signature = signature;
                    return Pending();
                }
                if (refusal != null) return new(GuImmortalOperationStatus.Refused, refusal);
                completedTransfers.Add(operation.Value, signature);
                Publish(new GuImmortalEnvironmentChange(environment, change));
                return new(GuImmortalOperationStatus.Committed, null);
            }
            finally { transferring = false; }

            static GuImmortalOperationResult Pending() => new(GuImmortalOperationStatus.PendingRecovery,
                "Blessed land travel is paused while a colonist's original position is restored.");
        }

        private bool TryMoves(GuImmortalOperationId operation, List<GuImmortalPawnMove> moves, Func<bool> validate, out string reason)
        {
            if (moves.Count == 0)
            {
                reason = null;
                return true;
            }
            transferRecovery = new() { Operation = operation.Value, Moves = moves };
            foreach (var move in moves)
            {
                if (move.Move(validate, out reason)) continue;
                if (transferRecovery.Restore()) transferRecovery = null;
                return false;
            }
            transferRecovery = null;
            reason = null;
            return true;
        }

        internal static bool TryArrival(Pawn pawn, GuImmortalMapAnchor anchor, ISet<IntVec3> reserved,
            out Map map, out IntVec3 cell)
        {
            map = anchor?.Map;
            cell = IntVec3.Invalid;
            if (map == null) return false;
            foreach (var candidate in GenRadial.RadialCellsAround(anchor.Cell, 4, true))
            {
                if (reserved?.Contains(candidate) == true || !JobDriver_GuPocketProbeTravel.CanLand(map, candidate, pawn)) continue;
                cell = candidate;
                return true;
            }
            return false;
        }

        private static bool TryGetSurfaceAnchor(GuImmortalReturnLocation location, out GuImmortalMapAnchor anchor)
        {
            anchor = null;
            if (location.Cell is not { } cell || location.MapId is not { } id) return false;
            var map = Verse.Find.Maps.FirstOrDefault(map => map.uniqueID == id && map.Tile == location.Tile);
            if (map?.Tile.Layer?.IsRootSurface != true || !CanBuildEndpoint(map, cell)) return false;
            anchor = new(map, cell);
            return true;
        }

        internal static bool CanBuildEndpoint(Map map, IntVec3 cell) =>
            map != null && cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map)
            && cell.GetThingList(map).Count == 0;

        private static void RemoveEndpoints(GuImmortalRoute route)
        {
            if (route.Outside is { Destroyed: false }) route.Outside.Destroy();
            if (route.Inside is { Destroyed: false }) route.Inside.Destroy();
        }

        private static string PawnId(Pawn pawn) => pawn?.GetUniqueLoadID();
        private static bool IsOwner(GuImmortalEnvironmentRecord land, Pawn pawn) => pawn != null && land?.Owner == pawn;
        private static bool CanAct(Pawn pawn) => pawn is { Spawned: true, Downed: false, Dead: false }
            && pawn.GetLord() == null;
        private static bool ValidKey(string value) => !string.IsNullOrEmpty(value) && value.Length <= 100
            && value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
    }
}
