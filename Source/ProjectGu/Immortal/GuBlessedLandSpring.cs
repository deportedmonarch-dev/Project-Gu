using System;
using System.Linq;
using ProjectGu.Springs;
using Verse;

namespace ProjectGu.Immortal
{
    /// <summary>The land ledger owns the spring's reserve and undelivered stones in every representation.</summary>
    internal sealed class GuBlessedLandSpring : IExposable
    {
        private GuSpringResource resource;
        private int outputCapacity;
        private int storedStones;
        private long lostStones;
        private bool harvesting;

        public GuBlessedLandSpring() { }

        internal GuBlessedLandSpring(GuImmortalEnvironmentId land, int reserve, int capacity)
        {
            if (reserve < 0) throw new ArgumentOutOfRangeException(nameof(reserve));
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            resource = new GuSpringResource { Id = land.Value, Reserve = reserve };
            outputCapacity = capacity;
        }

        internal int Reserve => resource.Reserve;
        internal int StoredStones => storedStones;
        internal int LifetimeProduced => resource.LifetimeProduced;
        internal long LostStones => lostStones;
        internal Thing Anchor => resource.Anchor;

        internal void Attach(Map map)
        {
            if (Anchor is { Spawned: true })
                throw new InvalidOperationException("The blessed land spring already has a live anchor.");

            var def = DefDatabase<ThingDef>.GetNamed("GU_BlessedLandSpring");
            var near = map.Center + new IntVec3(10, 0, 0);
            var cell = GenRadial.RadialCellsAround(near, 6, true).FirstOrDefault(candidate =>
                GenAdj.OccupiedRect(candidate, Rot4.North, def.size).Cells.All(
                    entry => entry.InBounds(map) && entry.Standable(map) && entry.GetThingList(map).Count == 0), IntVec3.Invalid);
            if (!cell.IsValid) throw new InvalidOperationException("There is no clear footprint for the blessed land spring.");

            var anchor = ThingMaker.MakeThing(def);
            anchor.TryGetComp<CompGuBlessedLandSpring>().Bind(resource.Id);
            if (GenSpawn.Spawn(anchor, cell, map, Rot4.North) != anchor || !anchor.Spawned)
                throw new InvalidOperationException("The blessed land spring failed to spawn.");
            resource.Cell = cell;
            resource.Anchor = anchor;
        }

        // Provisional conversion follows the native spring reserve: one reserve unit per primeval stone.
        internal bool TryRecordOutput(int produced)
        {
            if (produced <= 0 || produced > resource.Reserve || resource.LifetimeProduced > int.MaxValue - produced
                || harvesting) return false;
            int accrued = Math.Min(produced, outputCapacity - storedStones);
            int overflow = produced - accrued;
            resource.Reserve -= produced;
            resource.LifetimeProduced += produced;
            storedStones += accrued;
            lostStones += overflow;
            return true;
        }

        internal bool TryHarvest(Thing anchor, Pawn pawn)
        {
            if (harvesting || storedStones <= 0 || anchor != Anchor || !anchor.Spawned
                || pawn.Map != anchor.Map || !anchor.OccupiedRect().ExpandedBy(1).Contains(pawn.Position)) return false;

            var map = anchor.Map;
            var def = DefDatabase<ThingDef>.GetNamed("GU_PrimevalStone");
            var stones = ThingMaker.MakeThing(def);
            stones.stackCount = Math.Min(storedStones, def.stackLimit);
            int placed = 0;
            harvesting = true;
            try
            {
                GenPlace.TryPlaceThing(stones, pawn.Position, map, ThingPlaceMode.Near,
                    (physical, count) =>
                    {
                        if (physical.Spawned && physical.Map == map && physical.def == def)
                            placed += count;
                    }, cell => cell.Standable(map) && !cell.GetTerrain(map).IsWater);
                return placed > 0;
            }
            finally
            {
                storedStones -= placed;
                if (!stones.Spawned && !stones.Destroyed) stones.Destroy();
                harvesting = false;
            }
        }

        public void ExposeData()
        {
            Scribe_Deep.Look(ref resource, "guImmortalSpringResource");
            Scribe_Values.Look(ref outputCapacity, "guImmortalSpringOutputCapacity");
            Scribe_Values.Look(ref storedStones, "guImmortalSpringStoredStones");
            Scribe_Values.Look(ref lostStones, "guImmortalSpringLostStones");
        }
    }
}
