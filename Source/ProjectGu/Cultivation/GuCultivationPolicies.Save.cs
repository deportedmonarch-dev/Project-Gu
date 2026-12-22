using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ProjectGu.Cultivation
{
    internal sealed partial class GuCultivationPolicies : IExposable
    {
        /// <summary>1: CM-1 S1 to S3. 2: automatic Gu feeding in both categories; version 1 data reads with feeding on, and the old
        /// per-cultivator feeding switch is handed over by <see cref="GuWorldComponent"/> after load.</summary>
        private const int CurrentVersion = 2;
        private List<GuCultivationPolicy> policiesToLoad;
        private List<GuPolicyAssignment> assignmentsToLoad;
        private Dictionary<string, GuPawnStoneSettings> legacyStones;

        /// <summary>
        /// True from loading a pre-CM-1 save until <see cref="CompleteMigration"/> runs in LoadedGame. While pending, the
        /// legacy per-aperture flags and stone rows remain the authority, so nothing reads defaults in their place.
        /// </summary>
        internal bool MigrationPending { get; private set; }

        /// <summary>A store for a save written before CM-1; legacy settings are collected during load and migrated afterwards.</summary>
        internal static GuCultivationPolicies PendingMigration() => new() { MigrationPending = true, legacyStones = new(StringComparer.Ordinal) };

        internal void MarkMigrationPending()
        {
            if (assignments.Count != 0 || policies.Count != 2) throw new InvalidOperationException("Only an unused policy store can await migration.");
            MigrationPending = true;
            legacyStones ??= new(StringComparer.Ordinal);
        }

        internal void NoteLegacyStone(string pawnId, GuPawnStoneSettings settings)
        {
            if (MigrationPending && !string.IsNullOrWhiteSpace(pawnId) && settings.IsValid) legacyStones[pawnId] = settings;
        }

        private GuPawnStoneSettings LegacyStonesFor(string pawnId) =>
            legacyStones != null && pawnId != null && legacyStones.TryGetValue(pawnId, out var settings) ? settings : GuPawnStoneSettings.Default;

        /// <summary>
        /// Converts the legacy per-aperture flags and stone rows into overrides of the mortal default policy, so each pawn's
        /// effective settings are exactly what they were. Pawns equal to the defaults get no row. Returns the rows created.
        /// </summary>
        internal int CompleteMigration(IEnumerable<GuLegacyCultivationFlags> apertures)
        {
            if (!MigrationPending) return 0;
            var legacy = new Dictionary<string, GuMortalCultivationSettings>(StringComparer.Ordinal);
            foreach (var entry in legacyStones) legacy[entry.Key] = GuMortalCultivationSettings.Default with { Stones = entry.Value };
            foreach (var flags in apertures ?? Enumerable.Empty<GuLegacyCultivationFlags>())
            {
                if (string.IsNullOrWhiteSpace(flags.PawnId)) continue;
                var current = legacy.TryGetValue(flags.PawnId, out var known) ? known : GuMortalCultivationSettings.Default;
                legacy[flags.PawnId] = current with { Cultivate = flags.Cultivate, Breakthrough = flags.Breakthrough, RareAids = flags.RareAids };
            }
            MigrationPending = false;
            legacyStones = null;
            foreach (var entry in legacy.OrderBy(entry => entry.Key, StringComparer.Ordinal))
                SetIndividualMortal(entry.Key, entry.Value);
            return assignments.Count;
        }

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving && MigrationPending)
                throw new InvalidOperationException("Cultivation policies cannot be saved before the legacy settings are migrated.");
            int version = CurrentVersion;
            Scribe_Values.Look(ref version, "guCultivationPolicySchema", forceSave: true);
            Scribe_Values.Look(ref nextPolicyNumber, "guCultivationPolicyNext", 1);
            Scribe_Values.Look(ref mortalDefaultId, "guCultivationMortalDefault", MortalDefaultId);
            Scribe_Values.Look(ref immortalDefaultId, "guCultivationImmortalDefault", ImmortalDefaultId);
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                var list = policies.ToList();
                var rows = assignments.Values.Where(row => !row.IsDefault).OrderBy(row => row.PawnId, StringComparer.Ordinal).ToList();
                Scribe_Collections.Look(ref list, "guCultivationPolicyList", LookMode.Deep);
                if (rows.Count != 0) Scribe_Collections.Look(ref rows, "guCultivationPolicyAssignments", LookMode.Deep);
                return;
            }

            if (Scribe.mode == LoadSaveMode.LoadingVars && (version is < 1 or > CurrentVersion || nextPolicyNumber < 1))
                throw new InvalidOperationException("Invalid cultivation policy schema.");
            Scribe_Collections.Look(ref policiesToLoad, "guCultivationPolicyList", LookMode.Deep);
            Scribe_Collections.Look(ref assignmentsToLoad, "guCultivationPolicyAssignments", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars) AdoptPolicies();
            if (Scribe.mode != LoadSaveMode.ResolvingCrossRefs) return;
            var pawnIds = Scribe.loader.crossRefs.crossReferencingExposables.OfType<Pawn>()
                .Select(pawn => pawn.GetUniqueLoadID()).ToHashSet(StringComparer.Ordinal);
            int unresolved = 0;
            assignments.Clear();
            foreach (var row in assignmentsToLoad ?? Enumerable.Empty<GuPolicyAssignment>())
            {
                if (row == null || string.IsNullOrWhiteSpace(row.PawnId) || !Enum.IsDefined(row.Source)
                    || (row.OverrideMask & ~GuPolicyField.All) != 0 || !row.Overrides.IsValid
                    || (row.ImmortalOverrideMask & ~GuImmortalCultivationSettings.Fields) != 0)
                    throw new InvalidOperationException("Invalid cultivation policy assignment.");
                if (!pawnIds.Contains(row.PawnId))
                {
                    unresolved++;
                    continue;
                }
                if (Find(row.MortalPolicyId) is not { Category: GuPolicyCategory.Mortal }) row.MortalPolicyId = null;
                if (Find(row.ImmortalPolicyId) is not { Category: GuPolicyCategory.Immortal }) row.ImmortalPolicyId = null;
                if (!assignments.TryAdd(row.PawnId, row)) throw new InvalidOperationException("Duplicate cultivation policy assignment.");
                Compact(row);
            }
            if (unresolved > 0) Log.Message($"[Project Gu] Dropped {unresolved} cultivation policy assignment(s) for unresolved pawns.");
            assignmentsToLoad = null;
        }

        private void AdoptPolicies()
        {
            var loaded = policiesToLoad ?? new List<GuCultivationPolicy>();
            if (loaded.Any(policy => policy == null || string.IsNullOrWhiteSpace(policy.Id) || !Enum.IsDefined(policy.Category)
                    || !policy.Mortal.IsValid)
                || loaded.Select(policy => policy.Id).Distinct(StringComparer.Ordinal).Count() != loaded.Count)
                throw new InvalidOperationException("Invalid cultivation policy list.");
            policies.Clear();
            policies.AddRange(loaded);
            if (Find(mortalDefaultId) is not { Category: GuPolicyCategory.Mortal }) mortalDefaultId = null;
            if (Find(immortalDefaultId) is not { Category: GuPolicyCategory.Immortal }) immortalDefaultId = null;
            EnsureDefaults();
            policiesToLoad = null;
        }

        internal static void LookMortal(ref GuMortalCultivationSettings settings, string prefix)
        {
            bool cultivate = settings.Cultivate, breakthrough = settings.Breakthrough, rareAids = settings.RareAids, autoFeed = settings.AutoFeed;
            var stones = settings.Stones;
            bool allowed = stones.Allowed, automatic = stones.Automatic;
            int limit = stones.DailyLimit, protect = stones.ProtectFromSlot;
            var order = stones.SpendOrder;
            var defaults = GuMortalCultivationSettings.Default;
            Scribe_Values.Look(ref cultivate, prefix + "Cultivate", defaults.Cultivate);
            Scribe_Values.Look(ref breakthrough, prefix + "Breakthrough", defaults.Breakthrough);
            Scribe_Values.Look(ref rareAids, prefix + "RareAids", defaults.RareAids);
            Scribe_Values.Look(ref allowed, prefix + "StoneAllowed", defaults.Stones.Allowed);
            Scribe_Values.Look(ref automatic, prefix + "StoneAutomatic", defaults.Stones.Automatic);
            Scribe_Values.Look(ref limit, prefix + "StoneDailyLimit", defaults.Stones.DailyLimit);
            Scribe_Values.Look(ref protect, prefix + "StoneProtect", defaults.Stones.ProtectFromSlot);
            Scribe_Values.Look(ref order, prefix + "StoneSpendOrder", defaults.Stones.SpendOrder);
            Scribe_Values.Look(ref autoFeed, prefix + "AutoFeed", defaults.AutoFeed);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
                settings = new(cultivate, breakthrough, rareAids, new GuPawnStoneSettings(allowed, automatic, limit, protect, order), autoFeed);
        }

        internal static void LookImmortal(ref GuImmortalCultivationSettings settings, string prefix)
        {
            bool autoFeed = settings.AutoFeed;
            Scribe_Values.Look(ref autoFeed, prefix + "ImmortalAutoFeed", GuImmortalCultivationSettings.Default.AutoFeed);
            if (Scribe.mode == LoadSaveMode.LoadingVars) settings = new(autoFeed);
        }
    }

    /// <summary>The three pre-CM-1 per-aperture flags of one pawn, read once for migration.</summary>
    internal readonly record struct GuLegacyCultivationFlags(string PawnId, bool Cultivate, bool Breakthrough, bool RareAids);

    internal sealed partial class GuCultivationPolicy : IExposable
    {
        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "guPolicyId");
            Scribe_Values.Look(ref Label, "guPolicyLabel");
            Scribe_Values.Look(ref Category, "guPolicyCategory");
            GuCultivationPolicies.LookMortal(ref Mortal, "guPolicy");
            GuCultivationPolicies.LookImmortal(ref Immortal, "guPolicy");
        }
    }

    internal sealed partial class GuPolicyAssignment : IExposable
    {
        public void ExposeData()
        {
            int mask = (int)OverrideMask, immortalMask = (int)ImmortalOverrideMask;
            Scribe_Values.Look(ref PawnId, "guPolicyPawn");
            Scribe_Values.Look(ref MortalPolicyId, "guPolicyMortal");
            Scribe_Values.Look(ref ImmortalPolicyId, "guPolicyImmortal");
            Scribe_Values.Look(ref mask, "guPolicyOverrideMask");
            GuCultivationPolicies.LookMortal(ref Overrides, "guOverride");
            Scribe_Values.Look(ref immortalMask, "guPolicyImmortalOverrideMask");
            GuCultivationPolicies.LookImmortal(ref ImmortalOverrides, "guOverride");
            Scribe_Values.Look(ref Source, "guPolicySource");
            Scribe_Values.Look(ref SourceAuthority, "guPolicySourceAuthority");
            if (Scribe.mode != LoadSaveMode.LoadingVars) return;
            OverrideMask = (GuPolicyField)mask;
            ImmortalOverrideMask = (GuPolicyField)immortalMask;
        }
    }
}
