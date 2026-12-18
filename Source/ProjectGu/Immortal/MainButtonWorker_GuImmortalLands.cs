using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Immortal
{
    public sealed class MainButtonWorker_GuImmortalLands : MainButtonWorker
    {
        public override bool Visible => base.Visible && GuImmortalEnvironments.Instance?.Records.Count > 0;

        public override void Activate() => Find.WindowStack.Add(new Dialog_GuImmortalLands());
    }

    internal sealed class Dialog_GuImmortalLands : Window
    {
        private Vector2 scroll;
        public override Vector2 InitialSize => new(530f, 400f);

        internal Dialog_GuImmortalLands()
        {
            doCloseX = true;
            draggable = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width - 30f, 32f), "Blessed lands");
            Text.Font = GameFont.Small;

            var lands = GuImmortalEnvironments.Instance.Records;
            var viewport = new Rect(0f, 36f, inRect.width, inRect.height - 36f);
            float width = viewport.width - 16f;
            float height = lands.Sum(land => 32f + GuImmortalLandControls.Height(land));
            Widgets.BeginScrollView(viewport, ref scroll, new Rect(0f, 0f, width, height));
            float y = 0f;
            foreach (var land in lands)
            {
                Widgets.Label(new Rect(0f, y, width, 26f), land.Owner?.LabelShortCap ?? "Owner unavailable");
                y += 26f;
                GuImmortalLandControls.Draw(new Rect(0f, y, width, GuImmortalLandControls.Height(land)), land, () => Close());
                y += GuImmortalLandControls.Height(land) + 6f;
            }
            Widgets.EndScrollView();
        }
    }

    internal static class GuImmortalLandControls
    {
        private const float RowHeight = 28f;
        internal static float Height(GuImmortalEnvironmentRecord land) => (2 + land.Routes.Count) * RowHeight + 24f;

        internal static void Draw(Rect rect, GuImmortalEnvironmentRecord land, Action beforeJump = null)
        {
            bool placed = land.Placement.Kind == GuImmortalPlacementKind.Placed;
            bool abstractLand = land.Representation == GuImmortalRepresentation.Abstract;
            string location = placed
                ? $"Placed at {land.PlacementAnchor?.Map?.Parent?.Label ?? "tile " + land.Placement.Site}, {land.PlacementAnchor?.Cell}"
                : $"Carried by {land.Owner?.LabelShort ?? "its owner"}";
            string representation = abstractLand ? "Abstract" : land.LiveMap != null ? "Materialized" : "Map unavailable";
            int open = land.Routes.Count(route => route.IsOpen(land));
            var state = new Rect(rect.x, rect.y, rect.width, 24f);
            Widgets.Label(state, $"{location}  ·  {representation}  ·  {(open == 0 ? "Entrance closed" : $"{open} open")}");
            float y = state.yMax;

            void Jump(Action jump)
            {
                beforeJump?.Invoke();
                jump();
            }

            Rect Button(int column, int columns)
            {
                float width = rect.width / columns;
                return new Rect(rect.x + column * width, y, width - 4f, RowHeight - 4f);
            }

            bool viewerOwnsLand = land.Owner?.Faction == Faction.OfPlayer;
            if (Widgets.ButtonText(Button(0, 3), land.LiveMap != null ? "Jump inside" : "View land"))
                Jump(() => GuImmortalLandCommands.JumpToInterior(land));
            if (Widgets.ButtonText(Button(1, 3), "Jump to owner", active: land.Owner?.Tile.Valid == true || land.Owner?.MapHeld != null))
                Jump(() => GuImmortalLandCommands.JumpToOwner(land.Owner));
            if (placed && Widgets.ButtonText(Button(2, 3), "Jump to site"))
                Jump(() => GuImmortalLandCommands.JumpToPlacedSite(land));
            else if (!placed && abstractLand && viewerOwnsLand && Widgets.ButtonText(Button(2, 3), "Materialize"))
                GuImmortalLandCommands.Materialize(land, beforeJump);

            y += RowHeight;
            DrawAction(Button(0, 3), placed ? GuImmortalLandCommands.ActionKind.Retract : GuImmortalLandCommands.ActionKind.Place,
                land, beforeJump: beforeJump);
            if (land.Routes.Count == 0)
                DrawAction(Button(1, 3), GuImmortalLandCommands.ActionKind.OpenEntrance, land, beforeJump: beforeJump);

            y += RowHeight;
            foreach (var route in land.Routes.ToArray())
            {
                if (Widgets.ButtonText(Button(0, 3), "Surface end", active: route.Outside?.Spawned == true))
                    Jump(() => GuImmortalLandCommands.JumpToEntrance(route.Outside));
                if (Widgets.ButtonText(Button(1, 3), "Inside end", active: route.Inside?.Spawned == true))
                    Jump(() => GuImmortalLandCommands.JumpToEntrance(route.Inside));
                DrawAction(Button(2, 3), GuImmortalLandCommands.ActionKind.CloseEntrance, land, route.Id);
                y += RowHeight;
            }
        }

        private static void DrawAction(Rect rect, GuImmortalLandCommands.ActionKind action, GuImmortalEnvironmentRecord land,
            string entranceId = null, Action beforeJump = null)
        {
            var reason = GuImmortalLandCommands.Refusal(action, land, entranceId);
            if (Widgets.ButtonText(rect, GuImmortalLandCommands.Label(action), active: reason == null))
                GuImmortalLandCommands.Execute(action, land, entranceId, beforeJump);
            if (reason != null) TooltipHandler.TipRegion(rect, reason);
        }
    }
}
