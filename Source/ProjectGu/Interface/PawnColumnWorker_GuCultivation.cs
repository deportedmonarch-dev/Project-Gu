using System.Collections.Generic;
using System.Linq;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ProjectGu.Interface
{
    /// <summary>Shared drawing for Cultivation tab columns. Cells read the cached row; a pawn without a row draws nothing.</summary>
    public abstract class PawnColumnWorker_GuCultivation : PawnColumnWorker
    {
        internal static readonly Color Warning = new(1f, 0.78f, 0.35f);
        internal static readonly Color Danger = new(1f, 0.45f, 0.35f);
        internal static readonly Color Good = new(0.55f, 0.85f, 0.55f);
        internal static readonly Color Muted = new(0.62f, 0.62f, 0.62f);

        public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
        {
            if (!GuCultivationTable.IsPlaceholder(pawn) && GuCultivationTable.Row(pawn) is { } row) DoRow(rect, row, table);
        }

        internal abstract void DoRow(Rect rect, GuCultivatorRow row, PawnTable table);

        public override int GetMinWidth(PawnTable table) => Mathf.Max(base.GetMinWidth(table), def.width);
        public override int GetOptimalWidth(PawnTable table) => Mathf.Max(GetMinWidth(table), def.width);

        public override int Compare(Pawn a, Pawn b)
        {
            var ra = GuCultivationTable.Row(a);
            var rb = GuCultivationTable.Row(b);
            if (ra == null || rb == null) return (ra == null).CompareTo(rb == null);
            return Key(ra).CompareTo(Key(rb));
        }

        internal virtual float Key(GuCultivatorRow row) => 0f;

        internal static void Cell(Rect rect, string text, string tip = null, Color? color = null, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            if (text == null) return;
            Rect inner = rect.ContractedBy(4f, 0f);
            Text.Font = GameFont.Small;
            Text.Anchor = anchor;
            Text.WordWrap = false;
            GUI.color = color ?? Color.white;
            Widgets.Label(inner, text.Truncate(inner.width));
            GUI.color = Color.white;
            Text.WordWrap = true;
            Text.Anchor = TextAnchor.UpperLeft;
            if (!tip.NullOrEmpty() && Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, tip);
        }

        internal static void Bar(Rect rect, float fraction, Color color, string label, string tip, bool highlight = false)
        {
            Rect bar = rect.ContractedBy(4f, 6f);
            if (!BarTextures.TryGetValue(color, out var fill))
                BarTextures[color] = fill = SolidColorMaterials.NewSolidColorTexture(color * new Color(1f, 1f, 1f, 0.55f));
            Widgets.FillableBar(bar, Mathf.Clamp01(fraction), fill, BaseContent.GreyTex, doBorder: false);
            Cell(bar, label, null, highlight ? Good : Color.white, TextAnchor.MiddleCenter);
            if (!tip.NullOrEmpty() && Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, tip);
        }

        /// <summary>Applies a change, refreshes the rows, and records the summary for the tab's result line.</summary>
        internal static void Report(GuBulkResult result, bool bulk)
        {
            GuCultivationTable.MarkDirty();
            // A single successful row change speaks for itself; bulk changes and refusals get one summary line.
            if (!bulk && result.Skipped.Count == 0) return;
            GuCultivationTable.LastResult = result;
            Messages.Message(result.Summary, result.Changed.Count > 0 ? MessageTypeDefOf.TaskCompletion : MessageTypeDefOf.RejectInput, false);
        }

        private static readonly Dictionary<Color, Texture2D> BarTextures = new();
    }

    /// <summary>Rank and minor stage, or the immortal realm. Sorted by progression.</summary>
    public sealed class PawnColumnWorker_GuRealm : PawnColumnWorker_GuCultivation
    {
        internal override void DoRow(Rect rect, GuCultivatorRow row, PawnTable table) =>
            Cell(rect, row.RealmLabel, row.IsMortal ? $"{row.RealmLabel} Stage mortal cultivator." : "An ascended immortal with a blessed land.",
                row.IsMortal ? (Color?)null : Good);

        internal override float Key(GuCultivatorRow row) => row.RealmSort;
    }

    /// <summary>Primeval essence against capacity, or an immortal's essence beads.</summary>
    public sealed class PawnColumnWorker_GuEssence : PawnColumnWorker_GuCultivation
    {
        private static readonly Color Sea = new(0.35f, 0.6f, 0.9f);

        internal override void DoRow(Rect rect, GuCultivatorRow row, PawnTable table)
        {
            if (row.IsMortal)
                Bar(rect, row.Capacity <= 0 ? 0f : (float)(row.Essence / row.Capacity), Sea, $"{row.Essence:0} / {row.Capacity:0}", row.EssenceTip);
            else
            {
                // Compact: one bead mark in the immortal colour and the count; the full description is in the tooltip.
                float mark = 14f;
                GuImmortalBeads.DrawRow(new Rect(rect.x + 8f, rect.center.y - mark / 2f, mark, mark), 1m);
                Cell(new Rect(rect.x + 8f + mark + 4f, rect.y, rect.width - mark - 12f, rect.height),
                    $"{Combat.GuAbilityHost.FormatBeads(row.Beads)} {(row.Beads == 1m ? "bead" : "beads")}", null, GuImmortalBeads.RankColor(6));
                TooltipHandler.TipRegion(rect, GuImmortalBeads.Describe(row.Beads) + (row.EssenceTip.NullOrEmpty() ? "" : "\n\n" + row.EssenceTip));
            }
        }

        internal override float Key(GuCultivatorRow row) => row.IsMortal ? (row.Capacity <= 0 ? 0f : (float)(row.Essence / row.Capacity)) : 2f;
    }

    /// <summary>Progress toward the next stage, breakthrough readiness or the assault in progress.</summary>
    public sealed class PawnColumnWorker_GuProgress : PawnColumnWorker_GuCultivation
    {
        private static readonly Color Walls = new(0.75f, 0.6f, 0.95f);

        internal override void DoRow(Rect rect, GuCultivatorRow row, PawnTable table)
        {
            // A held breakthrough keeps the ready (green) bar with plain text, so readiness stays visible without reading as active.
            if (row.IsMortal) Bar(rect, row.Progress, row.ProgressHighlight || row.BreakthroughHeld != null ? Good : Walls, row.ProgressLabel, row.ProgressTip, row.ProgressHighlight);
            else Cell(rect, row.ProgressLabel, row.ProgressTip, Muted, TextAnchor.MiddleCenter);
        }

        internal override float Key(GuCultivatorRow row) => row.ProgressSort;
    }

    /// <summary>What the cultivator is doing now, or why they are not cultivating in Cultivate time.</summary>
    public sealed class PawnColumnWorker_GuActivity : PawnColumnWorker_GuCultivation
    {
        internal override void DoRow(Rect rect, GuCultivatorRow row, PawnTable table) =>
            // CM1-11: orange only for an obstacle the player can fix; a deliberate limit or a passing interruption is grey.
            Cell(rect, row.Activity, row.ActivityTip ?? row.Activity, !row.Idle ? (Color?)null : row.IdleCause != null ? Warning : Muted);

        internal override float Key(GuCultivatorRow row) => row.Idle ? 1f : 0f;
    }

    /// <summary>The assigned shared policy, with a dropdown limited to the pawn's category and the policy editor.</summary>
    public sealed class PawnColumnWorker_GuPolicy : PawnColumnWorker_GuCultivation
    {
        private const float HeaderButtonHeight = 32f;

        public override void DoHeader(Rect rect, PawnTable table)
        {
            base.DoHeader(rect, table);
            MouseoverSounds.DoRegion(rect);
            Rect button = new(rect.x, rect.y + (rect.height - 65f), Mathf.Min(rect.width, 360f), HeaderButtonHeight);
            if (Widgets.ButtonText(button, "Manage policies"))
                Find.WindowStack.Add(new Dialog_GuCultivationPolicies(null));
            TooltipHandler.TipRegion(button, "Create and edit shared cultivation policies. Editing a policy changes every cultivator assigned to it, except their individual settings.");
        }

        public override int GetMinHeaderHeight(PawnTable table) => Mathf.Max(base.GetMinHeaderHeight(table), 65);

        internal override void DoRow(Rect rect, GuCultivatorRow row, PawnTable table)
        {
            if (row.Policy == null) return;
            Rect button = rect.ContractedBy(2f);
            string label = row.Policy.Label + (row.Overrides != GuPolicyField.None ? " *" : "");
            if (row.ManageRefusal != null)
            {
                Cell(button, label, $"Shared policy \"{row.Policy.Label}\". It cannot be changed now: {row.ManageRefusal}.", Muted);
                return;
            }
            if (Widgets.ButtonText(button, label.Truncate(button.width - 8f)))
            {
                var options = new List<FloatMenuOption>();
                var policies = GuCultivationTable.Policies;
                foreach (var policy in policies.PoliciesIn(row.Category).OrderBy(p => p != policies.DefaultFor(row.Category)).ThenBy(p => p.Label))
                {
                    var chosen = policy;
                    options.Add(new FloatMenuOption(policy.Label + (policy == row.Policy ? " (current)" : ""), () =>
                        Report(GuCultivationBulk.AssignPolicy(policies, new[] { row.Target }, chosen), bulk: false)));
                }
                options.Add(new FloatMenuOption("Edit policies…", () => Find.WindowStack.Add(new Dialog_GuCultivationPolicies(row.Policy))));
                Find.WindowStack.Add(new FloatMenu(options));
            }
            TooltipHandler.TipRegion(button, $"Shared policy \"{row.Policy.Label}\"."
                + (row.Overrides != GuPolicyField.None ? "\n* This cultivator also has individual settings (see the Individual column)." : "")
                + "\n\nAssigning a different policy keeps their individual settings.");
        }

        public override int Compare(Pawn a, Pawn b) =>
            string.CompareOrdinal(GuCultivationTable.Row(a)?.Policy?.Label, GuCultivationTable.Row(b)?.Policy?.Label);
    }

    /// <summary>Individual settings that differ from the assigned policy, with "reset to policy".</summary>
    public sealed class PawnColumnWorker_GuOverrides : PawnColumnWorker_GuCultivation
    {
        internal override void DoRow(Rect rect, GuCultivatorRow row, PawnTable table)
        {
            if (row.Overrides == GuPolicyField.None) return;
            var fields = Fields(row.Overrides).ToList();
            string tip = $"Individual settings for {row.Pawn.LabelShort} only; the shared policy \"{row.Policy?.Label}\" is unchanged:\n"
                + string.Join("\n", fields.Select(field => $"  {GuCultivationBulk.FieldLabel(field)}: {Describe(row, field)} (policy: {Describe(row, field, policy: true)})"));
            string label = fields.Count == 1 ? "1 setting" : $"{fields.Count} settings";
            if (row.ManageRefusal != null)
            {
                Cell(rect, label, tip + $"\n\nCannot be changed now: {row.ManageRefusal}.", Warning, TextAnchor.MiddleCenter);
                return;
            }
            Rect button = rect.ContractedBy(2f);
            GUI.color = Warning;
            bool clicked = Widgets.ButtonText(button, label);
            GUI.color = Color.white;
            TooltipHandler.TipRegion(button, tip + "\n\nClick to return settings to the policy.");
            if (!clicked) return;
            var policies = GuCultivationTable.Policies;
            var options = new List<FloatMenuOption>
            {
                new("Reset all to policy", () => Report(GuCultivationBulk.FollowPolicy(policies, new[] { row.Target }, GuPolicyField.All), bulk: false))
            };
            foreach (var field in fields)
            {
                var chosen = field;
                options.Add(new FloatMenuOption($"{GuCultivationBulk.FieldLabel(field)}: follow policy ({Describe(row, field, policy: true)})",
                    () => Report(GuCultivationBulk.FollowPolicy(policies, new[] { row.Target }, chosen), bulk: false)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        internal override float Key(GuCultivatorRow row) => Fields(row.Overrides).Count();

        internal static IEnumerable<GuPolicyField> Fields(GuPolicyField mask)
        {
            for (int bit = 1; bit <= (int)GuPolicyField.All; bit <<= 1)
                if ((mask & (GuPolicyField)bit) != 0) yield return (GuPolicyField)bit;
        }

        /// <summary>A field's effective value, or the assigned policy's value. Feeding is the one field both categories have.</summary>
        internal static string Describe(GuCultivatorRow row, GuPolicyField field, bool policy = false) => field == GuPolicyField.AutoFeed
            ? (policy ? row.PolicyAutoFeed : row.AutoFeed) ? "on" : "off"
            : Describe(policy ? row.PolicySettings : row.Settings, field);

        internal static string Describe(GuMortalCultivationSettings settings, GuPolicyField field) => field switch
        {
            GuPolicyField.Cultivate => settings.Cultivate ? "on" : "off",
            GuPolicyField.Breakthrough => settings.Breakthrough ? "on" : "off",
            GuPolicyField.RareAids => settings.RareAids ? "on" : "off",
            GuPolicyField.StoneAllowed => settings.Stones.Allowed ? "allowed" : "disallowed",
            GuPolicyField.StoneAutomatic => settings.Stones.Automatic ? "on" : "off",
            GuPolicyField.StoneDailyLimit => settings.Stones.DailyLimit < 0 ? "no limit" : settings.Stones.DailyLimit.ToString(),
            GuPolicyField.StoneProtectFrom => Dialog_GuCultivationPolicies.ProtectLabel(settings.Stones.ProtectFromSlot),
            GuPolicyField.StoneSpendOrder => settings.Stones.SpendOrder == GuEssenceSpendOrder.LowestFirst ? "lowest quality first" : "highest quality first",
            _ => ""
        };
    }

    /// <summary>
    /// One autonomous permission (mortals). A corner mark shows an individual setting. Disabled cells explain why. Shift-click
    /// the header for explicitly labelled changes to every shown cultivator.
    /// </summary>
    public abstract class PawnColumnWorker_GuPermission : PawnColumnWorker_GuCultivation
    {
        internal abstract GuPolicyField Field { get; }
        internal abstract GuCultivationOperation Operation { get; }

        internal static bool Value(GuMortalCultivationSettings settings, GuPolicyField field) => field switch
        {
            GuPolicyField.Cultivate => settings.Cultivate,
            GuPolicyField.Breakthrough => settings.Breakthrough,
            GuPolicyField.RareAids => settings.RareAids,
            _ => settings.Stones.Allowed && settings.Stones.Automatic
        };

        public override int GetMinWidth(PawnTable table) => Mathf.Max(base.GetMinWidth(table), 28);
        public override int GetMaxWidth(PawnTable table) => Mathf.Max(GetMinWidth(table), def.width);

        internal override void DoRow(Rect rect, GuCultivatorRow row, PawnTable table)
        {
            if (!row.IsMortal) return;
            bool value = Value(row.Settings, Field);
            string disabled = row.ManageRefusal;
            if (disabled == null && Field == GuPolicyField.StoneAutomatic && !row.Settings.Stones.Allowed)
                disabled = (row.Overrides & GuPolicyField.StoneAllowed) != 0
                    ? "stone use is disallowed by this cultivator's individual setting"
                    : $"stone use is disallowed by the policy \"{row.Policy?.Label}\"; change it in Manage policies";
            Vector2 topLeft = new(rect.x + (rect.width - 24f) / 2f, rect.y + (rect.height - 24f) / 2f);
            bool shown = value;
            Widgets.Checkbox(topLeft, ref shown, 24f, disabled != null);
            bool overridden = (row.Overrides & Field) != 0 || (Field == GuPolicyField.StoneAutomatic && (row.Overrides & GuPolicyField.StoneAllowed) != 0);
            if (overridden)
            {
                GUI.color = Warning;
                Widgets.DrawBoxSolid(new Rect(topLeft.x + 20f, topLeft.y - 1f, 6f, 6f), Warning);
                GUI.color = Color.white;
            }
            Rect box = new(topLeft, new Vector2(24f, 24f));
            if (Mouse.IsOver(box)) TooltipHandler.TipRegion(box, Tip(row, value, overridden, disabled));
            if (disabled == null && shown != value)
                Report(GuCultivationBulk.SetPermission(GuCultivationTable.Policies, new[] { row.Target }, Field, shown), bulk: false);
        }

        private string Tip(GuCultivatorRow row, bool value, bool overridden, string disabled)
        {
            string label = GuCultivationBulk.FieldLabel(Field);
            string tip = overridden
                ? $"{label}: {(value ? "on" : "off")} — individual setting for {row.Pawn.LabelShort} (policy \"{row.Policy?.Label}\": {(Value(row.PolicySettings, Field) ? "on" : "off")})."
                : $"{label}: {(value ? "on" : "off")}, from the shared policy \"{row.Policy?.Label}\".";
            if (disabled != null) return tip + $"\n\nCannot be changed now: {disabled}.";
            tip += "\n\nChanging this box sets an individual setting for this cultivator only.";
            if (value && GuCultivationRules.Refusal(row.Pawn, Operation, aperture: row.Aperture) is { } refusal
                && !refusal.StartsWith("not permitted", System.StringComparison.Ordinal))
                tip += $"\n\nAllowed, but currently refused: {refusal}.";
            return tip;
        }

        internal override float Key(GuCultivatorRow row) => row.IsMortal ? (Value(row.Settings, Field) ? 2f : 1f) : 0f;

        public override void DoHeader(Rect rect, PawnTable table)
        {
            base.DoHeader(rect, table);
            MouseoverSounds.DoRegion(rect);
        }

        protected override string GetHeaderTip(PawnTable table) => base.GetHeaderTip(table)
            + "\n\nShift-click: change this setting for every cultivator shown, as individual settings, or return them to their policies.";

        protected override void HeaderClicked(Rect headerRect, PawnTable table)
        {
            if (!Event.current.shift)
            {
                base.HeaderClicked(headerRect, table);
                return;
            }
            var targets = GuCultivationTable.ShownRows().Where(row => row.IsMortal).Select(row => row.Target).ToList();
            var policies = GuCultivationTable.Policies;
            if (policies == null || targets.Count == 0) return;
            string label = GuCultivationBulk.FieldLabel(Field);
            Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
            {
                new($"{label} ON as an individual setting for {targets.Count} shown cultivators",
                    () => Report(GuCultivationBulk.SetPermission(policies, targets, Field, true), bulk: true)),
                new($"{label} OFF as an individual setting for {targets.Count} shown cultivators",
                    () => Report(GuCultivationBulk.SetPermission(policies, targets, Field, false), bulk: true)),
                new($"{label}: return {targets.Count} shown cultivators to their policies",
                    () => Report(GuCultivationBulk.FollowPolicy(policies, targets, Field == GuPolicyField.StoneAutomatic
                        ? GuPolicyField.StoneAutomatic | GuPolicyField.StoneAllowed : Field), bulk: true))
            }));
        }
    }

    public sealed class PawnColumnWorker_GuCultivatePermission : PawnColumnWorker_GuPermission
    {
        internal override GuPolicyField Field => GuPolicyField.Cultivate;
        internal override GuCultivationOperation Operation => GuCultivationOperation.Cultivate;
    }

    public sealed class PawnColumnWorker_GuStonePermission : PawnColumnWorker_GuPermission
    {
        internal override GuPolicyField Field => GuPolicyField.StoneAutomatic;
        internal override GuCultivationOperation Operation => GuCultivationOperation.AbsorbStones;
    }

    public sealed class PawnColumnWorker_GuBreakthroughPermission : PawnColumnWorker_GuPermission
    {
        internal override GuPolicyField Field => GuPolicyField.Breakthrough;
        internal override GuCultivationOperation Operation => GuCultivationOperation.Breakthrough;
    }

    public sealed class PawnColumnWorker_GuRareAidsPermission : PawnColumnWorker_GuPermission
    {
        internal override GuPolicyField Field => GuPolicyField.RareAids;
        internal override GuCultivationOperation Operation => GuCultivationOperation.RareAids;
    }

    /// <summary>Stones absorbed today against the daily limit; click to set an individual limit.</summary>
    public sealed class PawnColumnWorker_GuStones : PawnColumnWorker_GuCultivation
    {
        private static readonly int[] Limits = { -1, 0, 1, 2, 3, 5, 10 };

        internal override void DoRow(Rect rect, GuCultivatorRow row, PawnTable table)
        {
            if (!row.IsMortal) return;
            var stones = row.Settings.Stones;
            string label = !stones.Allowed ? "not allowed" : $"{row.StonesToday} / {(stones.DailyLimit < 0 ? "∞" : stones.DailyLimit.ToString())}";
            bool overridden = (row.Overrides & GuPolicyField.StoneDailyLimit) != 0;
            string tip = $"Primeval stones absorbed today: {row.StonesToday}. Daily limit: {(stones.DailyLimit < 0 ? "none" : stones.DailyLimit.ToString())}"
                + (overridden ? $" (individual setting; policy \"{row.Policy?.Label}\": {PawnColumnWorker_GuOverrides.Describe(row.PolicySettings, GuPolicyField.StoneDailyLimit)})."
                    : $" (from the policy \"{row.Policy?.Label}\").")
                + $"\nProtected essence: {Dialog_GuCultivationPolicies.ProtectLabel(stones.ProtectFromSlot)}."
                + $"\nTreasury reserve: {GuStoneAbsorption.Settings?.TreasuryReserve ?? 0} stones are never used automatically (stock {GuCultivationTable.TreasuryStock}).";
            Color? color = !stones.Allowed ? Muted : stones.DailyLimit >= 0 && row.StonesToday >= stones.DailyLimit ? Warning : null;
            if (row.ManageRefusal != null || !stones.Allowed)
            {
                Cell(rect, label, tip + (row.ManageRefusal != null ? $"\n\nCannot be changed now: {row.ManageRefusal}." : ""), color, TextAnchor.MiddleCenter);
                return;
            }
            Rect button = rect.ContractedBy(2f);
            if (overridden)
            {
                GUI.color = Warning;
                Widgets.DrawBoxSolid(new Rect(button.xMax - 6f, button.y, 6f, 6f), Warning);
            }
            GUI.color = color ?? Color.white;
            bool clicked = Widgets.ButtonText(button, label);
            GUI.color = Color.white;
            TooltipHandler.TipRegion(button, tip + "\n\nClick to set an individual daily limit for this cultivator.");
            if (!clicked) return;
            var policies = GuCultivationTable.Policies;
            var options = Limits.Select(limit => new FloatMenuOption(
                (limit < 0 ? "No daily limit" : $"{limit} per day") + " (individual setting)",
                () => Report(GuCultivationBulk.SetDailyLimit(policies, new[] { row.Target }, limit), bulk: false))).ToList();
            options.Add(new FloatMenuOption($"Follow policy ({PawnColumnWorker_GuOverrides.Describe(row.PolicySettings, GuPolicyField.StoneDailyLimit)})",
                () => Report(GuCultivationBulk.FollowPolicy(policies, new[] { row.Target }, GuPolicyField.StoneDailyLimit), bulk: false)));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        internal override float Key(GuCultivatorRow row) => row.IsMortal ? row.StonesToday : -1f;
    }

    /// <summary>The cultivator's Gu and how many need food (mortals and immortals).</summary>
    public sealed class PawnColumnWorker_GuUpkeep : PawnColumnWorker_GuCultivation
    {
        internal override void DoRow(Rect rect, GuCultivatorRow row, PawnTable table)
        {
            if (row.GuTotal == 0)
            {
                Cell(rect, "no Gu", row.GuTip, Muted, TextAnchor.MiddleCenter);
                return;
            }
            Color? color = row.GuWorst switch
            {
                GuNourishmentLevel.Withering => Danger,
                GuNourishmentLevel.Starving => Danger,
                GuNourishmentLevel.Hungry => Warning,
                _ => null
            };
            string label = row.GuHungry == 0 ? $"{row.GuTotal} Gu · fed"
                : row.GuStarving > 0 ? $"{row.GuTotal} Gu · {row.GuStarving} starving"
                : $"{row.GuTotal} Gu · {row.GuHungry} hungry";
            Cell(rect, label, row.GuTip + (row.AutoFeed ? "" : "\n\nAutomatic feeding is off for this cultivator" + PawnColumnWorker_GuAutoFeed.Source(row) + "."), color, TextAnchor.MiddleCenter);
        }

        internal override float Key(GuCultivatorRow row) => (int)row.GuWorst * 1000 + row.GuHungry;
    }

    /// <summary>
    /// Whether the cultivator feeds their own hungry Gu automatically (mortals and immortals), from their policy or as an
    /// individual setting. A corner mark shows an individual setting, as in the permission columns.
    /// </summary>
    public sealed class PawnColumnWorker_GuAutoFeed : PawnColumnWorker_GuCultivation
    {
        public override int GetMinWidth(PawnTable table) => Mathf.Max(base.GetMinWidth(table), 28);

        internal override void DoRow(Rect rect, GuCultivatorRow row, PawnTable table)
        {
            Vector2 topLeft = new(rect.x + (rect.width - 24f) / 2f, rect.y + (rect.height - 24f) / 2f);
            bool value = row.AutoFeed;
            Widgets.Checkbox(topLeft, ref value, 24f, row.ManageRefusal != null);
            if (IsIndividual(row)) Widgets.DrawBoxSolid(new Rect(topLeft.x + 20f, topLeft.y - 1f, 6f, 6f), Warning);
            Rect box = new(topLeft, new Vector2(24f, 24f));
            if (Mouse.IsOver(box))
                TooltipHandler.TipRegion(box, $"Automatic Gu feeding: {(row.AutoFeed ? "on" : "off")}{Source(row)}.\n\nWhen on, {row.Pawn.LabelShort}'s own hungry Gu "
                    + "are fed from their inventory or reachable stockpiles, without interrupting them."
                    + (row.ManageRefusal != null ? $"\n\nCannot be changed now: {row.ManageRefusal}."
                        : "\n\nChanging this box sets an individual setting for this cultivator only."));
            if (row.ManageRefusal == null && value != row.AutoFeed)
                Report(GuCultivationBulk.SetAutoFeed(GuCultivationTable.Policies, new[] { row.Target }, value), bulk: false);
        }

        private static bool IsIndividual(GuCultivatorRow row) => (row.Overrides & GuPolicyField.AutoFeed) != 0;

        /// <summary>Where the value comes from: " (individual setting; policy "X": on)" or ", from the shared policy "X"".</summary>
        internal static string Source(GuCultivatorRow row) => IsIndividual(row)
            ? $" (individual setting; policy \"{row.Policy?.Label}\": {(row.PolicyAutoFeed ? "on" : "off")})"
            : $", from the shared policy \"{row.Policy?.Label}\"";

        internal override float Key(GuCultivatorRow row) => row.AutoFeed ? 1f : 0f;

        protected override string GetHeaderTip(PawnTable table) => base.GetHeaderTip(table)
            + "\n\nShift-click: change this setting for every cultivator shown, as individual settings, or return them to their policies.";

        protected override void HeaderClicked(Rect headerRect, PawnTable table)
        {
            if (!Event.current.shift)
            {
                base.HeaderClicked(headerRect, table);
                return;
            }
            var targets = GuCultivationTable.ShownRows().Select(row => row.Target).ToList();
            var policies = GuCultivationTable.Policies;
            if (policies == null || targets.Count == 0) return;
            Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
            {
                new($"Automatic Gu feeding ON as an individual setting for {targets.Count} shown cultivators",
                    () => Report(GuCultivationBulk.SetAutoFeed(policies, targets, true), bulk: true)),
                new($"Automatic Gu feeding OFF as an individual setting for {targets.Count} shown cultivators",
                    () => Report(GuCultivationBulk.SetAutoFeed(policies, targets, false), bulk: true)),
                new($"Automatic Gu feeding: return {targets.Count} shown cultivators to their policies",
                    () => Report(GuCultivationBulk.FollowPolicy(policies, targets, GuPolicyField.AutoFeed), bulk: true))
            }));
        }
    }
}
