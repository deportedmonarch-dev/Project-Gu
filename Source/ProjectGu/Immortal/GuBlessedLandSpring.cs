using System;
using System.Linq;
using ProjectGu.Springs;
using Verse;

namespace ProjectGu.Immortal
{
    /// <summary>The land ledger owns the spring's reserve and undelivered stones in every representation.</summary>
    internal sealed class GuBlessedLandSpring : IExposable, IGuProductionProcess
    {
        private static readonly GuProductionResource Qi = new GuProductionResource.Reserve("guImmortalSpringQi");
        private static readonly GuImmortalProductionSettlement Settlement = new();

        private GuSpringResource resource;
        private int outputCapacity;
        private int storedStones;
        private long lostStones;
        private bool harvesting;
        private ThingDef stoneDef;
        private bool productionInitialized;
        private GuProductionPath path;
        private int watermark;
        private long revision;
        private double progress;
        private double timeRatio;
        private double cyclesPerInternalTick;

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
        internal GuProductionPath Path => path;
        public string Id => "guImmortalSpring";
        private ThingDef StoneDef => stoneDef ??= DefDatabase<ThingDef>.GetNamed("GU_PrimevalStone");
        private GuProductionResource Stone => new GuProductionResource.Item(StoneDef);

        internal void InitializeProduction(int now, double ratio, double rate, GuProductionPath initialPath, ThingDef outputDef = null)
        {
            if (productionInitialized) return;
            watermark = now;
            timeRatio = ratio;
            cyclesPerInternalTick = rate;
            path = initialPath;
            stoneDef = outputDef;
            productionInitialized = true;
        }

        public GuProductionState ReadState() => new(revision, watermark, progress, path,
            // One reserve unit pays for one primeval stone.
            new([new(Qi, 1)], [new(Stone, 1)],
                path == GuProductionPath.Native ? cyclesPerInternalTick * timeRatio : cyclesPerInternalTick),
            [new(watermark, timeRatio)], [new(new(Qi, Reserve), null)],
            [new(new(Stone, StoredStones), path == GuProductionPath.Native && Anchor is { Spawned: true } ? Anchor : null)]);

        internal GuProductionSettlementResult SettleAbstract(int now) => Settlement.Settle(this, now);

        // Called only after successfully attaching the physical anchor.
        internal bool TryActivateNative(int now)
        {
            if (path != GuProductionPath.Settlement || SettleAbstract(now).Status != GuProductionSettlementStatus.Current
                || watermark != now) return false;
            path = GuProductionPath.Native;
            revision++;
            return true;
        }

        internal bool TryAdvanceNative(int now)
        {
            if (!productionInitialized || path != GuProductionPath.Native) return false;
            if (now <= watermark) return true;
            double cycles = progress + ((long)now - watermark) * timeRatio * cyclesPerInternalTick;
            if (!double.IsFinite(cycles)) return false;
            int completed = (int)Math.Min(Math.Floor(cycles), Reserve);
            double remainder = completed == Reserve ? 0 : cycles - completed;
            return TryApply(now, remainder, completed, out _, out _);
        }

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

        internal void DetachRejectedAnchor()
        {
            var anchor = Anchor;
            resource.Anchor = null;
            resource.Cell = IntVec3.Invalid;
            if (anchor is { Destroyed: false }) anchor.Destroy(DestroyMode.Vanish);
        }

        public bool TryCommitSettlement(GuProductionSettlement settlement, out GuProductionReceipt receipt)
        {
            receipt = null;
            if (settlement == null || settlement.ExpectedRevision != revision
                || settlement.ConsumedInputs == null || settlement.GrossOutput == null) return false;

            int completed = 0;
            if (settlement.ConsumedInputs.Count != 0 || settlement.GrossOutput.Count != 0)
            {
                if (path != GuProductionPath.Settlement || settlement.ConsumedInputs.Count != 1
                    || settlement.GrossOutput.Count != 1) return false;
                var input = settlement.ConsumedInputs[0];
                if (input.Resource != Qi || input.Units <= 0 || input.Units > Reserve
                    || settlement.GrossOutput[0] != new GuProductionAmount(Stone, input.Units)) return false;
                completed = (int)input.Units;
            }
            if (path == GuProductionPath.Native && settlement.FractionalCycles != progress) return false;

            if (!TryApply(settlement.ThroughOutsideTick, settlement.FractionalCycles, completed, out int accrued, out int overflow))
                return false;
            receipt = new(accrued > 0 ? [new(Stone, accrued)] : [], overflow > 0 ? [new(Stone, overflow)] : []);
            return true;
        }

        private bool TryApply(int now, double remainder, int completed, out int accrued, out int overflow)
        {
            accrued = 0;
            overflow = 0;
            if (!productionInitialized || harvesting || now <= watermark || !double.IsFinite(remainder)
                || remainder is < 0 or >= 1 || resource.LifetimeProduced > int.MaxValue - completed) return false;

            accrued = Math.Min(completed, outputCapacity - storedStones);
            overflow = completed - accrued;
            if (lostStones > long.MaxValue - overflow) return false;

            resource.Reserve -= completed;
            resource.LifetimeProduced += completed;
            storedStones += accrued;
            lostStones += overflow;
            watermark = now;
            progress = remainder;
            revision++;
            return true;
        }

        internal bool TryHarvest(Thing anchor, Pawn pawn)
        {
            if (harvesting || anchor != Anchor || !anchor.Spawned
                || pawn.Map != anchor.Map || !anchor.OccupiedRect().ExpandedBy(1).Contains(pawn.Position)
                || !TryAdvanceNative(GenTicks.TicksGame) || storedStones <= 0) return false;

            var map = anchor.Map;
            var def = StoneDef;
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
                if (placed > 0) revision++;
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
            Scribe_Values.Look(ref productionInitialized, "guImmortalSpringProductionInitialized");
            Scribe_Values.Look(ref path, "guImmortalSpringProductionPath");
            Scribe_Values.Look(ref watermark, "guImmortalSpringWatermark");
            Scribe_Values.Look(ref revision, "guImmortalSpringRevision");
            Scribe_Values.Look(ref progress, "guImmortalSpringProgress");
            Scribe_Values.Look(ref timeRatio, "guImmortalSpringTimeRatio");
            Scribe_Values.Look(ref cyclesPerInternalTick, "guImmortalSpringCyclesPerInternalTick");
        }
    }
}
