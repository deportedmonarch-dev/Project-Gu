using System;
using System.Collections.Generic;
using System.Text;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectGu.Immortal
{
    internal static class GuImmortalLandPanel
    {
        internal static float Draw(Rect rect, GuImmortalEnvironmentRecord land, string heading, Action leavePanel)
        {
            string state = Describe(land);
            float innerWidth = rect.width - 12f;
            float headingHeight = Text.CalcHeight(heading, innerWidth);
            float stateHeight = Text.CalcHeight(state, innerWidth);
            rect.height = headingHeight + stateHeight + 46f;
            Widgets.DrawMenuSection(rect);
            float x = rect.x + 6f;
            float y = rect.y + 6f;
            Widgets.Label(new Rect(x, y, innerWidth, headingHeight), heading);
            y += headingHeight;
            Widgets.Label(new Rect(x, y, innerWidth, stateHeight), state);
            y += stateHeight + 4f;

            float buttonWidth = Mathf.Min(112f, (innerWidth - 6f) / 2f);
            if (Widgets.ButtonText(new Rect(x, y, buttonWidth, 28f), "Actions"))
                GuImmortalLandCommands.ShowActions(land, leavePanel);
            if (Widgets.ButtonText(new Rect(x + buttonWidth + 6f, y, buttonWidth, 28f), "Jump to"))
                ShowJumps(land, leavePanel);
            return rect.height;
        }

        internal static string Describe(GuImmortalEnvironmentRecord land)
        {
            string placement = land.Placement.Kind == GuImmortalPlacementKind.Placed
                ? $"Placed at {Location(land.PlacedSite.Tile, land.PlacementAnchor?.Cell)}"
                : $"Carried · {OwnerLocation(land.Owner)}";
            string representation = land.Representation == GuImmortalRepresentation.Abstract ? "Abstract"
                : land.LiveMap != null ? "Materialized" : "Materialized (map unavailable)";
            var lines = new StringBuilder().Append(placement).Append(" · ").Append(representation);
            bool open = false;
            foreach (var route in land.Routes)
            {
                if (!route.IsOpen(land)) continue;
                lines.Append("\nEntrance open · outside ").Append(Location(route.Outside.Map.Tile, route.Outside.Position))
                    .Append(" · inside ").Append(GuImmortalLandCommands.CellLabel(route.Inside.Position));
                open = true;
            }
            if (!open) lines.Append("\nEntrance closed");
            return lines.ToString();
        }

        private static string OwnerLocation(Pawn owner)
        {
            if (owner == null) return "owner location unavailable";
            return Location(owner.Tile, owner.MapHeld != null ? owner.PositionHeld : null);
        }

        private static string Location(PlanetTile tile, IntVec3? cell)
        {
            if (!tile.Valid) return "location unavailable";
            return cell is { IsValid: true } location ? $"tile {tile} {GuImmortalLandCommands.CellLabel(location)}" : $"tile {tile}";
        }

        private static void ShowJumps(GuImmortalEnvironmentRecord land, Action leavePanel)
        {
            var options = new List<FloatMenuOption>();
            var owner = land.Owner;
            GlobalTargetInfo ownerTarget = owner == null ? GlobalTargetInfo.Invalid
                : owner.MapHeld != null ? new GlobalTargetInfo(owner) : new GlobalTargetInfo(owner.Tile);
            Add("Jump to owner", ownerTarget);
            if (land.PlacedSite is { Spawned: true } site) Add("Jump to placed site", site);
            if (land.LiveMap is { } map) Add("Jump to land interior", new GlobalTargetInfo(map.Center, map));
            for (int i = 0; i < land.Routes.Count; i++)
            {
                var route = land.Routes[i];
                if (!route.IsOpen(land)) continue;
                string suffix = land.Routes.Count > 1 ? $" ({i + 1})" : "";
                Add("Jump to outside end" + suffix, route.Outside);
                Add("Jump to inside end" + suffix, route.Inside);
            }
            Find.WindowStack.Add(new FloatMenu(options));

            void Add(string label, GlobalTargetInfo target) =>
                options.Add(GuImmortalLandCommands.Option(label, CameraJumper.CanJump(target) ? null : "Location unavailable.", () =>
                {
                    leavePanel();
                    CameraJumper.TryJump(target, CameraJumper.MovementMode.Cut);
                }));
        }
    }
}
