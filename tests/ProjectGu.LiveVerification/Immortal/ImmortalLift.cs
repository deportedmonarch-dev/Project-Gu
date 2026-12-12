using System.Diagnostics;
using Verse;

namespace ProjectGu.Verification.Immortal;

internal static class ImmortalLift
{
    internal static void Capture(ImmortalProbeComponent component, ImmortalProbeRecord record)
    {
        var parent = record.Parent;
        var map = parent.Map;
        LiveImmortalGate.Require(ImmortalLedger.CanUnload(map) && parent.Lifted.Count == 0, "Lift requires an empty holder and no ordinary pawns.");
        var watch = Stopwatch.StartNew();
        record.Ledger = ImmortalLedger.Capture(map, includeThings: false);
        // Gu use the verified WorldSite teardown path. Holding their manifestations would test a different custody rule.
        foreach (var thing in ImmortalLedger.OrdinaryThings(map).ToArray())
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
