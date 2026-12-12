using System.Diagnostics;
using System.Text.Json;
using RimWorld;
using Verse;

namespace ProjectGu.Verification.Immortal;

internal static class ImmortalMeasure
{
    private static readonly int[] Counts = { 0, 1, 4, 8 };

    internal static IEnumerable<bool> Sample(ImmortalProbeComponent component, string stage)
    {
        var parts = stage.Split('-');
        int expected = int.Parse(parts[2]);
        int loaded = component.Records.Count(record => record.Parent.HasMap);
        LiveImmortalGate.Require(component.Records.Count == expected && loaded == (parts[1] is "ledger" or "lifted" ? 1 : expected),
            "The matched performance fixture loaded with the intended environment counts.");
        for (int warmup = 0; warmup < 2500;)
        {
            long batchStart = Stopwatch.GetTimestamp();
            do
            {
                Find.TickManager.DoSingleTick();
                warmup++;
            }
            while (warmup < 2500 && Stopwatch.GetElapsedTime(batchStart).TotalMilliseconds < 50);
            yield return true;
        }
        var samples = new double[12_500];
        var windows = new double[5];
        long allocated = 0;
        for (int i = 0; i < samples.Length;)
        {
            long allocatedBefore = GC.GetTotalAllocatedBytes(false);
            long batchStart = Stopwatch.GetTimestamp();
            do
            {
                long tickStart = Stopwatch.GetTimestamp();
                Find.TickManager.DoSingleTick();
                var elapsed = Stopwatch.GetElapsedTime(tickStart).TotalMilliseconds;
                windows[i / 2500] += elapsed;
                samples[i++] = elapsed;
            }
            while (i < samples.Length && Stopwatch.GetElapsedTime(batchStart).TotalMilliseconds < 50);
            allocated += GC.GetTotalAllocatedBytes(false) - allocatedBefore;
            yield return true;
        }
        Array.Sort(samples);
        double At(double p) => samples[(int)Math.Ceiling(samples.Length * p) - 1];
        double mean = samples.Average();
        using var process = Process.GetCurrentProcess();
        var save = GenFilePaths.FilePathForSavedGame("autostart");
        var result = new
        {
            stage, ticks = samples.Length, environments = expected, loaded, maps = Find.Maps.Count,
            addresses = Find.WorldObjects.AllWorldObjects.Count(obj => obj.Tile.Valid
                && obj.Tile.Layer is ProjectGu.Underground.GuUndergroundAddressLayer),
            tps = 1000.0 / mean, meanMs = mean, p50Ms = At(0.50), p95Ms = At(0.95), p99Ms = At(0.99),
            maxMs = samples[^1], windowsMs = windows, allocated, managedHeapBytes = GC.GetTotalMemory(false),
            workingSetBytes = process.WorkingSet64, saveBytes = new FileInfo(save).Length,
            generationMicroseconds = component.GenerationMicroseconds, events = component.Events
        };
        File.WriteAllText(ImmortalCensus.PathFor(stage), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
    }

    internal static void Prepare(ImmortalProbeComponent component, string tier)
    {
        if (tier == "lifted")
        {
            foreach (var record in component.Records.Skip(1)) ImmortalLift.Capture(component, record);
            GameDataSaveLoader.SaveGame("gu-immortal-lifted-8");
            return;
        }
        var home = Find.CurrentMap;
        var owners = home.mapPawns.FreeColonistsSpawned.Take(8).ToList();
        while (owners.Count < 8)
        {
            var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
            var cell = home.AllCells.First(candidate => candidate.Standable(home) && candidate.GetFirstPawn(home) == null);
            GenSpawn.Spawn(pawn, cell, home);
            owners.Add(pawn);
        }
        if (tier == "bare") GameDataSaveLoader.SaveGame("autostart");
        foreach (int count in Counts)
        {
            while (component.Records.Count < count)
            {
                LiveImmortalGate.Require(component.TryCreate(owners[component.Records.Count], out var record, out var reason), reason);
                long tickStarted = Stopwatch.GetTimestamp();
                Find.TickManager.DoSingleTick();
                component.GenerationMicroseconds[^1] += (long)Stopwatch.GetElapsedTime(tickStarted).TotalMicroseconds;
                if (tier == "furnished") Furnish(record.Parent.Map);
            }
            GameDataSaveLoader.SaveGame($"gu-immortal-{tier}-{count}");
        }
        if (tier != "furnished") return;
        foreach (var record in component.Records.Skip(1)) ImmortalLedger.Unload(component, record);
        GameDataSaveLoader.SaveGame("gu-immortal-ledger-8");
    }

    private static void Furnish(Map map)
    {
        var cells = map.AllCells.Where(cell => cell.x is >= 10 and < 60 && cell.z is >= 10 and < 60).GetEnumerator();
        void Spawn(ThingDef def, int count, ThingDef stuff = null)
        {
            for (int i = 0; i < count; i++)
            {
                cells.MoveNext();
                var thing = ThingMaker.MakeThing(def, stuff);
                if (def.category == ThingCategory.Item) thing.stackCount = 25;
                GenSpawn.Spawn(thing, cells.Current, map);
            }
        }
        Spawn(ThingDefOf.Wall, 60, ThingDefOf.WoodLog);
        Spawn(ThingDef.Named("Plant_Rice"), 200);
        Spawn(ThingDefOf.Steel, 20);
    }
}
