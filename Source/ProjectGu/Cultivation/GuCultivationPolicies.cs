using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectGu.Cultivation
{
    /// <summary>CM1-2: mortal and immortal cultivators use separate policy categories in one store.</summary>
    internal enum GuPolicyCategory { Mortal = 1, Immortal = 2 }

    /// <summary>Who set an assignment. Delegated is reserved for future explicitly delegated institutional authority (CM1-1).</summary>
    internal enum GuAssignmentSource { Player = 0, Delegated = 1 }

    /// <summary>The individual fields of a mortal policy that a pawn can override.</summary>
    [Flags]
    internal enum GuPolicyField
    {
        None = 0,
        Cultivate = 1,
        Breakthrough = 2,
        RareAids = 4,
        StoneAllowed = 8,
        StoneAutomatic = 16,
        StoneDailyLimit = 32,
        StoneProtectFrom = 64,
        StoneSpendOrder = 128,
        All = 255
    }

    /// <summary>
    /// Every mortal cultivation control a policy carries. These are exactly the per-pawn settings that existed before CM-1
    /// (MC4/MC6); immortals currently have no cultivation controls, so the immortal category carries no settings yet.
    /// </summary>
    internal readonly record struct GuMortalCultivationSettings(bool Cultivate, bool Breakthrough, bool RareAids, GuPawnStoneSettings Stones)
    {
        /// <summary>The pre-CM-1 defaults: autonomous cultivation on, breakthroughs and rare aids off, default stone use.</summary>
        internal static GuMortalCultivationSettings Default => new(true, false, false, GuPawnStoneSettings.Default);

        internal bool IsValid => Stones.IsValid;

        internal static GuPolicyField Differences(GuMortalCultivationSettings a, GuMortalCultivationSettings b)
        {
            var mask = GuPolicyField.None;
            if (a.Cultivate != b.Cultivate) mask |= GuPolicyField.Cultivate;
            if (a.Breakthrough != b.Breakthrough) mask |= GuPolicyField.Breakthrough;
            if (a.RareAids != b.RareAids) mask |= GuPolicyField.RareAids;
            if (a.Stones.Allowed != b.Stones.Allowed) mask |= GuPolicyField.StoneAllowed;
            if (a.Stones.Automatic != b.Stones.Automatic) mask |= GuPolicyField.StoneAutomatic;
            if (a.Stones.DailyLimit != b.Stones.DailyLimit) mask |= GuPolicyField.StoneDailyLimit;
            if (a.Stones.ProtectFromSlot != b.Stones.ProtectFromSlot) mask |= GuPolicyField.StoneProtectFrom;
            if (a.Stones.SpendOrder != b.Stones.SpendOrder) mask |= GuPolicyField.StoneSpendOrder;
            return mask;
        }

        /// <summary>The policy's values with the masked fields taken from <paramref name="individual"/>.</summary>
        internal static GuMortalCultivationSettings Combine(GuMortalCultivationSettings policy, GuMortalCultivationSettings individual,
            GuPolicyField mask)
        {
            if (mask == GuPolicyField.None) return policy;
            T Pick<T>(GuPolicyField field, T fromPolicy, T fromIndividual) => (mask & field) != 0 ? fromIndividual : fromPolicy;
            var p = policy.Stones;
            var i = individual.Stones;
            return new(
                Pick(GuPolicyField.Cultivate, policy.Cultivate, individual.Cultivate),
                Pick(GuPolicyField.Breakthrough, policy.Breakthrough, individual.Breakthrough),
                Pick(GuPolicyField.RareAids, policy.RareAids, individual.RareAids),
                new GuPawnStoneSettings(
                    Pick(GuPolicyField.StoneAllowed, p.Allowed, i.Allowed),
                    Pick(GuPolicyField.StoneAutomatic, p.Automatic, i.Automatic),
                    Pick(GuPolicyField.StoneDailyLimit, p.DailyLimit, i.DailyLimit),
                    Pick(GuPolicyField.StoneProtectFrom, p.ProtectFromSlot, i.ProtectFromSlot),
                    Pick(GuPolicyField.StoneSpendOrder, p.SpendOrder, i.SpendOrder)));
        }
    }

    /// <summary>A shared, named cultivation policy. Editing it changes every cultivator assigned to it, except their overrides.</summary>
    internal sealed partial class GuCultivationPolicy
    {
        internal string Id;
        internal string Label;
        internal GuPolicyCategory Category;
        internal GuMortalCultivationSettings Mortal = GuMortalCultivationSettings.Default;
    }

    /// <summary>One pawn's assignment and individual overrides. Only rows that differ from the defaults exist.</summary>
    internal sealed partial class GuPolicyAssignment
    {
        internal string PawnId;
        /// <summary>Null follows the mortal category default.</summary>
        internal string MortalPolicyId;
        /// <summary>Null follows the immortal category default.</summary>
        internal string ImmortalPolicyId;
        internal GuPolicyField OverrideMask;
        /// <summary>Only the fields in <see cref="OverrideMask"/> are meaningful.</summary>
        internal GuMortalCultivationSettings Overrides = GuMortalCultivationSettings.Default;
        internal GuAssignmentSource Source;
        internal string SourceAuthority;

        internal bool IsDefault => MortalPolicyId == null && ImmortalPolicyId == null && OverrideMask == GuPolicyField.None
            && Source == GuAssignmentSource.Player && SourceAuthority == null;
    }

    /// <summary>
    /// CM-1 colony cultivation policies: the single authority for every cultivator's cultivation settings. A pawn's effective
    /// settings are its assigned policy (or the category default) with its individual overrides applied.
    /// </summary>
    internal sealed partial class GuCultivationPolicies
    {
        internal const string MortalDefaultId = "mortal-default";
        internal const string ImmortalDefaultId = "immortal-default";

        private readonly List<GuCultivationPolicy> policies = new();
        private readonly Dictionary<string, GuPolicyAssignment> assignments = new(StringComparer.Ordinal);
        private string mortalDefaultId = MortalDefaultId;
        private string immortalDefaultId = ImmortalDefaultId;
        private int nextPolicyNumber = 1;

        public GuCultivationPolicies() => EnsureDefaults();

        internal IReadOnlyList<GuCultivationPolicy> Policies => policies;
        internal int AssignmentRowCount => assignments.Count;

        internal IEnumerable<GuCultivationPolicy> PoliciesIn(GuPolicyCategory category) => policies.Where(p => p.Category == category);

        internal GuCultivationPolicy Find(string id) => id == null ? null : policies.FirstOrDefault(p => p.Id == id);

        internal GuCultivationPolicy DefaultFor(GuPolicyCategory category) =>
            Find(category == GuPolicyCategory.Mortal ? mortalDefaultId : immortalDefaultId);

        internal bool SetDefault(GuPolicyCategory category, string policyId)
        {
            if (Find(policyId) is not { } policy || policy.Category != category) return false;
            if (category == GuPolicyCategory.Mortal) mortalDefaultId = policyId;
            else immortalDefaultId = policyId;
            return true;
        }

        /// <summary>The policy assigned to this pawn in the category, or the category default.</summary>
        internal GuCultivationPolicy PolicyFor(string pawnId, GuPolicyCategory category)
        {
            assignments.TryGetValue(pawnId ?? "", out var row);
            string id = category == GuPolicyCategory.Mortal ? row?.MortalPolicyId : row?.ImmortalPolicyId;
            return Find(id) ?? DefaultFor(category);
        }

        internal GuPolicyField OverridesFor(string pawnId) =>
            assignments.TryGetValue(pawnId ?? "", out var row) ? row.OverrideMask : GuPolicyField.None;

        internal GuAssignmentSource SourceFor(string pawnId) =>
            assignments.TryGetValue(pawnId ?? "", out var row) ? row.Source : GuAssignmentSource.Player;

        internal GuMortalCultivationSettings EffectiveMortal(string pawnId)
        {
            if (MigrationPending)
                return GuMortalCultivationSettings.Default with { Stones = LegacyStonesFor(pawnId) };
            var policy = PolicyFor(pawnId, GuPolicyCategory.Mortal).Mortal;
            return assignments.TryGetValue(pawnId ?? "", out var row)
                ? GuMortalCultivationSettings.Combine(policy, row.Overrides, row.OverrideMask)
                : policy;
        }

        /// <summary>
        /// Changes one individual's effective mortal settings. Fields equal to the assigned policy stop being overrides; fields
        /// that differ become overrides. The shared policy is never modified.
        /// </summary>
        internal void SetIndividualMortal(string pawnId, GuMortalCultivationSettings settings)
        {
            if (string.IsNullOrWhiteSpace(pawnId) || !settings.IsValid) throw new ArgumentException("Invalid cultivation settings.");
            var policy = PolicyFor(pawnId, GuPolicyCategory.Mortal).Mortal;
            var row = RowForWrite(pawnId);
            row.OverrideMask = GuMortalCultivationSettings.Differences(policy, settings);
            row.Overrides = row.OverrideMask == GuPolicyField.None ? GuMortalCultivationSettings.Default : settings;
            Compact(row);
        }

        /// <summary>Assigns a policy without touching the pawn's overrides. A null policy follows the category default.</summary>
        internal bool Assign(string pawnId, GuPolicyCategory category, string policyId,
            GuAssignmentSource source = GuAssignmentSource.Player, string authority = null)
        {
            if (string.IsNullOrWhiteSpace(pawnId)) return false;
            if (policyId != null && (Find(policyId) is not { } policy || policy.Category != category)) return false;
            var row = RowForWrite(pawnId);
            if (category == GuPolicyCategory.Mortal)
            {
                row.MortalPolicyId = policyId;
                // An override equal to the newly assigned policy is no longer an exception.
                row.OverrideMask &= GuMortalCultivationSettings.Differences(PolicyFor(pawnId, category).Mortal, row.Overrides);
                if (row.OverrideMask == GuPolicyField.None) row.Overrides = GuMortalCultivationSettings.Default;
            }
            else row.ImmortalPolicyId = policyId;
            row.Source = source;
            row.SourceAuthority = source == GuAssignmentSource.Player ? null : authority;
            Compact(row);
            return true;
        }

        internal void ResetOverrides(string pawnId)
        {
            if (!assignments.TryGetValue(pawnId ?? "", out var row)) return;
            row.OverrideMask = GuPolicyField.None;
            row.Overrides = GuMortalCultivationSettings.Default;
            Compact(row);
        }

        /// <summary>Returns only the given fields to the assigned policy; other overrides stay (CM-1 S2 bulk "follow policy").</summary>
        internal bool ClearOverrides(string pawnId, GuPolicyField fields)
        {
            if (!assignments.TryGetValue(pawnId ?? "", out var row) || (row.OverrideMask & fields) == 0) return false;
            row.OverrideMask &= ~fields;
            if (row.OverrideMask == GuPolicyField.None) row.Overrides = GuMortalCultivationSettings.Default;
            Compact(row);
            return true;
        }

        internal GuCultivationPolicy Create(GuPolicyCategory category, string label, GuCultivationPolicy copyFrom = null)
        {
            if (!Enum.IsDefined(category) || string.IsNullOrWhiteSpace(label)) throw new ArgumentException("Invalid cultivation policy.");
            if (copyFrom != null && copyFrom.Category != category) throw new ArgumentException("A policy can only copy its own category.");
            string id;
            do id = "policy-" + nextPolicyNumber++; while (Find(id) != null);
            var policy = new GuCultivationPolicy
            {
                Id = id, Label = label.Trim(), Category = category,
                Mortal = copyFrom?.Mortal ?? GuMortalCultivationSettings.Default
            };
            policies.Add(policy);
            return policy;
        }

        internal bool Rename(string policyId, string label)
        {
            if (Find(policyId) is not { } policy || string.IsNullOrWhiteSpace(label)) return false;
            policy.Label = label.Trim();
            return true;
        }

        /// <summary>Edits a shared mortal policy; every assigned pawn follows it except in the fields it overrides.</summary>
        internal bool EditMortal(string policyId, GuMortalCultivationSettings settings)
        {
            if (Find(policyId) is not { Category: GuPolicyCategory.Mortal } policy || !settings.IsValid) return false;
            policy.Mortal = settings;
            // An override equal to the new policy value is no longer an exception.
            foreach (var row in assignments.Values.Where(row => PolicyFor(row.PawnId, GuPolicyCategory.Mortal) == policy).ToList())
            {
                row.OverrideMask &= GuMortalCultivationSettings.Differences(settings, row.Overrides);
                if (row.OverrideMask == GuPolicyField.None) row.Overrides = GuMortalCultivationSettings.Default;
                Compact(row);
            }
            return true;
        }

        /// <summary>Deletes a policy that is not a category default. Its pawns return to the category default, keeping overrides.</summary>
        internal bool Delete(string policyId)
        {
            if (Find(policyId) is not { } policy || policy == DefaultFor(policy.Category)) return false;
            foreach (var row in assignments.Values.ToList())
            {
                if (row.MortalPolicyId == policyId) row.MortalPolicyId = null;
                if (row.ImmortalPolicyId == policyId) row.ImmortalPolicyId = null;
                Compact(row);
            }
            policies.Remove(policy);
            return true;
        }

        internal int CountAssigned(GuCultivationPolicy policy, IEnumerable<string> pawnIds) =>
            policy == null ? 0 : pawnIds.Count(id => PolicyFor(id, policy.Category) == policy);

        private GuPolicyAssignment RowForWrite(string pawnId)
        {
            if (!assignments.TryGetValue(pawnId, out var row))
            {
                row = new GuPolicyAssignment { PawnId = pawnId };
                assignments.Add(pawnId, row);
            }
            return row;
        }

        private void Compact(GuPolicyAssignment row)
        {
            if (row.IsDefault) assignments.Remove(row.PawnId);
        }

        private void EnsureDefaults()
        {
            if (Find(MortalDefaultId) == null && DefaultFor(GuPolicyCategory.Mortal) == null)
                policies.Insert(0, new GuCultivationPolicy { Id = MortalDefaultId, Label = "Mortal default", Category = GuPolicyCategory.Mortal });
            if (Find(ImmortalDefaultId) == null && DefaultFor(GuPolicyCategory.Immortal) == null)
                policies.Add(new GuCultivationPolicy { Id = ImmortalDefaultId, Label = "Immortal default", Category = GuPolicyCategory.Immortal });
            if (DefaultFor(GuPolicyCategory.Mortal) == null) mortalDefaultId = MortalDefaultId;
            if (DefaultFor(GuPolicyCategory.Immortal) == null) immortalDefaultId = ImmortalDefaultId;
        }
    }
}
