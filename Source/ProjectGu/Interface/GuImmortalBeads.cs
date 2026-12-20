using System;
using ProjectGu.Combat;
using ProjectGu.Cultivation;
using ProjectGu.Immortal;
using UnityEngine;
using Verse;

namespace ProjectGu.Interface
{
    /// <summary>
    /// ABC-14. Immortal essence shown as discrete beads of one rank, never as a fill bar: one bead mark per whole bead (up
    /// to a row), a count, and the fractional bead left over by expenditure. The bead mark is drawn procedurally
    /// (provisional presentation, no external art).
    /// </summary>
    [StaticConstructorOnStartup]
    internal static class GuImmortalBeads
    {
        private static readonly Texture2D Bead = MakeBead();

        internal static Color RankColor(int rank) =>
            GuApertureRankDef.ForRank(rank)?.StageColor(0) is { } color && color.a > 0f ? color : new Color(0.55f, 0.85f, 0.35f);

        /// <summary>Whole beads plus the exact fractional bead, from fixed-point units.</summary>
        internal static decimal BeadsOf(long units) => (decimal)units / IGuEssenceStock.UnitsPerEssence;

        internal static string Describe(decimal beads, int rank = 6) =>
            $"{GuAbilityHost.FormatBeads(beads)} {GuAbilityHost.BeadLabel} {(beads == 1m ? "bead" : "beads")} (Rank {rank} immortal essence)";

        /// <summary>A row of bead marks in <paramref name="rect"/>; returns the width used.</summary>
        internal static float DrawRow(Rect rect, decimal beads, int rank = 6)
        {
            float size = rect.height;
            int fit = Math.Max(1, (int)(rect.width / (size + 2f)));
            decimal wholeDecimal = decimal.Floor(beads);
            int whole = wholeDecimal > fit ? fit : (int)wholeDecimal;
            decimal fraction = beads - wholeDecimal;
            var color = RankColor(rank);
            float x = rect.x;
            var old = GUI.color;
            for (int i = 0; i < whole; i++)
            {
                GUI.color = color;
                GUI.DrawTexture(new Rect(x, rect.y, size, size), Bead);
                x += size + 2f;
            }
            if (fraction > 0m && whole < fit)
            {
                // The partly spent bead: a smaller, fainter mark sized by what remains.
                float scale = 0.35f + 0.65f * (float)fraction;
                float s = size * scale;
                GUI.color = new Color(color.r, color.g, color.b, 0.55f);
                GUI.DrawTexture(new Rect(x + (size - s) / 2f, rect.y + (size - s) / 2f, s, s), Bead);
                x += size + 2f;
            }
            GUI.color = old;
            return x - rect.x;
        }

        private static Texture2D MakeBead()
        {
            const int n = 32;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "GU_ImmortalBead", filterMode = FilterMode.Bilinear };
            var pixels = new Color[n * n];
            float c = (n - 1) / 2f, r = n / 2f - 1f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - c, dy = y - c, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Clamp01(r - d);
                    // Lit from the upper left: a bright highlight over a darker rim.
                    float hx = x - c * 0.6f, hy = y - c * 1.4f;
                    float light = Mathf.Clamp01(1.15f - Mathf.Sqrt(hx * hx + hy * hy) / n);
                    float shade = Mathf.Lerp(0.55f, 1f, light);
                    pixels[y * n + x] = new Color(shade, shade, shade, edge);
                }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }

    /// <summary>The immortal's bead reserve beside their Gu commands, like the psyfocus gizmo beside psycasts (ABC-14).</summary>
    internal sealed class GuImmortalEssenceGizmo(GuImmortalEnvironmentRecord land) : Gizmo
    {
        public override float Order { get => -90f; set => base.Order = value; }

        public override float GetWidth(float maxWidth) => Mathf.Min(170f, maxWidth);

        public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
        {
            var panel = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), Height);
            Widgets.DrawWindowBackground(panel);
            var content = panel.ContractedBy(6f);
            var beads = land?.EssenceProduction is { } stock ? GuImmortalBeads.BeadsOf(stock.TotalUnits) : 0m;
            ApertureTabStyle.Label(new Rect(content.x, content.y, content.width, 18f), "Immortal essence · R6", Color.white, GameFont.Tiny);
            GuImmortalBeads.DrawRow(new Rect(content.x, content.y + 20f, content.width, 16f), beads);
            ApertureTabStyle.Label(new Rect(content.x, content.y + 38f, content.width, 20f),
                $"{GuAbilityHost.FormatBeads(beads)} {GuAbilityHost.BeadLabel} beads", Color.white, GameFont.Tiny);
            if (Mouse.IsOver(panel))
                TooltipHandler.TipRegion(panel, GuImmortalBeads.Describe(beads) + "\n\nProduced by the blessed land in its own time; no storage limit.\n\n"
                    + GuAbilityHost.ExpenditureNote);
            return new GizmoResult(GizmoState.Clear);
        }
    }
}
