using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectGu.Immortal
{
    internal enum GuImmortalLandAction { Place, Retract, OpenEntrance, CloseEntrance }

    internal static class GuImmortalLandCommands
    {
        private const string NoInsideCell = "Clear a cell near the center of the blessed land for the inside entrance.";

        internal readonly record struct Availability(bool Loaded, bool StandingOwner, bool Placed, bool HasRoutes,
            bool OnSurface, bool Inside, bool OnSiteMap, bool BesideSite)
        {
            internal string Refusal(GuImmortalLandAction action)
            {
                if (action == GuImmortalLandAction.CloseEntrance)
                    return !StandingOwner ? "Only the standing owner can close the entrance."
                        : !HasRoutes ? "That entrance is already closed." : null;
                if (!Loaded) return "Materialize the blessed land to use physical access.";
                if (!StandingOwner) return "The owner must be standing and available.";
                return action switch
                {
                    GuImmortalLandAction.Place when Placed => "This blessed land is already placed.",
                    GuImmortalLandAction.Place when HasRoutes => "Close its open entrances before placing this blessed land.",
                    GuImmortalLandAction.Place when !OnSurface => "The owner must be standing on the surface.",
                    GuImmortalLandAction.Retract when !Placed => "Place the blessed land before retracting it.",
                    GuImmortalLandAction.Retract when !Inside && !BesideSite => "Retract from the blessed land or beside its placed site.",
                    GuImmortalLandAction.OpenEntrance when HasRoutes => "Close the current entrance before opening another.",
                    GuImmortalLandAction.OpenEntrance when Placed && !Inside && !OnSiteMap => "Open the entrance from inside or beside the placed site.",
                    GuImmortalLandAction.OpenEntrance when !Placed && !OnSurface => "The owner must be standing on the surface.",
                    _ => null
                };
            }
        }

        internal static Availability ReadAvailability(GuImmortalEnvironmentRecord land)
        {
            var owner = land.Owner;
            var ownerMap = owner?.Map;
            var anchor = land.PlacementAnchor;
            bool onSiteMap = ownerMap != null && anchor?.Map == ownerMap;
            return new(land.LiveMap != null, GuImmortalEnvironments.CanUseLandCommands(owner),
                land.Placement.Kind == GuImmortalPlacementKind.Placed, land.Routes.Count != 0,
                ownerMap?.Tile.Layer?.IsRootSurface == true, ownerMap != null && ownerMap == land.LiveMap,
                onSiteMap, onSiteMap && owner.Position.AdjacentTo8WayOrInside(anchor.Cell));
        }

        internal static string Label(GuImmortalLandAction action) => action switch
        {
            GuImmortalLandAction.Place => "Place",
            GuImmortalLandAction.Retract => "Retract",
            GuImmortalLandAction.OpenEntrance => "Open entrance",
            GuImmortalLandAction.CloseEntrance => "Close entrance",
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };

        internal static string CrossingLabel(Building_GuImmortalEntrance end) =>
            end.Direction == GuImmortalCrossingDirection.Inbound ? "Enter" : "Exit";

        internal static string CrossingRefusal(Building_GuImmortalEntrance end, Pawn pawn)
        {
            var environments = GuImmortalEnvironments.Instance;
            if (environments == null) return "The blessed land is unavailable.";
            var reason = environments.CrossingRefusal(end.Land, end.EntranceId, end.Direction, pawn, out _);
            return reason ?? (pawn.CanReach(end, PathEndMode.Touch, Danger.Some) ? null : "There is no path to the entrance.");
        }

        internal static void OrderCrossing(Building_GuImmortalEntrance end, Pawn pawn, Thing goods = null)
        {
            var reason = CrossingRefusal(end, pawn);
            if (reason == null) end.Order(pawn, goods);
            else Reject(reason);
        }

        internal static bool ReportCrossing(GuImmortalOperationResult result, Building_GuImmortalEntrance end, Pawn pawn) =>
            Report(result, $"{pawn.LabelShortCap} {(end.Direction == GuImmortalCrossingDirection.Inbound ? "entered" : "exited")} the blessed land.", new LookTargets(pawn));

        internal static void Materialize(GuImmortalEnvironmentRecord land)
        {
            if (!GuImmortalEnvironments.Instance.TryMaterialize(land, out var reason))
            {
                Reject(reason);
                return;
            }
            Success("Blessed land materialized.", InteriorTarget(land));
            GuImmortalRemoteView.Open(land, land.LiveMap);
        }

        internal static void CloseEntrance(GuImmortalEnvironmentRecord land, GuImmortalRoute route)
        {
            var result = GuImmortalEnvironments.Instance.CloseEntrance(GuImmortalEnvironments.NewOperation(), land.Id, land.Owner, route.Id);
            Report(result, "Blessed land entrance closed.", LandTarget(land));
        }

        internal static void ConfirmRetract(GuImmortalEnvironmentRecord land)
        {
            var reason = ReadAvailability(land).Refusal(GuImmortalLandAction.Retract);
            if (reason != null)
            {
                Reject(reason);
                return;
            }

            var owner = land.Owner;
            var companions = Find.Selector.SelectedObjects.OfType<Pawn>()
                .Where(pawn => pawn != owner && pawn.Map == land.LiveMap).ToArray();
            var travelers = owner.Map == land.LiveMap ? companions.Prepend(owner) : companions;
            var names = string.Join(", ", travelers.Select(pawn => pawn.LabelShort));
            string travel = names.Length == 0 ? "No pawns will be moved."
                : $"These pawns will return to the surface beside the placed site: {names}.";
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                $"Retract this blessed land into its owner? The placed site will disappear and all entrances will close.\n\n{travel} Other pawns and contents will stay in the land.",
                () => Retract(land, companions), title: "Retract blessed land"));
        }

        internal static void Retract(GuImmortalEnvironmentRecord land, IReadOnlyList<Pawn> companions)
        {
            var result = GuImmortalEnvironments.Instance.Retract(GuImmortalEnvironments.NewOperation(), land.Id, land.Owner, companions);
            Report(result, "Blessed land retracted into its owner.", LandTarget(land));
        }

        internal static void BeginCellTargeting(GuImmortalEnvironmentRecord land, GuImmortalLandAction action)
        {
            var reason = ReadAvailability(land).Refusal(action);
            if (reason != null)
            {
                Reject(reason);
                return;
            }

            bool placing = action == GuImmortalLandAction.Place;
            if (!placing && !FindInteriorCell(land.LiveMap).IsValid)
            {
                Reject(NoInsideCell);
                return;
            }
            var anchor = placing ? null : land.PlacementAnchor;
            var map = anchor?.Map ?? land.Owner.Map;
            CameraJumper.TryJump(anchor?.Cell ?? land.Owner.Position, map, CameraJumper.MovementMode.Cut);
            Find.Targeter.BeginTargeting(new TargetingParameters
            {
                canTargetLocations = true, canTargetPawns = false, canTargetBuildings = false, canTargetItems = false
            }, target => CommitCell(land, action, map, target.Cell),
                highlightAction: target =>
                {
                    if (Find.CurrentMap != map || !target.Cell.InBounds(map)) return;
                    var color = CellRefusal(land, action, map, target.Cell) == null ? Color.green : Color.red;
                    GenDraw.DrawFieldEdges(new List<IntVec3> { target.Cell }, color);
                },
                targetValidator: target =>
                {
                    var refusal = CellRefusal(land, action, map, target.Cell);
                    if (refusal == null) return true;
                    Reject(refusal);
                    return false;
                }, playSoundOnAction: false,
                onGuiAction: target =>
                {
                    var refusal = CellRefusal(land, action, map, target.Cell);
                    Widgets.MouseAttachedLabel(refusal ?? (placing ? "Place blessed land here" : "Place outside entrance here"),
                        colorOverride: refusal == null ? null : ColoredText.WarningColor);
                });
        }

        internal static string CellRefusal(GuImmortalEnvironmentRecord land, GuImmortalLandAction action, Map map, IntVec3 cell)
        {
            var state = ReadAvailability(land);
            var reason = state.Refusal(action);
            if (reason != null) return reason;
            var owner = land.Owner;
            var anchor = action == GuImmortalLandAction.OpenEntrance && state.Placed ? land.PlacementAnchor : null;
            if (map == null || Find.CurrentMap != map || map.Tile.Layer?.IsRootSurface != true)
                return "Choose a cell on the surface map.";
            if ((anchor != null && (anchor.Map != map || !anchor.Cell.AdjacentTo8WayOrInside(cell)))
                || (!state.Inside && (owner.Map != map || !owner.Position.AdjacentTo8WayOrInside(cell))))
                return anchor == null ? "Choose a cell beside the owner." : "Choose a cell beside the placed site and within the owner's reach.";
            return !GuImmortalEnvironments.CanBuildEndpoint(map, cell) ? "Choose an empty, visible, walkable cell." : null;
        }

        internal static void CommitCell(GuImmortalEnvironmentRecord land, GuImmortalLandAction action, Map map, IntVec3 cell)
        {
            var environments = GuImmortalEnvironments.Instance;
            var outside = new GuImmortalMapAnchor(map, cell).Location;
            var operation = GuImmortalEnvironments.NewOperation();
            if (action == GuImmortalLandAction.Place)
            {
                var result = environments.Place(operation, land.Id, land.Owner, outside);
                Report(result, "Blessed land placed.", LandTarget(land));
                return;
            }

            var inside = land.LiveMap;
            if (inside == null)
            {
                Reject("Materialize the blessed land to use physical access.");
                return;
            }
            var candidate = FindInteriorCell(inside);
            if (!candidate.IsValid)
            {
                Reject(NoInsideCell);
                return;
            }
            var entrance = new GuImmortalEntrance(operation.Value, outside, candidate);
            var opened = environments.OpenEntrance(operation, land.Id, land.Owner, entrance);
            Report(opened, "Blessed land entrance opened.", new LookTargets(new GlobalTargetInfo(cell, map), new GlobalTargetInfo(candidate, inside)));
        }

        private static IntVec3 FindInteriorCell(Map map)
        {
            foreach (var cell in GenRadial.RadialCellsAround(map.Center, 8, true))
                if (GuImmortalEnvironments.CanBuildEndpoint(map, cell)) return cell;
            return IntVec3.Invalid;
        }

        internal static LookTargets InteriorTarget(GuImmortalEnvironmentRecord land) => new(land.LiveMap.Center, land.LiveMap);

        private static LookTargets LandTarget(GuImmortalEnvironmentRecord land) => land.PlacedSite is { Spawned: true } site
            ? new LookTargets(site) : new LookTargets(land.Owner);

        private static bool Report(GuImmortalOperationResult result, string message, LookTargets targets)
        {
            if (result.Status == GuImmortalOperationStatus.Committed)
            {
                Success(message, targets);
                return true;
            }
            Reject(result.Reason);
            return false;
        }

        private static void Success(string message, LookTargets targets) =>
            Messages.Message(message, targets, MessageTypeDefOf.PositiveEvent, false);

        private static void Reject(string reason) => Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
    }
}
