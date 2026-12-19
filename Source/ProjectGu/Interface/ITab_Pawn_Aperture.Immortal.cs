using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectGu.Interface
{
    /// <summary>
    /// The first page of the Aperture tab for an ascended immortal (ABC-4): immortal essence, the blessed land and a summary
    /// of retained Gu. Gu management and techniques use the ordinary Gu and Techniques pages. Mortal cultivation, walls,
    /// breakthroughs and primeval essence controls are deliberately absent.
    /// </summary>
    public sealed partial class ITab_Pawn_Aperture
    {
        private Vector2 immortalScroll;
        private float immortalContentHeight = 600f;

        private void DrawImmortalOverview(Rect rect)
        {
            if (Concealed(rect)) return;
            var view = View;
            var land = view.Land;
            Rect viewRect = new Rect(0f, 0f, rect.width - 16f, immortalContentHeight);
            Widgets.BeginScrollView(rect, ref immortalScroll, viewRect);
            float y = 0f;
            Rect c = new Rect(0f, 0f, viewRect.width, 0f);

            ApertureTabStyle.Line(c, ref y, "Immortal essence", ApertureTabStyle.Heading, GameFont.Medium);
            if (land.EssenceProduction == null)
                ApertureTabStyle.Line(c, ref y, "This blessed land does not produce immortal essence yet.", ApertureTabStyle.Muted);
            else
            {
                float fill = view.ImmortalEssenceCapacity > 0 ? Mathf.Clamp01((float)(view.ImmortalEssence / view.ImmortalEssenceCapacity)) : 0f;
                Rect bar = new Rect(c.x, y, c.width, 22f);
                Widgets.FillableBar(bar, fill);
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(bar, $"{view.ImmortalEssence:0.##} / {view.ImmortalEssenceCapacity:0.##} green grape immortal essence");
                Text.Anchor = TextAnchor.UpperLeft;
                y += 28f;
                ApertureTabStyle.Line(c, ref y, $"Produced by the blessed land in its own time: {land.EffectiveTimeFlow:0.##}× the outside world.",
                    ApertureTabStyle.Body, GameFont.Small);
                if (view.ImmortalEssenceNote != null) ApertureTabStyle.Line(c, ref y, view.ImmortalEssenceNote, ApertureTabStyle.Warning);
            }
            y += 8f;

            DrawBlessedLand(c, ref y, land, view.CanManage);
            y += 4f;

            ApertureTabStyle.Line(c, ref y, $"Retained Gu: {view.Claims}/{view.ClaimCapacity} places", ApertureTabStyle.Heading, GameFont.Medium);
            var stored = view.Gu.Where(entry => entry.Placement == GuApertureGuPlacement.Aperture).ToList();
            if (stored.Count == 0)
                ApertureTabStyle.Line(c, ref y, "No Gu is kept in this immortal aperture.", ApertureTabStyle.Muted);
            foreach (var entry in stored)
            {
                string allegiance = entry.RecognizesHost ? "recognizes this immortal" : entry.OwnerName != null ? $"recognizes {entry.OwnerName}" : "unrefined";
                string hunger = entry.Nourishment.Impaired ? " · withering from starvation"
                    : entry.Record.Species?.SimulatedFeeding != null ? $" · {LevelLabel(entry.Nourishment.Level).ToLowerInvariant()}" : "";
                ApertureTabStyle.Line(c, ref y, $"{entry.Record.Species?.LabelCap ?? entry.Record.SpeciesDefName} · {allegiance}{hunger}",
                    entry.Nourishment.Impaired ? ApertureTabStyle.Warning : ApertureTabStyle.Body);
            }
            ApertureTabStyle.Line(c, ref y, "Feed, store and withdraw Gu on the Gu page. Their techniques are listed on the Techniques page.",
                ApertureTabStyle.Muted, GameFont.Tiny, 8f);

            ApertureTabStyle.Line(c, ref y, "Mortal cultivation has ended", ApertureTabStyle.Heading, GameFont.Medium);
            ApertureTabStyle.Line(c, ref y, "The mortal aperture was shattered in ascension. Aperture walls, minor stages, breakthroughs and primeval essence no longer apply.",
                ApertureTabStyle.Muted);
            ApertureTabStyle.Line(c, ref y, "Refining new Gu and using mortal Gu techniques as an immortal await a decision on how immortal essence pays for them.",
                ApertureTabStyle.Muted, GameFont.Tiny);

            immortalContentHeight = Mathf.Max(y + 8f, rect.height);
            Widgets.EndScrollView();
        }
    }
}
