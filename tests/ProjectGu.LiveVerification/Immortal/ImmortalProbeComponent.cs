using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Verification.Immortal;

public sealed class ImmortalProbeComponent : GameComponent
{
    internal static string Stage { get; } = Environment.GetCommandLineArgs()
        .FirstOrDefault(arg => arg.StartsWith("-guimmortal=", StringComparison.Ordinal))?.Substring("-guimmortal=".Length);
    internal static bool Enabled => Stage != null && Prefs.DevMode;
    internal static ImmortalProbeComponent Instance => Current.Game?.GetComponent<ImmortalProbeComponent>();
    internal static GuWorldComponent Cultivators => Current.Game.GetComponent<GuWorldComponent>();
    internal static GuIndividualRegistry Registry => Current.Game.GetComponent<GuIndividualRegistry>();
    internal List<ImmortalProbeRecord> Records = new();
    internal List<string> Events = new();
    internal List<int> PawnIds = new();
    internal List<int> ThingIds = new();
    internal List<string> GuIds = new();
    internal List<long> GenerationMicroseconds = new();
    internal bool Busy;
    internal bool SimulateFull;
    private bool pending;
    private IEnumerator<bool> performance;

    public ImmortalProbeComponent(Game game) { }

    public override void ExposeData()
    {
        if (!Enabled) return;
        Scribe_Collections.Look(ref Records, "guImmortalProbeV1", LookMode.Deep);
        Scribe_Collections.Look(ref Events, "guImmortalProbeEvents", LookMode.Value);
        Scribe_Collections.Look(ref PawnIds, "guImmortalProbePawns", LookMode.Value);
        Scribe_Collections.Look(ref ThingIds, "guImmortalProbeThings", LookMode.Value);
        Scribe_Collections.Look(ref GuIds, "guImmortalProbeGu", LookMode.Value);
        Scribe_Collections.Look(ref GenerationMicroseconds, "guImmortalProbeGeneration", LookMode.Value);
        Records ??= new();
        Events ??= new();
        PawnIds ??= new();
        ThingIds ??= new();
        GuIds ??= new();
        GenerationMicroseconds ??= new();
    }

    public override void StartedNewGame() => QueueStage();
    public override void LoadedGame() => QueueStage();

    private void QueueStage()
    {
        if (!Enabled || Stage == "manual") return;
        Find.TickManager.Pause();
        pending = true;
    }

    public override void GameComponentUpdate()
    {
        if (!Enabled || LongEventHandler.AnyEventNowOrWaiting) return;
        if (performance != null)
        {
            if (!LiveImmortalGate.AdvancePerformance(performance))
            {
                performance.Dispose();
                performance = null;
            }
            return;
        }
        if (!pending) return;
        pending = false;
        if (Stage == "manual") return;
        if (Stage.StartsWith("perf-", StringComparison.Ordinal) && !Stage.StartsWith("perf-prepare-", StringComparison.Ordinal))
        {
            LiveImmortalGate.Begin();
            performance = ImmortalMeasure.Sample(this, Stage).GetEnumerator();
        }
        else LiveImmortalGate.Run(this);
    }

    public override void GameComponentTick()
    {
        if (!Enabled || Busy || Find.TickManager.TicksGame % 250 != 0) return;
        foreach (var record in Records)
            if (record.Mode != EnvironmentMode.Dropped && record.Owner is { Dead: true, Discarded: false } owner)
                ObserveDeath(record, owner, PlanetTile.Invalid);
    }

    internal void Note(string message)
    {
        if (Events.Count == 128) Events.RemoveAt(0);
        Events.Add($"{Find.TickManager.TicksGame}: {message}");
    }

    internal bool TryCreate(Pawn owner, out ImmortalProbeRecord record, out string reason)
    {
        record = null;
        if (!Enabled || Busy || LongEventHandler.AnyEventNowOrWaiting)
            return ImmortalTransfer.Refuse("Generation is unavailable during a world operation.", out reason);
        var cultivator = Cultivators.GetOrCreate(owner);
        if (cultivator == null || owner.Map == null || owner.Downed || owner.Dead || !owner.Map.Tile.Layer.IsRootSurface)
            return ImmortalTransfer.Refuse("A surface cultivator is required.", out reason);
        if (Records.Any(row => row.OwnerCultivatorId == cultivator.Id && row.Mode != EnvironmentMode.Dropped))
            return ImmortalTransfer.Refuse("The cultivator already owns an environment.", out reason);
        if (SimulateFull || Records.Count + Find.WorldObjects.AllWorldObjects.OfType<GuUndergroundLevelParent>().Count() >= 8
            || Find.Maps.Count >= 127)
            return ImmortalTransfer.Refuse("The combined level budget is full.", out reason);
        var layer = GuUndergroundAddressLayer.Resolve(Find.WorldGrid, create: true);
        var address = layer.AvailableAddress();
        if (!address.Valid) return ImmortalTransfer.Refuse("The underground address pool is full.", out reason);
        var parent = (ImmortalEnvironmentParent)WorldObjectMaker.MakeWorldObject(
            DefDatabase<WorldObjectDef>.GetNamed("GU_ImmortalProbeEnvironment"));
        parent.EnvId = Guid.NewGuid().ToString("N");
        parent.Tile = address;
        var candidate = new ImmortalProbeRecord { EnvId = parent.EnvId, Parent = parent, OwnerCultivatorId = cultivator.Id };
        Busy = true;
        try
        {
            Find.WorldObjects.Add(parent);
            Generate(candidate);
            candidate.TerrainHash = HashTerrain(parent.Map);
            Records.Add(candidate);
            record = candidate;
            reason = null;
            return true;
        }
        catch
        {
            if (parent.HasMap) ImmortalGuards.RemoveMap(parent.Map);
            if (parent.Spawned) ImmortalGuards.RemoveFailedParent(parent);
            throw;
        }
        finally { Busy = false; }
    }

    internal void Generate(ImmortalProbeRecord record)
    {
        var oldMap = Find.CurrentMap;
        var watch = Stopwatch.StartNew();
        StageTiming.Record("immortal.generate.start");
        try
        {
            var map = MapGenerator.GenerateMap(new IntVec3(75, 1, 75), record.Parent, record.Parent.MapGeneratorDef,
                null, null, false, false);
            LiveImmortalGate.Require(map != null && record.Parent.Map == map, "The native parent owns the generated map.");
            record.LastLoadedTick = Find.TickManager.TicksGame;
        }
        finally
        {
            if (oldMap != null) Current.Game.CurrentMap = oldMap;
            GenerationMicroseconds.Add(watch.ElapsedTicks * 1_000_000 / Stopwatch.Frequency);
            StageTiming.Record("immortal.generate.end");
        }
    }

    internal static string HashTerrain(Map map)
    {
        var terrain = string.Join("\n", map.AllCells.Select(cell => map.terrainGrid.TerrainAt(cell).defName));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(terrain)));
    }

    internal void ObserveDeath(ImmortalProbeRecord record, Pawn pawn, PlanetTile deathTile)
    {
        if (record.Mode == EnvironmentMode.Dropped || !pawn.Dead || pawn.Discarded) return;
        if (!deathTile.Valid || !deathTile.Layer.IsRootSurface)
            deathTile = record.AnchorCaravan?.Tile ?? record.AnchorTile;
        if (!deathTile.Valid || !GenWorldClosest.TryFindClosestPassableTile(deathTile, out var tile))
        {
            Note("Death observed without a passable surface anchor.");
            return;
        }
        var site = (ImmortalDroppedSite)WorldObjectMaker.MakeWorldObject(
            DefDatabase<WorldObjectDef>.GetNamed("GU_ImmortalProbeDroppedSite"));
        site.Tile = tile;
        site.EnvId = record.EnvId;
        Find.WorldObjects.Add(site);
        record.DroppedSite = site;
        record.Mode = EnvironmentMode.Dropped;
        record.Revision++;
        Note($"Dropped {record.EnvId} at {tile}; corpse {pawn.Corpse?.GetUniqueLoadID()}.");
    }
}
