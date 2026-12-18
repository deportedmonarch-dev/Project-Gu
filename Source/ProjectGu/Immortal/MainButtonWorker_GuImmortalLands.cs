using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Immortal
{
    public sealed class MainButtonWorker_GuImmortalLands : MainButtonWorker
    {
        public override bool Visible => base.Visible && GuImmortalEnvironments.Instance?.Records.Count > 0;

        public override void Activate()
        {
            if (GuImmortalEnvironments.Instance is { } environments)
                Find.WindowStack.Add(new Window_GuImmortalLands(environments));
        }
    }

    internal sealed class Window_GuImmortalLands : Window
    {
        private readonly GuImmortalEnvironments environments;
        private Vector2 scroll;
        private float contentHeight;

        public override Vector2 InitialSize => new(Mathf.Min(650f, UI.screenWidth), Mathf.Min(430f, UI.screenHeight));

        internal Window_GuImmortalLands(GuImmortalEnvironments environments)
        {
            this.environments = environments;
            doCloseX = true;
        }

        public override void DoWindowContents(Rect rect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(rect.x, rect.y, rect.width - 30f, 32f), "Immortal Lands");
            Text.Font = GameFont.Small;
            var viewport = new Rect(rect.x, rect.y + 40f, rect.width, rect.height - 40f);
            var view = new Rect(0f, 0f, viewport.width - 16f, Mathf.Max(viewport.height, contentHeight));
            Widgets.BeginScrollView(viewport, ref scroll, view);
            float y = 0;
            foreach (var land in environments.Records)
            {
                const float buttonWidth = 98f;
                const float padding = 8f;
                float textWidth = view.width - buttonWidth - padding * 3f;
                string owner = land.Owner?.LabelShortCap ?? "Owner unknown";
                string details = GuImmortalLandPanel.State(land);
                foreach (var route in land.Routes)
                    if (route.IsOpen(land)) details += "\n" + GuImmortalLandPanel.EndLocations(land, route);
                float ownerHeight = Text.CalcHeight(owner, textWidth);
                float detailsHeight = Text.CalcHeight(details, textWidth);
                float height = Mathf.Max(70f, ownerHeight + detailsHeight + padding * 2f);
                Widgets.DrawMenuSection(new Rect(0f, y, view.width, height));
                Widgets.Label(new Rect(padding, y + padding, textWidth, ownerHeight), owner);
                Widgets.Label(new Rect(padding, y + padding + ownerHeight, textWidth, detailsHeight), details);
                float buttonX = view.width - buttonWidth - padding;
                if (Widgets.ButtonText(new Rect(buttonX, y + padding, buttonWidth, 26f), "Jump"))
                    GuImmortalLandPanel.ShowJumpMenu(land, () => Close());
                if (land.Owner?.Faction == Faction.OfPlayer
                    && Widgets.ButtonText(new Rect(buttonX, y + padding + 30f, buttonWidth, 26f), "Actions"))
                    GuImmortalLandPanel.ShowActions(land, () => Close());
                y += height + 6f;
            }
            contentHeight = y;
            Widgets.EndScrollView();
        }
    }
}
