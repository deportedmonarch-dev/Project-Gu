using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ProjectGu.Interface
{
    /// <summary>
    /// CM1-10: the Cultivation table's worker. Like the native mechanoid table it keeps each group's rows together, so the
    /// groupable group column below can span them; within a group the player's column sort applies as usual. With no
    /// grouping this is exactly the colony pawn table.
    /// </summary>
    public sealed class PawnTable_GuCultivation : PawnTable_PlayerPawns
    {
        public PawnTable_GuCultivation(PawnTableDef def, Func<IEnumerable<Pawn>> pawnsGetter, int uiWidth, int uiHeight)
            : base(def, pawnsGetter, uiWidth, uiHeight) { }

        protected override IEnumerable<Pawn> PrimarySortFunction(IEnumerable<Pawn> input)
        {
            var sorted = base.PrimarySortFunction(input);
            if (GuCultivationTable.Grouping == GuCultivationGrouping.None) return sorted;
            // OrderBy is stable, so the column sort survives inside each group.
            return sorted.OrderBy(pawn => GuCultivationTable.Row(pawn) is { } row ? GuCultivationTable.GroupOrder(row) : (int.MaxValue, 0, ""));
        }
    }

    /// <summary>
    /// CM1-10: the optional group column, drawn the native way (a groupable column whose cell spans the group's rows, as the
    /// mechanoid table does for overseers). Its cell names the group and its size and collapses or expands it on click. With
    /// no grouping the column takes no width and draws nothing, so the ordinary table is unchanged.
    /// </summary>
    public sealed class PawnColumnWorker_GuGroup : PawnColumnWorker
    {
        private const int MinGroupWidth = 110;
        private const int MaxGroupWidth = 240;
        private static bool Grouped => GuCultivationTable.Grouping != GuCultivationGrouping.None;

        // Wide enough for the longest group name shown (arrow, name and count), within bounds; measured on table recache only.
        public override int GetMinWidth(PawnTable table)
        {
            if (!Grouped) return 0;
            float widest = 0f;
            Text.Font = GameFont.Small;
            foreach (var row in GuCultivationTable.ShownRows())
                widest = Mathf.Max(widest, Text.CalcSize($"{GuCultivationTable.GroupLabel(row)} ({GuCultivationTable.GroupCount(GuCultivationTable.GroupKey(row))})").x);
            return Mathf.Clamp(Mathf.CeilToInt(widest + 30f), MinGroupWidth, MaxGroupWidth);
        }
        public override int GetOptimalWidth(PawnTable table) => GetMinWidth(table);
        public override int GetMaxWidth(PawnTable table) => GetMinWidth(table);

        public override void DoHeader(Rect rect, PawnTable table)
        {
            if (!Grouped) return;
            base.DoHeader(rect, table);
        }

        public override bool CanGroupWith(Pawn pawn, Pawn other) => Grouped
            && GuCultivationTable.Row(pawn) is { } a && GuCultivationTable.Row(other) is { } b
            && GuCultivationTable.GroupKey(a) == GuCultivationTable.GroupKey(b);

        public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
        {
            if (!Grouped || GuCultivationTable.Row(pawn) is not { } row) return;
            string key = GuCultivationTable.GroupKey(row);
            bool collapsed = GuCultivationTable.IsCollapsed(key);
            int count = GuCultivationTable.GroupCount(key);
            // The heading sits on the group's first row; the rest of the spanning cell is a quiet band.
            Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.035f));
            Rect head = new(rect.x, rect.y, rect.width, Mathf.Min(rect.height, 30f));
            Rect arrow = new(head.x + 4f, head.y + (head.height - 14f) / 2f, 14f, 14f);
            GUI.DrawTexture(arrow, collapsed ? TexButton.Reveal : TexButton.Collapse);
            string label = $"{GuCultivationTable.GroupLabel(row)} ({count})";
            PawnColumnWorker_GuCultivation.Cell(new Rect(arrow.xMax, head.y, head.xMax - arrow.xMax, head.height), label,
                color: collapsed ? PawnColumnWorker_GuCultivation.Muted : (Color?)null);
            Widgets.DrawHighlightIfMouseover(head);
            TooltipHandler.TipRegion(head, (collapsed ? "Click to show" : "Click to hide") + $" the {count} cultivators in this group."
                + "\n\nShift-click to show or hide every group.");
            if (Widgets.ButtonInvisible(head))
            {
                if (Event.current.shift) GuCultivationTable.SetAllCollapsed(!collapsed);
                else GuCultivationTable.ToggleGroup(key);
                (collapsed ? SoundDefOf.TabOpen : SoundDefOf.TabClose).PlayOneShotOnCamera();
                table.SetDirty();
            }
        }
    }

    /// <summary>
    /// The native name column, except on a collapsed group's placeholder row, which shows how many cultivators are hidden
    /// instead of naming the one pawn that stands for them.
    /// </summary>
    public sealed class PawnColumnWorker_GuLabel : PawnColumnWorker_Label
    {
        public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
        {
            if (!GuCultivationTable.IsPlaceholder(pawn) || GuCultivationTable.Row(pawn) is not { } row)
            {
                base.DoCell(rect, pawn, table);
                return;
            }
            int count = GuCultivationTable.GroupCount(GuCultivationTable.GroupKey(row));
            PawnColumnWorker_GuCultivation.Cell(new Rect(rect.x + rect.height, rect.y, rect.width - rect.height, Mathf.Min(rect.height, 30f)),
                $"{count} hidden", "Click the group to show them.", PawnColumnWorker_GuCultivation.Muted);
        }
    }
}
