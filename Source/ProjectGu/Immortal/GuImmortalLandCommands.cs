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
        internal enum ActionKind { Place, Retract, OpenEntrance, CloseEntrance }

        internal readonly record struct Availability(bool CanUse, bool Materialized, bool Placed,
            bool HasEntrances, bool HasSelectedEntrance, bool OnSurface, bool Inside,
            bool OnSiteMap, bool BesideSite);

        internal static string Label(ActionKind action) => action switch
        {
            ActionKind.Place => "Place",
            ActionKind.Retract => "Retract",
            ActionKind.OpenEntrance => "Open entrance",
            ActionKind.CloseEntrance => "Close entrance",
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };

        internal static string Refusal(ActionKind action, Availability state)
        {
            if (!state.CanUse) return "Only the standing colony owner can use this command.";
            if (!state.Materialized && action != ActionKind.CloseEntrance)
                return "Materialize the blessed land before using this command.";

            return action switch
            {
                ActionKind.Place when state.Placed => "This blessed land is already placed.",
                ActionKind.Place when state.HasEntrances => "Close its entrances before placing this blessed land.",
                ActionKind.Place when !state.OnSurface => "The owner must be on the surface to place this blessed land.",
                ActionKind.Retract when !state.Placed => "Place the blessed land before retracting it.",
                ActionKind.Retract when !state.Inside && !state.BesideSite => "Retract from inside the blessed land or beside its placed site.",
                ActionKind.OpenEntrance when state.HasEntrances => "Close the existing entrance before opening another.",
                ActionKind.OpenEntrance when state.Placed && !state.OnSiteMap && !state.Inside =>
                    "The owner must be inside the blessed land or on the placed site's map.",
                ActionKind.OpenEntrance when !state.Placed && !state.OnSurface => "The owner must be on the surface to open an entrance.",
                ActionKind.CloseEntrance when !state.HasSelectedEntrance => "That entrance is already closed.",
                _ => null
            };
        }

        internal static string Refusal(ActionKind action, GuImmortalEnvironmentRecord land, string entranceId = null)
        {
            if (land == null) return "This blessed land is unavailable.";
            var owner = land.Owner;
            var ownerMap = owner?.Map;
            var inside = land.LiveMap;
            var site = land.PlacementAnchor;
            var siteMap = site?.Map;
            bool onSiteMap = siteMap != null && ownerMap == siteMap;
            return Refusal(action, new Availability(
                owner?.Faction == Faction.OfPlayer && GuImmortalEnvironments.CanUseLandCommands(owner),
                inside != null, land.Placement.Kind == GuImmortalPlacementKind.Placed,
                land.Routes.Count > 0, entranceId != null && land.Routes.Exists(route => route.Id == entranceId),
                IsSurface(ownerMap), inside != null && ownerMap == inside, onSiteMap,
                onSiteMap && owner.Position.AdjacentTo8WayOrInside(site.Cell)));
        }

        internal static void Execute(ActionKind action, GuImmortalEnvironmentRecord land, string entranceId = null,
            Action beginTargeting = null)
        {
            if (Refusal(action, land, entranceId) is { } reason)
            {
                Reject(reason);
                return;
            }

            switch (action)
            {
                case ActionKind.Place:
                case ActionKind.OpenEntrance:
                    TargetCell(action, land, beginTargeting);
                    break;
                case ActionKind.Retract:
                    ConfirmRetraction(land);
                    break;
                case ActionKind.CloseEntrance:
                    CloseEntrance(land, entranceId);
                    break;
            }
        }

        private static void TargetCell(ActionKind action, GuImmortalEnvironmentRecord land, Action beginTargeting)
        {
            bool opening = action == ActionKind.OpenEntrance;
            bool atSite = opening && land.Placement.Kind == GuImmortalPlacementKind.Placed;
            var targetMap = atSite ? land.PlacementAnchor?.Map : land.Owner.Map;
            if (!IsSurface(targetMap))
            {
                Reject("The surface map is unavailable.");
                return;
            }
            if (opening && !FindInsideCell(land.LiveMap).IsValid)
            {
                Reject("Clear a cell near the center of the blessed land.");
                return;
            }

            string CellRefusal(IntVec3 cell)
            {
                if (Refusal(action, land) is { } reason) return reason;
                if (Find.CurrentMap != targetMap || !IsSurface(targetMap))
                    return "Choose a cell on the surface map.";
                var owner = land.Owner;
                if (atSite && (land.PlacementAnchor?.Map != targetMap
                    || !land.PlacementAnchor.Cell.AdjacentTo8WayOrInside(cell)))
                    return "Choose a cell beside the placed site.";
                if ((!atSite || owner.Map != land.LiveMap)
                    && (owner.Map != targetMap || !owner.Position.AdjacentTo8WayOrInside(cell)))
                    return "Choose a cell beside the owner.";
                return GuImmortalEnvironments.CanBuildEndpoint(targetMap, cell) ? null : "Choose a clear, visible cell.";
            }

            beginTargeting?.Invoke();
            CameraJumper.TryJump(atSite ? land.PlacementAnchor.Cell : land.Owner.Position, targetMap);
            var highlightedCell = new List<IntVec3>(1);
            Find.Targeter.BeginTargeting(TargetingParameters.ForCell(),
                action: target =>
                {
                    var outside = new GuImmortalMapAnchor(targetMap, target.Cell);
                    var environments = GuImmortalEnvironments.Instance;
                    if (!opening)
                    {
                        var result = environments.Place(GuImmortalEnvironments.NewOperation(), land.Id, land.Owner, outside.Location);
                        Report(result, "Blessed land placed.", new TargetInfo(outside.Cell, targetMap));
                        return;
                    }

                    var insideMap = land.LiveMap;
                    var inside = FindInsideCell(insideMap);
                    if (!inside.IsValid)
                    {
                        Reject("Clear a cell near the center of the blessed land.");
                        return;
                    }
                    var operation = GuImmortalEnvironments.NewOperation();
                    var entrance = new GuImmortalEntrance(operation.Value, outside.Location, inside);
                    Report(environments.OpenEntrance(operation, land.Id, land.Owner, entrance), "Blessed land entrance opened.",
                        new LookTargets(new TargetInfo(outside.Cell, targetMap), new TargetInfo(inside, insideMap)));
                },
                highlightAction: target =>
                {
                    if (Find.CurrentMap is not { } map || !target.Cell.InBounds(map)) return;
                    highlightedCell.Clear();
                    highlightedCell.Add(target.Cell);
                    GenDraw.DrawFieldEdges(highlightedCell, CellRefusal(target.Cell) == null ? Color.green : Color.red);
                },
                targetValidator: target =>
                {
                    if (CellRefusal(target.Cell) is not { } reason) return true;
                    Reject(reason);
                    return false;
                },
                playSoundOnAction: false,
                onGuiAction: target =>
                {
                    Widgets.MouseAttachedLabel(CellRefusal(target.Cell) ?? "Choose a cell", yOffset: 34f);
                });
        }

        private static bool IsSurface(Map map) => map?.Tile.Layer?.IsRootSurface == true;

        private static IntVec3 FindInsideCell(Map map)
        {
            if (map != null)
                foreach (var cell in GenRadial.RadialCellsAround(map.Center, 8f, true))
                    if (GuImmortalEnvironments.CanBuildEndpoint(map, cell)) return cell;
            return IntVec3.Invalid;
        }

        private static void ConfirmRetraction(GuImmortalEnvironmentRecord land)
        {
            var owner = land.Owner;
            var map = land.LiveMap;
            var companions = Find.Selector.SelectedObjects.OfType<Pawn>()
                .Where(pawn => pawn != owner && pawn.Map == map).ToArray();
            bool ownerInside = owner.Map == map;
            var travelers = ownerInside ? companions.Prepend(owner) : companions.AsEnumerable();
            string names = string.Join(", ", travelers.Select(pawn => pawn.LabelShort));
            string returns = names.Length == 0 ? "No pawns will return to the surface." : $"Returning to the surface: {names}.";
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                $"Retract this blessed land?\n\n{returns}\nAll entrances will close.", () =>
                {
                    if (Refusal(ActionKind.Retract, land) is { } reason)
                    {
                        Reject(reason);
                        return;
                    }
                    if ((owner.Map == land.LiveMap) != ownerInside)
                    {
                        Reject("The owner changed maps. Confirm retraction again.");
                        return;
                    }
                    var site = land.PlacementAnchor;
                    var targets = site?.Map is { } surface
                        ? new LookTargets(new GlobalTargetInfo(site.Cell, surface), owner)
                        : new LookTargets(owner);
                    var result = GuImmortalEnvironments.Instance.Retract(GuImmortalEnvironments.NewOperation(),
                        land.Id, owner, companions);
                    Report(result, "Blessed land retracted.", targets);
                }));
        }

        private static void CloseEntrance(GuImmortalEnvironmentRecord land, string entranceId)
        {
            var anchor = land.Routes.Find(route => route.Id == entranceId).Anchor;
            var targets = anchor?.Map is { } map ? new LookTargets(anchor.Cell, map) : new LookTargets(land.Owner);
            var result = GuImmortalEnvironments.Instance.CloseEntrance(GuImmortalEnvironments.NewOperation(),
                land.Id, land.Owner, entranceId);
            Report(result, "Blessed land entrance closed.", targets);
        }

        internal static string CrossingLabel(Building_GuImmortalEntrance entrance) =>
            entrance.Direction == GuImmortalCrossingDirection.Inbound ? "Enter" : "Exit";

        internal static string CrossingRefusal(Building_GuImmortalEntrance entrance, Pawn pawn)
        {
            var environments = GuImmortalEnvironments.Instance;
            if (environments == null) return "This blessed land is unavailable.";
            return environments.CrossingRefusal(entrance.Land, entrance.EntranceId, entrance.Direction, pawn, out _)
                ?? (pawn.CanReach(entrance, PathEndMode.Touch, Danger.Some) ? null : "There is no path to the entrance.");
        }

        internal static void OrderCrossing(Building_GuImmortalEntrance entrance, Pawn pawn, Thing goods = null)
        {
            if (CrossingRefusal(entrance, pawn) is { } reason)
            {
                Reject(reason);
                return;
            }
            var job = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("GU_ImmortalCrossEntrance"), entrance, goods);
            if (goods != null) job.count = goods.stackCount;
            pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }

        internal static bool Cross(Building_GuImmortalEntrance entrance, Pawn pawn, GuImmortalOperationId operation)
        {
            var result = GuImmortalEnvironments.Instance.Cross(operation, entrance.EnvironmentId, entrance.EntranceId,
                entrance.Direction, pawn);
            string verb = entrance.Direction == GuImmortalCrossingDirection.Inbound ? "entered" : "exited";
            return Report(result, $"{pawn.LabelShort} {verb} the blessed land.", pawn);
        }

        internal static void JumpToPlacedSite(GuImmortalEnvironmentRecord land)
        {
            if (land.PlacementAnchor is { Map: { } map } anchor) CameraJumper.TryJump(anchor.Cell, map);
            else if (land.PlacedSite is { Spawned: true } site) CameraJumper.TryJumpAndSelect(site);
        }

        internal static void JumpToEntrance(Building_GuImmortalEntrance entrance)
        {
            if (entrance is { Spawned: true }) CameraJumper.TryJumpAndSelect(entrance);
            else Reject("That end of the entrance is unavailable.");
        }

        internal static void JumpToInterior(GuImmortalEnvironmentRecord land)
        {
            if (land.LiveMap is { } map) CameraJumper.TryJump(map.Center, map, CameraJumper.MovementMode.Cut);
            else GuImmortalRemoteView.Open(land, null);
        }

        internal static void JumpToOwner(Pawn owner)
        {
            if (owner != null) CameraJumper.TryJumpAndSelect(owner);
        }

        internal static void Materialize(GuImmortalEnvironmentRecord land, Action beforeJump)
        {
            if (!GuImmortalEnvironments.Instance.TryMaterialize(land, out var reason))
            {
                Reject(reason);
                return;
            }
            var map = land.LiveMap;
            Success("Blessed land materialized.", new TargetInfo(map.Center, map));
            beforeJump?.Invoke();
            JumpToInterior(land);
        }

        internal static void Reject(string reason) => Messages.Message(reason, MessageTypeDefOf.RejectInput, false);

        private static bool Report(GuImmortalOperationResult result, string message, LookTargets targets)
        {
            if (result.Status != GuImmortalOperationStatus.Committed)
            {
                Reject(result.Reason);
                return false;
            }
            Success(message, targets);
            return true;
        }

        private static void Success(string message, LookTargets targets) =>
            Messages.Message(message, targets, MessageTypeDefOf.PositiveEvent, false);
    }
}
