using System;
using System.Collections.Generic;
using ProjectGu.Underground;
using RimWorld;
using Verse;

namespace ProjectGu.Springs
{
    public sealed class GuSpringNourishment : IExposable
    {
        internal int Basic;
        internal int GuYue;
        internal int NextPulse = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref Basic, "basic");
            Scribe_Values.Look(ref GuYue, "guYue");
            Scribe_Values.Look(ref NextPulse, "nextPulse", -1);
        }
    }

    public sealed partial class CompGuSpiritSpring
    {
        private const int NourishmentPulse = 5000;
        private const int NourishmentPerBill = 12;
        private const int NourishmentCapacity = 24;
        private GuSpringNourishment legacyNourishment;
        private ref GuSpringNourishment Nourishment => ref (resource == null ? ref legacyNourishment : ref resource.Nourishment);
        internal int BasicNourishment => Nourishment?.Basic ?? 0;
        internal int GuYueNourishment => Nourishment?.GuYue ?? 0;

        internal bool NeedsNourishment(bool specialized) =>
            UniqueHabitat && ActiveReserve > 0 &&
            (!specialized || GuMoonlightStudy.Research?.IsFinished == true) &&
            (specialized ? GuYueNourishment : BasicNourishment) <= NourishmentCapacity - NourishmentPerBill;

        internal void ReceiveNourishment(bool specialized)
        {
            Nourishment ??= new();
            ref int reserve = ref (specialized ? ref Nourishment.GuYue : ref Nourishment.Basic);
            reserve = Math.Min(NourishmentCapacity, reserve + NourishmentPerBill);
            if (Nourishment.NextPulse < 0) Nourishment.NextPulse = Find.TickManager.TicksGame + NourishmentPulse;
        }

        private void TickNourishment(int now)
        {
            var state = Nourishment;
            if (state == null || state.NextPulse < 0 || now < state.NextPulse) return;
            // Missed time only dissipates nourishment. Productive work stays local and bounded.
            int elapsed = 1 + (now - state.NextPulse) / NourishmentPulse;
            state.Basic = Math.Max(0, state.Basic - elapsed);
            state.GuYue = Math.Max(0, state.GuYue - elapsed);
            if (ActiveReserve > 0 && (state.Basic > 0 || state.GuYue > 0))
                NourishVegetation(state);
            state.NextPulse = state.Basic > 0 || state.GuYue > 0 ? now + NourishmentPulse : -1;
        }

        private void NourishVegetation(GuSpringNourishment state)
        {
            Map map = parent.Map;
            var ecology = map.GetComponent<GuEcologyMapComponent>();
            ThingDef grass = DefDatabase<ThingDef>.GetNamedSilentFail("GU_SpiritGrass");
            ThingDef orchid = DefDatabase<ThingDef>.GetNamedSilentFail("GU_MoonOrchid");
            var sources = new List<Plant>();
            Plant basic = null, moon = null;
            TerrainDef TerrainAt(IntVec3 cell) => cell.InBounds(map) ? cell.GetTerrain(map) : null;
            var footprint = parent.OccupiedRect();
            var approach = UsesCavernComposition ? GuSpringCavernLayout.MakeDryApproach(ActiveApproach, footprint) : null;
            foreach (var cell in CellRect.CenteredOn(parent.Position, HabitatRadius).ClipInsideMap(map).Cells)
            {
                if (cell.GetPlant(map) is not Plant plant || plant.Blighted ||
                    plant.def.GetCompProperties<CompProperties_GuSpiritFlora>() is not { } flora ||
                    ecology.HabitatOwnerAt(cell, plant.def) != this || !GuFloraGrowth.SuitableGround(flora, cell, TerrainAt))
                    continue;
                if ((plant.def == grass || plant.def == orchid && state.GuYue > 0) && plant.Growth >= 0.65f)
                    sources.Add(plant);
                if (plant.Growth >= 1f && plant.HitPoints >= plant.MaxHitPoints) continue;
                if (plant.def == orchid && state.GuYue > 0)
                    moon = PreferTending(moon, plant);
                else
                    basic = PreferTending(basic, plant);
            }

            if (state.Basic > 0 && Tend(basic)) state.Basic--;
            if (state.GuYue > 0 && Tend(moon)) state.GuYue--;
            if (state.GuYue > 0 && Spread(orchid)) state.GuYue--;
            if (state.Basic > 0 && Spread(grass)) state.Basic--;

            bool Spread(ThingDef species)
            {
                if (species == null) return false;
                var flora = species.GetCompProperties<CompProperties_GuSpiritFlora>();
                int spacing = Math.Clamp(flora.minimumSpacing - 1, 0, 4);
                float spreadRadius = Math.Max(3f, spacing + 2.5f);
                foreach (var source in sources)
                {
                    if (source.def != species) continue;
                    foreach (var cell in GenRadial.RadialCellsAround(source.Position, spreadRadius, false))
                    {
                        if (!cell.InBounds(map) || !HabitatContains(cell) || cell.Fogged(map) ||
                            !GuFloraGrowth.SuitableGround(flora, cell, TerrainAt) ||
                            ecology.HabitatOwnerAt(cell, species) != this || !CanPlant(map, cell, species, footprint, approach) ||
                            HasPlantWithin(cell, species, spacing))
                            continue;
                        GenSpawn.Spawn(species, cell, map);
                        return true;
                    }
                }
                return false;
            }

            bool HasPlantWithin(IntVec3 cell, ThingDef species, int spacing)
            {
                foreach (var nearby in CellRect.CenteredOn(cell, spacing).ClipInsideMap(map).Cells)
                    if (nearby.GetPlant(map)?.def == species) return true;
                return false;
            }
        }

        private static Plant PreferTending(Plant current, Plant candidate)
        {
            if (current == null) return candidate;
            int currentDamage = current.MaxHitPoints - current.HitPoints;
            int candidateDamage = candidate.MaxHitPoints - candidate.HitPoints;
            return candidateDamage > currentDamage || candidateDamage == currentDamage && candidate.Growth < current.Growth
                ? candidate : current;
        }

        private bool Tend(Plant plant)
        {
            if (plant == null) return false;
            bool changed = false;
            if (plant.Growth < 1f && plant.GrowthRate > 0f)
            {
                plant.Growth = Math.Min(1f, plant.Growth + 0.08f);
                changed = true;
            }
            if (plant.HitPoints < plant.MaxHitPoints)
            {
                plant.HitPoints = Math.Min(plant.MaxHitPoints, plant.HitPoints + 6);
                changed = true;
            }
            if (changed) habitatDirty = true;
            return changed;
        }
    }
}
