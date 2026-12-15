using System;
using System.Text;
using ProjectGu.Cultivation;
using UnityEngine;
using Verse;

namespace ProjectGu.Interface
{
    internal sealed class GuEssenceGizmo(Hediff_Aperture aperture, Action openSettings) : Gizmo
    {
        public override float Order { get => -90f; set => base.Order = value; }

        public override float GetWidth(float maxWidth) => Mathf.Min(190f, maxWidth);

        public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
        {
            var panel = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), Height);
            Widgets.DrawWindowBackground(panel);
            var content = panel.ContractedBy(6f);
            var heading = new Rect(content.x, content.y, content.width, 18f);
            var bar = new Rect(content.x, heading.yMax + 1f, content.width, 19f);
            var button = new Rect(content.x, bar.yMax + 3f, content.width, 22f);
            var stock = aperture.PrimevalEssence;
            var stage = aperture.CultivationState;

            ApertureTabStyle.Label(heading, $"Primeval essence · R{stage.Rank} {stage.Stage}", Color.white, GameFont.Tiny);
            DrawStock(bar, stock);
            string volume = $"{ToEssence(stock.TotalUnits):0.##} / {ToEssence(stock.CapacityUnits):0.##}";
            ApertureTabStyle.Label(bar, volume, Color.white, GameFont.Tiny, TextAnchor.MiddleCenter);
            if (Mouse.IsOver(bar)) TooltipHandler.TipRegion(bar, DescribeStock(stock));
            if (Widgets.ButtonText(button, "Essence policy")) openSettings();
            return new GizmoResult(GizmoState.Clear);
        }

        private static void DrawStock(Rect bar, IGuEssenceStock stock)
        {
            Widgets.DrawBoxSolid(bar, ApertureTabStyle.BarBack);
            if (stock.CapacityUnits <= 0) return;
            float start = bar.x;
            for (int slot = 0; slot < GuPrimevalStock.QualityCount && start < bar.xMax; slot++)
            {
                var quality = GuPrimevalStock.QualityAt(slot);
                long units = stock.UnitsAt(quality);
                if (units == 0) continue;
                float width = Mathf.Min(bar.xMax - start, (float)((double)units / stock.CapacityUnits * bar.width));
                var color = GuApertureRankDef.ForRank(quality.Rank)?.StageColor((int)quality.Stage) ?? Color.white;
                Widgets.DrawBoxSolid(new Rect(start, bar.y, width, bar.height), Color.Lerp(color, Color.black, 0.45f));
                start += width;
            }
        }

        private static string DescribeStock(IGuEssenceStock stock)
        {
            if (stock.TotalUnits == 0) return "The primeval sea is empty.";
            var text = new StringBuilder("Stored primeval essence");
            for (int slot = 0; slot < GuPrimevalStock.QualityCount; slot++)
            {
                var quality = GuPrimevalStock.QualityAt(slot);
                long units = stock.UnitsAt(quality);
                if (units == 0) continue;
                text.AppendLine().Append($"Rank {quality.Rank} {quality.Stage}: {ToEssence(units):0.#########}");
                long reserved = units - stock.UnitsAt(quality, includeReserved: false);
                if (reserved > 0) text.Append($" ({ToEssence(reserved):0.#########} reserved)");
            }
            return text.ToString();
        }

        private static double ToEssence(long units) => (double)units / IGuEssenceStock.UnitsPerEssence;
    }
}
