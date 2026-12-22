using System;
using ProjectGu.Domain;
using RimWorld;
using Verse;

namespace ProjectGu.Sustenance
{
    /// <summary>Why a Gu in the player's care needs the player (CM1-9).</summary>
    internal enum GuFeedingConcern
    {
        /// <summary>Fed, or hungry while automatic feeding works: no alert.</summary>
        None = 0,
        /// <summary>Hungry, and its cultivator's automatic feeding is off.</summary>
        FeedingOff = 1,
        /// <summary>Hungry, and automatic feeding has failed persistently (no food in reach, access refused, no feeder).</summary>
        FeedingBlocked = 2,
        /// <summary>Starving or withering: always needs attention.</summary>
        Starving = 3
    }

    /// <summary>One Gu's attention state with the player-facing obstacle and action. A read-only snapshot.</summary>
    internal readonly struct GuFeedingAttentionEntry
    {
        internal readonly GuRecord Record;
        internal readonly GuNourishmentSnapshot Snapshot;
        internal readonly GuFeedingConcern Concern;
        /// <summary>What stops automatic feeding, or null when it works or has not failed persistently yet.</summary>
        internal readonly string Obstacle;
        /// <summary>What the player can do about it.</summary>
        internal readonly string Action;
        /// <summary>The pawn whose aperture or inventory holds it, or null.</summary>
        internal readonly Pawn Holder;
        /// <summary>The cultivator whose automatic feeding provisions it, or null.</summary>
        internal readonly Pawn Provisioner;
        /// <summary>Where it is, for example "Ana's aperture", "carried by Bo", "storage bowl".</summary>
        internal readonly string Where;
        /// <summary>The obstacle's category for grouping, for example "No moonflower within reach".</summary>
        internal readonly string Kind;

        internal GuFeedingAttentionEntry(GuRecord record, GuNourishmentSnapshot snapshot, GuFeedingConcern concern, string obstacle,
            string action, Pawn holder, Pawn provisioner, string where, string kind)
        {
            Kind = kind;
            Record = record;
            Snapshot = snapshot;
            Concern = concern;
            Obstacle = obstacle;
            Action = action;
            Holder = holder;
            Provisioner = provisioner;
            Where = where;
        }

        internal string Name => Record?.Species?.LabelCap.ToString() ?? Record?.SpeciesDefName ?? "Gu";
    }

    /// <summary>
    /// CM1-9 attention rules for Gu feeding, shared by the Cultivation tab and the alerts. Starving Gu always need attention.
    /// Hungry Gu need attention only when automatic feeding is off or cannot work: its last
    /// <see cref="PersistentFailures"/> or more provisioning attempts (about one an in-game hour) failed for a real obstacle.
    /// Ordinary hunger while automatic feeding works never alerts. Read-only: nothing here settles, feeds or reserves.
    /// </summary>
    internal static class GuFeedingAttention
    {
        /// <summary>Consecutive failed provisioning attempts (about an in-game hour apart) before an obstacle counts as persistent.</summary>
        internal const int PersistentFailures = 2;

        internal const string NoCultivatorReason = "not in a player cultivator's own care";
        internal const string FeedingOffReason = "automatic feeding is off";

        /// <summary>Provisioning outcomes that are not obstacles: they reset the failure count.</summary>
        internal static bool CountsAsFailure(GuProvisionResult result) =>
            !result.Fed && result.Reason != null && result.Reason != "it is sated" && result.Reason != "hunger is paused"
            && result.Reason != FeedingOffReason;

        internal static GuFeedingAttentionEntry Classify(GuIndividualRegistry registry, GuRecord record, GuNourishmentSnapshot snapshot)
        {
            var holder = GuSustenanceComponent.HolderOf(registry, record);
            var provisioner = GuProvisioning.ProvisionerOf(registry, record);
            string where = Where(registry, record, holder);
            if (!snapshot.Simulated || snapshot.Mode != GuSustenanceMode.Advancing || snapshot.Level < GuNourishmentLevel.Hungry)
                return new(record, snapshot, GuFeedingConcern.None, null, null, holder, provisioner, where, null);

            var component = GuSustenanceComponent.Instance;
            string diet = GuSustenanceComponent.DietSummary(record.Species?.SimulatedFeeding);
            string obstacle = null, action = null, kind = null;
            bool off = provisioner != null && component?.AutoTendEnabled(provisioner) == false;
            if (off)
            {
                (obstacle, action, kind) = DescribeOff(provisioner.LabelShort, FeedingPolicyLabel(provisioner));
            }
            else if (component != null && component.PersistentFailure(record.Id) is { } failure)
                (obstacle, action, kind) = Describe(failure, provisioner?.LabelShort, registry.FeedingHousingOf(record), diet);

            var concern = snapshot.Level >= GuNourishmentLevel.Starving ? GuFeedingConcern.Starving
                : off ? GuFeedingConcern.FeedingOff
                : obstacle != null ? GuFeedingConcern.FeedingBlocked
                : GuFeedingConcern.None;
            if (concern == GuFeedingConcern.Starving && action == null)
            {
                action = $"feed it {diet} by hand";
                kind = "Not fed yet";
            }
            return new(record, snapshot, concern, obstacle, action, holder, provisioner, where, kind);
        }

        /// <summary>The shared policy that decides this cultivator's feeding, or null when their individual setting does.</summary>
        private static string FeedingPolicyLabel(Pawn cultivator)
        {
            var policies = Interface.GuCultivationTable.Policies;
            var category = Cultivation.GuCultivationRules.CategoryOf(cultivator);
            string id = cultivator.GetUniqueLoadID();
            return policies == null || (policies.OverridesFor(id, category) & Cultivation.GuPolicyField.AutoFeed) != 0
                ? null : policies.PolicyFor(id, category)?.Label;
        }

        /// <summary>
        /// Feeding switched off, by the policy or by the individual setting. Alerts group by the last value, so one shared policy
        /// with feeding off gives one group with one fix however many cultivators follow it.
        /// </summary>
        internal static (string Obstacle, string Action, string Kind) DescribeOff(string cultivator, string policy) => policy == null
            ? ($"automatic feeding is off for {cultivator} (individual setting)",
                "turn automatic feeding on for them in the Cultivation tab, or feed it by hand", "Automatic feeding is off (individual setting)")
            : ($"automatic feeding is off for {cultivator} (policy \"{policy}\")",
                $"turn automatic feeding on in the policy \"{policy}\" (Cultivation tab, Manage policies) or for one cultivator, or feed it by hand",
                $"Automatic feeding is off in the policy \"{policy}\"");

        /// <summary>
        /// The player-facing obstacle and action for a persistent provisioning failure. Pure, so it is covered by the managed
        /// suite. <paramref name="cultivator"/> is null when no cultivator provisions the Gu.
        /// </summary>
        internal static (string Obstacle, string Action, string Kind) Describe(string reason, string cultivator, string housing, string diet)
        {
            if (cultivator == null || reason == NoCultivatorReason)
                return housing != null
                    ? ($"its {housing} has no {diet} to give it", $"stock its {housing} with {diet}, or feed it by hand", $"No {diet} in its {housing}")
                    : ("nothing feeds it automatically where it is", $"feed it {diet} by hand, or give it to its cultivator to keep", "Nothing feeds it automatically");
            if (reason != null && reason.StartsWith("no ", StringComparison.Ordinal) && !reason.StartsWith("no individual", StringComparison.Ordinal))
                return ($"no {diet} in {cultivator}'s inventory or reachable stockpiles",
                    $"store {diet} in a stockpile on the cultivator's map or in their inventory, or feed it by hand", $"No {diet} within reach");
            if (reason != null && reason.Contains("access policy"))
                return ("the Gu access policy does not allow provisioning", "change the access policy, or feed it by hand", "Access policy refuses provisioning");
            return (reason ?? "automatic feeding failed", "feed it by hand", "Automatic feeding failed");
        }

        /// <summary>"hungry, starving in 1 day", "starving, weakened in 5 hours", "withering, dies in 2 hours".</summary>
        internal static string StateText(GuNourishmentSnapshot snapshot) => snapshot.Level switch
        {
            GuNourishmentLevel.Hungry => $"hungry, starving in {snapshot.TicksUntilStarving.ToStringTicksToPeriod()}",
            GuNourishmentLevel.Starving => $"starving, weakened in {snapshot.TicksUntilImpaired.ToStringTicksToPeriod()}",
            GuNourishmentLevel.Withering => $"withering, dies in {snapshot.TicksUntilDeath.ToStringTicksToPeriod()}",
            _ => "fed"
        };

        private static string Where(GuIndividualRegistry registry, GuRecord record, Pawn holder)
        {
            if (holder != null && registry.ApertureHostOf(record) == holder) return $"{holder.LabelShort}'s aperture";
            if (holder != null) return $"carried by {holder.LabelShort}";
            return registry.FeedingHousingOf(record) is { } housing ? $"in a {housing}" : "on the ground";
        }
    }
}
