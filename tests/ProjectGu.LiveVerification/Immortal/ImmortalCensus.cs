using System.Text.Json;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Verification.Immortal;

internal static class ImmortalCensus
{
    internal sealed record PawnRow(int Id, string Location, string Faction, bool Dead);
    internal sealed record ThingRow(int Id, string Location, string Def, int Count, int Quality, float Growth, float Fuel);
    internal sealed record GuRow(string Id, int Revision, string Placement, string NativeId, int? MapId);
    internal sealed record LandRow(string Id, string OwnerId, string Parent, string Address, string Mode, int Revision);
    internal sealed record Snapshot(PawnRow[] Pawns, ThingRow[] Things, GuRow[] Gu, LandRow[] Lands,
        string[] RegistryProblems, string[] Events, int Tick);

    internal static Snapshot Take(ImmortalProbeComponent component)
    {
        var things = Locate();
        var pawns = component.PawnIds.Select(id =>
        {
            var row = Unique(things, id);
            var pawn = (Pawn)row.Thing;
            LiveImmortalGate.Require(!pawn.Discarded && (pawn.Dead || row.Location != "world pawn index"),
                $"Pawn {id} has physical custody.");
            LiveImmortalGate.Require(pawn.GetCaravan() == null || pawn.IsWorldPawn(),
                $"Caravan pawn {id} is registered for native deep save.");
            return new PawnRow(id, row.Location, pawn.Faction?.GetUniqueLoadID(), pawn.Dead);
        }).ToArray();
        var items = component.ThingIds.Select(id =>
        {
            var stored = component.Records.Select(record => record.Ledger?.FindStoredThing(id)).SingleOrDefault(row => row != null);
            if (stored != null && component.Records.Any(record => record.Mode == EnvironmentMode.Unloaded))
            {
                LiveImmortalGate.Require(!things.Any(row => row.Thing.thingIDNumber == id),
                    $"Ledger Thing {id} has no competing native placement.");
                return stored;
            }
            var row = Unique(things, id);
            var thing = row.Thing;
            return new ThingRow(id, row.Location, thing.def.defName, thing.stackCount,
                thing.TryGetQuality(out var quality) ? (int)quality : -1, thing is Plant plant ? plant.Growth : 0,
                thing.TryGetComp<CompRefuelable>()?.Fuel ?? 0);
        }).ToArray();

        var registry = ImmortalProbeComponent.Registry;
        registry.ApplyPendingEvents();
        var gu = component.GuIds.Select(id =>
        {
            var record = registry.Records.Single(row => row.Id == id);
            var custody = record.Custody;
            LiveImmortalGate.Require(record.IsLiving && !record.IsQuarantined && !record.IsUnresolved
                && custody.Kind != GuCustodyKind.Unavailable, $"Gu {id} has an actionable placement.");
            if (custody.Kind is GuCustodyKind.WildPawn or GuCustodyKind.DormantGround or GuCustodyKind.DormantInventory)
                LiveImmortalGate.Require(things.Count(row => row.Thing.GetUniqueLoadID() == custody.NativeOwnerId) == 1,
                    $"Gu {id} has exactly one native projection.");
            return new GuRow(id, record.CustodyRevision, custody.Kind.ToString(), custody.NativeOwnerId, registry.Observe(record).Map?.uniqueID);
        }).ToArray();
        var lands = component.Records.Select(record =>
        {
            LiveImmortalGate.Require(record.Parent.Spawned && record.Parent.EnvId == record.EnvId
                && component.Records.Count(other => other.Parent.Tile == record.Parent.Tile) == 1,
                $"Environment {record.EnvId} has one authoritative address.");
            return new LandRow(record.EnvId, record.OwnerCultivatorId, record.Parent.GetUniqueLoadID(),
                record.Parent.Tile.ToString(), record.Mode.ToString(), record.Revision);
        }).ToArray();
        var problems = registry.Records.Where(record => record.IsQuarantined || record.IsUnresolved)
            .Select(record => record.Id).Order().ToArray();
        return new Snapshot(pawns, items, gu, lands, problems, component.Events.ToArray(), Find.TickManager.TicksGame);
    }

    internal static Thing FindThing(int id) => Unique(Locate(), id).Thing;

    private static (Thing Thing, string Location) Unique(List<(Thing Thing, string Location)> things, int id)
    {
        var matches = things.Where(row => row.Thing.thingIDNumber == id).ToArray();
        LiveImmortalGate.Require(matches.Length == 1, $"Thing {id} has one physical location; found {matches.Length}.");
        return matches[0];
    }

    private static List<(Thing Thing, string Location)> Locate()
    {
        var things = new List<(Thing Thing, string Location)>();
        var holders = new HashSet<IThingHolder>(ReferenceEqualityComparer.Instance);
        void WalkHolder(IThingHolder holder, string location)
        {
            if (!holders.Add(holder)) return;
            var contents = holder.GetDirectlyHeldThings();
            if (contents == null) return;
            foreach (var thing in contents) WalkThing(thing, location);
        }
        void WalkThing(Thing thing, string location)
        {
            things.Add((thing, location));
            if (thing is Pawn pawn)
            {
                foreach (var held in pawn.inventory?.innerContainer ?? Enumerable.Empty<Thing>())
                    WalkThing(held, $"inventory {pawn.thingIDNumber}");
                if (pawn.equipment != null)
                    foreach (var held in pawn.equipment.AllEquipmentListForReading) WalkThing(held, $"equipment {pawn.thingIDNumber}");
                if (pawn.carryTracker?.CarriedThing is { } carried) WalkThing(carried, $"carry {pawn.thingIDNumber}");
            }
            else if (thing is IThingHolder holder) WalkHolder(holder, $"holder {thing.thingIDNumber}");
        }
        foreach (var map in Find.Maps)
            foreach (var thing in map.listerThings.AllThings) WalkThing(thing, $"map {map.uniqueID}");
        foreach (var worldObject in Find.WorldObjects.AllWorldObjects)
        {
            if (worldObject is ImmortalEnvironmentParent parent) WalkHolder(parent, $"lift {parent.ID}");
            else if (worldObject is IThingHolder holder) WalkHolder(holder, $"world object {worldObject.ID}");
        }
        // Caravan pawns may also be indexed by WorldPawns. Index membership is not a second physical placement.
        var placedPawns = things.Select(row => row.Thing).OfType<Pawn>().ToHashSet(ReferenceEqualityComparer.Instance);
        foreach (var pawn in Find.WorldPawns.AllPawnsAliveOrDead)
            if (!placedPawns.Contains(pawn)) WalkThing(pawn, "world pawn index");
        return things;
    }

    internal static void Compare(Snapshot previous, Snapshot now, bool reconstructed = false, bool allowGrowth = false,
        bool samePlacement = false, int? expectedDeath = null)
    {
        foreach (var pawn in previous.Pawns)
        {
            var current = now.Pawns.Single(row => row.Id == pawn.Id);
            LiveImmortalGate.Require(current.Faction == pawn.Faction && (current.Dead == pawn.Dead
                || !pawn.Dead && current.Dead && pawn.Id == expectedDeath), $"Pawn changed unexpectedly: {pawn} -> {current}.");
        }
        foreach (var pair in previous.Things.Zip(now.Things))
            LiveImmortalGate.Require((reconstructed || pair.First.Id == pair.Second.Id) && pair.First.Def == pair.Second.Def
                && pair.First.Count == pair.Second.Count && pair.First.Quality == pair.Second.Quality
                && (allowGrowth || Math.Abs(pair.First.Growth - pair.Second.Growth) < 0.000001f)
                && Math.Abs(pair.First.Fuel - pair.Second.Fuel) < 0.000001f
                && (!samePlacement || pair.First.Location == pair.Second.Location),
                $"Tracked Thing changed unexpectedly: {pair.First} -> {pair.Second}.");
        LiveImmortalGate.Require(now.Things.Length >= previous.Things.Length, "No tracked Thing disappeared.");
        foreach (var old in previous.Gu)
            LiveImmortalGate.Require(now.Gu.Single(row => row.Id == old.Id).Revision >= old.Revision, $"Gu {old.Id} revision is monotonic.");
        LiveImmortalGate.Require(!now.RegistryProblems.Except(previous.RegistryProblems).Any(),
            "The step introduced no quarantined or unresolved Gu records.");
        foreach (var old in previous.Lands)
        {
            var row = now.Lands.Single(land => land.Id == old.Id);
            LiveImmortalGate.Require(row.Parent == old.Parent && row.Address == old.Address && row.OwnerId == old.OwnerId
                && row.Revision >= old.Revision, $"Environment {old.Id} retained its owner, parent and address.");
        }
        if (samePlacement)
            LiveImmortalGate.Require(previous.Pawns.SequenceEqual(now.Pawns) && previous.Things.Length == now.Things.Length
                && previous.Gu.SequenceEqual(now.Gu) && previous.Lands.SequenceEqual(now.Lands),
                "The fresh process retained all recorded placements, custody observations and revisions.");
    }

    internal static string PathFor(string stage) => Path.Combine(GenFilePaths.SaveDataFolderPath, $"immortal-{stage}.json");
    internal static Snapshot Read(string stage) => JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(PathFor(stage)));
    internal static void Write(string stage, Snapshot snapshot) =>
        File.WriteAllText(PathFor(stage), JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true }));
}
