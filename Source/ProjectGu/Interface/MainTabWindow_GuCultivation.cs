using System.Collections.Generic;
using System.Linq;
using ProjectGu.Cultivation;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Interface
{
    /// <summary>
    /// CM-1 S2 (CM1-3): the Cultivation main tab. A native pawn table of every player cultivator with shared policies,
    /// individual settings, filters, collective changes and the treasury reserve. All changes go through
    /// <see cref="GuCultivationBulk"/> and the existing feeding and treasury settings; the rules service still decides every
    /// action when it is attempted.
    /// </summary>
    public sealed class MainTabWindow_GuCultivation : MainTabWindow_PawnTable
    {
        private const float ToolbarHeight = 32f;
        private const float Gap = 8f;
        private readonly QuickSearchWidget search = new();
        private int seenVersion = -1;
        private string reserveBuffer;
        private int reserveBufferValue = -1;

        protected override PawnTableDef PawnTableDef => DefDatabase<PawnTableDef>.GetNamed("GU_Cultivation");
        protected override float ExtraTopSpace => ToolbarHeight + Gap;
        protected override float ExtraBottomSpace => 40f;
        protected override IEnumerable<Pawn> Pawns => GuCultivationTable.ShownPawns();

        public override Vector2 RequestedTabSize
        {
            get
            {
                var size = base.RequestedTabSize;
                // Room for the toolbar and the empty-state text even with no rows.
                return new Vector2(Mathf.Max(size.x, 1100f), Mathf.Max(size.y, 220f));
            }
        }

        public override void PostOpen()
        {
            GuCultivationTable.MarkDirty();
            GuCultivationTable.RefreshIfDue();
            seenVersion = GuCultivationTable.Version;
            base.PostOpen();
        }

        public override void DoWindowContents(Rect rect)
        {
            GuCultivationTable.RefreshIfDue();
            if (GuCultivationTable.Version != seenVersion)
            {
                seenVersion = GuCultivationTable.Version;
                SetDirty();
            }
            DoToolbar(new Rect(rect.x, rect.y, rect.width, ToolbarHeight));
            if (!GuCultivationTable.AllRows.Any())
            {
                using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Color.gray))
                    Widgets.Label(new Rect(rect.x, rect.y + ExtraTopSpace, rect.width, rect.height - ExtraTopSpace - ExtraBottomSpace),
                        "No cultivators yet. Colonists appear here once their aperture opens at awakening, and stay after ascension as immortals.");
            }
            else if (!GuCultivationTable.ShownRows().Any())
            {
                using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Color.gray))
                    Widgets.Label(new Rect(rect.x, rect.y + ExtraTopSpace, rect.width, 60f), "No cultivator matches the current filters.");
            }
            else base.DoWindowContents(rect);
            DoFooter(new Rect(rect.x, rect.yMax - ExtraBottomSpace + 8f, rect.width, ExtraBottomSpace - 8f));
        }

        private void DoToolbar(Rect bar)
        {
            var all = GuCultivationTable.AllRows;
            int mortals = all.Count(row => row.IsMortal);
            int attention = all.Count(row => row.NeedsAttention);
            float x = bar.x;

            string filter = GuCultivationTable.Filter switch
            {
                GuCultivationFilter.Mortal => $"Mortals ({mortals})",
                GuCultivationFilter.Immortal => $"Immortals ({all.Count - mortals})",
                _ => $"All cultivators ({all.Count})"
            };
            Rect filterRect = new(x, bar.y, 180f, bar.height);
            if (Widgets.ButtonText(filterRect, filter))
                Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
                {
                    new($"All cultivators ({all.Count})", () => SetFilter(GuCultivationFilter.All)),
                    new($"Mortals ({mortals})", () => SetFilter(GuCultivationFilter.Mortal)),
                    new($"Immortals ({all.Count - mortals})", () => SetFilter(GuCultivationFilter.Immortal))
                }));
            TooltipHandler.TipRegion(filterRect, "Show all cultivators, only mortals (who use stones and breakthroughs) or only immortals.");
            x = filterRect.xMax + Gap;

            Rect attentionRect = new(x, bar.y, 190f, bar.height);
            bool only = GuCultivationTable.AttentionOnly;
            Widgets.CheckboxLabeled(attentionRect, $"Needs attention ({attention})", ref only);
            if (only != GuCultivationTable.AttentionOnly) { GuCultivationTable.AttentionOnly = only; SetDirty(); }
            TooltipHandler.TipRegion(attentionRect, AttentionTip(all));
            x = attentionRect.xMax + Gap;

            Rect groupRect = new(x, bar.y, 170f, bar.height);
            string grouping = GuCultivationTable.Grouping switch
            {
                GuCultivationGrouping.Realm => "Group by realm",
                GuCultivationGrouping.Policy => "Group by policy",
                _ => "No grouping"
            };
            if (Widgets.ButtonText(groupRect, grouping)) GroupMenu();
            TooltipHandler.TipRegion(groupRect, "Group the table by realm or by assigned policy. Click a group's name to hide or show its "
                + "cultivators; shift-click to hide or show every group. Sorting by a column still applies within each group.");
            x = groupRect.xMax + Gap * 2f;

            Rect searchRect = new(x, bar.y + (bar.height - 24f) / 2f, 200f, 24f);
            // An alert that opens the tab clears the search; keep the widget in step.
            if (GuCultivationTable.Search.Length == 0 && !string.IsNullOrEmpty(search.filter.Text)) search.Reset();
            void Changed() { GuCultivationTable.Search = search.filter.Text ?? ""; SetDirty(); }
            search.OnGUI(searchRect, Changed, Changed);
            TooltipHandler.TipRegion(searchRect, "Filter by cultivator name or policy name.");

            float right = bar.xMax;
            right = DoTreasury(bar, right);
            Rect assignRect = new(right - 220f - Gap, bar.y, 220f, bar.height);
            if (Widgets.ButtonText(assignRect, "Assign policy to…")) AssignMenu();
            TooltipHandler.TipRegion(assignRect, "Assign one shared policy to every cultivator shown in its category (mortal or immortal), or to the colonists selected on the map. "
                + "Individual settings are kept. Cultivators you cannot direct now are skipped and listed.");
        }

        private float DoTreasury(Rect bar, float right)
        {
            var stones = GuStoneAbsorption.Settings;
            if (stones == null) return right;
            Rect plus = new(right - 28f, bar.y + 2f, 28f, bar.height - 4f);
            Rect field = new(plus.x - 64f, bar.y + 4f, 60f, bar.height - 8f);
            Rect minus = new(field.x - 32f, bar.y + 2f, 28f, bar.height - 4f);
            Rect label = new(minus.x - 250f, bar.y, 246f, bar.height);
            int reserve = stones.TreasuryReserve;
            using (new TextBlock(TextAnchor.MiddleRight))
                Widgets.Label(label, $"Treasury reserve (stock {GuCultivationTable.TreasuryStock})");
            int step = Event.current.shift ? 10 : 1;
            if (Widgets.ButtonText(minus, "−")) reserve = Mathf.Max(0, reserve - step);
            if (Widgets.ButtonText(plus, "+")) reserve += step;
            if (reserveBufferValue != reserve) { reserveBuffer = reserve.ToString(); reserveBufferValue = reserve; }
            Widgets.TextFieldNumeric(field, ref reserve, ref reserveBuffer, 0, 1000000);
            if (reserve != stones.TreasuryReserve)
            {
                stones.TreasuryReserve = reserve;
                reserveBufferValue = reserve;
                GuCultivationTable.MarkDirty();
            }
            TooltipHandler.TipRegion(new Rect(label.x, bar.y, plus.xMax - label.x, bar.height),
                $"Primeval stones kept back from automatic use: cultivators never absorb stones that would bring the colony's stock below "
                + $"{stones.TreasuryReserve}. Manual orders are not limited. Current stock on your home maps: {GuCultivationTable.TreasuryStock}.\n\nShift-click − or + to change by 10.");
            return label.x;
        }

        private void DoFooter(Rect rect)
        {
            var all = GuCultivationTable.AllRows;
            int mortals = all.Count(row => row.IsMortal);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Color.gray))
                Widgets.Label(new Rect(rect.x, rect.y, 420f, rect.height),
                    $"{all.Count} cultivators: {mortals} mortal, {all.Count - mortals} immortal · {all.Count(row => row.NeedsAttention)} need attention");
            if (GuCultivationTable.LastResult is not { } result) return;
            Rect line = new(rect.x + 430f, rect.y, rect.width - 430f, rect.height);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, result.Skipped.Count > 0 ? PawnColumnWorker_GuCultivation.Warning : Color.white))
                Widgets.Label(line, result.Summary.Truncate(line.width));
            TooltipHandler.TipRegion(line, result.Tooltip);
        }

        private void SetFilter(GuCultivationFilter filter)
        {
            GuCultivationTable.Filter = filter;
            SetDirty();
        }

        private void GroupMenu()
        {
            void Set(GuCultivationGrouping grouping)
            {
                if (GuCultivationTable.Grouping != grouping) GuCultivationTable.ExpandAll();
                GuCultivationTable.Grouping = grouping;
                SetDirty();
            }
            var options = new List<FloatMenuOption>
            {
                new("No grouping", () => Set(GuCultivationGrouping.None)),
                new("Group by realm", () => Set(GuCultivationGrouping.Realm)),
                new("Group by policy", () => Set(GuCultivationGrouping.Policy))
            };
            if (GuCultivationTable.Grouping != GuCultivationGrouping.None)
            {
                options.Add(new FloatMenuOption("Hide every group", () => { GuCultivationTable.SetAllCollapsed(true); SetDirty(); }));
                options.Add(new FloatMenuOption("Show every group", () => { GuCultivationTable.ExpandAll(); SetDirty(); }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static string AttentionTip(IReadOnlyList<GuCultivatorRow> rows)
        {
            var lines = rows.Where(row => row.NeedsAttention).Select(row => $"{row.Pawn.LabelShortCap}: {string.Join("; ", row.Attention)}").ToList();
            return "Show only cultivators with something you can act on: a starving Gu, hungry Gu whose automatic feeding is off or "
                + "cannot reach food, or Cultivate time lost because no primeval stone is available. Limits you set yourself (a held "
                + "breakthrough, stone settings, the daily limit, the treasury reserve) are shown in the table but are not counted here." + (lines.Count > 0 ? "\n\n" + string.Join("\n", lines) : "\n\nNothing needs attention.");
        }

        private static void AssignMenu()
        {
            var policies = GuCultivationTable.Policies;
            if (policies == null || policies.MigrationPending) return;
            var shown = GuCultivationTable.ShownRows().Select(row => row.Target).ToList();
            var selected = Find.Selector.SelectedPawns.Select(GuCultivationTable.Row).Where(row => row != null).Select(row => row.Target).ToList();
            var options = new List<FloatMenuOption>();
            foreach (var category in new[] { GuPolicyCategory.Mortal, GuPolicyCategory.Immortal })
            {
                // Only cultivators of the policy's own category can follow it; a category with none here offers nothing.
                var shownHere = shown.Where(target => target.Category == category).ToList();
                var selectedHere = selected.Where(target => target.Category == category).ToList();
                string kind = category == GuPolicyCategory.Mortal ? "mortal" : "immortal";
                foreach (var policy in policies.PoliciesIn(category).OrderBy(p => p != policies.DefaultFor(category)).ThenBy(p => p.Label))
                {
                    var chosen = policy;
                    if (shownHere.Count > 0)
                        options.Add(new FloatMenuOption($"\"{policy.Label}\" → {shownHere.Count} shown {kind} cultivators",
                            () => PawnColumnWorker_GuCultivation.Report(GuCultivationBulk.AssignPolicy(policies, shownHere, chosen), bulk: true)));
                    if (selectedHere.Count > 0)
                        options.Add(new FloatMenuOption($"\"{policy.Label}\" → {selectedHere.Count} {kind} selected on the map",
                            () => PawnColumnWorker_GuCultivation.Report(GuCultivationBulk.AssignPolicy(policies, selectedHere, chosen), bulk: true)));
                }
            }
            options.Add(new FloatMenuOption("Manage policies…", () => Find.WindowStack.Add(new Dialog_GuCultivationPolicies(null))));
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
