using System.Diagnostics;
using RimWorld;
using Verse;

namespace ProjectGu.Verification.Immortal;

internal sealed class ImmortalLedger : IExposable
{
    private List<LedgerThing> contents = new();
    private List<GridRun> grid = new();

    internal ImmortalCensus.ThingRow FindStoredThing(int id) => contents.FirstOrDefault(row => row.FormerId == id)?.CensusRow();

    public void ExposeData()
    {
        Scribe_Collections.Look(ref contents, "contents", LookMode.Deep);
        Scribe_Collections.Look(ref grid, "grids", LookMode.Deep);
    }

    internal static ImmortalLedger Capture(Map map, bool includeThings)
    {
        var ledger = new ImmortalLedger();
        foreach (var cell in map.AllCells)
        {
            var terrain = map.terrainGrid.TerrainAt(cell);
            var roof = map.roofGrid.RoofAt(cell);
            var run = ledger.grid.LastOrDefault();
            if (run == null || run.Terrain != terrain || run.Roof != roof)
                ledger.grid.Add(run = new GridRun { Terrain = terrain, Roof = roof });
            run.Length++;
        }
        if (includeThings)
            ledger.contents.AddRange(OrdinaryThings(map).Select(thing => new LedgerThing(thing)));
        return ledger;
    }

    internal static IEnumerable<Thing> OrdinaryThings(Map map) => map.listerThings.AllThings.Where(thing =>
        (thing.def.category is ThingCategory.Building or ThingCategory.Plant or ThingCategory.Item)
        && ImmortalProbeComponent.Registry.Resolve(thing) == null);

    internal static bool CanUnload(Map map) => map.mapPawns.AllPawnsSpawned.All(pawn =>
        ImmortalProbeComponent.Registry.Resolve(pawn) != null);

    internal static void Unload(ImmortalProbeComponent component, ImmortalProbeRecord record, Action testOtherMap = null)
    {
        var map = record.Parent.Map;
        LiveImmortalGate.Require(!component.Busy && CanUnload(map), "Cannot unload while ordinary pawns are present.");
        component.Busy = true;
        try
        {
            var watch = Stopwatch.StartNew();
            record.Ledger = Capture(map, includeThings: true);
            record.LastLoadedTick = Find.TickManager.TicksGame;
            ImmortalGuards.RemoveMap(map, testOtherMap);
            ImmortalProbeComponent.Registry.ApplyPendingEvents();
            LiveImmortalGate.Require(!record.Parent.HasMap && record.Parent.Spawned, "Unload removed only the map.");
            record.Mode = EnvironmentMode.Unloaded;
            record.Revision++;
            component.Note($"Ledger unload {watch.Elapsed.TotalMilliseconds:F1} ms; {record.Ledger.contents.Count} Things, {record.Ledger.grid.Count} grid runs.");
        }
        finally { component.Busy = false; }
    }

    internal static void Regenerate(ImmortalProbeComponent component, ImmortalProbeRecord record)
    {
        var elapsed = Find.TickManager.TicksGame - record.LastLoadedTick;
        component.Generate(record);
        var map = record.Parent.Map;
        LiveImmortalGate.Require(ImmortalProbeComponent.HashTerrain(map) == record.TerrainHash, "Same address regenerated the original terrain hash.");
        foreach (var thing in OrdinaryThings(map).ToArray()) thing.Destroy();
        using var cells = map.AllCells.GetEnumerator();
        foreach (var run in record.Ledger.grid)
        {
            for (int i = 0; i < run.Length; i++)
            {
                LiveImmortalGate.Require(cells.MoveNext(), "Grid run stays inside the regenerated map.");
                map.terrainGrid.SetTerrain(cells.Current, run.Terrain);
                map.roofGrid.SetRoof(cells.Current, run.Roof);
            }
        }
        LiveImmortalGate.Require(!cells.MoveNext(), "Ledger covers the entire regenerated map.");
        component.Note($"Regenerated after {elapsed} unloaded ticks.");
    }

    internal static void RecoverGu(ImmortalProbeRecord record)
    {
        var registry = ImmortalProbeComponent.Registry;
        var map = record.Parent.Map;
        foreach (var gu in registry.WorldSiteRecordsAt(map).ToArray())
        {
            int revision = gu.CustodyRevision;
            var cell = map.AllCells.First(cell => GuIndividualRegistry.CanPlaceDormant(map, cell, null));
            LiveImmortalGate.Require(registry.TryRecoverFromWorldSite(gu.Id, revision, map, cell, out _, out var reason), reason);
            LiveImmortalGate.Require(gu.CustodyRevision == revision + 1, "Recovered Gu advances one custody revision.");
        }
    }

    internal static void Restore(ImmortalProbeComponent component, ImmortalProbeRecord record)
    {
        LiveImmortalGate.Require(record.Ledger != null && !record.Parent.HasMap && !component.Busy, "A retained ledger is required.");
        component.Busy = true;
        try
        {
            var watch = Stopwatch.StartNew();
            Regenerate(component, record);
            var map = record.Parent.Map;
            var oldIds = component.ThingIds.ToArray();
            foreach (var row in record.Ledger.contents)
            {
                var thing = row.Spawn(map);
                if (oldIds.Contains(row.FormerId))
                    component.ThingIds[component.ThingIds.IndexOf(row.FormerId)] = thing.thingIDNumber;
                LiveImmortalGate.Require(row.Matches(thing), $"Restored ledger values for {thing}.");
            }
            LiveImmortalGate.Require(OrdinaryThings(map).Count() == record.Ledger.contents.Count, "Ledger Thing count is conserved.");
            RecoverGu(record);
            record.Ledger = null;
            record.Mode = record.DroppedSite == null ? EnvironmentMode.Loaded : EnvironmentMode.Dropped;
            record.Revision++;
            component.Note($"Ledger restore {watch.Elapsed.TotalMilliseconds:F1} ms.");
        }
        finally { component.Busy = false; }
    }

    private sealed class GridRun : IExposable
    {
        public TerrainDef Terrain;
        public RoofDef Roof;
        public int Length;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref Terrain, "terrain");
            Scribe_Defs.Look(ref Roof, "roof");
            Scribe_Values.Look(ref Length, "length");
        }
    }

    private sealed class LedgerThing : IExposable
    {
        public int FormerId;
        private ThingDef def;
        private ThingDef stuff;
        private IntVec3 cell;
        private Rot4 rotation;
        private int hitPoints;
        private int count;
        private int quality = -1;
        private float growth;
        private float fuel;
        private Faction faction;

        public LedgerThing() { }

        public LedgerThing(Thing thing)
        {
            FormerId = thing.thingIDNumber;
            def = thing.def;
            stuff = thing.Stuff;
            cell = thing.Position;
            rotation = thing.Rotation;
            hitPoints = thing.HitPoints;
            count = thing.stackCount;
            quality = thing.TryGetQuality(out var q) ? (int)q : -1;
            growth = thing is Plant plant ? plant.Growth : 0;
            fuel = thing.TryGetComp<CompRefuelable>()?.Fuel ?? 0;
            faction = thing.Faction;
        }

        public ImmortalCensus.ThingRow CensusRow() => new(FormerId, "ledger", def.defName, count, quality, growth, fuel);

        public Thing Spawn(Map map)
        {
            var thing = ThingMaker.MakeThing(def, stuff);
            if (def.useHitPoints) thing.HitPoints = hitPoints;
            thing.stackCount = count;
            if (quality >= 0) thing.TryGetComp<CompQuality>().SetQuality((QualityCategory)quality, null);
            if (thing is Plant plant) plant.Growth = growth;
            if (faction != null) thing.SetFactionDirect(faction);
            return GenSpawn.Spawn(thing, cell, map, rotation);
        }

        public bool Matches(Thing thing) => thing.def == def && thing.Stuff == stuff && thing.Position == cell
            && thing.Rotation == rotation && (!def.useHitPoints || thing.HitPoints == hitPoints) && thing.stackCount == count
            && (quality < 0 || thing.TryGetQuality(out var actual) && (int)actual == quality)
            && (thing is not Plant plant || plant.Growth == growth) && thing.Faction == faction;

        public void ExposeData()
        {
            Scribe_Values.Look(ref FormerId, "formerId");
            Scribe_Defs.Look(ref def, "def");
            Scribe_Defs.Look(ref stuff, "stuff");
            Scribe_Values.Look(ref cell, "cell");
            Scribe_Values.Look(ref rotation, "rotation");
            Scribe_Values.Look(ref hitPoints, "hp");
            Scribe_Values.Look(ref count, "count");
            Scribe_Values.Look(ref quality, "quality", -1);
            Scribe_Values.Look(ref growth, "growth");
            Scribe_Values.Look(ref fuel, "observedFuel");
            Scribe_References.Look(ref faction, "faction");
        }
    }
}
