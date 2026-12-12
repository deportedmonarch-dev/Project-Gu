using System.Diagnostics;
using System.Text.Json;
using RimWorld;
using Verse;

namespace ProjectGu.Verification.Immortal;

internal static class ImmortalLift
{
    private sealed record LiftRow(int Id, string Def, int Count, int Quality, float Growth, float Fuel, string Cell, int Rotation);

    internal static void CheckThings(ImmortalProbeComponent component, ImmortalProbeRecord record, bool capture, bool mapReloaded = false)
    {
        var parent = record.Parent;
        var rows = (parent.HasMap
            ? ImmortalLedger.OrdinaryThings(parent.Map).Select(thing => Describe(thing, thing.Position, thing.Rotation))
            : parent.Lifted.Select((thing, i) => Describe(thing, parent.LiftCells[i], parent.LiftRotations[i])))
            .OrderBy(row => row.Id)
            .ToArray();
        var path = ImmortalCensus.PathFor("lift-things");
        if (capture)
        {
            File.WriteAllText(path, JsonSerializer.Serialize(rows));
            return;
        }
        var expected = JsonSerializer.Deserialize<LiftRow[]>(File.ReadAllText(path));
        LiveImmortalGate.Require(rows.Length == expected.Length, $"The lift retained {expected.Length} Things, observed {rows.Length}.");
        var byId = rows.ToDictionary(row => row.Id);
        var byCell = rows.ToLookup(row => (row.Def, row.Cell));
        var consumed = new HashSet<int>();
        int compressed = 0;
        int growthChanged = 0;
        foreach (var recorded in expected)
        {
            var original = recorded;
            if (!byId.TryGetValue(original.Id, out var actual))
            {
                // The native map compressor only saves the Def and cell of eligible Things.
                LiveImmortalGate.Require(mapReloaded && DefDatabase<ThingDef>.GetNamed(original.Def).saveCompressible,
                    $"Lift lost native Thing {original}.");
                actual = byCell[(original.Def, original.Cell)].Single();
                compressed++;
                if (Math.Abs(actual.Growth - original.Growth) >= 0.000001f) growthChanged++;
                original = original with { Id = actual.Id, Growth = actual.Growth };
            }
            LiveImmortalGate.Require(consumed.Add(actual.Id)
                && actual with { Growth = original.Growth, Fuel = original.Fuel } == original
                && Math.Abs(actual.Growth - original.Growth) < 0.000001f
                && Math.Abs(actual.Fuel - original.Fuel) < 0.000001f,
                $"Lift Thing changed: {original} -> {actual}.");
        }
        if (mapReloaded) component.Note($"Native map reload recreated {compressed} compressible Things; growth changed for {growthChanged}.");
    }

    private static LiftRow Describe(Thing thing, IntVec3 cell, Rot4 rotation) =>
        new(thing.thingIDNumber, thing.def.defName, thing.stackCount,
            thing.TryGetQuality(out var quality) ? (int)quality : -1,
            thing is Plant plant ? plant.Growth : 0, thing.TryGetComp<CompRefuelable>()?.Fuel ?? 0,
            cell.ToString(), rotation.AsInt);

    internal static void Capture(ImmortalProbeComponent component, ImmortalProbeRecord record, Thing heldGu = null)
    {
        var parent = record.Parent;
        var map = parent.Map;
        LiveImmortalGate.Require(ImmortalLedger.CanUnload(map) && parent.Lifted.Count == 0, "Lift requires an empty holder and no ordinary pawns.");
        var watch = Stopwatch.StartNew();
        record.Ledger = ImmortalLedger.Capture(map, includeThings: false);
        var things = ImmortalLedger.OrdinaryThings(map);
        if (heldGu != null) things = things.Append(heldGu);
        foreach (var thing in things.ToArray())
        {
            var cell = thing.Position;
            var rotation = thing.Rotation;
            thing.DeSpawn(DestroyMode.WillReplace);
            if (!parent.Lifted.TryAdd(thing, canMergeWithExistingStacks: false))
            {
                GenSpawn.Spawn(thing, cell, map, rotation);
                RestoreThings(parent, map);
                throw new InvalidOperationException($"Native holder refused {thing}.");
            }
            parent.LiftCells.Add(cell);
            parent.LiftRotations.Add(rotation);
        }
        record.LastLoadedTick = Find.TickManager.TicksGame;
        ImmortalGuards.RemoveMap(map);
        ImmortalProbeComponent.Registry.ApplyPendingEvents();
        LiveImmortalGate.Require(!parent.HasMap && parent.Spawned, "Lift removed only the map.");
        record.Mode = EnvironmentMode.Lifted;
        record.Revision++;
        component.Note($"Lift unload {watch.Elapsed.TotalMilliseconds:F1} ms; retained {parent.Lifted.Count} native Things.");
    }

    internal static void ObserveHeldGu(ImmortalProbeComponent component, string stage)
    {
        var record = component.Records[0];
        var registry = ImmortalProbeComponent.Registry;
        if (stage == "held-gu")
        {
            ImmortalCensus.Compare(ImmortalCensus.Read("restored-reload"), ImmortalCensus.Take(component), samePlacement: true);
            var gu = registry.Resolve(component.GuIds[0]);
            var projection = record.Parent.Map.listerThings.AllThings.Single(thing => registry.Resolve(thing) == gu);
            Capture(component, record, projection);
        }

        LiveImmortalGate.Require(!record.Parent.HasMap && record.Parent.Spawned, "Held-Gu diagnostic has an unloaded map.");
        registry.ApplyPendingEvents();
        var current = registry.Records.Single(row => row.Id == component.GuIds[0]);
        var observed = registry.Observe(current);
        var result = new
        {
            current.Id, current.CustodyRevision, nativeId = observed.NativeId,
            form = observed.Form.ToString(), custody = current.Custody.Kind.ToString(),
            unresolved = current.Unresolved.ToString(), current.QuarantineReason,
            held = record.Parent.Lifted.Where(thing => thing.GuTag()?.GuId == current.Id)
                .Select(thing => thing.GetUniqueLoadID()).ToArray()
        };
        File.WriteAllText(ImmortalCensus.PathFor(stage), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
    }

    internal static void Restore(ImmortalProbeComponent component, ImmortalProbeRecord record)
    {
        var watch = Stopwatch.StartNew();
        ImmortalLedger.Regenerate(component, record);
        RestoreThings(record.Parent, record.Parent.Map);
        ImmortalLedger.RecoverGu(record);
        record.Ledger = null;
        record.Mode = EnvironmentMode.Loaded;
        record.Revision++;
        component.Note($"Lift restore {watch.Elapsed.TotalMilliseconds:F1} ms.");
    }

    private static void RestoreThings(ImmortalEnvironmentParent parent, Map map)
    {
        LiveImmortalGate.Require(parent.Lifted.Count == parent.LiftCells.Count
            && parent.Lifted.Count == parent.LiftRotations.Count, "Lift position table matches the holder.");
        while (parent.Lifted.Count > 0)
        {
            var thing = parent.Lifted[0];
            var cell = parent.LiftCells[0];
            var rotation = parent.LiftRotations[0];
            parent.Lifted.Remove(thing);
            var restored = GenSpawn.Spawn(thing, cell, map, rotation);
            LiveImmortalGate.Require(ReferenceEquals(thing, restored) && thing.Spawned, "Lift retained native Thing identity.");
            parent.LiftCells.RemoveAt(0);
            parent.LiftRotations.RemoveAt(0);
        }
    }
}
