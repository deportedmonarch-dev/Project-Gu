using System.Collections.Generic;
using ProjectGu.Cultivation;
using UnityEngine;
using Verse;

namespace ProjectGu.Interface
{
    internal sealed class Dialog_GuEssencePolicy : Window
    {
        private readonly Hediff_Aperture aperture;
        private readonly GuStonePolicySettings settings;
        private readonly string pawnId;
        private bool stoneUse;
        private bool automatic;
        private int budget;
        private string budgetBuffer;
        private int reserve;
        private string reserveBuffer;
        private GuEssenceSpendOrder order;
        private int protectFrom;

        internal Dialog_GuEssencePolicy(Hediff_Aperture aperture, GuStonePolicySettings settings)
        {
            this.aperture = aperture;
            this.settings = settings;
            pawnId = aperture.pawn.GetUniqueLoadID();
            var policy = settings.ForPawn(pawnId);
            stoneUse = policy.Allowed;
            automatic = policy.Automatic;
            budget = policy.DailyLimit;
            reserve = settings.TreasuryReserve;
            order = policy.SpendOrder;
            protectFrom = policy.ProtectFromSlot;
            doCloseX = true;
            forcePause = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new(470f, 410f);

        public override void DoWindowContents(Rect inRect)
        {
            var rows = new Listing_Standard();
            rows.Begin(inRect);
            rows.Label($"{aperture.pawn.LabelShort}'s essence policy");
            rows.GapLine();
            rows.CheckboxLabeled("Allow primeval stone use", ref stoneUse);
            rows.CheckboxLabeled("Absorb stones automatically when essence is low", ref automatic);
            DrawNumber(rows.GetRect(28f), "Daily stone budget (-1 for unlimited)", ref budget, ref budgetBuffer, -1);
            rows.Label($"Stones absorbed today: {settings.SpentToday(pawnId, GuStoneAbsorption.Day)}");
            DrawNumber(rows.GetRect(28f), "Colony treasury reserve (stones)", ref reserve, ref reserveBuffer, 0);
            rows.GapLine();
            if (rows.ButtonText($"Spend order: {SpendOrderLabel(order)}")) OpenSpendOrderMenu();
            if (rows.ButtonText($"Protect: {ProtectionLabel(protectFrom)}")) OpenProtectionMenu();
            rows.Label("Protected qualities stay out of ordinary costs and wall nourishment.");
            rows.Gap();
            if (rows.ButtonText("Apply"))
            {
                if (GuStoneAbsorption.Settings == settings && GuApertureActions.CanManage(aperture.pawn, aperture))
                {
                    settings.SetForPawn(pawnId, new(stoneUse, automatic, budget, protectFrom, order));
                    settings.TreasuryReserve = reserve;
                }
                Close();
            }
            rows.End();
        }

        private static void DrawNumber(Rect row, string label, ref int value, ref string buffer, int minimum)
        {
            Widgets.Label(new Rect(row.x, row.y, row.width - 106f, row.height), label);
            Widgets.TextFieldNumeric(new Rect(row.xMax - 100f, row.y, 100f, row.height), ref value, ref buffer, minimum);
            value = Mathf.Max(minimum, value);
        }

        private static string SpendOrderLabel(GuEssenceSpendOrder order) =>
            order == GuEssenceSpendOrder.LowestFirst ? "Lowest quality first" : "Highest quality first";

        private void OpenSpendOrderMenu() => Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
        {
            new(SpendOrderLabel(GuEssenceSpendOrder.LowestFirst), () => order = GuEssenceSpendOrder.LowestFirst),
            new(SpendOrderLabel(GuEssenceSpendOrder.HighestFirst), () => order = GuEssenceSpendOrder.HighestFirst)
        }));

        private static string ProtectionLabel(int slot)
        {
            if (slot < 0) return "No qualities";
            if (slot == 0) return "All qualities";
            var quality = GuPrimevalStock.QualityAt(slot);
            return $"Rank {quality.Rank} {quality.Stage} and above";
        }

        private void OpenProtectionMenu()
        {
            var options = new List<FloatMenuOption> { new(ProtectionLabel(-1), () => protectFrom = -1) };
            for (int slot = 0; slot < GuPrimevalStock.QualityCount; slot++)
            {
                int selected = slot;
                options.Add(new FloatMenuOption(ProtectionLabel(selected), () => protectFrom = selected));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
