using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectGu.Cultivation
{
    /// <summary>One cultivator a management change may apply to. A non-null refusal means the player cannot change them now.</summary>
    internal readonly record struct GuBulkTarget(string PawnId, string Name, GuPolicyCategory Category, string Refusal = null);

    /// <summary>The outcome of one management change over one or more cultivators, for the one-line summary and its tooltip.</summary>
    internal sealed class GuBulkResult
    {
        internal readonly List<string> Changed = new();
        internal readonly List<string> Unchanged = new();
        internal readonly List<(string Name, string Reason)> Skipped = new();
        internal string Action;

        internal int Total => Changed.Count + Unchanged.Count + Skipped.Count;

        /// <summary>"Changed 7. Skipped 2: 1 not under your direct control, 1 immortal (no mortal controls)."</summary>
        internal string Summary
        {
            get
            {
                var parts = new List<string> { $"{Action}: changed {Changed.Count}" };
                if (Unchanged.Count > 0) parts.Add($"already set {Unchanged.Count}");
                string text = string.Join(", ", parts) + ".";
                if (Skipped.Count > 0)
                    text += $" Skipped {Skipped.Count}: " + string.Join(", ", Skipped.GroupBy(s => s.Reason)
                        .Select(group => $"{group.Count()} {group.Key}")) + ".";
                return text;
            }
        }

        internal string Tooltip
        {
            get
            {
                var lines = new List<string> { Summary, "" };
                if (Changed.Count > 0) lines.Add("Changed: " + string.Join(", ", Changed));
                if (Unchanged.Count > 0) lines.Add("Already set: " + string.Join(", ", Unchanged));
                foreach (var group in Skipped.GroupBy(s => s.Reason))
                    lines.Add($"Skipped ({group.Key}): " + string.Join(", ", group.Select(s => s.Name)));
                return string.Join("\n", lines);
            }
        }
    }

    /// <summary>
    /// CM-1 S2: every Cultivation-tab change to cultivation settings, for one row or many. Each change is made through the
    /// policy store, so a shared policy is edited only by the policy editor, an assignment never creates an override, and a
    /// toggle labelled as an individual setting changes only the pawns it names. Cultivators the player cannot direct now are
    /// skipped with their reason. Nothing here can bypass eligibility, the treasury reserve or an external authority, which
    /// the rules service applies when an action is attempted.
    /// </summary>
    internal static class GuCultivationBulk
    {
        internal const string ImmortalSkip = "immortal (no mortal cultivation controls)";
        internal const string StonesDisallowedSkip = "stone use disallowed by their settings";

        /// <summary>Assigns a shared policy. Overrides are kept; one that now equals the policy stops being an override.</summary>
        internal static GuBulkResult AssignPolicy(GuCultivationPolicies store, IEnumerable<GuBulkTarget> targets, GuCultivationPolicy policy)
        {
            if (store == null || policy == null) throw new ArgumentNullException(policy == null ? nameof(policy) : nameof(store));
            var result = new GuBulkResult { Action = $"Assign policy \"{policy.Label}\"" };
            foreach (var target in targets)
            {
                if (Skip(result, target)) continue;
                if (target.Category != policy.Category)
                {
                    result.Skipped.Add((target.Name, target.Category == GuPolicyCategory.Immortal ? "immortal (mortal policy)" : "mortal (immortal policy)"));
                    continue;
                }
                if (store.PolicyFor(target.PawnId, policy.Category) == policy) result.Unchanged.Add(target.Name);
                else if (store.Assign(target.PawnId, policy.Category, policy.Id)) result.Changed.Add(target.Name);
                else result.Skipped.Add((target.Name, "the policy is unavailable"));
            }
            return result;
        }

        /// <summary>Sets one permission as each pawn's individual setting. Where it equals the pawn's policy, no override remains.</summary>
        internal static GuBulkResult SetPermission(GuCultivationPolicies store, IEnumerable<GuBulkTarget> targets, GuPolicyField field, bool value)
        {
            if (field is not (GuPolicyField.Cultivate or GuPolicyField.Breakthrough or GuPolicyField.RareAids or GuPolicyField.StoneAutomatic))
                throw new ArgumentOutOfRangeException(nameof(field));
            var result = new GuBulkResult { Action = $"{FieldLabel(field)} {(value ? "on" : "off")} (individual setting)" };
            foreach (var target in targets)
            {
                if (Skip(result, target) || SkipImmortal(result, target)) continue;
                var current = store.EffectiveMortal(target.PawnId);
                if (field == GuPolicyField.StoneAutomatic && !current.Stones.Allowed)
                {
                    result.Skipped.Add((target.Name, StonesDisallowedSkip));
                    continue;
                }
                var next = field switch
                {
                    GuPolicyField.Cultivate => current with { Cultivate = value },
                    GuPolicyField.Breakthrough => current with { Breakthrough = value },
                    GuPolicyField.RareAids => current with { RareAids = value },
                    _ => current with { Stones = current.Stones with { Automatic = value } }
                };
                Apply(store, result, target, current, next);
            }
            return result;
        }

        /// <summary>Sets automatic Gu feeding as each cultivator's individual setting, mortal or immortal (CM1-9).</summary>
        internal static GuBulkResult SetAutoFeed(GuCultivationPolicies store, IEnumerable<GuBulkTarget> targets, bool value)
        {
            var result = new GuBulkResult { Action = $"{FieldLabel(GuPolicyField.AutoFeed)} {(value ? "on" : "off")} (individual setting)" };
            foreach (var target in targets)
            {
                if (Skip(result, target)) continue;
                if (store.EffectiveAutoFeed(target.PawnId, target.Category) == value) result.Unchanged.Add(target.Name);
                else
                {
                    store.SetIndividualAutoFeed(target.PawnId, target.Category, value);
                    result.Changed.Add(target.Name);
                }
            }
            return result;
        }

        /// <summary>Sets the daily stone limit as an individual setting; -1 means no limit.</summary>
        internal static GuBulkResult SetDailyLimit(GuCultivationPolicies store, IEnumerable<GuBulkTarget> targets, int limit)
        {
            if (limit < -1) throw new ArgumentOutOfRangeException(nameof(limit));
            var result = new GuBulkResult { Action = $"Daily stone limit {(limit < 0 ? "none" : limit.ToString())} (individual setting)" };
            foreach (var target in targets)
            {
                if (Skip(result, target) || SkipImmortal(result, target)) continue;
                var current = store.EffectiveMortal(target.PawnId);
                Apply(store, result, target, current, current with { Stones = current.Stones with { DailyLimit = limit } });
            }
            return result;
        }

        /// <summary>Returns the given fields to each pawn's assigned policy.</summary>
        internal static GuBulkResult FollowPolicy(GuCultivationPolicies store, IEnumerable<GuBulkTarget> targets, GuPolicyField fields)
        {
            var result = new GuBulkResult { Action = fields == GuPolicyField.All ? "Reset to policy" : $"{FieldLabel(fields)}: follow policy" };
            foreach (var target in targets)
            {
                if (Skip(result, target)) continue;
                // Immortals follow their policy only in the fields an immortal policy has.
                if ((fields & GuImmortalCultivationSettings.Fields) == 0 && SkipImmortal(result, target)) continue;
                if (store.ClearOverrides(target.PawnId, fields, target.Category)) result.Changed.Add(target.Name);
                else result.Unchanged.Add(target.Name);
            }
            return result;
        }

        internal static string FieldLabel(GuPolicyField field) => field switch
        {
            GuPolicyField.Cultivate => "Cultivate",
            GuPolicyField.Breakthrough => "Attempt breakthroughs",
            GuPolicyField.RareAids => "Use rare aids",
            GuPolicyField.StoneAllowed => "Stone use",
            GuPolicyField.StoneAutomatic => "Absorb stones automatically",
            GuPolicyField.StoneDailyLimit => "Daily stone limit",
            GuPolicyField.StoneProtectFrom => "Protected essence quality",
            GuPolicyField.StoneSpendOrder => "Essence spend order",
            GuPolicyField.AutoFeed => "Automatic Gu feeding",
            _ => "Cultivation settings"
        };

        private static void Apply(GuCultivationPolicies store, GuBulkResult result, GuBulkTarget target,
            GuMortalCultivationSettings current, GuMortalCultivationSettings next)
        {
            if (next == current)
            {
                result.Unchanged.Add(target.Name);
                return;
            }
            store.SetIndividualMortal(target.PawnId, next);
            result.Changed.Add(target.Name);
        }

        private static bool Skip(GuBulkResult result, GuBulkTarget target)
        {
            if (target.Refusal == null) return false;
            result.Skipped.Add((target.Name, target.Refusal));
            return true;
        }

        private static bool SkipImmortal(GuBulkResult result, GuBulkTarget target)
        {
            if (target.Category != GuPolicyCategory.Immortal) return false;
            result.Skipped.Add((target.Name, ImmortalSkip));
            return true;
        }
    }
}
