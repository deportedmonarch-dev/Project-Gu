using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    internal static class GuImmortalLandPanel
    {
        internal static string State(GuImmortalEnvironmentRecord land)
        {
            string location = land.PlacedSite is { Spawned: true } site
                ? $"Placed at {Location(land.PlacementAnchor?.Map, site.Tile, land.PlacementAnchor?.Cell)}"
                : $"Carried · {OwnerLocation(land.Owner)}";
            string representation = land.Representation == GuImmortalRepresentation.Abstract ? "Abstract"
                : land.LiveMap == null ? "Materialized (map unavailable)" : "Materialized";
            return $"{location}\n{representation} · Entrance {(FirstOpenRoute(land) == null ? "closed" : "open")}";
        }

        internal static string EndLocations(GuImmortalEnvironmentRecord land, GuImmortalRoute route)
        {
            var outside = route.Outside;
            var placement = land.PlacementAnchor;
            string insideLine = $"Inside: blessed land {Coordinates(route.Inside.Position)}";
            if (land.PlacedSite is { Spawned: true } && placement?.Map == outside.Map && placement.Cell == outside.Position)
                return insideLine;
            return $"Outside: {Location(outside.Map, outside.Map.Tile, outside.Position)}\n{insideLine}";
        }

        internal static GuImmortalRoute FirstOpenRoute(GuImmortalEnvironmentRecord land)
        {
            foreach (var route in land.Routes)
                if (route.IsOpen(land)) return route;
            return null;
        }

        private static string OwnerLocation(Pawn owner)
        {
            if (owner?.MapHeld is { } map)
                return map.Tile.Layer?.IsRootSurface == true ? Location(map, map.Tile, owner.PositionHeld) : map.Parent.LabelCap;
            if (owner?.GetCaravan() is { Spawned: true } caravan) return Location(caravan.LabelCap, caravan.Tile, null);
            return owner?.Tile is { Valid: true } tile ? Location("World map", tile, null) : "owner location unavailable";
        }

        private static string Location(Map map, PlanetTile tile, IntVec3? cell) =>
            Location(map?.Parent?.LabelCap ?? "Surface", tile, cell);

        private static string Location(string label, PlanetTile tile, IntVec3? cell)
        {
            if (cell is { IsValid: true } value) label += $" {Coordinates(value)}";
            if (Prefs.DevMode && tile.Valid) label += $", tile {tile.tileId}";
            return label;
        }

        private static string Coordinates(IntVec3 cell) => $"({cell.x}, {cell.z})";

        internal static void ShowJumpMenu(GuImmortalEnvironmentRecord land, Action beforeJump = null)
        {
            var options = new List<FloatMenuOption>();
            void Add(string label, Action jump) => options.Add(new FloatMenuOption(label, () =>
            {
                beforeJump?.Invoke();
                jump();
            }));

            if (land.Owner is { } owner && (owner.MapHeld != null || owner.Tile.Valid))
                Add("Jump to owner", () => CameraJumper.TryJumpAndSelect(owner));
            if (land.PlacedSite is { Spawned: true } site)
                Add("Jump to placed site", () => CameraJumper.TryJumpAndSelect(site));
            if (land.LiveMap is { } map)
                Add("Jump to land interior", () => GuImmortalRemoteView.Open(land, map));
            else Add("View land details", () => GuImmortalRemoteView.Open(land, null));
            foreach (var route in land.Routes)
            {
                if (!route.IsOpen(land)) continue;
                Add($"Jump to outside entrance {Coordinates(route.Outside.Position)}", () => JumpToEnd(route.Outside));
                Add($"Jump to inside entrance {Coordinates(route.Inside.Position)}", () => JumpToEnd(route.Inside));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        internal static void JumpToEnd(Building_GuImmortalEntrance end) => CameraJumper.TryJumpAndSelect(end);

        internal static void ShowActions(GuImmortalEnvironmentRecord land, Action beforeAction = null)
        {
            var state = GuImmortalLandCommands.ReadAvailability(land);
            var options = new List<FloatMenuOption>();
            void Add(string label, Action run, string refusal = null) => options.Add(refusal == null
                ? new FloatMenuOption(label, () => { beforeAction?.Invoke(); run(); })
                : new FloatMenuOption($"{label} ({refusal})", null));

            if (land.EssenceProduction != null) Add("Inspect land and essence", () => GuImmortalRemoteView.Inspect(land));
            if (land.Representation == GuImmortalRepresentation.Abstract) Add("Materialize", () => GuImmortalLandCommands.Materialize(land));
            var placement = state.Placed ? GuImmortalLandAction.Retract : GuImmortalLandAction.Place;
            Add(GuImmortalLandCommands.Label(placement), () =>
            {
                if (state.Placed) GuImmortalLandCommands.ConfirmRetract(land);
                else GuImmortalLandCommands.BeginCellTargeting(land, placement);
            }, state.Refusal(placement));

            var opening = GuImmortalLandAction.OpenEntrance;
            var closing = GuImmortalLandAction.CloseEntrance;
            if (!state.HasRoutes)
                Add(GuImmortalLandCommands.Label(opening), () => GuImmortalLandCommands.BeginCellTargeting(land, opening), state.Refusal(opening));
            foreach (var route in land.Routes)
            {
                string label = GuImmortalLandCommands.Label(closing);
                if (land.Routes.Count > 1) label += $" {Coordinates(route.Anchor.Cell)}";
                Add(label, () => GuImmortalLandCommands.CloseEntrance(land, route), state.Refusal(closing));
                if (!route.IsOpen(land)) continue;
                var owner = land.Owner;
                var end = owner?.Map == route.Inside.Map ? route.Inside : route.Outside;
                Add(GuImmortalLandCommands.CrossingLabel(end), () => GuImmortalLandCommands.OrderCrossing(end, owner),
                    GuImmortalLandCommands.CrossingRefusal(end, owner));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
