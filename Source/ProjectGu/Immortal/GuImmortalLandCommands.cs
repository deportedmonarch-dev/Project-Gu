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
    internal static class GuImmortalLandCommands
    {
        private const string Place = "Place";
        private const string Open = "Open entrance";
        internal const string Close = "Close entrance";
        private const string Retract = "Retract";

        internal static void ShowActions(GuImmortalEnvironmentRecord land, Action leavePanel)
        {
            var options = new List<FloatMenuOption>();
            var owner = land.Owner;
            if (owner != null && owner.Faction == Faction.OfPlayer)
            {
                if (land.Representation == GuImmortalRepresentation.Abstract)
                {
                    options.Add(new FloatMenuOption("View land details", () => GuImmortalRemoteView.Open(land, null)));
                    var refusal = GuImmortalEnvironments.Instance.MaterializationRefusal(land);
                    options.Add(Option("Materialize", refusal, () => Materialize(land, leavePanel)));
                }
                else
                {
                    bool placed = land.Placement.Kind == GuImmortalPlacementKind.Placed;
                    if (placed)
                    {
                        var companions = Find.Selector.SelectedObjects.OfType<Pawn>()
                            .Where(pawn => pawn != owner && pawn.Map == land.LiveMap).ToArray();
                        var refusal = GuImmortalEnvironments.RetractRefusal(land, owner, companions);
                        options.Add(Option(Retract, refusal, () => ConfirmRetraction(land, owner, companions)));
                    }
                    else
                    {
                        options.Add(Option(Place, TargetMap(land, opening: false, out _),
                            () => BeginPlacement(land, opening: false, leavePanel)));
                    }

                    if (land.Routes.Count == 0)
                    {
                        options.Add(Option(Open, TargetMap(land, opening: true, out _),
                            () => BeginPlacement(land, opening: true, leavePanel)));
                    }
                    else
                    {
                        for (int i = 0; i < land.Routes.Count; i++)
                        {
                            var route = land.Routes[i];
                            var suffix = land.Routes.Count > 1 ? $" ({i + 1})" : "";
                            options.Add(Option(Close + suffix, CloseRefusal(land, route.Id), () => CloseRoute(land, route.Id)));
                            bool inside = owner.Map == land.LiveMap;
                            var end = inside ? route.Inside : route.Outside;
                            string label = CrossingLabel(inside ? GuImmortalCrossingDirection.Outbound : GuImmortalCrossingDirection.Inbound);
                            options.Add(Option(label + suffix, CrossingRefusal(end, owner), () =>
                            {
                                if (OrderCrossing(end, owner)) leavePanel();
                            }));
                        }
                    }
                }
            }
            else if (land.Representation == GuImmortalRepresentation.Abstract)
            {
                options.Add(new FloatMenuOption("View land details", () => GuImmortalRemoteView.Open(land, null)));
            }
            if (options.Count == 0) options.Add(new FloatMenuOption("No owner commands available", null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        internal static string TargetMap(GuImmortalEnvironmentRecord land, bool opening, out Map map)
        {
            map = null;
            var owner = land.Owner;
            var refusal = opening ? GuImmortalEnvironments.OpenEntranceRefusal(land, owner)
                : GuImmortalEnvironments.PlaceRefusal(land, owner);
            if (refusal != null) return refusal;
            if (opening && land.Routes.Count != 0) return "Close the existing entrance first.";
            if (opening && land.Placement.Kind == GuImmortalPlacementKind.Placed)
            {
                var anchor = land.PlacementAnchor;
                map = anchor?.Map;
                if (map == null) return "The placed site has no loaded surface map.";
                if (owner.Map != land.LiveMap && (owner.Map != map
                    || Math.Abs(owner.Position.x - anchor.Cell.x) > 2 || Math.Abs(owner.Position.z - anchor.Cell.z) > 2))
                    return "Bring the owner near the placed site or open the entrance from inside.";
            }
            else
            {
                map = owner.Map;
            }
            return map?.Tile.Layer?.IsRootSurface == true ? null : "Bring the owner to the surface.";
        }

        private static void BeginPlacement(GuImmortalEnvironmentRecord land, bool opening, Action leavePanel)
        {
            var refusal = TargetMap(land, opening, out var map);
            if (refusal != null) { Reject(refusal); return; }
            var owner = land.Owner;
            var focus = opening && land.Placement.Kind == GuImmortalPlacementKind.Placed
                ? land.PlacementAnchor.Cell : owner.Position;
            if (opening && !FindInsideCell(land).IsValid)
            {
                Reject("Clear a cell near the center of the blessed land for the inside end.");
                return;
            }

            leavePanel();
            CameraJumper.TryJump(focus, map, CameraJumper.MovementMode.Cut);
            var outline = new List<IntVec3>(1);

            string CellRefusal(LocalTargetInfo target)
            {
                if (Find.CurrentMap != map) return "Return to the surface map where targeting started.";
                if (land.Owner != owner) return "The owner of the blessed land has changed.";
                var reason = TargetMap(land, opening, out var currentMap);
                if (reason != null) return reason;
                if (currentMap != map) return "The owner or placed site is now on a different map.";
                if (!GuImmortalEnvironments.CanBuildEndpoint(map, target.Cell))
                    return "Choose an empty, standable, visible cell.";
                if (opening && !GuImmortalEnvironments.IsEntranceCellInRange(land, owner, map, target.Cell))
                    return "Choose a cell beside the owner or at the placed site.";
                if (!opening && !GuImmortalEnvironments.IsBeside(owner, map, target.Cell))
                    return "Choose a cell beside the owner.";
                return null;
            }

            Find.Targeter.BeginTargeting(TargetingParameters.ForCell(), target =>
            {
                var environments = GuImmortalEnvironments.Instance;
                var operation = GuImmortalEnvironments.NewOperation();
                var outside = new GuImmortalMapAnchor(map, target.Cell).Location;
                if (!opening)
                {
                    Report(environments.Place(operation, land.Id, owner, outside), "Blessed land placed.",
                        new GlobalTargetInfo(target.Cell, map));
                    return;
                }
                var inside = FindInsideCell(land);
                if (!inside.IsValid)
                {
                    Reject("Clear a cell near the center of the blessed land for the inside end.");
                    return;
                }
                var entrance = new GuImmortalEntrance(operation.Value, outside, inside);
                Report(environments.OpenEntrance(operation, land.Id, owner, entrance),
                    $"Entrance opened. Inside end at {CellLabel(inside)}.",
                    new GlobalTargetInfo(target.Cell, map));
            }, target =>
            {
                if (Find.CurrentMap != map || !target.Cell.InBounds(map)) return;
                outline.Clear();
                outline.Add(target.Cell);
                GenDraw.DrawFieldEdges(outline, CellRefusal(target) == null ? Color.green : Color.red);
            }, target =>
            {
                var reason = CellRefusal(target);
                if (reason == null) return true;
                Reject(reason);
                return false;
            }, onGuiAction: target =>
            {
                Widgets.MouseAttachedLabel(CellRefusal(target) ?? (opening ? "Place outside end" : "Place blessed land"));
            });
        }

        private static IntVec3 FindInsideCell(GuImmortalEnvironmentRecord land)
        {
            var map = land.LiveMap;
            if (map == null) return IntVec3.Invalid;
            foreach (var cell in GenRadial.RadialCellsAround(map.Center, 8f, true))
                if (GuImmortalEnvironments.CanBuildEndpoint(map, cell)) return cell;
            return IntVec3.Invalid;
        }

        private static void Materialize(GuImmortalEnvironmentRecord land, Action leavePanel)
        {
            if (!GuImmortalEnvironments.Instance.TryMaterialize(land, out var reason))
            {
                Reject(reason);
                return;
            }
            var map = land.LiveMap;
            var target = new GlobalTargetInfo(map.Center, map);
            Messages.Message("Blessed land materialized.", target, MessageTypeDefOf.PositiveEvent, false);
            leavePanel();
            CameraJumper.TryJump(target, CameraJumper.MovementMode.Cut);
        }

        private static void ConfirmRetraction(GuImmortalEnvironmentRecord land, Pawn owner, Pawn[] companions)
        {
            string travelers = companions.Length == 0 ? "No companions are selected to return."
                : $"Selected companions returning with the land's retraction: {string.Join(", ", companions.Select(pawn => pawn.LabelShort))}.";
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                "Retract this blessed land into its owner? The placed site and all entrances will close. "
                + "The owner, if inside, and the selected companions will return beside the site. "
                + $"All other occupants and contents stay inside.\n\n{travelers}",
                () => Report(GuImmortalEnvironments.Instance.Retract(GuImmortalEnvironments.NewOperation(), land.Id, owner, companions),
                    "Blessed land retracted. The owner now carries it.", owner),
                title: Retract));
        }

        internal static string CloseRefusal(GuImmortalEnvironmentRecord land, string id)
        {
            var owner = land?.Owner;
            if (owner == null || owner.Faction != Faction.OfPlayer) return "The owner is outside your control.";
            return GuImmortalEnvironments.CloseEntranceRefusal(land, owner, id, out _);
        }

        internal static void CloseRoute(GuImmortalEnvironmentRecord land, string id)
        {
            var refusal = CloseRefusal(land, id);
            if (refusal != null) { Reject(refusal); return; }
            var route = land.Routes.Find(candidate => candidate.Id == id);
            var target = route?.Outside is { Spawned: true } outside
                ? new GlobalTargetInfo(outside.Position, outside.Map) : new GlobalTargetInfo(land.Owner);
            Report(GuImmortalEnvironments.Instance.CloseEntrance(GuImmortalEnvironments.NewOperation(), land.Id, land.Owner, id),
                "Entrance closed at both ends.", target);
        }

        internal static string CrossingLabel(GuImmortalCrossingDirection direction) =>
            direction == GuImmortalCrossingDirection.Inbound ? "Enter" : "Exit";

        internal static string CrossingRefusal(Building_GuImmortalEntrance end, Pawn pawn)
        {
            if (end is not { Spawned: true }) return "This blessed land entrance is closed.";
            var refusal = GuImmortalEnvironments.Instance.CrossingRefusal(end.Land, end.EntranceId, end.Direction, pawn, out _);
            return refusal ?? (!pawn.CanReach(end, PathEndMode.Touch, Danger.Some) ? "There is no path to the entrance." : null);
        }

        internal static void ChooseTraveler(Building_GuImmortalEntrance end)
        {
            Find.Targeter.BeginTargeting(TargetingParameters.ForPawns(), target => OrderCrossing(end, target.Pawn), null, target =>
            {
                var reason = CrossingRefusal(end, target.Pawn);
                if (reason == null) return true;
                Reject(reason);
                return false;
            },
                onGuiAction: _ => Widgets.MouseAttachedLabel("Choose a colonist to cross"));
        }

        internal static bool OrderCrossing(Building_GuImmortalEntrance end, Pawn pawn, Thing goods = null)
        {
            var refusal = CrossingRefusal(end, pawn);
            if (refusal != null) { Reject(refusal); return false; }
            if (end.Order(pawn, goods)) return true;
            Reject("The colonist cannot start crossing right now.");
            return false;
        }

        internal static FloatMenuOption Option(string label, string reason, Action action) =>
            new(reason == null ? label : $"{label} ({reason})", reason == null ? action : null);

        internal static string CellLabel(IntVec3 cell) => $"({cell.x}, {cell.z})";

        internal static bool Report(GuImmortalOperationResult result, string success, GlobalTargetInfo target)
        {
            if (result.Status == GuImmortalOperationStatus.Committed)
            {
                Messages.Message(success, target, MessageTypeDefOf.PositiveEvent, false);
                return true;
            }
            Reject(result.Reason);
            return false;
        }

        private static void Reject(string reason) => Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
    }
}
