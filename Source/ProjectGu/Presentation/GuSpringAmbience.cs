using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ProjectGu.Springs;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Presentation
{
    /// <summary>
    /// One kind of ambient spirit drawn around a spring, scaled from that spring's authoritative cohort. Declared on the
    /// spring's <see cref="CompProperties_GuSpiritSpring"/>. Purely cosmetic: no Thing, pawn, record or selection exists.
    /// </summary>
    public sealed class GuAmbientSpirits
    {
        public Domain.GuSpeciesDef species;
        public string texPath = "ProjectGU/Effects/HopeSpirit";
        public Color color = new Color(0.78f, 0.92f, 1f, 0.85f);
        public int maxSpirits = 14;
        public FloatRange size = new FloatRange(0.5f, 0.8f);
    }

    /// <summary>
    /// Draws luminous spirits from the current adult count. Habitat sampling is shared by a spring's profiles and only runs
    /// periodically while the habitat is on screen. Each sprite drifts inside its selected cell.
    /// </summary>
    internal static class GuSpringAmbience
    {
        private static readonly Dictionary<string, Material> materials = new();
        private static readonly HashSet<string> missing = new();
        private static readonly ConditionalWeakTable<CompGuSpiritSpring, Habitat> habitats = new();
        private const int MaxSpirits = 14;
        private const float HabitatRefreshSeconds = 5f;
        private static readonly int BankSearchCells = GenRadial.NumCellsInRadius(2f);

        private enum Ground { Dry, Bank, Water }
        private sealed class Habitat
        {
            internal IntVec3[] Cells = Array.Empty<IntVec3>();
            internal float RefreshAt = float.NegativeInfinity;
        }

        internal static int LastFrameSpirits { get; private set; }

        /// <summary>Number of habitat slots the current mature cohort can occupy.</summary>
        internal static int SpiritCount(CompGuSpiritSpring spring, GuAmbientSpirits profile)
        {
            if (spring == null || profile?.species == null) return 0;
            return Math.Min(Math.Clamp(profile.maxSpirits, 0, MaxSpirits), spring.MatureCountFor(profile.species.defName));
        }

        internal static void ForgetHabitat(CompGuSpiritSpring spring) => habitats.Remove(spring);

        internal static IReadOnlyList<IntVec3> HabitatCells(CompGuSpiritSpring spring, float time)
        {
            var habitat = habitats.GetOrCreateValue(spring);
            if (time >= habitat.RefreshAt)
            {
                habitat.Cells = SampleHabitat(spring);
                habitat.RefreshAt = time + HabitatRefreshSeconds;
            }
            return habitat.Cells;
        }

        internal static bool CanShowAt(IntVec3 cell, Map map) =>
            cell.InBounds(map) && !cell.Fogged(map) && cell.Standable(map);

        private static IntVec3[] SampleHabitat(CompGuSpiritSpring spring)
        {
            var anchor = spring.parent;
            var map = anchor.Map;
            var footprint = anchor.OccupiedRect();
            var candidates = new List<(IntVec3 Cell, Ground Ground, float Spacing, float Jitter)>();
            int seed = GenText.StableStringHash(spring.HabitatId ?? "");
            foreach (IntVec3 cell in CellRect.CenteredOn(anchor.Position, spring.AmbientHabitatRadius).Cells)
            {
                if (footprint.Contains(cell) || !CanShowAt(cell, map)) continue;
                Ground ground = cell.GetTerrain(map).IsWater ? Ground.Water : Ground.Dry;
                if (ground == Ground.Dry)
                    for (int i = 1; i < BankSearchCells; i++)
                    {
                        IntVec3 near = cell + GenRadial.RadialPattern[i];
                        if (!near.InBounds(map) || !near.GetTerrain(map).IsWater || !near.Standable(map)) continue;
                        ground = Ground.Bank;
                        break;
                    }
                candidates.Add((cell, ground, 0f, Hash01(seed, cell.GetHashCode(), 1)));
            }

            var cells = new IntVec3[Math.Min(MaxSpirits, candidates.Count)];
            for (int slot = 0; slot < cells.Length; slot++)
            {
                Ground preferred = slot % 2 == 0 ? Ground.Water : Ground.Bank;
                int best = -1, bestPriority = -1;
                float bestScore = float.NegativeInfinity;
                for (int i = 0; i < candidates.Count; i++)
                {
                    var candidate = candidates[i];
                    int priority = candidate.Ground == preferred ? 2 : candidate.Ground == Ground.Dry ? 0 : 1;
                    float score = candidate.Spacing + candidate.Jitter;
                    if (priority < bestPriority || priority == bestPriority && score <= bestScore) continue;
                    best = i;
                    bestPriority = priority;
                    bestScore = score;
                }
                IntVec3 selected = cells[slot] = candidates[best].Cell;
                candidates.RemoveAt(best);
                for (int i = 0; i < candidates.Count; i++)
                {
                    var candidate = candidates[i];
                    float distance = selected.DistanceToSquared(candidate.Cell);
                    candidate.Spacing = slot == 0 ? distance : Math.Min(candidate.Spacing, distance);
                    candidates[i] = candidate;
                }
            }
            return cells;
        }

        internal static void BeginFrame() => LastFrameSpirits = 0;

        internal static void Draw(CompGuSpiritSpring spring)
        {
            if (ProjectGuMod.Settings?.ambientSpirits == false || spring?.parent is not { Spawned: true } anchor) return;
            var profiles = spring.AmbientProfiles;
            if (profiles == null || profiles.Count == 0) return;
            var map = anchor.Map;
            if (map != Find.CurrentMap) return;
            var view = Find.CameraDriver.CurrentViewRect;
            if (!view.ExpandedBy(spring.AmbientHabitatRadius + 1).Contains(anchor.Position)) return;
            float time = Time.realtimeSinceStartup;
            foreach (var profile in profiles)
            {
                int count = SpiritCount(spring, profile);
                if (count == 0) continue;
                var material = MaterialFor(profile);
                if (material == null) continue;
                var cells = HabitatCells(spring, time);
                int seed = GenText.StableStringHash(spring.HabitatId ?? "") ^ profile.species.shortHash;
                int assigned = 0;
                for (int i = 0; i < cells.Count && assigned < count; i++)
                {
                    IntVec3 cell = cells[i];
                    if (!CanShowAt(cell, map)) continue;
                    assigned++;
                    if (!view.Contains(cell)) continue;
                    float u1 = Hash01(seed, i, 1), u2 = Hash01(seed, i, 2), u3 = Hash01(seed, i, 3), u4 = Hash01(seed, i, 4);
                    var pos = new Vector3(cell.x + 0.5f + 0.16f * Mathf.Sin(time * (0.35f + u3 * 0.2f) + u1 * 13f),
                        AltitudeLayer.MoteOverhead.AltitudeFor() + i * 0.0005f,
                        cell.z + 0.5f + 0.16f * Mathf.Sin(time * (0.45f + u4 * 0.2f) + u2 * 17f));
                    float pulse = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(time * (1.3f + u2) + u1 * 20f));
                    float alpha = Mathf.Clamp01(profile.color.a * pulse);
                    if (alpha < 0.02f) continue;
                    float size = Mathf.Lerp(profile.size.min, profile.size.max, u4) * (0.9f + 0.1f * pulse);
                    var mat = alpha >= 0.99f ? material : FadedMaterialPool.FadedVersionOf(material, alpha);
                    Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size, 1f, size)), mat, 0);
                    LastFrameSpirits++;
                }
                if (assigned < Math.Min(count, cells.Count)) ForgetHabitat(spring);
            }
        }

        private static Material MaterialFor(GuAmbientSpirits profile)
        {
            if (profile.texPath.NullOrEmpty() || missing.Contains(profile.texPath)) return null;
            string key = profile.texPath + "|" + profile.color;
            if (materials.TryGetValue(key, out var material)) return material;
            if (ContentFinder<Texture2D>.Get(profile.texPath, false) == null)
            {
                missing.Add(profile.texPath);
                Log.Warning($"[Project GU] Ambient spirit texture {profile.texPath} is missing; spring spirits will not be drawn.");
                return null;
            }
            var color = profile.color;
            color.a = 1f;
            material = MaterialPool.MatFrom(profile.texPath, ShaderDatabase.MoteGlow, color);
            materials[key] = material;
            return material;
        }

        private static float Hash01(int seed, int index, int salt)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u ^ (uint)(index + 1) * 2246822519u ^ (uint)salt * 3266489917u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                h *= 3266489917u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
