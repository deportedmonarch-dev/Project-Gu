using UnityEngine;
using Verse;

namespace ProjectGu.Springs
{
    public sealed partial class CompGuSpiritSpring
    {
        private SpringReserveGizmo reserveGizmo;

        [StaticConstructorOnStartup]
        private sealed class SpringReserveGizmo(CompGuSpiritSpring spring) : Gizmo
        {
            private static readonly Texture2D PrimevalBar = SolidColorMaterials.NewSolidColorTexture(new Color(0.36f, 0.56f, 0.61f));
            private static readonly Texture2D BasicBar = SolidColorMaterials.NewSolidColorTexture(new Color(0.30f, 0.49f, 0.32f));
            private static readonly Texture2D GuYueBar = SolidColorMaterials.NewSolidColorTexture(new Color(0.46f, 0.38f, 0.60f));

            public override float Order { get => 100f; set => base.Order = value; }
            public override float GetWidth(float maxWidth) => Mathf.Min(230f, maxWidth);

            public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
            {
                var rect = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), Height);
                Widgets.DrawWindowBackground(rect);
                var row = rect.ContractedBy(5f);
                row.height = 20f;
                var font = Text.Font;
                var anchor = Text.Anchor;
                Text.Font = GameFont.Tiny;
                int maxReserve = spring.ManagedSpring ? spring.Profile?.initialReserve ?? 0 : spring.Props.initialReserve;
                DrawRow(row, "Primeval reserve", spring.Reserve, maxReserve, PrimevalBar);
                row.y += 22f;
                DrawRow(row, "Basic nourishment", spring.BasicNourishment, NourishmentCapacity, BasicBar);
                if (GuMoonlightStudy.Research?.IsFinished == true || spring.GuYueNourishment > 0)
                {
                    row.y += 22f;
                    DrawRow(row, "Gu Yue nourishment", spring.GuYueNourishment, NourishmentCapacity, GuYueBar);
                }
                if (spring.basicSpreadBlocked && spring.BasicNourishment > 0)
                    TooltipHandler.TipRegion(new Rect(rect.x, rect.y + 27f, rect.width, 20f),
                        "At the last nourishment pass, spirit grass had no suitable space to spread near mature patches. Nourishment still maintains existing plants.");
                if (spring.guYueSpreadBlocked && spring.GuYueNourishment > 0)
                    TooltipHandler.TipRegion(new Rect(rect.x, rect.y + 49f, rect.width, 20f),
                        "At the last nourishment pass, Moon Orchids had no suitable space to spread near mature plants. Nourishment still maintains existing plants.");
                Text.Anchor = anchor;
                Text.Font = font;
                return new GizmoResult(GizmoState.Clear);
            }

            private static void DrawRow(Rect row, string label, int value, int capacity, Texture2D fill)
            {
                var bar = row;
                bar.xMin += row.width * 0.53f;
                row.xMax = bar.xMin - 3f;
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(row, label);
                Widgets.FillableBar(bar, capacity > 0 ? Mathf.Clamp01((float)value / capacity) : 0f, fill, BaseContent.BlackTex, true);
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(bar, $"{Mathf.Max(0, value)} / {capacity}");
            }
        }
    }
}
