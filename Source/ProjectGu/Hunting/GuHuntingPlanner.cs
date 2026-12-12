using System;
using System.Collections.Generic;
using System.Linq;
using ProjectGu.Domain;
using ProjectGu.Springs;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Hunting
{
    public sealed class GuHuntingPolicy : IExposable
    {
        internal ThingDef Stock = GuLureDeployment.Stock;
        internal int Target = 1;
        internal int Reserve;
        internal bool OneTime;
        internal bool Paused;
        internal int Remaining;
        internal int Canceled;
        internal HashSet<IntVec3> Excluded = new();
        internal Zone_GuHunting Zone;
        internal IntVec3 Spot;
        internal int Key;
        internal int Due;
        internal int Cursor;
        internal LinkedListNode<GuHuntingPolicy> SupplyNode;
        internal readonly HashSet<Building_GuDeployedLure> Live = new();
        internal readonly HashSet<GuLureDeploymentMarker> Orders = new();
        internal readonly HashSet<GuLureDeploymentMarker> Owned = new();
        internal int EffectiveTarget => Math.Max(0, Target - Canceled);
        internal static int OpenSlots(int target, int live, int pending) => Math.Max(0, target - live - pending);
        internal static int StockNeeded(int reserve, int pending = 0, bool pickup = true) =>
            reserve + pending + (pickup ? 1 : 0);
        internal string Status => Paused ? "Paused" : OneTime ? $"Batch remaining: {Remaining}"
            : Canceled > 0 ? $"Automatic replacement ({Canceled} canceled)" : "Automatic replacement";

        public void ExposeData()
        {
            Scribe_Defs.Look(ref Stock, "stock");
            Scribe_Values.Look(ref Target, "target", 1);
            Scribe_Values.Look(ref Reserve, "reserve");
            Scribe_Values.Look(ref OneTime, "oneTime");
            Scribe_Values.Look(ref Paused, "paused");
            Scribe_Values.Look(ref Remaining, "remaining");
            Scribe_Values.Look(ref Canceled, "canceled");
            Scribe_Collections.Look(ref Excluded, "excluded", LookMode.Value);
            Stock ??= GuLureDeployment.Stock;
            Excluded ??= new();
        }
    }

    public sealed partial class GuHuntingPlanner : MapComponent
    {
        internal const int MaxTarget = 32;
        internal const int MaxReserve = 500;
        internal const int Manual = int.MinValue;
        internal const int MaxPending = 24;
        internal const int CandidatesPerVisit = 16;
        private const int ReconciliationsPerTick = 2;
        private const int StockSample = 24;
        private const int WorkerSample = 4;
        private const int Retry = 600;
        private const int BucketSize = 16;

        private Dictionary<IntVec3, GuHuntingPolicy> spots = new();
        private readonly Dictionary<int, GuHuntingPolicy> requests = new();
        private readonly LinkedList<GuHuntingPolicy> supplyWake = new();
        private readonly SortedSet<GuHuntingPolicy> due = new(Comparer<GuHuntingPolicy>.Create((a, b) =>
            a.Due != b.Due ? a.Due.CompareTo(b.Due) : a.Key.CompareTo(b.Key)));
        private readonly Dictionary<ThingDef, SortedSet<(int Reserve, int Owner)>> floors = new();
        private readonly Dictionary<ThingDef, int> pendingByStock = new();
        private readonly Dictionary<IntVec3, Dictionary<IntVec3, int>> coverage = new();
        private int pending;
        private int wakeRemaining;
        private bool ready;

        internal (int Pending, int Due, int PeakPending, long Reconciliations, long Candidates, long ReachChecks,
            long Orders, long Jobs, long Placements)
            Metrics => (pending, due.Count, peakPending, reconciliations, candidates, reachChecks, orders, jobs, placements);
        private int peakPending;
        private long reconciliations, candidates, reachChecks, orders, jobs, placements;

        public GuHuntingPlanner(Map map) : base(map)
        {
            map.events.ThingSpawned += SupplyChanged;
            map.events.ThingDespawned += SupplyChanged;
            map.events.ThingSpawned += TrackHunterTarget;
            map.events.ThingDespawned += ForgetHunterThing;
            map.events.TerrainChanged += CellChanged;
            map.events.RoofChanged += CellChanged;
            map.events.CellFogChanged += (cell, _) => CellChanged(cell);
            map.events.BuildingSpawned += BuildingChanged;
            map.events.BuildingDespawned += BuildingChanged;
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref spots, "guTendedPositions", LookMode.Value, LookMode.Deep);
            spots ??= new();
        }

        public override void FinalizeInit()
        {
            foreach (var zone in map.zoneManager.AllZones.OfType<Zone_GuHunting>()) Register(zone);
            foreach (var (cell, policy) in spots)
            {
                policy.Spot = cell;
                Register(policy, SpotKey(cell));
            }
            foreach (var order in map.designationManager.SpawnedDesignationsOfDef(GuLureDeployment.Order))
                GuLureDeployment.EnsureMarker(map, order.target.Cell);
            foreach (var marker in map.listerThings.ThingsOfDef(GuLureDeployment.Marker).OfType<GuLureDeploymentMarker>().ToArray())
            {
                Track(marker, true);
                if (marker.Owner != Manual && (!requests.TryGetValue(marker.Owner, out var owner) || !Contains(owner, marker.Position)))
                {
                    // Track the removal as well, even during index reconstruction.
                    Track(marker, false);
                    Withdraw(marker);
                }
            }
            foreach (var lure in map.listerThings.ThingsOfDef(GuLureDeployment.Deployed).OfType<Building_GuDeployedLure>())
                Track(lure, true);
            ready = true;
        }

        private static int Now => Find.TickManager.TicksGame;
        private int SpotKey(IntVec3 cell) => -2 - map.cellIndices.CellToIndex(cell);
        internal bool HasSpot(IntVec3 cell) => spots.ContainsKey(cell);

        internal void Register(Zone_GuHunting zone)
        {
            if (IsRegistered(zone.Policy)) return;
            zone.Policy.Zone = zone;
            Register(zone.Policy, zone.ID);
            foreach (var cell in zone.Cells) TrackScoutInterest(cell, zone: true, added: true);
        }

        private void Register(GuHuntingPolicy policy, int id)
        {
            if (requests.ContainsKey(id)) return;
            policy.Key = id;
            requests.Add(id, policy);
            policy.SupplyNode = supplyWake.AddLast(policy);
            AddFloor(policy);
            Schedule(policy, Now);
        }

        internal void Unregister(GuHuntingPolicy policy)
        {
            if (!IsRegistered(policy)) return;
            if (policy.Zone is { } zone)
                foreach (var cell in zone.Cells) TrackScoutInterest(cell, zone: true, added: false);
            requests.Remove(policy.Key);
            due.Remove(policy);
            supplyWake.Remove(policy.SupplyNode);
            RemoveFloor(policy);
            foreach (var marker in policy.Owned.ToArray()) Withdraw(marker);
            policy.Owned.Clear();
            policy.Orders.Clear();
            policy.Live.Clear();
        }

        private bool IsRegistered(GuHuntingPolicy policy) =>
            requests.TryGetValue(policy.Key, out var registered) && registered == policy;

        // Native zone selection and future callers share this revalidating policy boundary.
        // The region or its owner supplies intent. Only this planner may issue managed native orders.
        public bool TryConfigure(Zone_GuHunting zone, ThingDef stock, int target, int reserve,
            bool oneTime, bool paused, bool renew = false)
        {
            if (zone == null) return false;
            var policy = zone.Policy;
            if (!IsRegistered(policy) || zone.Map != map || !CanManage(stock)
                || target is < 0 or > MaxTarget || reserve is < 0 or > MaxReserve) return false;
            bool newBatch = renew || oneTime && !policy.OneTime;
            RemoveFloor(policy);
            policy.Stock = stock;
            policy.Target = target;
            policy.Reserve = reserve;
            policy.Paused = paused;
            policy.OneTime = oneTime;
            if (renew)
            {
                policy.Canceled = 0;
                policy.Excluded.Clear();
            }
            policy.Remaining = !oneTime ? 0 : newBatch
                ? GuHuntingPolicy.OpenSlots(policy.EffectiveTarget, policy.Live.Count, policy.Orders.Count)
                : Math.Min(policy.Remaining, target);
            AddFloor(policy);
            TrimOrders(policy);
            wakeRemaining = supplyWake.Count;
            Schedule(policy, Now);
            return true;
        }

        public bool TryWithdraw(Zone_GuHunting zone) => zone != null
            && TryConfigure(zone, zone.Policy.Stock, 0, 0, oneTime: false, paused: true);

        internal void SetSpot(IntVec3 cell, ThingDef stock, bool enabled)
        {
            if (!enabled)
            {
                if (spots.Remove(cell, out var old)) Unregister(old);
                return;
            }
            if (!CanManage(stock) || !cell.InBounds(map) || spots.ContainsKey(cell)
                || GuLureDeployment.MarkerAt(map, cell) is { Owner: not Manual }) return;
            var policy = new GuHuntingPolicy { Stock = stock, Spot = cell };
            spots.Add(cell, policy);
            Register(policy, SpotKey(cell));
            if (GuLureDeployment.MarkerAt(map, cell) is { } marker) policy.Orders.Add(marker);
            if (cell.GetFirstThing<Building_GuDeployedLure>(map) is { } lure) policy.Live.Add(lure);
        }

        private bool CanManage(ThingDef stock) => GuLureDeployment.Researched
            && CompGuSpiritSpring.PlayerCanAccessEncounterMap(map) && stock is { category: ThingCategory.Item }
            && !string.IsNullOrEmpty(stock.defName) && DefDatabase<ThingDef>.GetNamedSilentFail(stock.defName) == stock
            && stock.GetModExtension<GuLureProperties>() != null;

        private void AddFloor(GuHuntingPolicy policy)
        {
            if (policy.Reserve == 0) return;
            if (!floors.TryGetValue(policy.Stock, out var set)) floors.Add(policy.Stock, set = new());
            set.Add((policy.Reserve, policy.Key));
        }

        private void RemoveFloor(GuHuntingPolicy policy)
        {
            if (floors.TryGetValue(policy.Stock, out var set)) set.Remove((policy.Reserve, policy.Key));
        }

        private int Floor(ThingDef stock) => floors.TryGetValue(stock, out var set) ? set.Max.Reserve : 0;

        internal bool HasManagedStock()
        {
            foreach (var stock in pendingByStock.Keys)
                if (map.listerThings.ThingsOfDef(stock).Count > 0) return true;
            return false;
        }

        private void SupplyChanged(Thing thing)
        {
            if (supplyWake.Count > 0 && thing.def.GetModExtension<GuLureProperties>() != null)
                wakeRemaining = supplyWake.Count;
        }

        private GuHuntingPolicy ZoneAt(IntVec3 cell) => (map.zoneManager.ZoneAt(cell) as Zone_GuHunting)?.Policy;
        private bool Contains(GuHuntingPolicy policy, IntVec3 cell) =>
            policy.Zone == null ? policy.Spot == cell : ZoneAt(cell) == policy;

        internal void ZoneCellChanged(Zone_GuHunting zone, IntVec3 cell)
        {
            var policy = zone.Policy;
            var current = ZoneAt(cell);
            TrackScoutInterest(cell, zone: true, added: current != null);
            if (!IsRegistered(policy)) return;
            bool inside = current == policy;
            if (GuLureDeployment.MarkerAt(map, cell) is { } marker)
            {
                if (inside) policy.Orders.Add(marker);
                else
                {
                    policy.Orders.Remove(marker);
                    if (marker.Owner == policy.Key) Withdraw(marker);
                }
            }
            if (cell.GetFirstThing<Building_GuDeployedLure>(map) is { } lure)
            {
                if (inside) policy.Live.Add(lure);
                else policy.Live.Remove(lure);
            }
            Schedule(policy, Now + 1);
        }

        private void BuildingChanged(Building building)
        {
            if (!ready || requests.Count == 0 || building is Building_GuDeployedLure) return;
            foreach (var cell in building.OccupiedRect().Cells) CellChanged(cell);
        }

        private void CellChanged(IntVec3 cell)
        {
            if (!ready) return;
            if (ZoneAt(cell) is { } zone) Schedule(zone, Now);
            if (spots.TryGetValue(cell, out var spot)) Schedule(spot, Now);
        }

        internal void MarkerChanged(GuLureDeploymentMarker marker, bool added)
        {
            if (ready) Track(marker, added);
        }

        private void Track(GuLureDeploymentMarker marker, bool added)
        {
            var cell = marker.Position;
            ChangeCoverage(cell, added);
            if (ZoneAt(cell) is { } zone) Update(zone, zone.Orders, marker, added);
            if (spots.TryGetValue(cell, out var spot)) Update(spot, spot.Orders, marker, added);
            if (marker.Owner == Manual) return;
            pending += added ? 1 : -1;
            peakPending = Math.Max(peakPending, pending);
            int count = pendingByStock.GetValueOrDefault(marker.Stock) + (added ? 1 : -1);
            if (count == 0) pendingByStock.Remove(marker.Stock);
            else pendingByStock[marker.Stock] = count;
            if (requests.TryGetValue(marker.Owner, out var owner)) Update(owner, owner.Owned, marker, added);
        }

        internal void LureChanged(Building_GuDeployedLure lure, bool added)
        {
            if (ready) Track(lure, added);
        }

        private void Track(Building_GuDeployedLure lure, bool added)
        {
            var cell = lure.Position;
            TrackScoutInterest(cell, zone: false, added);
            ChangeCoverage(cell, added);
            if (ZoneAt(cell) is { } zone) Update(zone, zone.Live, lure, added);
            if (spots.TryGetValue(cell, out var spot)) Update(spot, spot.Live, lure, added);
        }

        private void Update<T>(GuHuntingPolicy policy, HashSet<T> index, T thing, bool added)
        {
            if (added) index.Add(thing);
            else index.Remove(thing);
            Schedule(policy, Now + 1);
        }

        private static IntVec3 Bucket(IntVec3 cell) => new(cell.x / BucketSize, 0, cell.z / BucketSize);

        private void ChangeCoverage(IntVec3 cell, bool added)
        {
            var key = Bucket(cell);
            if (!coverage.TryGetValue(key, out var cells)) coverage.Add(key, cells = new());
            var count = cells.GetValueOrDefault(cell) + (added ? 1 : -1);
            if (count <= 0) cells.Remove(cell);
            else cells[cell] = count;
            if (cells.Count == 0) coverage.Remove(key);
        }

        private float CoverageScore(IntVec3 cell, float radius)
        {
            int range = (int)Math.Ceiling(radius * 2);
            float nearest = range * range;
            for (int x = Math.Max(0, cell.x - range) / BucketSize; x <= Math.Min(map.Size.x - 1, cell.x + range) / BucketSize; x++)
                for (int z = Math.Max(0, cell.z - range) / BucketSize; z <= Math.Min(map.Size.z - 1, cell.z + range) / BucketSize; z++)
                    if (coverage.TryGetValue(new IntVec3(x, 0, z), out var cells))
                        foreach (var other in cells.Keys)
                            nearest = Math.Min(nearest, cell.DistanceToSquared(other));
            return nearest;
        }

        internal void OrderCanceled(GuLureDeploymentMarker marker)
        {
            if (marker.Completed || marker.Recalled) return;
            if (spots.TryGetValue(marker.Position, out var spot)) SetSpot(marker.Position, spot.Stock, false);
            if (ZoneAt(marker.Position) is { } owner && owner.Canceled < MaxTarget)
            {
                owner.Excluded.Add(marker.Position);
                owner.Canceled++;
                Schedule(owner, Now);
            }
        }

        private void Withdraw(GuLureDeploymentMarker marker)
        {
            marker.Recalled = true;
            GuLureDeployment.WithdrawOrder(map, marker.Position);
        }

        private void TrimOrders(GuHuntingPolicy policy)
        {
            int room = GuHuntingPolicy.OpenSlots(policy.EffectiveTarget, policy.Live.Count, policy.Orders.Count - policy.Owned.Count);
            foreach (var marker in policy.Owned.OrderBy(m => m.thingIDNumber).ToArray())
            {
                if (marker.Stock != policy.Stock || !Contains(policy, marker.Position) || room <= 0) Withdraw(marker);
                else room--;
            }
        }

        private void Schedule(GuHuntingPolicy policy, int tick)
        {
            if (!IsRegistered(policy)) return;
            if (due.TryGetValue(policy, out _) && policy.Due <= tick) return;
            due.Remove(policy);
            policy.Due = tick;
            due.Add(policy);
        }

        public override void MapComponentTick()
        {
            for (int i = 0; i < ReconciliationsPerTick && wakeRemaining > 0 && supplyWake.First is { } node; i++, wakeRemaining--)
            {
                supplyWake.RemoveFirst();
                supplyWake.AddLast(node);
                Schedule(node.Value, Now);
            }
            for (int i = 0; i < ReconciliationsPerTick && due.Min is { } policy && policy.Due <= Now; i++)
            {
                due.Remove(policy);
                Reconcile(policy);
            }
        }

        private void Reconcile(GuHuntingPolicy policy)
        {
            reconciliations++;
            TrimOrders(policy);
            if (!CanManage(policy.Stock)) return;
            var workers = map.mapPawns.FreeColonistsSpawned;
            foreach (var marker in policy.Owned.ToArray())
                if (!SiteUsable(marker) || workers.Count is > 0 and <= WorkerSample
                    && !map.reservationManager.IsReserved(marker.Position) && !ReachableByWorker(marker.Position, workers))
                    Withdraw(marker);
            if (policy.Owned.Count > 0) Schedule(policy, Now + Retry);
            if (policy.Paused || policy.OneTime && policy.Remaining == 0
                || policy.Live.Count + policy.Orders.Count >= policy.EffectiveTarget) return;

            Schedule(policy, Now + Retry);
            if (pending >= MaxPending || map.listerThings.ThingsOfDef(policy.Stock).Count == 0) return;
            if (workers.Count == 0) return;
            // Rotate the planning witness; every actual worker revalidates against its own allowed area and reach.
            int start = (int)(reconciliations % workers.Count);
            Pawn worker = null;
            int required = GuHuntingPolicy.StockNeeded(Floor(policy.Stock), pendingByStock.GetValueOrDefault(policy.Stock));
            var committed = CommittedStock(policy.Stock, null, planning: true);
            for (int i = 0; i < Math.Min(workers.Count, WorkerSample); i++)
            {
                var pawn = workers[(start + i) % workers.Count];
                if (!pawn.IsColonistPlayerControlled || pawn.Downed || !HasStock(pawn, policy.Stock, required, committed)) continue;
                worker = pawn;
                break;
            }
            if (worker == null) return;
            var destination = FindPosition(policy, worker);
            if (!destination.IsValid) return;
            if (GuLureDeployment.IssueOrder(map, destination, policy.Stock, policy.Key))
            {
                if (policy.OneTime) policy.Remaining--;
                orders++;
            }
        }

        private IntVec3 FindPosition(GuHuntingPolicy policy, Pawn pawn)
        {
            int count = policy.Zone?.CellCount ?? 1;
            if (count == 0) return IntVec3.Invalid;
            IntVec3 best = IntVec3.Invalid;
            float bestScore = -1;
            float radius = policy.Stock.GetModExtension<GuLureProperties>().scentRadius;
            int sample = Math.Min(count, CandidatesPerVisit);
            for (int i = 0; i < sample; i++)
            {
                var cell = policy.Zone == null ? policy.Spot : policy.Zone.cells[(policy.Cursor + i * count / sample) % count];
                candidates++;
                if (policy.Excluded.Contains(cell) || cell.IsForbidden(pawn) || !cell.InAllowedArea(pawn)
                    || GuLureDeployment.MarkerAt(map, cell) != null || !GuLureDeployment.CanSetOut(map, cell)
                    || policy.Zone != null && !ZoneSite(cell, policy.Stock)) continue;
                float score = CoverageScore(cell, radius);
                if (score <= bestScore) continue;
                reachChecks++;
                if (!pawn.CanReserveAndReach(cell, PathEndMode.OnCell, pawn.NormalMaxDanger())) continue;
                best = cell;
                bestScore = score;
            }
            policy.Cursor = (policy.Cursor + 1) % count;
            return best;
        }

        private bool ReachableByWorker(IntVec3 cell, List<Pawn> workers)
        {
            foreach (var pawn in workers)
            {
                if (!pawn.IsColonistPlayerControlled || pawn.Downed || !cell.InAllowedArea(pawn) || cell.IsForbidden(pawn)) continue;
                reachChecks++;
                if (pawn.CanReach(cell, PathEndMode.OnCell, pawn.NormalMaxDanger())) return true;
            }
            return false;
        }

        private bool ZoneSite(IntVec3 cell, ThingDef stock)
        {
            if (cell.GetTerrain(map) is { dangerous: true } or { IsWater: true }
                || cell.GetThingList(map).Any(thing => thing is Building || thing.def.IsBlueprint
                    || thing.def.IsFrame || thing.def.category == ThingCategory.Item)) return false;
            var properties = stock.GetModExtension<GuLureProperties>();
            foreach (var species in properties.compatibleSpecies)
                if (properties.Attracts(species) && species.HasSurfacePopulation
                    && GuSurfaceEcology.PublicHabitat(map, cell, species.surfaceHabitat)) return true;
            foreach (var spring in map.GetComponent<GuEcologyMapComponent>().SpringsInRange(cell, properties.scentRadius))
            {
                if (spring.parent.Position.Fogged(map)) continue;
                reachChecks++;
                if (map.reachability.CanReach(cell, spring.parent, PathEndMode.Touch, TraverseMode.NoPassClosedDoors, Danger.Some))
                    return true;
            }
            return false;
        }

        private Dictionary<Thing, int> CommittedStock(ThingDef stock, Job ownJob, bool planning)
        {
            var committed = new Dictionary<Thing, int>();
            foreach (var reservation in map.reservationManager.ReservationsReadOnly)
            {
                if (reservation.Target.Thing is not { } item || item.def != stock || reservation.Job == ownJob) continue;
                // Planning already charges managed requests against the stock ledger.
                if (planning && reservation.Job?.targetC.Thing is GuLureDeploymentMarker { Owner: not Manual }) continue;
                committed[item] = committed.GetValueOrDefault(item) + (reservation.StackCount < 0 ? item.stackCount : reservation.StackCount);
            }
            return committed;
        }

        private bool HasStock(Pawn pawn, ThingDef stock, int required, Dictionary<Thing, int> committed)
        {
            if (required <= 0) return true;
            var items = map.listerThings.ThingsOfDef(stock);
            // Only accessible units from the rotating sample can support the reserve.
            int count = Math.Min(items.Count, StockSample);
            if (count == 0) return false;
            int start = items.Count <= StockSample ? 0 : Now / Retry * StockSample % items.Count;
            for (int i = 0; i < count; i++)
            {
                var item = items[(start + i) % items.Count];
                if (!GuLureDeployment.ManagedStockAllowed(pawn, item)) continue;
                int available = item.stackCount - committed.GetValueOrDefault(item);
                if (available <= 0) continue;
                reachChecks++;
                if (!pawn.CanReach(item, PathEndMode.ClosestTouch, pawn.NormalMaxDanger())) continue;
                required -= available;
                if (required <= 0) return true;
            }
            return false;
        }

        internal bool Authorizes(GuLureDeploymentMarker marker, Pawn pawn)
        {
            if (marker.Owner == Manual) return true;
            return requests.TryGetValue(marker.Owner, out var policy) && policy.Owned.Contains(marker)
                && policy.Stock == marker.Stock && CanManage(marker.Stock) && Contains(policy, marker.Position)
                && policy.Live.Count < policy.EffectiveTarget && !marker.Position.IsForbidden(pawn)
                && marker.Position.InAllowedArea(pawn);
        }

        internal bool SiteUsable(GuLureDeploymentMarker marker) => marker.Owner == Manual
            || GuLureDeployment.CanSetOut(map, marker.Position)
            && (marker.Owner < 0 || ZoneSite(marker.Position, marker.Stock));

        internal bool CanSpend(GuLureDeploymentMarker marker, Pawn pawn, Job job, bool pickup)
        {
            if (marker.Owner == Manual) return true;
            int required = GuHuntingPolicy.StockNeeded(Floor(marker.Stock), pickup: pickup);
            return required == 0 || HasStock(pawn, marker.Stock, required, CommittedStock(marker.Stock, job, planning: false));
        }

        internal void JobIssued(GuLureDeploymentMarker marker)
        {
            if (marker.Owner != Manual) jobs++;
        }

        internal void OrderCompleted(GuLureDeploymentMarker marker)
        {
            if (marker.Owner != Manual) placements++;
        }
    }
}
