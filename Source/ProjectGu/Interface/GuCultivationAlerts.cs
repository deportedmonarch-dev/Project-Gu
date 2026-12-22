using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using ProjectGu.Sustenance;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectGu.Interface
{
    /// <summary>
    /// CM-1 S3: the cached state behind the cultivation alerts. Rebuilt at most once every <see cref="RefreshTicks"/> game ticks
    /// (and about once a second while paused, when no ticks run, so a fix made while paused clears promptly). Cultivator facts
    /// come from the Cultivation tab's rows; Gu facts come from the sustenance sweep's small set of hungry individuals, so
    /// nothing scans maps or every record. One alert per concern groups every affected pawn: no letters, no repeated messages.
    /// </summary>
    internal static class GuCultivationAlerts
    {
        internal const int RefreshTicks = 250;
        private const float PausedRefreshSeconds = 1f;
        internal const int MaxListed = 12;

        private static Game game;
        private static int refreshedTick = int.MinValue;
        private static float refreshedAt = -10f;
        private static bool dirty = true;

        internal static readonly List<GuFeedingAttentionEntry> Starving = new();
        internal static readonly List<GuFeedingAttentionEntry> Blocked = new();
        internal static readonly List<GuCultivatorRow> BreakthroughBlocked = new();
        internal static readonly List<GuCultivatorRow> Idle = new();
        internal static readonly List<GlobalTargetInfo> StarvingTargets = new();
        internal static readonly List<GlobalTargetInfo> BlockedTargets = new();
        internal static readonly List<GlobalTargetInfo> BreakthroughTargets = new();
        internal static readonly List<GlobalTargetInfo> IdleTargets = new();

        // Measurements for the performance check. Never saved.
        internal static long Refreshes { get; private set; }
        internal static double LastRefreshMs { get; private set; }
        internal static double MaxRefreshMs { get; private set; }

        internal static void MarkDirty() => dirty = true;

        internal static void ResetMeasurements() => Refreshes = 0;

        internal static void RefreshIfDue()
        {
            if (Current.Game is not { } current || Find.TickManager is not { } ticks) return;
            int now = ticks.TicksGame;
            bool due = dirty || game != current || now < refreshedTick || now - refreshedTick >= RefreshTicks
                || ticks.Paused && Time.realtimeSinceStartup - refreshedAt >= PausedRefreshSeconds;
            if (due) RefreshNow();
        }

        internal static void RefreshNow()
        {
            long started = Stopwatch.GetTimestamp();
            game = Current.Game;
            refreshedTick = Find.TickManager?.TicksGame ?? 0;
            refreshedAt = Time.realtimeSinceStartup;
            dirty = false;
            Starving.Clear();
            Blocked.Clear();
            BreakthroughBlocked.Clear();
            Idle.Clear();
            StarvingTargets.Clear();
            BlockedTargets.Clear();
            BreakthroughTargets.Clear();
            IdleTargets.Clear();
            if (game == null) return;

            GuCultivationTable.RefreshNow();
            foreach (var row in GuCultivationTable.AllRowsCached)
            {
                if (row.BreakthroughBlocked) Add(BreakthroughBlocked, BreakthroughTargets, row);
                if (row.IdleAction != null) Add(Idle, IdleTargets, row);
            }

            var registry = game.GetComponent<GuIndividualRegistry>();
            var sustenance = GuSustenanceComponent.Instance;
            if (registry is { IsReadyForInterface: true } && sustenance != null)
            {
                var drop = new List<string>();
                foreach (string id in sustenance.Concerns(registry))
                {
                    var record = registry.FindRecord(id);
                    if (record == null || !record.IsLiving) { drop.Add(id); continue; }
                    var entry = GuFeedingAttention.Classify(registry, record, GuSustenance.Snapshot(registry, record));
                    if (entry.Snapshot.Level < Domain.GuNourishmentLevel.Hungry || entry.Snapshot.Mode != Domain.GuSustenanceMode.Advancing)
                    {
                        drop.Add(id);
                        continue;
                    }
                    switch (entry.Concern)
                    {
                        case GuFeedingConcern.Starving: Add(Starving, StarvingTargets, entry, registry); break;
                        case GuFeedingConcern.FeedingOff:
                        case GuFeedingConcern.FeedingBlocked: Add(Blocked, BlockedTargets, entry, registry); break;
                    }
                }
                foreach (string id in drop) sustenance.DropConcern(id);
                // Most urgent first: the soonest death or starvation leads each list.
                Starving.Sort((a, b) => a.Snapshot.TicksUntilDeath.CompareTo(b.Snapshot.TicksUntilDeath));
                Blocked.Sort((a, b) => a.Snapshot.TicksUntilStarving.CompareTo(b.Snapshot.TicksUntilStarving));
            }

            Refreshes++;
            LastRefreshMs = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
            if (LastRefreshMs > MaxRefreshMs) MaxRefreshMs = LastRefreshMs;
        }

        private static void Add(List<GuCultivatorRow> into, List<GlobalTargetInfo> targets, GuCultivatorRow row)
        {
            into.Add(row);
            if (row.Pawn.Spawned) targets.Add(row.Pawn);
        }

        private static void Add(List<GuFeedingAttentionEntry> into, List<GlobalTargetInfo> targets, GuFeedingAttentionEntry entry,
            GuIndividualRegistry registry)
        {
            into.Add(entry);
            GlobalTargetInfo target = entry.Holder is { Spawned: true } holder ? holder
                : registry.ProjectionOf(entry.Record) is { Spawned: true } thing ? thing : GlobalTargetInfo.Invalid;
            if (target.IsValid && !targets.Contains(target)) targets.Add(target);
        }

        /// <summary>Opens the Cultivation tab showing every cultivator who needs attention.</summary>
        internal static void OpenTabNeedingAttention()
        {
            GuCultivationTable.Filter = GuCultivationFilter.All;
            GuCultivationTable.Search = "";
            GuCultivationTable.AttentionOnly = true;
            // Every row the alert means must be visible, so any hidden groups open.
            GuCultivationTable.ExpandAll();
            GuCultivationTable.MarkDirty();
            if (DefDatabase<MainButtonDef>.GetNamedSilentFail("GU_Cultivation") is { } tab) Find.MainTabsRoot.SetCurrentTab(tab);
        }

        /// <summary>
        /// Gu grouped by obstacle, most common first: a heading per obstacle, one line per place, and the fix once per group.
        /// At most <see cref="MaxListed"/> place lines in all, so a large colony's explanation stays readable.
        /// </summary>
        internal static string GroupedByObstacle(IReadOnlyList<GuFeedingAttentionEntry> entries)
        {
            var sb = new StringBuilder();
            int budget = MaxListed;
            foreach (var kind in entries.GroupBy(entry => entry.Kind ?? "Needs feeding").OrderByDescending(group => group.Count()))
            {
                sb.AppendLine($"{kind.Key} ({kind.Count()}):");
                var places = kind.GroupBy(entry => entry.Where).ToList();
                int shown = Mathf.Min(places.Count, Mathf.Max(1, budget));
                foreach (var place in places.Take(shown))
                {
                    var gu = place.ToList();
                    string list = string.Join(", ", gu.Take(3).Select(entry => $"{entry.Name} ({GuFeedingAttention.StateText(entry.Snapshot)})"));
                    if (gu.Count > 3) list += $" and {gu.Count - 3} more";
                    sb.AppendLine($"  - {place.Key.CapitalizeFirst()}: {list}");
                }
                budget -= shown;
                if (places.Count > shown) sb.AppendLine($"  - and {places.Count - shown} more places");
                if (kind.First().Action is { } action) sb.AppendLine($"  To fix: {action}.");
                sb.AppendLine();
            }
            return sb.ToString().TrimEndNewlines();
        }

        /// <summary>The native count suffix, as in "Minor break risk x6".</summary>
        internal static string Counted(string label, int count) => count > 1 ? $"{label} x{count}" : label;
    }

    /// <summary>
    /// Gu starving or withering in the player's care: critical. Announced once by the native critical-alert message when it
    /// first appears, never per Gu. Click to jump to each holder or Gu.
    /// </summary>
    public sealed class Alert_GuStarving : Alert_Critical
    {
        public Alert_GuStarving() => defaultLabel = "Gu starving";

        public override string GetLabel()
        {
            int count = GuCultivationAlerts.Starving.Count;
            return GuCultivationAlerts.Counted("Gu starving", count);
        }

        public override TaggedString GetExplanation()
        {
            var entries = GuCultivationAlerts.Starving;
            return "These Gu are starving. Starving Gu weaken, then wither and die without food.\n\n"
                + GuCultivationAlerts.GroupedByObstacle(entries)
                + "\n\nFeeding a starving Gu at any time before death ends the starvation.";
        }

        public override AlertReport GetReport()
        {
            GuCultivationAlerts.RefreshIfDue();
            if (GuCultivationAlerts.Starving.Count == 0) return AlertReport.Inactive;
            return GuCultivationAlerts.StarvingTargets.Count > 0 ? AlertReport.CulpritsAre(GuCultivationAlerts.StarvingTargets) : AlertReport.Active;
        }
    }

    /// <summary>
    /// Hungry Gu that automatic feeding will not reach: feeding is off for their cultivator, or it has failed persistently for
    /// a real obstacle. Ordinary hunger while automatic feeding works never appears here (CM1-9). Click to jump to each holder.
    /// </summary>
    public sealed class Alert_GuFeedingBlocked : Alert
    {
        public Alert_GuFeedingBlocked()
        {
            defaultLabel = "Gu feeding blocked";
            defaultPriority = AlertPriority.High;
        }

        public override string GetLabel()
        {
            int count = GuCultivationAlerts.Blocked.Count;
            return GuCultivationAlerts.Counted("Gu feeding blocked", count);
        }

        public override TaggedString GetExplanation()
        {
            var entries = GuCultivationAlerts.Blocked;
            return "These Gu are hungry, and automatic feeding will not reach them. They start starving when their nourishment runs out.\n\n"
                + GuCultivationAlerts.GroupedByObstacle(entries);
        }

        public override AlertReport GetReport()
        {
            GuCultivationAlerts.RefreshIfDue();
            if (GuCultivationAlerts.Blocked.Count == 0) return AlertReport.Inactive;
            return GuCultivationAlerts.BlockedTargets.Count > 0 ? AlertReport.CulpritsAre(GuCultivationAlerts.BlockedTargets) : AlertReport.Active;
        }
    }

    /// <summary>Cultivators ready to break through whose policy does not permit autonomous breakthroughs. Click to open the tab.</summary>
    public sealed class Alert_GuBreakthroughNotPermitted : Alert
    {
        public Alert_GuBreakthroughNotPermitted() => defaultLabel = "Breakthrough not permitted";

        public override string GetLabel()
        {
            int count = GuCultivationAlerts.BreakthroughBlocked.Count;
            return GuCultivationAlerts.Counted("Breakthrough not permitted", count);
        }

        public override TaggedString GetExplanation()
        {
            var sb = new StringBuilder("These cultivators are ready to assault their rank wall, but their cultivation settings do not permit autonomous breakthroughs:\n\n");
            foreach (var row in GuCultivationAlerts.BreakthroughBlocked.Take(GuCultivationAlerts.MaxListed))
                sb.AppendLine($"  - {row.Pawn.NameShortColored.Resolve()}: {row.RealmLabel}, policy \"{row.Policy?.Label ?? "default"}\""
                    + ((row.Overrides & Cultivation.GuPolicyField.Breakthrough) != 0 ? " (individual setting)" : ""));
            if (GuCultivationAlerts.BreakthroughBlocked.Count > GuCultivationAlerts.MaxListed)
                sb.AppendLine($"  - and {GuCultivationAlerts.BreakthroughBlocked.Count - GuCultivationAlerts.MaxListed} more");
            sb.Append("\nAllow breakthroughs in their policy or for each cultivator in the Cultivation tab, or order the attempt from their Aperture tab.");
            return sb.ToString();
        }

        public override string GetJumpToTargetsText => "Click to open the Cultivation tab showing who needs attention";

        public override AlertReport GetReport()
        {
            GuCultivationAlerts.RefreshIfDue();
            if (GuCultivationAlerts.BreakthroughBlocked.Count == 0) return AlertReport.Inactive;
            return GuCultivationAlerts.BreakthroughTargets.Count > 0 ? AlertReport.CulpritsAre(GuCultivationAlerts.BreakthroughTargets) : AlertReport.Active;
        }

        protected override void OnClick() => GuCultivationAlerts.OpenTabNeedingAttention();
    }

    /// <summary>
    /// Mortals in Cultivate time who cannot cultivate for a reason the player can fix: no essence, and stones blocked by their
    /// settings, the daily limit, the treasury reserve or an empty map. Click to open the tab.
    /// </summary>
    public sealed class Alert_GuCultivatorsIdle : Alert
    {
        public Alert_GuCultivatorsIdle() => defaultLabel = "Cannot cultivate";

        public override string GetLabel()
        {
            int count = GuCultivationAlerts.Idle.Count;
            return GuCultivationAlerts.Counted("Cannot cultivate", count);
        }

        public override TaggedString GetExplanation()
        {
            var sb = new StringBuilder("It is Cultivate time in these schedules, but there is no essence to nourish the walls and no stone they may use:\n\n");
            foreach (var group in GuCultivationAlerts.Idle.GroupBy(row => row.IdleAction).Take(GuCultivationAlerts.MaxListed))
            {
                var names = group.Select(row => row.Pawn.NameShortColored.Resolve()).ToList();
                string who = names.Count <= 6 ? string.Join(", ", names) : string.Join(", ", names.Take(6)) + $" and {names.Count - 6} more";
                string cause = group.First().IdleCause;
                int split = cause.IndexOf("stones: ", System.StringComparison.Ordinal);
                sb.AppendLine($"  - {who}: {(split >= 0 ? cause.Substring(split + 8) : cause)}.");
                sb.AppendLine($"     {group.Key.CapitalizeFirst()}.");
            }
            return sb.ToString().TrimEndNewlines();
        }

        public override string GetJumpToTargetsText => "Click to open the Cultivation tab showing who needs attention";

        public override AlertReport GetReport()
        {
            GuCultivationAlerts.RefreshIfDue();
            if (GuCultivationAlerts.Idle.Count == 0) return AlertReport.Inactive;
            return GuCultivationAlerts.IdleTargets.Count > 0 ? AlertReport.CulpritsAre(GuCultivationAlerts.IdleTargets) : AlertReport.Active;
        }

        protected override void OnClick() => GuCultivationAlerts.OpenTabNeedingAttention();
    }
}
