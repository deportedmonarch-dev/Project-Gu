using System;
using System.Collections.Generic;
using System.Linq;
using ProjectGu.Combat;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using ProjectGu.Jobs;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectGu.Interface
{
    /// <summary>Which cultivators the Cultivation tab lists.</summary>
    internal enum GuCultivationFilter { All, Mortal, Immortal }

    internal enum GuCultivationGrouping { None, Realm, Policy }

    /// <summary>
    /// One cultivator's row in the Cultivation tab: a read-only snapshot of authoritative aperture, policy, ledger, registry and
    /// job state. Rebuilt about once a second while the tab is open and immediately after every change; never saved.
    /// </summary>
    internal sealed class GuCultivatorRow
    {
        internal Pawn Pawn;
        internal string PawnId;
        internal GuPolicyCategory Category;
        internal Hediff_Aperture Aperture;
        internal GuImmortalEnvironmentRecord Land;
        /// <summary>Why the player cannot change this cultivator's settings now, or null.</summary>
        internal string ManageRefusal;

        internal int Rank;
        internal int Stage;
        internal string RealmLabel;
        internal int RealmSort;

        internal double Essence;
        internal double Capacity;
        internal decimal Beads;
        internal string EssenceTip;

        internal float Progress;
        internal string ProgressLabel;
        internal string ProgressTip;
        internal float ProgressSort;
        internal bool ProgressHighlight;

        internal string Activity;
        internal string ActivityTip;
        internal bool Idle;
        /// <summary>Why this mortal cannot cultivate in Cultivate time, when the player can act on it; otherwise null.</summary>
        internal string IdleCause;
        /// <summary>What the player can do about <see cref="IdleCause"/>.</summary>
        internal string IdleAction;
        /// <summary>Ready to break through, but autonomous breakthroughs are deliberately not permitted: why. Shown, never alerted.</summary>
        internal string BreakthroughHeld;

        internal GuCultivationPolicy Policy;
        internal GuPolicyField Overrides;
        internal GuMortalCultivationSettings Settings;
        internal GuMortalCultivationSettings PolicySettings;
        internal int StonesToday;

        internal int GuTotal;
        internal int GuHungry;
        internal int GuStarving;
        internal GuNourishmentLevel GuWorst;
        /// <summary>The most serious CM1-9 feeding concern among this cultivator's Gu, with its obstacle.</summary>
        internal Sustenance.GuFeedingConcern GuConcern;
        internal string GuObstacle;
        internal string GuTip;
        internal bool AutoFeed;
        /// <summary>What the assigned policy says about automatic feeding, whatever the individual setting.</summary>
        internal bool PolicyAutoFeed;

        internal readonly List<string> Attention = new();

        internal bool IsMortal => Category == GuPolicyCategory.Mortal;
        internal bool NeedsAttention => Attention.Count > 0;
        internal GuBulkTarget Target => new(PawnId, Pawn.LabelShortCap, Category, ManageRefusal);
    }

    /// <summary>
    /// The Cultivation tab's cached rows and view state (filters and the last change summary; session only, never saved).
    /// Rows are rebuilt at most once a second while the tab is drawn, or at once after a change. Work is bounded by the number
    /// of player cultivators and their own Gu: nothing scans maps or all pawns every frame.
    /// </summary>
    internal static class GuCultivationTable
    {
        private const float RefreshSeconds = 1f;
        private static readonly Dictionary<Pawn, GuCultivatorRow> rows = new();
        private static readonly List<GuCultivatorRow> ordered = new();
        private static readonly List<Thing_GuDormantProjection> held = new();
        private static float refreshedAt = -10f;
        private static Game game;

        internal static GuCultivationFilter Filter = GuCultivationFilter.All;
        internal static bool AttentionOnly;
        internal static string Search = "";
        internal static GuBulkResult LastResult;
        internal static int Version { get; private set; }
        internal static int TreasuryStock { get; private set; }

        internal static GuCultivationPolicies Policies => Current.Game?.GetComponent<GuWorldComponent>()?.Cultivation?.Policies;
        internal static IReadOnlyList<GuCultivatorRow> AllRows
        {
            get
            {
                RefreshIfDue();
                return ordered;
            }
        }

        /// <summary>The rows from the last rebuild, without refreshing (the alerts rebuild on their own schedule).</summary>
        internal static IReadOnlyList<GuCultivatorRow> AllRowsCached => ordered;

        internal static void MarkDirty()
        {
            refreshedAt = -10f;
            GuCultivationAlerts.MarkDirty();
        }

        internal static GuCultivatorRow Row(Pawn pawn)
        {
            RefreshIfDue();
            return pawn != null && rows.TryGetValue(pawn, out var row) ? row : null;
        }

        // ---- CM1-10: optional collapsible grouping (session view state, like the filters; nothing is saved) ----------------

        internal static GuCultivationGrouping Grouping = GuCultivationGrouping.None;
        private static readonly HashSet<string> collapsed = new();
        private static readonly Dictionary<string, int> groupCounts = new();
        private static readonly HashSet<Pawn> placeholders = new();

        internal static string GroupKey(GuCultivatorRow row) => Grouping switch
        {
            GuCultivationGrouping.Realm => row.IsMortal ? "rank" + row.Rank : "immortal",
            GuCultivationGrouping.Policy => (row.IsMortal ? "m:" : "i:") + (row.Policy?.Id ?? "none"),
            _ => null
        };

        internal static string GroupLabel(GuCultivatorRow row) => Grouping switch
        {
            GuCultivationGrouping.Realm => row.IsMortal ? $"Rank {row.Rank}" : "Immortals",
            GuCultivationGrouping.Policy => row.Policy?.Label is not { } policy ? "No policy"
                : row.IsMortal || policy.IndexOf("immortal", StringComparison.OrdinalIgnoreCase) >= 0 ? policy : policy + " (immortal)",
            _ => null
        };

        /// <summary>Group order: highest realm first; mortal policies before immortal ones, each colony default first.</summary>
        internal static (int, int, string) GroupOrder(GuCultivatorRow row)
        {
            if (Grouping == GuCultivationGrouping.Realm) return (row.IsMortal ? -row.Rank : -100, 0, "");
            var policies = Policies;
            bool isDefault = row.Policy != null && policies != null && row.Policy == policies.DefaultFor(row.Category);
            return (row.IsMortal ? 0 : 1, isDefault ? 0 : 1, row.Policy?.Label ?? "");
        }

        internal static bool IsCollapsed(string key) => key != null && collapsed.Contains(key);
        internal static int GroupCount(string key) => key != null && groupCounts.TryGetValue(key, out int n) ? n : 0;
        /// <summary>The one row standing for a collapsed group: only the group cell and a hidden-count are drawn on it.</summary>
        internal static bool IsPlaceholder(Pawn pawn) => placeholders.Contains(pawn);

        internal static void ToggleGroup(string key)
        {
            if (key == null) return;
            if (!collapsed.Remove(key)) collapsed.Add(key);
        }

        internal static void SetAllCollapsed(bool collapse)
        {
            collapsed.Clear();
            if (collapse)
                foreach (var row in ordered)
                    if (Shown(row) && GroupKey(row) is { } key) collapsed.Add(key);
        }

        internal static void ExpandAll() => collapsed.Clear();

        /// <summary>
        /// The rows the current filters show, in no particular order (the pawn table sorts them). When grouped, a collapsed
        /// group contributes one placeholder row, so its group cell stays in the table to be expanded again.
        /// </summary>
        internal static IEnumerable<Pawn> ShownPawns()
        {
            RefreshIfDue();
            groupCounts.Clear();
            placeholders.Clear();
            var result = new List<Pawn>();
            HashSet<string> placed = null;
            foreach (var row in ordered)
            {
                if (!Shown(row)) continue;
                string key = GroupKey(row);
                if (key != null) groupCounts[key] = GroupCount(key) + 1;
                if (IsCollapsed(key))
                {
                    placed ??= new HashSet<string>();
                    if (!placed.Add(key)) continue;
                    placeholders.Add(row.Pawn);
                }
                result.Add(row.Pawn);
            }
            return result;
        }

        internal static bool Shown(GuCultivatorRow row) =>
            (Filter == GuCultivationFilter.All || (Filter == GuCultivationFilter.Mortal) == row.IsMortal)
            && (!AttentionOnly || row.NeedsAttention)
            && (string.IsNullOrEmpty(Search) || row.Pawn.LabelShort.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0
                || (row.Policy?.Label.IndexOf(Search, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0);

        internal static IEnumerable<GuCultivatorRow> ShownRows()
        {
            RefreshIfDue();
            return ordered.Where(Shown);
        }

        internal static void RefreshIfDue()
        {
            float now = Time.realtimeSinceStartup;
            if (game == Current.Game && now - refreshedAt < RefreshSeconds) return;
            RefreshNow();
        }

        /// <summary>Rebuilds the rows now. The alerts call this at most once per <see cref="GuCultivationAlerts.RefreshTicks"/>.</summary>
        internal static void RefreshNow()
        {
            refreshedAt = Time.realtimeSinceStartup;
            game = Current.Game;
            Refresh();
        }

        private static void Refresh()
        {
            Version++;
            rows.Clear();
            ordered.Clear();
            if (Current.Game == null) return;
            var policies = Policies;
            var registry = Current.Game.GetComponent<GuIndividualRegistry>();
            var stones = GuStoneAbsorption.Settings;
            var lands = GuImmortalEnvironments.Instance;
            int day = GuStoneAbsorption.Day;
            foreach (var pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
            {
                if (pawn?.health?.hediffSet == null) continue;
                var aperture = GuApertureActions.FindAperture(pawn);
                var land = aperture == null ? lands?.FindOwnedBy(pawn) as GuImmortalEnvironmentRecord : null;
                if (aperture == null && (land == null || GuIndividualRegistry.ImmortalManager(land) != pawn)) continue;
                var row = new GuCultivatorRow { Pawn = pawn, PawnId = pawn.GetUniqueLoadID(), Aperture = aperture, Land = land };
                row.Category = aperture != null ? GuPolicyCategory.Mortal : GuPolicyCategory.Immortal;
                row.ManageRefusal = ManageRefusal(pawn, aperture, land, policies);
                if (aperture != null) ReadMortal(row, policies, stones, day);
                else ReadImmortal(row, policies);
                ReadActivity(row);
                row.AutoFeed = Sustenance.GuSustenanceComponent.Instance?.AutoTendEnabled(pawn) == true;
                row.PolicyAutoFeed = row.Policy?.AutoFeed ?? true;
                if (registry != null) ReadGu(row, registry);
                // CM1-9: starving always; hungry only when automatic feeding is off or cannot work; ordinary hunger never.
                switch (row.GuConcern)
                {
                    case Sustenance.GuFeedingConcern.Starving:
                        row.Attention.Add("a Gu is starving: " + (row.GuObstacle ?? "feed it by hand"));
                        break;
                    case Sustenance.GuFeedingConcern.FeedingOff:
                        row.Attention.Add("Gu are hungry and " + row.GuObstacle);
                        break;
                    case Sustenance.GuFeedingConcern.FeedingBlocked:
                        row.Attention.Add("Gu are hungry and automatic feeding cannot work: " + row.GuObstacle);
                        break;
                }
                rows[pawn] = row;
                ordered.Add(row);
            }
            TreasuryStock = CountTreasury();
        }

        private static string ManageRefusal(Pawn pawn, Hediff_Aperture aperture, GuImmortalEnvironmentRecord land, GuCultivationPolicies policies)
        {
            if (policies == null || policies.MigrationPending) return "cultivation settings are still loading";
            bool manageable = aperture != null ? GuApertureActions.CanManage(pawn, aperture) : GuApertureActions.CanManageImmortal(pawn, land);
            if (manageable) return null;
            if (!pawn.Spawned) return "away from your maps";
            if (pawn.InMentalState) return "in a mental break";
            return "not under your direct control";
        }

        private static void ReadMortal(GuCultivatorRow row, GuCultivationPolicies policies, GuStonePolicySettings stones, int day)
        {
            var aperture = row.Aperture;
            row.Rank = aperture.Rank;
            row.Stage = (int)aperture.CultivationState.Stage;
            row.RealmLabel = $"Rank {row.Rank} {StageLabel(row.Rank, row.Stage)}";
            row.RealmSort = row.Rank * 4 + row.Stage;
            row.Essence = aperture.PrimevalEssence.TotalUnits / (double)IGuEssenceStock.UnitsPerEssence;
            row.Capacity = aperture.MaxEssence;
            row.EssenceTip = $"{row.Essence:0.##} / {row.Capacity:0} primeval essence\nNatural recovery: {aperture.RegenerationPerHour:0.#} per hour.";
            row.Settings = aperture.CultivationSettings;
            if (policies != null)
            {
                row.Policy = policies.PolicyFor(row.PawnId, GuPolicyCategory.Mortal);
                row.Overrides = policies.OverridesFor(row.PawnId);
                row.PolicySettings = row.Policy?.Mortal ?? GuMortalCultivationSettings.Default;
            }
            row.StonesToday = stones?.SpentToday(row.PawnId, day) ?? 0;
            ReadProgress(row, aperture);
        }

        private static void ReadProgress(GuCultivatorRow row, Hediff_Aperture aperture)
        {
            bool peak = aperture.CultivationState.AtPeak;
            double required = aperture.WallNourishmentRequired;
            float walls = PrimevalSeaLayout.WallArc(aperture.WallNourishment, required);
            if (aperture.Breakthrough is { Status: not GuCultivationSessionStatus.Resolved } session)
            {
                row.Progress = Mathf.Clamp01((float)(session.Progress / session.RequiredProgress));
                bool paused = session.Status == GuCultivationSessionStatus.Paused;
                row.ProgressLabel = paused ? $"Assault paused {row.Progress:P0}" : $"Assault {row.Progress:P0}";
                row.ProgressTip = $"Assaulting the Rank {row.Rank + 1} wall: cracks {row.Progress:P0}." + (paused ? $"\nPaused: {session.Reason}." : "");
                row.ProgressSort = 3f + row.Progress;
                row.ProgressHighlight = true;
                return;
            }
            if (!peak)
            {
                string next = StageLabel(row.Rank, row.Stage + 1);
                row.Progress = walls;
                row.ProgressLabel = aperture.CanAdvanceMinorStage ? $"Ready: {next}" : $"Walls {walls:P0}";
                row.ProgressTip = $"{aperture.WallNourishment:0.##} / {required:0.##} wall nourishment toward {next} Stage ({walls:P0})."
                    + (aperture.CanAdvanceMinorStage ? "\nThe walls are fully nourished: the cultivator can advance." : "");
                row.ProgressSort = walls;
                row.ProgressHighlight = aperture.CanAdvanceMinorStage;
                return;
            }
            if (row.Rank >= GuPrimevalStock.RankCount)
            {
                row.Progress = 1f;
                row.ProgressLabel = "Rank 5 Peak";
                row.ProgressTip = "The final mortal rank. Ascension to immortality is never automatic: it needs a direct order from the Aperture tab.";
                row.ProgressSort = 2.5f;
                return;
            }
            row.Progress = walls;
            string refusal = aperture.BreakthroughRefusal();
            row.ProgressSort = 1f + walls;
            if (refusal == null)
            {
                row.ProgressLabel = "Breakthrough ready";
                row.ProgressHighlight = true;
                row.ProgressTip = $"Ready to assault the Rank {row.Rank + 1} wall (wall nourishment {walls:P0}).";
                // An effective prohibition (policy, individual setting or another authority) is the player's intent, not an
                // obstacle: it stays visible here and never raises an alert or "needs attention" (CM1-11).
                if (GuCultivationRules.Refusal(row.Pawn, GuCultivationOperation.Breakthrough, aperture: aperture) is { } prohibited)
                {
                    row.ProgressLabel = "Ready · held";
                    row.ProgressHighlight = false;
                    row.BreakthroughHeld = prohibited;
                    row.ProgressTip += $"\nAutonomous breakthroughs are not permitted: {prohibited}."
                        + "\nAllow them in the Breakthrough column, or order the attempt from the Aperture tab.";
                }
            }
            else
            {
                row.ProgressLabel = $"Rank wall {walls:P0}";
                row.ProgressTip = $"Rank {row.Rank + 1} wall nourishment {walls:P0}.\nNot ready to break through: {refusal}";
            }
        }

        private static void ReadImmortal(GuCultivatorRow row, GuCultivationPolicies policies)
        {
            var land = row.Land;
            row.Rank = GuImmortalEssenceProduction.GreenGrape.Rank;
            row.RealmLabel = $"Immortal · Rank {row.Rank}";
            row.RealmSort = 100;
            if (land.EssenceProduction is { } essence) row.Beads = GuImmortalBeads.BeadsOf(essence.TotalUnits);
            row.EssenceTip = $"Immortal essence: {GuImmortalBeads.Describe(row.Beads)} (as of the last settlement).\n"
                + "Immortals do not use primeval essence, walls or stones.";
            row.ProgressLabel = "Blessed land";
            row.ProgressTip = GuImmortalLandPanel.State(land);
            row.ProgressSort = 10f;
            if (policies == null) return;
            row.Policy = policies.PolicyFor(row.PawnId, GuPolicyCategory.Immortal);
            row.Overrides = policies.OverridesFor(row.PawnId, GuPolicyCategory.Immortal);
        }

        private static void ReadActivity(GuCultivatorRow row)
        {
            var pawn = row.Pawn;
            var driver = pawn.jobs?.curDriver;
            if (!pawn.Spawned)
            {
                row.Activity = pawn.GetCaravan() != null ? "Travelling with a caravan" : "Away from your maps";
                return;
            }
            if (pawn.InMentalState)
            {
                row.Activity = "Mental break";
                row.ActivityTip = pawn.MentalStateDef?.LabelCap;
                return;
            }
            string label = driver switch
            {
                JobDriver_GuNourishAperture => row.Aperture?.CultivationState.AtPeak == true ? "Nourishing the rank wall" : "Cultivating: nourishing walls",
                JobDriver_GuAbsorbPrimevalStone => "Absorbing a primeval stone",
                JobDriver_GuBreakthrough => $"Assaulting the Rank {row.Rank + 1} wall",
                JobDriver_GuChannelAbility => "Channeling a cultivation technique",
                JobDriver_GuRefineMortalGu => "Enforcing will over a Gu",
                JobDriver_GuFeedGu => "Feeding Gu",
                JobDriver_GuAscension => "Ascending",
                _ => null
            };
            if (label != null)
            {
                row.Activity = label;
                return;
            }
            if (row.Aperture != null && pawn.timetable != null && GuCultivationSchedule.IsCultivate(pawn.timetable.CurrentAssignment))
            {
                string reason = IdleReason(row, out string action, out bool intentional);
                if (reason != null)
                {
                    row.Idle = true;
                    row.Activity = (intentional ? "Held by your limits: " : "Not cultivating: ") + reason;
                    row.ActivityTip = "It is Cultivate time in this cultivator's schedule, but they cannot cultivate now: " + reason + "."
                        + (intentional ? "\nThis is a limit you set, so it raises no alert." : "")
                        + (action != null ? (intentional ? "\nTo change it: " : "\nTo fix: ") + action + "." : "");
                    // Only an obstacle to permitted cultivation is "attention"; a deliberate limit is shown here with its fix.
                    if (action != null && !intentional)
                    {
                        row.IdleCause = reason;
                        row.IdleAction = action;
                        row.Attention.Add("idle in Cultivate time: " + reason);
                    }
                    return;
                }
            }
            row.Activity = driver?.GetReport()?.CapitalizeFirst() ?? "Idle";
        }

        /// <summary>
        /// Why a mortal in Cultivate time is not cultivating, in the order the job giver checks, and the player's action when
        /// there is one. Only a cause with an action that is not the player's own deliberate limit (stone settings, daily limit,
        /// treasury reserve) raises an alert (CM-1 S3, CM1-11). Cheap: no path or job searches.
        /// </summary>
        private static string IdleReason(GuCultivatorRow row, out string action, out bool intentional)
        {
            action = null;
            intentional = false;
            var pawn = row.Pawn;
            var aperture = row.Aperture;
            if (Hediff_Aperture.InterruptionReason(pawn) is { } interruption) return interruption;
            if (GuCultivationRules.Refusal(pawn, GuCultivationOperation.Cultivate, aperture: aperture) is { } refusal) return refusal;
            if (pawn.Map?.dangerWatcher.DangerRating == StoryDanger.High) return "danger nearby";
            if (aperture.CanAdvanceMinorStage || aperture.CanNourishWalls || aperture.HasUnresolvedBreakthrough) return null;
            if (aperture.WallNourishmentRequired <= 0) return null;
            string stones = GuStoneAbsorption.PawnRefusal(pawn, manual: false);
            if (stones != null)
            {
                action = StoneAction(stones, row.StonesToday);
                intentional = action != null;
            }
            else if (!GuStoneAbsorption.CanDrawFromReserve(pawn.Map, carried: false))
            {
                stones = $"the treasury reserve ({GuStoneAbsorption.Settings?.TreasuryReserve ?? 0}) holds the remaining stones";
                action = "lower the treasury reserve at the top of the Cultivation tab, or bring in more primeval stones";
                intentional = true;
            }
            else if (!AnyUsableStone(pawn.Map))
            {
                stones = "no usable primeval stones on this map";
                action = "bring primeval stones to this map, or unforbid the ones there";
            }
            return stones == null ? null : "no essence to nourish the walls; stones: " + stones;
        }

        /// <summary>The player's action for a stone refusal, or null when the player cannot act on it from Project GU.</summary>
        internal static string StoneAction(string refusal, int stonesToday) => refusal switch
        {
            "stone use is disabled for this pawn" => "allow stone use in their cultivation policy, or for this cultivator",
            "automatic stone use is disabled for this pawn" => "allow automatic stone use in their cultivation policy, or for this cultivator",
            "daily stone budget reached" => $"raise their daily stone limit ({stonesToday} used today), or wait for tomorrow",
            _ => null
        };

        private static bool AnyUsableStone(Map map)
        {
            if (map == null || GuStoneAbsorption.StoneDef is not { } def) return false;
            foreach (var stack in map.listerThings.ThingsOfDef(def))
                if ((stack.Faction == null || stack.Faction == Faction.OfPlayer) && !stack.IsForbidden(Faction.OfPlayer)) return true;
            return false;
        }

        private static void ReadGu(GuCultivatorRow row, GuIndividualRegistry registry)
        {
            var records = new List<GuRecord>();
            if (row.Aperture != null) records.AddRange(registry.ApertureOccupants(row.Aperture));
            else records.AddRange(registry.ImmortalApertureOccupants(row.Land));
            GuApertureActions.CollectDormant(row.Pawn, held, null);
            foreach (var thing in held)
                if (registry.Resolve(thing) is { } record && registry.IsRecognizedByCultivator(record, row.Pawn) && !records.Contains(record))
                    records.Add(record);
            held.Clear();
            row.GuTotal = records.Count;
            var hungry = new List<string>();
            foreach (var record in records)
            {
                var snapshot = Sustenance.GuSustenance.Snapshot(registry, record);
                if (!snapshot.Simulated) continue;
                if (snapshot.Level > row.GuWorst) row.GuWorst = snapshot.Level;
                if (snapshot.Level < GuNourishmentLevel.Hungry) continue;
                row.GuHungry++;
                if (snapshot.Level >= GuNourishmentLevel.Starving) row.GuStarving++;
                var attention = Sustenance.GuFeedingAttention.Classify(registry, record, snapshot);
                if (attention.Concern > row.GuConcern)
                {
                    row.GuConcern = attention.Concern;
                    row.GuObstacle = attention.Obstacle;
                }
                hungry.Add($"  {attention.Name}: {Sustenance.GuFeedingAttention.StateText(snapshot)}"
                    + (attention.Obstacle != null ? $" ({attention.Obstacle})" : ""));
            }
            row.GuTip = records.Count == 0 ? "This cultivator keeps no Gu."
                : $"{records.Count} Gu in this cultivator's aperture or inventory."
                  + (hungry.Count == 0 ? "\nAll are fed." : "\nNeeding food:\n" + string.Join("\n", hungry));
        }

        internal static string StageLabel(int rank, int stage) =>
            GuApertureRankDef.ForRank(rank)?.Stage(stage)?.label?.CapitalizeFirst() ?? ((RankOneStage)Math.Clamp(stage, 0, 3)).ToString();

        private static int CountTreasury()
        {
            var def = GuStoneAbsorption.StoneDef;
            if (def == null) return 0;
            int total = 0;
            foreach (var map in Find.Maps)
            {
                if (!map.IsPlayerHome) continue;
                foreach (var stack in map.listerThings.ThingsOfDef(def))
                    if (stack.Faction == null || stack.Faction == Faction.OfPlayer) total += stack.stackCount;
            }
            return total;
        }
    }
}
