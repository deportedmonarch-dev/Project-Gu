using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HarmonyLib;
using ProjectGu;
using ProjectGu.Immortal;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static string ImmortalDeathCensus => Path.Combine(GenFilePaths.SaveDataFolderPath, "immortal-death.json");

    private sealed record DeathContents(GuImmortalRepresentation Representation, string Address, int? Map, string Terrain, string Pawns, string Goods, string Gu,
        string Credits, string DaoMarks, GuImmortalClock Clock, double Condition, EconomySnapshot Essence, SpringSnapshot Spring);

    private sealed record DeathRow(string Scenario, string Land, string FormerOwner, bool Sealed,
        GuImmortalPlacementKind Placement, string Site, string Marker, string Routes, bool Letter, DeathContents Contents);

    private static void PrepareImmortalDeath()
    {
        Find.TickManager.Pause();
        DebugSettings.enableStoryteller = false;
        var home = Find.CurrentMap;
        var directory = GuImmortalEnvironments.Instance;
        directory.LoadedAllowance = 4;
        var rows = new List<DeathRow>();
        var neighbors = new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(home.Tile, neighbors);
        var caravanTile = neighbors.FirstOrDefault(tile => !Find.WorldObjects.AnyWorldObjectAt(tile) && Find.WorldPathGrid.Passable(tile),
            PlanetTile.Invalid);
        Check(caravanTile.Valid, "The fixture needs an unoccupied, passable tile beside the colony for caravan cases.");

        var insideOwner = SpawnDeathColonist(home);
        var insideLand = CreateDeathLand(directory, insideOwner, "placed-inside");
        var insideRoute = OpenDeathEntrance(directory, insideLand, place: true);
        RequireTransfer(directory.Cross(new("death-owner-enter"), insideLand.Id, insideRoute.Id,
            GuImmortalCrossingDirection.Inbound, insideOwner));
        var visitor = SpawnDeathColonist(insideLand.LiveMap, insideRoute.Inside.Position);
        var animal = PawnGenerator.GeneratePawn(PawnKindDef.Named("Muffalo"));
        GenSpawn.Spawn(animal, Near(insideLand.LiveMap, insideRoute.Inside.Position, 1.5f), insideLand.LiveMap);
        PrepareDeathContents(insideLand, visitor);
        DeathContents before = ReadDeathContents(insideLand, insideOwner);
        var marker = insideLand.PlacedSite;
        KillDeathOwner(directory, insideLand, insideOwner);
        Check(insideLand.PlacedSite == marker && insideRoute.IsOpen(insideLand) && before == ReadDeathContents(insideLand),
            "Death inside preserves the existing marker, route and everything inside except the deceased owner.");
        rows.Add(CheckDeathCase("placed-inside", insideLand, insideOwner, home.Tile, visible: true));

        var outsideOwner = SpawnDeathColonist(home);
        var outsideLand = CreateDeathLand(directory, outsideOwner, "placed-outside");
        OpenDeathEntrance(directory, outsideLand, place: true);
        marker = outsideLand.PlacedSite;
        outsideOwner.DeSpawn();
        var away = CaravanMaker.MakeCaravan([outsideOwner], outsideOwner.Faction, caravanTile, true);
        Check(away.Spawned && outsideOwner.Tile == caravanTile, "The placed owner is outside at a different tile.");
        KillDeathOwner(directory, outsideLand, outsideOwner);
        Check(outsideLand.PlacedSite == marker, "A death away from the colony cannot relocate a rooted land.");
        rows.Add(CheckDeathCase("placed-outside", outsideLand, outsideOwner, home.Tile, visible: true));

        var openOwner = SpawnDeathColonist(home);
        var openLand = CreateDeathLand(directory, openOwner, "carried-open");
        var openRoute = OpenDeathEntrance(directory, openLand, place: false);
        KillDeathOwner(directory, openLand, openOwner);
        Check(openRoute.IsOpen(openLand), "A carried land keeps its live entrance on death.");
        rows.Add(CheckDeathCase("carried-open", openLand, openOwner, home.Tile, visible: true));

        var closedOwner = SpawnDeathColonist(home);
        var closedLand = CreateDeathLand(directory, closedOwner, "carried-closed");
        Check(closedLand.LiveMap != null && closedLand.Routes.Count == 0,
            "A loaded carried land can have both entrance endpoints closed.");
        KillDeathOwner(directory, closedLand, closedOwner);
        rows.Add(CheckDeathCase("carried-closed", closedLand, closedOwner, home.Tile, visible: true));

        var caravanOwner = SpawnDeathColonist(home);
        var caravanLand = CreateDeathLand(directory, caravanOwner, "caravan");
        caravanOwner.DeSpawn();
        var caravan = CaravanMaker.MakeCaravan([caravanOwner], caravanOwner.Faction, home.Tile, true);
        caravan.Tile = caravanTile;
        Check(caravanLand.LastKnownTile == home.Tile && caravanOwner.Tile == caravanTile,
            "The caravan death can distinguish current geography from the saved departure tile.");
        KillDeathOwner(directory, caravanLand, caravanOwner);
        rows.Add(CheckDeathCase("caravan", caravanLand, caravanOwner, caravanTile, visible: true));

        var fallbackOwner = SpawnDeathColonist(home);
        var fallbackLand = CreateDeathLand(directory, fallbackOwner, "last-known");
        fallbackOwner.DeSpawn();
        var formerCaravan = CaravanMaker.MakeCaravan([fallbackOwner], fallbackOwner.Faction, caravanTile, true);
        formerCaravan.RemovePawn(fallbackOwner);
        formerCaravan.Destroy();
        Check(!fallbackOwner.Tile.Valid && fallbackLand.LastKnownTile == caravanTile,
            "Leaving a caravan records its latest tile before the owner becomes unlocated.");
        KillDeathOwner(directory, fallbackLand, fallbackOwner);
        rows.Add(CheckDeathCase("last-known", fallbackLand, fallbackOwner, caravanTile, visible: true));

        var unlocatedOwner = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        Find.WorldPawns.PassToWorld(unlocatedOwner, PawnDiscardDecideMode.KeepForever);
        unlocatedOwner.SetFactionDirect(Faction.OfPlayer);
        var unplacedLand = CreateDeathLand(directory, unlocatedOwner, "unplaced");
        Check(unlocatedOwner.Faction == Faction.OfPlayer && !directory.CurrentGeographicTile(unlocatedOwner).Valid
            && !unplacedLand.LastKnownTile.Valid, "The player owner has never had a known location.");
        KillDeathOwner(directory, unplacedLand, unlocatedOwner);
        rows.Add(CheckDeathCase("unplaced", unplacedLand, unlocatedOwner, PlanetTile.Invalid, visible: true));

        var unknownOwner = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfAncients);
        unknownOwner.SetFactionDirect(Faction.OfAncients);
        CaravanMaker.MakeCaravan([unknownOwner], unknownOwner.Faction, caravanTile, true);
        var unknownLand = CreateDeathLand(directory, unknownOwner, "unknown");
        KillDeathOwner(directory, unknownLand, unknownOwner);
        rows.Add(CheckDeathCase("unknown", unknownLand, unknownOwner, caravanTile, visible: false));

        var witness = SpawnDeathColonist(home);
        var witnessedOwner = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfAncients);
        witnessedOwner.SetFactionDirect(Faction.OfAncients);
        GenSpawn.Spawn(witnessedOwner, Near(home, witness.Position, 1.5f), home);
        var witnessedLand = CreateDeathLand(directory, witnessedOwner, "witnessed");
        KillDeathOwner(directory, witnessedLand, witnessedOwner);
        rows.Add(CheckDeathCase("witnessed", witnessedLand, witnessedOwner, home.Tile, visible: true));

        File.WriteAllText(ImmortalDeathCensus, JsonSerializer.Serialize(rows));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyImmortalDeathReload()
    {
        Find.TickManager.Pause();
        DebugSettings.enableStoryteller = false;
        var directory = GuImmortalEnvironments.Instance;
        var rows = ReadDeathRows();
        foreach (var saved in rows)
        {
            var land = directory.Record(new(saved.Land));
            Check(land != null && land.IsOwnerless && land.Owner == null && SnapshotDeath(saved.Scenario, land) == saved,
                $"Fresh reload preserves all recorded state for {saved.Scenario}.");
        }

        var inside = directory.Record(new(rows.Single(row => row.Scenario == "placed-inside").Land));
        var route = inside.Routes.Single();
        var outsider = SpawnDeathColonist(route.Outside.Map, route.Outside.Position);
        var denied = directory.Cross(new("death-reenter"), inside.Id, route.Id, GuImmortalCrossingDirection.Inbound, outsider);
        Check(denied.Status == GuImmortalOperationStatus.Refused && denied.Reason.Contains("sealed") && outsider.Map == route.Outside.Map,
            "A visitor cannot enter a sealed land.");

        var animal = inside.LiveMap.mapPawns.AllPawnsSpawned.Single(pawn => pawn.RaceProps.Animal);
        RequireTransfer(directory.Cross(new("death-animal-exit"), inside.Id, route.Id, GuImmortalCrossingDirection.Outbound, animal));
        Check(animal.Map == route.Outside.Map, "An existing animal can leave.");
        var occupant = inside.LiveMap.mapPawns.FreeColonistsSpawned.Single();
        route.Inside.Order(occupant);
        AdvanceEnvironmentUntil(() => occupant.Map == route.Outside.Map, 2000, "An existing colonist can leave using the native exit job.");
        Check(route.IsOpen(inside), "The last exit remains intact after the occupants have left.");

        int now = GenTicks.TicksGame + GenDate.TicksPerDay;
        Find.TickManager.DebugSetTicksGame(now);
        Check(GuImmortalEnvironments.SettleEconomy(inside, now, out var reason), reason);
        inside.Spring.Anchor.TryGetComp<CompGuBlessedLandSpring>().CompTickRare();
        Check(inside.EssenceProduction.TotalUnits > 0 && inside.Spring.StoredStones > 0,
            "An ownerless sealed land continues native spring production and essence settlement.");
        var unplaced = directory.Record(new(rows.Single(row => row.Scenario == "unplaced").Land));
        Check(GuImmortalEnvironments.SettleEconomy(unplaced, now, out reason) && unplaced.EssenceProduction.TotalUnits > 0
            && unplaced.Representation == GuImmortalRepresentation.Abstract, reason ?? "Unplaced abstract land still settles.");
    }

    private static IEnumerable<Func<bool>> ImmortalDeathVisual()
    {
        Find.TickManager.Pause();
        Prefs.DevMode = false;
        var row = ReadDeathRows().Single(entry => entry.Scenario == "placed-inside");
        var land = GuImmortalEnvironments.Instance.Record(new(row.Land));
        var letter = DeathLetter(land);
        Check(letter != null, "The death letter is available after reload.");
        var outside = land.Routes.Single().Outside;
        CameraJumper.TryJumpAndSelect(outside, CameraJumper.MovementMode.Cut);
        Find.CameraDriver.SetRootPosAndSize(outside.DrawPos, 15f);
        var viewer = SpawnDeathColonist(outside.Map, outside.Position);
        Find.WindowStack.Add(new FloatMenu(outside.GetFloatMenuOptions(viewer).ToList()));
        foreach (var frame in CaptureSpringScreen("immortal-death-entrance")) yield return frame;
        Find.WindowStack.TryRemove(typeof(FloatMenu), doCloseSound: false);

        letter.OpenLetter();
        foreach (var frame in CaptureSpringScreen("immortal-death-letter")) yield return frame;
        Find.WindowStack.TryRemove(typeof(Dialog_NodeTreeWithFactionInfo), doCloseSound: false);

        CameraJumper.TryJumpAndSelect(land.Routes.Single().Inside, CameraJumper.MovementMode.Cut);
        var map = land.LiveMap;
        int noon = 12 * GenDate.TicksPerHour;
        int wait = (noon - GenLocalDate.DayTick(map) + GenDate.TicksPerDay) % GenDate.TicksPerDay;
        Find.TickManager.DebugSetTicksGame(GenTicks.TicksGame + wait);
        map.weatherManager.TransitionTo(WeatherDefOf.Clear);
        map.weatherManager.curWeatherAge = (int)WeatherManager.TransitionTicks;
        Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(), 17f);
        foreach (var frame in CaptureSpringScreen("immortal-death-interior")) yield return frame;

        letter.Choices.First().action();
        Check(Find.WindowStack.IsOpen<Dialog_MessageBox>(), "The letter links to the ownerless land's overview.");
        foreach (var frame in CaptureSpringScreen("immortal-death-ownership")) yield return frame;

        foreach (string view in new[] { "entrance", "letter", "interior", "ownership" })
        {
            string file = Path.Combine(GenFilePaths.SaveDataFolderPath, $"immortal-death-{view}.png");
            int deadline = Time.frameCount + 600;
            yield return () => Time.frameCount >= deadline || new FileInfo(file) is { Exists: true, Length: > 0 };
            Check(new FileInfo(file) is { Exists: true, Length: > 0 }, $"Captured death continuity {view}.");
        }
    }

    private static GuImmortalEnvironmentRecord CreateDeathLand(GuImmortalEnvironments directory, Pawn owner, string scenario)
    {
        var economy = DefDatabase<GuImmortalEconomyDef>.GetNamed("GU_ImmortalEconomy");
        var formation = new GuImmortalFormation(GenText.StableStringHash(scenario), GuImmortalGrade.Low, 1, 2);
        Check(directory.TryCreate(owner, formation, economy.ProvisionalSpringReserve, out var land, out var reason), reason);
        return (GuImmortalEnvironmentRecord)land;
    }

    private static Pawn SpawnDeathColonist(Map map, IntVec3? closeTo = null)
    {
        var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        pawn.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(pawn, Near(map, closeTo ?? map.Center, closeTo.HasValue ? 1.5f : 14f), map);
        return pawn;
    }

    private static GuImmortalRoute OpenDeathEntrance(GuImmortalEnvironments directory, GuImmortalEnvironmentRecord land, bool place)
    {
        var owner = land.Owner;
        var surface = owner.Map;
        var outside = GenRadial.RadialCellsAround(owner.Position, 14f, false)
            .Where(cell => GuImmortalEnvironments.CanBuildEndpoint(surface, cell))
            .SelectMany(cell => GenRadial.RadialCellsAround(cell, 1.5f, false)
                .Where(neighbor => neighbor == owner.Position || GuImmortalEnvironments.CanBuildEndpoint(surface, neighbor))
                .Select(neighbor => (Entrance: cell, Owner: neighbor)))
            .First();
        if (owner.Position != outside.Owner)
        {
            owner.DeSpawn();
            GenSpawn.Spawn(owner, outside.Owner, surface);
        }
        var anchor = new GuImmortalMapAnchor(surface, outside.Entrance);
        if (place) RequireTransfer(directory.Place(new($"{land.Id.Value}-place"), land.Id, owner, anchor.Location));
        var entrance = new GuImmortalEntrance("death-route", anchor.Location, Near(land.LiveMap, land.LiveMap.Center, 14f));
        RequireTransfer(directory.OpenEntrance(new($"{land.Id.Value}-open"), land.Id, owner, entrance));
        return land.Routes.Single();
    }

    private static void PrepareDeathContents(GuImmortalEnvironmentRecord land, Pawn neighbor)
    {
        var map = land.LiveMap;
        var wall = ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.WoodLog);
        GenSpawn.Spawn(wall, Near(map, map.Center + new IntVec3(6, 0, 4), 3f), map);
        var crop = (Plant)GenSpawn.Spawn(ThingDef.Named("Plant_Rice"), Near(map, map.Center + new IntVec3(5, 0, 4), 3f), map);
        crop.Growth = 0.35f;
        var cargo = ThingMaker.MakeThing(ThingDefOf.Steel);
        cargo.stackCount = 23;
        GenSpawn.Spawn(cargo, Near(map, map.Center + new IntVec3(4, 0, 4), 3f), map);
        SpawnGroundGu(neighbor);
        var marks = (Dictionary<string, long>)AccessTools.Field(typeof(GuImmortalEnvironmentRecord), "daoMarks").GetValue(land);
        marks.Add("fixture-wood", 23);
    }

    private static void KillDeathOwner(GuImmortalEnvironments directory, GuImmortalEnvironmentRecord land, Pawn owner)
    {
        int published = 0;
        void Changed(GuImmortalEnvironmentChange change)
        {
            if (change.Environment == land.Id && change.Kind == GuImmortalEnvironmentChangeKind.OwnerChanged) published++;
        }

        directory.Changed += Changed;
        try { owner.Kill(null); }
        finally { directory.Changed -= Changed; }
        Check(owner.Dead && land.IsOwnerless && land.IsSealed && published == 1 && directory.FindOwnedBy(owner) == null,
            "Exactly one committed death transition removes current ownership and seals entry.");
    }

    private static DeathRow CheckDeathCase(string scenario, GuImmortalEnvironmentRecord land, Pawn owner, PlanetTile tile, bool visible)
    {
        var placement = land.Placement;
        Check(land.FormerOwnerId == owner.GetUniqueLoadID(),
            $"Death case {scenario} retains the former owner's ID ({land.FormerOwnerId} expected {owner.GetUniqueLoadID()}).");
        Check(tile.Valid ? placement.Kind == GuImmortalPlacementKind.Placed && placement.Site is { } site && site == tile
                : placement.Kind == GuImmortalPlacementKind.Unplaced && !placement.Site.HasValue,
            $"Death case {scenario} resolves placement ({placement.Kind}, tile {placement.Site?.ToString() ?? "none"}, expected {tile}).");
        Check((land.PlacedSite != null) == (visible && tile.Valid),
            $"Death case {scenario} has the expected world marker (present: {land.PlacedSite != null}).");
        Check((DeathLetter(land) != null) == visible,
            $"Death case {scenario} has the expected death letter (former owner faction: {owner.Faction}).");
        return SnapshotDeath(scenario, land);
    }

    private static DeathRow[] ReadDeathRows() => JsonSerializer.Deserialize<DeathRow[]>(File.ReadAllText(ImmortalDeathCensus));

    private static GuImmortalLandDroppedLetter DeathLetter(GuImmortalEnvironmentRecord land) =>
        Find.LetterStack.LettersListForReading.OfType<GuImmortalLandDroppedLetter>().SingleOrDefault(letter => letter.EnvironmentId == land.Id);

    private static DeathRow SnapshotDeath(string scenario, GuImmortalEnvironmentRecord land) => new(
        scenario, land.Id.Value, land.FormerOwnerId, land.IsSealed, land.Placement.Kind, land.Placement.Site?.ToString(),
        land.PlacedSite?.GetUniqueLoadID(), string.Join("|", land.Routes.Where(route => route.IsOpen(land))
            .Select(route => $"{route.Id}/{route.Outside.ThingID}/{route.Inside.ThingID}")), DeathLetter(land) != null, ReadDeathContents(land));

    private static DeathContents ReadDeathContents(GuImmortalEnvironmentRecord land, Pawn exclude = null)
    {
        var map = land.LiveMap;
        string terrain = map == null ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            string.Join("|", map.AllCells.Select(cell => cell.GetTerrain(map).defName)))));
        string pawns = map == null ? null : string.Join("|", map.mapPawns.AllPawnsSpawned.Where(pawn => pawn != exclude && !pawn.Dead)
            .Select(pawn => $"{pawn.ThingID}/{pawn.Position}").OrderBy(entry => entry, StringComparer.Ordinal));
        string goods = map == null ? null : string.Join("|", map.listerThings.AllThings
            .Where(thing => thing.def == ThingDefOf.Wall || thing.def == ThingDefOf.Steel || thing is Plant)
            .Select(thing => $"{thing.ThingID}/{thing.Position}/{thing.stackCount}/{(thing as Plant)?.Growth:R}")
            .OrderBy(entry => entry, StringComparer.Ordinal));
        string gu = map == null ? null : string.Join("|", map.listerThings.AllThings.OfType<Thing_GuDormantProjection>()
            .Select(thing => JsonSerializer.Serialize(HaulSnapshot(IndividualRegistry.Resolve(thing), thing))));
        return new(land.Representation, land.Address?.ToString(), map?.uniqueID, terrain, pawns, goods, gu,
            JsonSerializer.Serialize(land.Ledger.ResourceCredits), JsonSerializer.Serialize(land.DaoMarks), land.Clock,
            land.Condition, SnapshotEconomy(land), SnapshotSpring(land));
    }
}
