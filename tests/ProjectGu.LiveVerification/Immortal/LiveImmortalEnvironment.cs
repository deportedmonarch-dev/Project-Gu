using System.Diagnostics;
using System.Text.Json;
using ProjectGu.Immortal;
using RimWorld;
using RimWorld.Planet;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private const string PlacedRoute = "placed-route";
    private const int FixtureCargo = 19;
    private sealed record EnvironmentCensus(string Land, string Owner, string Hauler, string Visitor, int Home, int Interior, string Address);

    private static string EnvironmentCensusPath => Path.Combine(GenFilePaths.SaveDataFolderPath, "immortal-environment.json");

    private static void PrepareImmortalEnvironment()
    {
        DebugSettings.enableStoryteller = false;
        var home = Find.CurrentMap;
        var colonists = home.mapPawns.FreeColonistsSpawned.Take(4).ToList();
        while (colonists.Count < 4)
        {
            var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
            var cell = home.AllCells.First(cell => GuImmortalEnvironments.CanBuildEndpoint(home, cell));
            GenSpawn.Spawn(pawn, cell, home);
            colonists.Add(pawn);
        }
        var owner = colonists[0];
        var visitor = colonists[1];
        var hauler = colonists[3];
        var directory = GuImmortalEnvironments.Instance;
        IGuImmortalTransfers transfers = directory;
        var baseline = SampleEnvironmentTicks();
        foreach (var pawn in colonists.Take(3)) GuImmortalDevelopment.GiveBlessedLand(pawn);
        Prefs.DevMode = false;
        GuImmortalDevelopment.GiveBlessedLand(hauler);
        Check(directory.FindOwnedBy(hauler) == null, "The development action cannot grant a land in ordinary gameplay.");
        var loaded = SampleEnvironmentTicks();
        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "immortal-environment-cost.json"),
            JsonSerializer.Serialize(new { baseline, loaded }));

        var land = (GuImmortalEnvironmentRecord)directory.FindOwnedBy(owner);
        var inside = land.LiveMap;
        var abstractLand = directory.FindOwnedBy(colonists[2]);
        Check(land.Representation == GuImmortalRepresentation.Loaded && loaded.Maps == baseline.Maps + 2
            && abstractLand.Representation == GuImmortalRepresentation.Abstract && !abstractLand.Address.HasValue,
            "The development action creates two loaded lands and an abstract third land.");
        var anchor = Near(home, owner.Position, 1.5f);
        var returnPoint = new GuImmortalMapAnchor(home, anchor);
        var arrival = Near(inside, inside.Center, 8);
        GuImmortalEntrance Entrance(string route) => new(route, returnPoint.Location, arrival);
        var refused = transfers.OpenEntrance(new("abstract"), abstractLand.Id, colonists[2], Entrance("abstract"));
        Check(refused.Status == GuImmortalOperationStatus.Refused && refused.Reason.Contains("loaded-land slot"),
            "The abstract land refuses entry with the loaded-land allowance explanation.");

        GuImmortalRemoteView.Open(land, inside);
        Check(Find.CurrentMap == inside && owner.Map == home, "Remote viewing changes the map view without moving the owner.");
        Current.Game.CurrentMap = home;
        RequireTransfer(transfers.OpenEntrance(new("carried-open"), land.Id, owner, Entrance("carried")));
        var carried = land.Routes.Single();
        var blocked = transfers.Cross(new("owner-blocked"), land.Id, carried.Id, GuImmortalCrossingDirection.Inbound, owner);
        Check(blocked.Status == GuImmortalOperationStatus.Refused && owner.Map == home,
            "The owner cannot enter through a carried aperture.");

        var steel = ThingMaker.MakeThing(ThingDefOf.Steel);
        steel.stackCount = FixtureCargo;
        GenSpawn.Spawn(steel, Near(home, hauler.Position, 8), home);
        Check(hauler.carryTracker.MaxStackSpaceEver(steel.def) >= FixtureCargo, "The fixture cargo fits in one haul.");
        carried.Outside.Order(hauler, steel);
        AdvanceEnvironmentUntil(() => hauler.Map == inside, 5000, "The native haul job crosses the carried entrance.");
        Check(inside.listerThings.ThingsOfDef(ThingDefOf.Steel).Sum(stack => stack.stackCount) == FixtureCargo
            && owner.Map == home, "The complete cargo passes while the owner stays outside.");
        Order(hauler, carried.Inside, "Leave blessed land", job: false);
        AdvanceEnvironmentUntil(() => hauler.Map == home, 5000, "The colonist leaves through the ordinary job.");
        RequireTransfer(transfers.CloseEntrance(new("carried-close"), land.Id, owner, carried.Id));
        Check(land.OpenEntrances.Count == 0 && carried.Inside.Destroyed && carried.Outside.Destroyed,
            "Closing the entrance removes both physical endpoints.");

        anchor = Near(home, owner.Position, 1.5f);
        returnPoint = new(home, anchor);
        RequireTransfer(transfers.Place(new("place"), land.Id, owner, returnPoint.Location));
        RequireTransfer(transfers.Place(new("place"), land.Id, owner, returnPoint.Location));
        Check(land.Placement.Kind == GuImmortalPlacementKind.Placed && land.Placement.Site == home.Tile
            && land.Address == inside.Tile && land.Address != home.Tile
            && Find.WorldObjects.AllWorldObjects.OfType<GuImmortalPlacedSite>().Count() == 1,
            "Placement has one world marker and preserves the hidden map address, even on replay.");
        // The haul above drops its cargo beside the first inside endpoint, so the earlier arrival cell may now
        // hold steel; choose a currently clear inside cell (the game correctly refuses an occupied one).
        arrival = Near(inside, inside.Center, 8);
        RequireTransfer(transfers.OpenEntrance(new("placed-open"), land.Id, owner, Entrance(PlacedRoute)));
        var placed = land.Routes.Single();
        Order(owner, placed.Outside, "Enter blessed land", job: false);
        AdvanceEnvironmentUntil(() => owner.Map == inside, 5000, "The owner enters only after placement.");
        Order(owner, placed.Inside, "Leave blessed land", job: false);
        AdvanceEnvironmentUntil(() => owner.Map == home, 5000, "The placed owner can leave normally.");
        Order(owner, placed.Outside, "Enter blessed land", job: false);
        AdvanceEnvironmentUntil(() => owner.Map == inside, 5000, "The placed owner can reenter.");
        Order(hauler, placed.Outside, "Enter blessed land", job: false);
        AdvanceEnvironmentUntil(() => hauler.Map == inside, 5000, "A companion can enter the placed land.");
        Order(visitor, placed.Outside, "Enter blessed land", job: false);
        AdvanceEnvironmentUntil(() => visitor.Map == inside, 5000, "Another visitor can stay in the land during retraction.");

        VerifyEnvironmentLocation(owner, inside);
        VerifyEnvironmentLocation(hauler, inside);
        VerifyEnvironmentLocation(visitor, inside);
        File.WriteAllText(EnvironmentCensusPath, JsonSerializer.Serialize(new EnvironmentCensus(
            land.Id.Value, owner.GetUniqueLoadID(), hauler.GetUniqueLoadID(), visitor.GetUniqueLoadID(),
            home.uniqueID, inside.uniqueID, land.Address.ToString())));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyImmortalEnvironmentReload()
    {
        Prefs.DevMode = false;
        var census = ReadEnvironmentCensus();
        var directory = GuImmortalEnvironments.Instance;
        var land = directory.Record(new(census.Land));
        IGuImmortalTransfers transfers = directory;
        var owner = land.Owner;
        var inside = land.LiveMap;
        var home = Find.Maps.Single(map => map.uniqueID == census.Home);
        var hauler = inside.mapPawns.AllPawnsSpawned.Single(pawn => pawn.GetUniqueLoadID() == census.Hauler);
        var visitor = inside.mapPawns.AllPawnsSpawned.Single(pawn => pawn.GetUniqueLoadID() == census.Visitor);
        Check(owner.GetUniqueLoadID() == census.Owner && inside.uniqueID == census.Interior
            && land.Address.ToString() == census.Address && land.OpenEntrances.Single().Id == PlacedRoute,
            "The loaded land preserves its owner, hidden map and live physical route.");
        VerifyEnvironmentLocation(owner, inside);
        VerifyEnvironmentLocation(hauler, inside);

        var anchor = land.PlacementAnchor.Location;
        RequireTransfer(transfers.Place(new("place"), land.Id, owner, anchor));
        Check(transfers.Place(new("place"), land.Id, hauler, anchor).Status == GuImmortalOperationStatus.Refused,
            "Replaying a stored operation works after reload and conflicting reuse is refused.");
        RequireTransfer(transfers.Retract(new("retract"), land.Id, owner, new[] { hauler }));
        RequireTransfer(transfers.Retract(new("retract"), land.Id, owner, new[] { hauler }));
        VerifyEnvironmentLocation(owner, home);
        VerifyEnvironmentLocation(hauler, home);
        VerifyEnvironmentLocation(visitor, inside);
        Check(land.Placement.Kind == GuImmortalPlacementKind.Carried && land.OpenEntrances.Count == 0
            && land.Address.ToString() == census.Address && land.LiveMap == inside
            && !Find.WorldObjects.AllWorldObjects.OfType<GuImmortalPlacedSite>().Any()
            && inside.listerThings.ThingsOfDef(ThingDefOf.Steel).Sum(stack => stack.stackCount) == FixtureCargo,
            "Retraction removes the external site and preserves the same land and all cargo.");
        GameDataSaveLoader.SaveGame("immortal-retracted");
    }

    private static EnvironmentCensus ReadEnvironmentCensus() =>
        JsonSerializer.Deserialize<EnvironmentCensus>(File.ReadAllText(EnvironmentCensusPath));

    private static void VerifyImmortalRetractionReload()
    {
        Prefs.DevMode = false;
        var census = ReadEnvironmentCensus();
        var directory = GuImmortalEnvironments.Instance;
        var land = directory.Record(new(census.Land));
        var home = Find.Maps.Single(map => map.uniqueID == census.Home);
        var hauler = home.mapPawns.AllPawnsSpawned.Single(pawn => pawn.GetUniqueLoadID() == census.Hauler);
        VerifyEnvironmentLocation(land.Owner, home);
        VerifyEnvironmentLocation(hauler, home);
        var visitor = land.LiveMap.mapPawns.AllPawnsSpawned.Single(pawn => pawn.GetUniqueLoadID() == census.Visitor);
        VerifyEnvironmentLocation(visitor, land.LiveMap);
        Check(land.LiveMap?.uniqueID == census.Interior && land.Address.ToString() == census.Address
            && land.Placement.Kind == GuImmortalPlacementKind.Carried && land.OpenEntrances.Count == 0
            && land.LiveMap.listerThings.ThingsOfDef(ThingDefOf.Steel).Sum(stack => stack.stackCount) == FixtureCargo
            && !Find.WorldObjects.AllWorldObjects.OfType<GuImmortalPlacedSite>().Any(),
            "The retracted land remains carried with its map and full cargo after a fresh-process load.");
        RequireTransfer(directory.Retract(new("retract"), land.Id, land.Owner, new[] { hauler }));
        var colonists = Find.Maps.SelectMany(map => map.mapPawns.FreeColonistsSpawned).ToArray();
        int locationViolations = colonists.GroupBy(pawn => pawn.GetUniqueLoadID()).Count(group => group.Count() != 1)
            + colonists.Count(pawn => pawn.IsWorldPawn() || pawn.holdingOwner != pawn.Map?.spawnedThings);
        Check(locationViolations == 0, "The final colony census finds zero physical location violations.");
        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "immortal-location-census.json"),
            JsonSerializer.Serialize(new { colonists = colonists.Length, locationViolations }));
    }

    private static IntVec3 Near(Map map, IntVec3 center, float radius) =>
        GenRadial.RadialCellsAround(center, radius, true)
            .First(cell => GuImmortalEnvironments.CanBuildEndpoint(map, cell));

    private static void RequireTransfer(GuImmortalOperationResult result) =>
        Check(result.Status == GuImmortalOperationStatus.Committed, result.Reason ?? "The transfer committed.");

    private static void VerifyEnvironmentLocation(Pawn pawn, Map map)
    {
        Check(pawn.Spawned && pawn.Map == map && !pawn.IsWorldPawn()
            && Find.Maps.Count(level => level.mapPawns.AllPawnsSpawned.Contains(pawn)) == 1
            // RimWorld 1.7 holds every spawned thing in its map's spawnedThings (Thing.SpawnSetup), so the only
            // acceptable holder is the pawn's own map, not none.
            && pawn.holdingOwner == map.spawnedThings, $"{pawn.LabelShort} has exactly one physical location (spawned {pawn.Spawned}, "
            + $"map {pawn.Map?.uniqueID.ToString() ?? "none"} expected {map.uniqueID}, world pawn {pawn.IsWorldPawn()}, "
            + $"spawned on {Find.Maps.Count(level => level.mapPawns.AllPawnsSpawned.Contains(pawn))} maps, "
            + $"held by {pawn.holdingOwner?.Owner?.GetType().Name ?? "nothing"}, job {pawn.CurJobDef?.defName ?? "none"}).");
    }

    private static void AdvanceEnvironmentUntil(Func<bool> done, int limit, string message)
    {
        for (int i = 0; i < limit && !done(); i++) Find.TickManager.DoSingleTick();
        Check(done(), message);
    }

    private sealed record EnvironmentCost(int Maps, int Ticks, double MeanMs, double P95Ms, long AllocatedBytes);

    private static EnvironmentCost SampleEnvironmentTicks()
    {
        for (int i = 0; i < 600; i++) Find.TickManager.DoSingleTick();
        var samples = new double[1800];
        long allocatedBefore = GC.GetTotalAllocatedBytes(true);
        for (int i = 0; i < samples.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            Find.TickManager.DoSingleTick();
            samples[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        long allocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
        Array.Sort(samples);
        return new(Find.Maps.Count, samples.Length, samples.Average(), samples[(int)(samples.Length * 0.95) - 1], allocated);
    }
}
