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
            if (!Find.WindowStack.TryRemove(typeof(Window_GuImmortalLands)))
                Find.WindowStack.Add(new Window_GuImmortalLands());
        }
    }

    internal sealed class Window_GuImmortalLands : Window
    {
        private Vector2 scroll;
        private float contentHeight;

        public Window_GuImmortalLands()
        {
            doCloseX = true;
            draggable = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new(Mathf.Min(640f, UI.screenWidth), Mathf.Min(440f, UI.screenHeight));

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width - 36f, 30f), "Immortal lands");
            Text.Font = GameFont.Small;

            var viewport = new Rect(0f, 38f, inRect.width, inRect.height - 38f);
            var content = new Rect(0f, 0f, viewport.width - 16f, contentHeight);
            Widgets.BeginScrollView(viewport, ref scroll, content);
            float y = 0f;
            var lands = GuImmortalEnvironments.Instance?.Records;
            if (lands == null || lands.Count == 0)
                Widgets.Label(new Rect(0f, 0f, content.width, 28f), "No blessed lands.");
            else
            {
                foreach (var land in lands)
                {
                    var row = new Rect(0f, y, content.width, 0f);
                    string heading = land.Owner is { } owner ? $"{owner.LabelShortCap}'s blessed land" : "Blessed land (owner unavailable)";
                    y += GuImmortalLandPanel.Draw(row, land, heading, () => Close()) + 8f;
                }
            }
            Widgets.EndScrollView();
            contentHeight = Mathf.Max(y, viewport.height);
        }
    }
}
