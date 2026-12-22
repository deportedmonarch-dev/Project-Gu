using System.Collections.Generic;
using System.Linq;
using ProjectGu.Cultivation;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Interface
{
    /// <summary>
    /// CM-1 S2 shared cultivation policy editor, laid out like the native apparel, food and drug policy dialogs. The header
    /// always says that the policy is shared and how many cultivators it affects (CM1-2). Mortal policies carry every mortal
    /// control. Immortal policies carry automatic Gu feeding, the only control immortals have, and say why there is no other.
    /// </summary>
    internal sealed class Dialog_GuCultivationPolicies : Window
    {
        private const float LeftWidth = 220f;
        private const float RowHeight = 30f;
        private static readonly int[] DailyLimits = { -1, 0, 1, 2, 3, 5, 10, 20 };
        private readonly QuickSearchWidget search = new();
        private GuPolicyCategory category = GuPolicyCategory.Mortal;
        private GuCultivationPolicy selected;
        private Vector2 scroll;

        internal Dialog_GuCultivationPolicies(GuCultivationPolicy policy)
        {
            selected = policy;
            if (policy != null) category = policy.Category;
            forcePause = true;
            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new(760f, 720f);

        private static GuCultivationPolicies Policies => GuCultivationTable.Policies;

        public override void DoWindowContents(Rect inRect)
        {
            var policies = Policies;
            if (policies == null || policies.MigrationPending)
            {
                Widgets.Label(inRect, "Cultivation policies are unavailable until the colony has finished loading.");
                return;
            }
            if (selected != null && policies.Find(selected.Id) != selected) selected = null;

            using (new TextBlock(GameFont.Medium))
                Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f), "Cultivation policies");
            Widgets.Label(new Rect(inRect.x, inRect.y + 32f, inRect.width, 44f),
                "Shared rules for what cultivators do on their own. Each cultivator follows one policy; individual settings in the Cultivation tab apply to one cultivator only.");

            Rect tabs = new(inRect.x, inRect.y + 108f, inRect.width, inRect.height - 108f - CloseButSize.y - 10f);
            TabDrawer.DrawTabs(tabs, new List<TabRecord>
            {
                new("Mortal", () => { category = GuPolicyCategory.Mortal; selected = null; }, category == GuPolicyCategory.Mortal),
                new("Immortal", () => { category = GuPolicyCategory.Immortal; selected = null; }, category == GuPolicyCategory.Immortal)
            });
            Widgets.DrawMenuSection(tabs);
            Rect body = tabs.ContractedBy(10f);
            selected ??= policies.DefaultFor(category);
            DrawList(new Rect(body.x, body.y, LeftWidth, body.height), policies);
            DrawPolicy(new Rect(body.x + LeftWidth + 12f, body.y, body.width - LeftWidth - 12f, body.height), policies);
        }

        private void DrawList(Rect rect, GuCultivationPolicies policies)
        {
            Rect searchRect = new(rect.x, rect.yMax - 24f, rect.width, 24f);
            Rect newRect = new(rect.x, searchRect.y - 10f - 32f, rect.width, 32f);
            Rect listRect = new(rect.x, rect.y, rect.width, newRect.y - 10f - rect.y);
            search.OnGUI(searchRect);
            if (Widgets.ButtonText(newRect, "New policy"))
                selected = policies.Create(category, UniqueLabel(policies, category == GuPolicyCategory.Mortal ? "New policy" : "New immortal policy"));
            Widgets.DrawMenuSection(listRect);
            var shown = policies.PoliciesIn(category).Where(p => search.filter.Matches(p.Label))
                .OrderBy(p => p != policies.DefaultFor(category)).ThenBy(p => p.Label).ToList();
            Rect outRect = listRect.ContractedBy(2f);
            Rect viewRect = new(0f, 0f, outRect.width - 16f, shown.Count * 32f);
            Widgets.BeginScrollView(outRect, ref scroll, viewRect);
            var cultivators = CultivatorIds();
            for (int i = 0; i < shown.Count; i++)
            {
                var policy = shown[i];
                Rect row = new(0f, i * 32f, viewRect.width, 32f);
                if (policy == selected) Widgets.DrawHighlightSelected(row);
                else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
                else if (i % 2 == 1) Widgets.DrawLightHighlight(row);
                string label = policy.Label + (policy == policies.DefaultFor(category) ? "*".Colorize(Color.gray) : "");
                using (new TextBlock(TextAnchor.MiddleLeft))
                {
                    Widgets.Label(new Rect(row.x + 8f, row.y, row.width - 48f, row.height), label);
                    using (new TextBlock(Color.gray))
                        Widgets.Label(new Rect(row.xMax - 40f, row.y, 36f, row.height), policies.CountAssigned(policy, cultivators).ToString());
                }
                if (Widgets.ButtonInvisible(row)) selected = policy;
            }
            Widgets.EndScrollView();
        }

        private void DrawPolicy(Rect rect, GuCultivationPolicies policies)
        {
            if (selected == null)
            {
                using (new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter, Color.gray))
                    Widgets.Label(rect, "No policy selected");
                return;
            }
            bool isDefault = selected == policies.DefaultFor(category);
            Rect header = new(rect.x, rect.y, rect.width, 32f);
            float icon = header.height;
            Rect delete = new(header.xMax - icon, header.y, icon, icon);
            Rect copy = new(delete.x - icon - 10f, header.y, icon, icon);
            Rect rename = new(copy.x - icon - 10f, header.y, icon, icon);
            Rect makeDefault = new(rename.x - icon - 10f, header.y, icon, icon);
            using (new TextBlock(GameFont.Medium))
                Widgets.LabelEllipses(new Rect(header.x, header.y, makeDefault.x - header.x - 8f, header.height),
                    selected.Label + (isDefault ? " (default)".Colorize(Color.gray) : ""));
            if (Widgets.ButtonImage(delete, TexUI.DismissTex, tooltip: isDefault ? "The default policy cannot be deleted." : "Delete this policy. Its cultivators return to the default policy and keep their individual settings."))
            {
                if (isDefault) Messages.Message("The default cultivation policy cannot be deleted.", MessageTypeDefOf.RejectInput, false);
                else
                {
                    var doomed = selected;
                    int affected = policies.CountAssigned(doomed, CultivatorIds());
                    Find.WindowStack.Add(new Dialog_Confirm($"Delete the cultivation policy \"{doomed.Label}\"? {affected} cultivators will follow "
                        + $"\"{policies.DefaultFor(category).Label}\" instead, keeping their individual settings.", "Delete", () =>
                    {
                        if (policies.Delete(doomed.Id)) { selected = null; GuCultivationTable.MarkDirty(); }
                    }));
                }
            }
            if (Widgets.ButtonImage(copy, TexUI.CopyTex, tooltip: "Duplicate this policy."))
            {
                selected = policies.Create(category, UniqueLabel(policies, selected.Label + " copy"), selected);
                GuCultivationTable.MarkDirty();
            }
            if (Widgets.ButtonImage(rename, TexUI.RenameTex, tooltip: "Rename this policy."))
                Find.WindowStack.Add(new Dialog_RenameGuPolicy(new GuPolicyName(selected)));
            if (!isDefault && Widgets.ButtonImage(makeDefault, TexUI.MakeDefault, tooltip: "Make this the default policy: cultivators without an assigned policy follow it."))
            {
                policies.SetDefault(category, selected.Id);
                GuCultivationTable.MarkDirty();
            }

            int count = policies.CountAssigned(selected, CultivatorIds());
            Rect banner = new(rect.x, header.yMax + 6f, rect.width, 28f);
            Widgets.DrawBoxSolid(banner, new Color(0.35f, 0.28f, 0.12f, 0.55f));
            using (new TextBlock(TextAnchor.MiddleLeft, PawnColumnWorker_GuCultivation.Warning))
                Widgets.Label(banner.ContractedBy(8f, 0f), $"Editing shared policy \"{selected.Label}\": affects {count} cultivator{(count == 1 ? "" : "s")}.");
            TooltipHandler.TipRegion(banner, "Changes here apply to every cultivator assigned to this policy, except in the fields where a cultivator has an individual setting.");

            var listing = new Listing_Standard();
            listing.Begin(new Rect(rect.x, banner.yMax + 10f, rect.width, rect.yMax - banner.yMax - 10f));
            if (category == GuPolicyCategory.Mortal) DrawMortalSettings(listing, policies, selected);
            else DrawImmortalSettings(listing, policies, selected);
            listing.End();
        }

        private static void DrawMortalSettings(Listing_Standard listing, GuCultivationPolicies policies, GuCultivationPolicy policy)
        {
            var s = policy.Mortal;
            var next = s;
            listing.Label("Autonomous cultivation".Colorize(ColoredText.SubtleGrayColor));
            bool cultivate = s.Cultivate, breakthrough = s.Breakthrough, rare = s.RareAids;
            listing.CheckboxLabeled("Cultivate in Cultivate and Anything time", ref cultivate,
                "Cultivators nourish their aperture walls and advance minor stages on their own.");
            listing.CheckboxLabeled("Attempt rank breakthroughs", ref breakthrough,
                "At Peak, cultivators assault the next rank wall on their own when ready. Ascension from Rank 5 is never automatic.");
            listing.CheckboxLabeled("Use rare aids", ref rare, "Cultivators may use rare cultivation aids on their own.");
            next = next with { Cultivate = cultivate, Breakthrough = breakthrough, RareAids = rare };

            listing.GapLine();
            listing.Label("Primeval stones".Colorize(ColoredText.SubtleGrayColor));
            var stones = s.Stones;
            bool allowed = stones.Allowed, automatic = stones.Automatic;
            listing.CheckboxLabeled("Allow primeval stone use", ref allowed, "Whether these cultivators may use primeval stones at all, by order or on their own.");
            if (allowed) listing.CheckboxLabeled("Absorb stones automatically when essence is low", ref automatic,
                "Cultivators absorb a stone on their own when their sea runs low, within the daily limit and never below the colony treasury reserve.");
            int limit = stones.DailyLimit;
            if (allowed && listing.ButtonTextLabeled("Daily stone limit per cultivator", limit < 0 ? "No limit" : $"{limit} per day"))
                Find.WindowStack.Add(new FloatMenu(DailyLimits.Select(value => new FloatMenuOption(value < 0 ? "No limit" : $"{value} per day",
                    () => Edit(policies, policy, m => m with { Stones = m.Stones with { DailyLimit = value } }))).ToList()));
            if (listing.ButtonTextLabeled("Protected essence", ProtectLabel(stones.ProtectFromSlot)))
            {
                var options = new List<FloatMenuOption> { new(ProtectLabel(-1), () => Edit(policies, policy, m => m with { Stones = m.Stones with { ProtectFromSlot = -1 } })) };
                for (int slot = 0; slot < GuPrimevalStock.QualityCount; slot++)
                {
                    int chosen = slot;
                    options.Add(new FloatMenuOption(ProtectLabel(chosen), () => Edit(policies, policy, m => m with { Stones = m.Stones with { ProtectFromSlot = chosen } })));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            }
            if (listing.ButtonTextLabeled("Essence spend order", stones.SpendOrder == GuEssenceSpendOrder.LowestFirst ? "Lowest quality first" : "Highest quality first"))
                Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
                {
                    new("Lowest quality first", () => Edit(policies, policy, m => m with { Stones = m.Stones with { SpendOrder = GuEssenceSpendOrder.LowestFirst } })),
                    new("Highest quality first", () => Edit(policies, policy, m => m with { Stones = m.Stones with { SpendOrder = GuEssenceSpendOrder.HighestFirst } }))
                }));
            next = next with { Stones = next.Stones with { Allowed = allowed, Automatic = automatic }, AutoFeed = DrawFeeding(listing, s.AutoFeed) };
            listing.Gap();
            using (new TextBlock(GameFont.Tiny, Color.gray))
                listing.Label($"The colony treasury reserve ({GuStoneAbsorption.Settings?.TreasuryReserve ?? 0} stones) and every eligibility rule still apply; "
                    + "a policy can only permit what the cultivator is able to do.");
            if (next != s) Edit(policies, policy, _ => next);
        }

        private static void DrawImmortalSettings(Listing_Standard listing, GuCultivationPolicies policies, GuCultivationPolicy policy)
        {
            bool feed = DrawFeeding(listing, policy.Immortal.AutoFeed, gap: false);
            listing.Gap();
            using (new TextBlock(GameFont.Tiny, Color.gray))
                listing.Label("Immortals have no aperture walls, primeval stones or rank breakthroughs, so feeding their own Gu is the only "
                    + "thing they do on their own. Their blessed land is managed from the Aperture tab.");
            if (feed != policy.Immortal.AutoFeed && policies.EditImmortal(policy.Id, policy.Immortal with { AutoFeed = feed })) GuCultivationTable.MarkDirty();
        }

        private static bool DrawFeeding(Listing_Standard listing, bool feed, bool gap = true)
        {
            if (gap) listing.GapLine();
            listing.Label("Gu upkeep".Colorize(ColoredText.SubtleGrayColor));
            listing.CheckboxLabeled("Feed their own Gu automatically", ref feed,
                "Each cultivator's own hungry Gu are fed from food they carry, then from unforbidden stockpiles they can reach, without interrupting "
                + "them. With this off, their Gu must be fed by hand and will eventually starve; hungry ones raise an alert.");
            return feed;
        }

        /// <summary>Edits the shared policy from its current values (menus apply later, so they read the policy at click time).</summary>
        private static void Edit(GuCultivationPolicies policies, GuCultivationPolicy policy,
            System.Func<GuMortalCultivationSettings, GuMortalCultivationSettings> change)
        {
            if (policies.Find(policy.Id) != policy) return;
            if (policies.EditMortal(policy.Id, change(policy.Mortal))) GuCultivationTable.MarkDirty();
        }

        /// <summary>The cultivators the shown category applies to.</summary>
        private List<string> CultivatorIds() =>
            GuCultivationTable.AllRows.Where(row => row.Category == category).Select(row => row.PawnId).ToList();

        private static string UniqueLabel(GuCultivationPolicies policies, string label)
        {
            string candidate = label;
            for (int n = 2; policies.Policies.Any(p => p.Label == candidate); n++) candidate = $"{label} {n}";
            return candidate;
        }

        internal static string ProtectLabel(int slot)
        {
            if (slot < 0) return "Nothing protected";
            if (slot == 0) return "All essence";
            var quality = GuPrimevalStock.QualityAt(slot);
            return $"Rank {quality.Rank} {quality.Stage} and above";
        }
    }

    /// <summary>Lets the native rename dialog rename a shared policy through the policy store.</summary>
    internal sealed class GuPolicyName : IRenameable
    {
        private readonly GuCultivationPolicy policy;
        internal GuPolicyName(GuCultivationPolicy policy) => this.policy = policy;

        public string RenamableLabel
        {
            get => policy.Label;
            set
            {
                if (GuCultivationTable.Policies?.Rename(policy.Id, value) == true) GuCultivationTable.MarkDirty();
            }
        }

        public string BaseLabel => "New policy";
        public string InspectLabel => policy.Label;
    }

    internal sealed class Dialog_RenameGuPolicy : Dialog_Rename<GuPolicyName>
    {
        internal Dialog_RenameGuPolicy(GuPolicyName name) : base(name) { }
    }
}
