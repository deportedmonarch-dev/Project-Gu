using ProjectGu.Clan;
using ProjectGu.Domain;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace ProjectGu.Verification.Immortal;

internal static class LiveImmortalGate
{
    private const string Save = "autostart";
    internal static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal static void Run(ImmortalProbeComponent component)
    {
        string stage = ImmortalProbeComponent.Stage;
        Begin();
        try
        {
            Require(ImmortalGuards.Installed, "Immortal lifecycle patches installed.");
            if (stage.StartsWith("perf-prepare-", StringComparison.Ordinal)) ImmortalMeasure.Prepare(component, stage.Split('-')[2]);
            else if (stage is "held-gu" or "held-gu-reload")
            {
                ImmortalLift.ObserveHeldGu(component, stage);
                if (stage == "held-gu") SaveCheckpoint(stage);
            }
            else Exercise(component, stage);
            Finish(CheckNativeErrors(stage));
        }
        catch (Exception error) { Finish($"FAIL {stage} {error}"); }
    }

    internal static void Begin()
    {
        StageTiming.Record("playing");
        StageTiming.Record("test.start");
        Find.TickManager.Pause();
        DebugSettings.enableStoryteller = false;
    }

    internal static bool AdvancePerformance(IEnumerator<bool> sample)
    {
        string stage = ImmortalProbeComponent.Stage;
        try
        {
            Require(ImmortalGuards.Installed, "Immortal lifecycle patches installed.");
            if (sample.MoveNext()) return true;
            Finish(CheckNativeErrors(stage));
        }
        catch (Exception error) { Finish($"FAIL {stage} {error}"); }
        return false;
    }

    private static string CheckNativeErrors(string stage)
    {
        var error = Log.Messages.FirstOrDefault(message => message.type == LogMessageType.Error);
        Require(error == null, $"Unexpected native error: {error?.text} {error?.StackTrace}");
        return $"PASS {stage}";
    }

    private static void Finish(string result)
    {
        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "priority0-result.txt"), result);
        StageTiming.Record("test.end");
        StageTiming.Record("exitRequested");
        StageTiming.Flush();
        UnityEngine.Application.Quit();
    }

    private static void Exercise(ImmortalProbeComponent component, string stage)
    {
        var previousStage = stage switch
        {
            "associate" => null,
            "travel" => "associate",
            "preserve" => "travel",
            "preserve-reload" => "preserve",
            "travel-reload" => "preserve-reload",
            "inside-reload" => "travel-reload",
            "death-inside" or "death-outside" or "unload" => "inside-reload",
            "dropped-reload" => "death-inside",
            "outside-reload" => "death-outside",
            "final-reload" => "dropped-reload",
            "unloaded-reload" => "unload",
            "lift" => "unloaded-reload",
            "lifted-reload" => "lift",
            "restored-reload" => "lifted-reload",
            _ => throw new ArgumentException($"Unknown immortal stage {stage}.")
        };
        var before = ImmortalCensus.Take(component);
        if (previousStage != null)
        {
            ImmortalCensus.Write($"{stage}-loaded", before);
            ImmortalCensus.Compare(ImmortalCensus.Read(previousStage), before, samePlacement: true);
        }
        switch (stage)
        {
            case "associate": Associate(component); break;
            case "travel": TransferMatrix(component); Travel(component); break;
            case "preserve": Preserve(component); break;
            case "preserve-reload": BeginTravel(component); break;
            case "travel-reload": EnterTravelling(component); break;
            case "inside-reload": ExitTravelling(component); break;
            case "death-inside": KillOwner(component, true); break;
            case "death-outside": KillOwner(component, false); break;
            case "dropped-reload": Discover(component); break;
            case "outside-reload": AssertDrop(component); break;
            case "final-reload": AssertDrop(component); break;
            case "unload": Unload(component); break;
            case "unloaded-reload": ImmortalLedger.Restore(component, component.Records[0]); break;
            case "lift": Lift(component); break;
            case "lifted-reload":
                ImmortalLift.CheckThings(component, component.Records[0], capture: false);
                ImmortalLift.Restore(component, component.Records[0]);
                ImmortalLift.CheckThings(component, component.Records[0], capture: false);
                break;
            case "restored-reload": ImmortalLift.CheckThings(component, component.Records[0], capture: false, mapReloaded: true); break;
        }
        var after = ImmortalCensus.Take(component);
        ImmortalCensus.Compare(before, after, reconstructed: stage == "unloaded-reload", allowGrowth: stage is "preserve" or "travel-reload",
            expectedDeath: stage is "death-inside" or "death-outside" ? component.PawnIds[0] : null);
        ImmortalCensus.Write(stage, after);
        var savePath = SaveCheckpoint(stage);
        if (stage is "inside-reload" or "unload" or "unloaded-reload" or "lift" or "lifted-reload")
            File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, $"immortal-{stage}-save-bytes.txt"),
                new FileInfo(savePath).Length.ToString());
    }

    private static string SaveCheckpoint(string stage)
    {
        GameDataSaveLoader.SaveGame(Save);
        var savePath = GenFilePaths.FilePathForSavedGame(Save);
        File.Copy(savePath, GenFilePaths.FilePathForSavedGame($"immortal-{stage}"), overwrite: true);
        return savePath;
    }

    private static Pawn FixturePawn(ImmortalProbeComponent component, int index) =>
        (Pawn)ImmortalCensus.FindThing(component.PawnIds[index]);

    private static void Associate(ImmortalProbeComponent component)
    {
        var home = Find.CurrentMap;
        var founders = home.mapPawns.FreeColonistsSpawned.ToArray();
        var owner = founders.Single(pawn => GuClanRoles.RoleOf(pawn) == GuClanRole.Elder);
        TickUntil(() => owner.health.hediffSet.GetFirstHediffOfDef(GuWorldComponent.ApertureDef) != null,
            900, "Clan elder completed founding.");
        var others = founders.Where(pawn => pawn != owner).Take(2).ToArray();
        Require(others.Length == 2, "The clan fixture has two additional pawns.");
        component.PawnIds.AddRange(new[] { owner, others[0], others[1] }.Select(pawn => pawn.thingIDNumber));
        var command = owner.GetGizmos().OfType<Command_Action>().Single(gizmo => gizmo.defaultLabel == "Create immortal environment");
        command.action();
        var record = component.Records.Single();
        var layer = GuUndergroundAddressLayer.Resolve(Find.WorldGrid, create: false);
        Require(record.Owner == owner && record.Parent.HasMap && layer.Owns(record.Parent.Tile)
            && Find.WorldObjects.AllWorldObjects.Count(candidate => candidate.Tile == record.Parent.Tile) == 1,
            "One map and one parent are associated through the founder's cultivator ID.");
        Require(!component.TryCreate(owner, out _, out var duplicate) && duplicate.Contains("already"), duplicate);
        component.SimulateFull = true;
        try { Require(!component.TryCreate(others[0], out _, out var full) && full.Contains("budget"), full); }
        finally { component.SimulateFull = false; }
        component.Note($"Associated {record.OwnerCultivatorId}, parent {record.Parent.GetUniqueLoadID()}, terrain {record.TerrainHash}.");
    }

    private static void TransferMatrix(ImmortalProbeComponent component)
    {
        var record = component.Records.Single();
        var owner = record.Owner;
        var home = owner.Map;
        var map = record.Parent.Map;
        Require(ImmortalProbeComponent.HashTerrain(map) == record.TerrainHash, "Loaded map retained generation hash.");
        Current.Game.DeinitAndRemoveMap(map, false);
        Require(record.Parent.Map == map, "Unscoped map teardown was refused.");
        foreach (bool drafted in new[] { false, true })
        {
            owner.drafter.Drafted = drafted;
            Channel(owner, map);
            Require(owner.Drafted == drafted, "Draft state survived entry.");
            Channel(owner, home);
            Require(owner.Drafted == drafted, "Draft state survived exit.");
        }
        owner.drafter.Drafted = false;
        var anesthesia = owner.health.AddHediff(HediffDef.Named("Anesthetic"));
        Require(owner.Downed && !ImmortalTransfer.Move(owner, false, out var downed) && downed.Contains("able"),
            "An anesthetized owner was refused before transfer.");
        owner.health.RemoveHediff(anesthesia);
        Require(!owner.Downed && owner.Map == home, "Downed refusal left the owner at the surface anchor.");
        var carried = Stack(ThingDefOf.Steel, 11);
        Require(owner.carryTracker.TryStartCarry(carried), "Added a tracked carried stack.");
        var packed = Stack(ThingDefOf.Silver, 13);
        Require(owner.inventory.innerContainer.TryAdd(packed, false), "Added a tracked inventory stack.");
        if (owner.equipment.Primary == null)
            owner.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_Revolver")));
        component.ThingIds.AddRange(new[] { carried, packed, owner.equipment.Primary }.Select(thing => thing.thingIDNumber));
        var before = ImmortalCensus.Take(component);
        Channel(owner, map);
        Require(owner.carryTracker.CarriedThing == carried, "The carried stack survived entry in the carry tracker.");
        Channel(owner, home);
        Require(owner.carryTracker.CarriedThing == carried, "The carried stack survived exit in the carry tracker.");
        ImmortalCensus.Compare(before, ImmortalCensus.Take(component));
        var beforeRefusal = ImmortalCensus.Take(component);
        Require(!ImmortalTransfer.Move(owner, true, out var rollback) && owner.Map == home && rollback.Contains("source"), rollback);
        ImmortalCensus.Compare(beforeRefusal, ImmortalCensus.Take(component), samePlacement: true);
        owner.carryTracker.innerContainer.Remove(carried);
        Require(owner.inventory.innerContainer.TryAdd(carried, false), "Packed the carried stack before caravan formation.");

        ImmortalTransfer.Order(owner);
        Tick(10);
        owner.drafter.Drafted = true;
        Tick(65);
        Require(owner.Map == home, "Drafting interrupted the channel.");
        owner.drafter.Drafted = false;
        ImmortalTransfer.Order(owner);
        Tick(10);
        owner.TakeDamage(new DamageInfo(DamageDefOf.Blunt, 1f));
        Tick(65);
        Require(owner.Map == home, "Damage interrupted the channel.");
        Require(!ImmortalTransfer.Move(FixturePawn(component, 2), false, out var denied) && !string.IsNullOrEmpty(denied), denied);
        ImmortalCensus.Compare(before, ImmortalCensus.Take(component));
        component.Note("Channel matrix, draft and damage interruptions, post-despawn rollback and non-owner refusal completed.");
    }

    private static void Channel(Pawn pawn, Map expected)
    {
        var command = pawn.GetGizmos().OfType<Command_Action>().Single(gizmo =>
            gizmo.defaultLabel is "Enter immortal environment" or "Exit immortal environment");
        command.action();
        TickUntil(() => pawn.Map == expected, 75, "Channel completed on its destination map.");
    }

    private static Thing Stack(ThingDef def, int count)
    {
        var thing = ThingMaker.MakeThing(def);
        thing.stackCount = count;
        return thing;
    }

    private static void Travel(ImmortalProbeComponent component)
    {
        var caravan = BeginTravel(component);
        EnterTravelling(component);
        ExitTravelling(component);
        var record = component.Records[0];
        var owner = record.Owner;
        var companion = FixturePawn(component, 2);
        var arrival = caravan.Tile;
        var newHomeParent = SettleUtility.AddNewHome(arrival, Faction.OfPlayer);
        var secondHome = GetOrGenerateMapUtility.GetOrGenerateMap(arrival, new IntVec3(75, 1, 75), null);
        Require(secondHome.Parent == newHomeParent, "Companion's new settlement owns its surface map.");
        CaravanEnterMapUtility.Enter(caravan, secondHome, pawn => ImmortalTransfer.Landing(secondHome, secondHome.Center, pawn));
        Require(owner.Map == secondHome && companion.Map == secondHome, "Both caravan pawns settled the new map.");
        Channel(owner, record.Parent.Map);
        Channel(owner, secondHome);

        // Move the companion off the disposable anchor, then remove the exact surface map while the owner is inside.
        var home = Find.Maps.First(map => map.IsPlayerHome && map != secondHome);
        MoveFixturePawn(companion, home);
        Channel(owner, record.Parent.Map);
        secondHome.Parent.Abandon(false);
        Require(!Find.Maps.Contains(secondHome), "The disposable anchor settlement was abandoned.");
        Require(ImmortalTransfer.Move(owner, false, out var fallback), fallback);
        var sole = owner.GetCaravan();
        Require(sole != null && sole.Tile == arrival, "Missing anchor exit retained the pawn in a surface caravan.");
        Require(!ImmortalTransfer.EnterCaravan(record, sole, owner, out var refusal) && refusal.Contains("Sole-member")
            && sole.PawnsListForReading.Single() == owner, refusal);
        CaravanEnterMapUtility.Enter(sole, home, pawn => ImmortalTransfer.Landing(home, home.Center, pawn));
        Current.Game.CurrentMap = home;
        AuditGc(component);
        component.Note("New settlement entry/exit, abandoned-anchor fallback and sole-member refusal completed.");
    }

    private static Caravan BeginTravel(ImmortalProbeComponent component)
    {
        var owner = component.Records[0].Owner;
        var companion = FixturePawn(component, 2);
        Provision(owner);
        Provision(companion);
        var home = owner.Map;
        var tiles = Find.WorldGrid.Surface.Tiles.Select(tile => tile.tile)
            .Where(tile => Find.WorldGrid.ApproxDistanceInTiles(home.Tile, tile) is >= 5 and <= 8
                && !Find.WorldObjects.AnyWorldObjectAt(tile) && TileFinder.IsValidTileForNewSettlement(tile))
            .Select(tile => (Tile: tile, Distance: Find.WorldGrid.TraversalDistanceBetween(home.Tile, tile, false, 15)))
            .Where(row => row.Distance is >= 5 and <= 15).OrderBy(row => row.Distance).First();
        var caravan = CaravanExitMapUtility.ExitMapAndCreateCaravan(new[] { owner, companion }, Faction.OfPlayer,
            home.Tile, tiles.Tile, tiles.Tile, sendMessage: false);
        Require(caravan != null && caravan.pather.Moving, "Native caravan started the surface route.");
        Require(caravan.PawnsListForReading.Count == 2, "Both living travelers joined the caravan.");
        AuditGc(component);
        component.Note($"Caravan departed {home.Tile} for {tiles.Tile}, {tiles.Distance} traversable tiles.");
        return caravan;
    }

    private static void EnterTravelling(ImmortalProbeComponent component)
    {
        var record = component.Records[0];
        var owner = record.Owner;
        var caravan = owner.GetCaravan();
        Require(caravan != null && caravan.pather.Moving, "Owner's caravan is still en route.");
        TickUntil(() => !caravan.pather.Moving, 120_000, "Caravan arrived at its destination.");
        var first = caravan.Tile;
        Require(ImmortalTransfer.EnterCaravan(record, caravan, owner, out var reason), reason);
        var adjacent = new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(first, adjacent);
        var next = adjacent.First(tile => !Find.WorldObjects.AnyWorldObjectAt(tile) && TileFinder.IsValidTileForNewSettlement(tile));
        Require(caravan.pather.StartPath(next, null), "Anchor caravan moved onward.");
        TickUntil(() => caravan.Tile == next, 40_000, "Anchor caravan arrived one tile onward.");
        Require(owner.Map == record.Parent.Map && record.AnchorCaravan.Tile != first, "Environment kept the moving anchor.");
        AuditGc(component);
        component.Note($"Owner entered at {first}; the companion travelled onward to {next}.");
    }

    private static void ExitTravelling(ImmortalProbeComponent component)
    {
        var record = component.Records[0];
        var caravan = record.AnchorCaravan;
        Require(caravan != null && caravan.Tile != record.AnchorTile, "Moved caravan anchor resolved.");
        Require(ImmortalTransfer.Move(record.Owner, false, out var reason), reason);
        Require(record.Owner.GetCaravan() == caravan && caravan.PawnsListForReading.Count == 2, "Exit joined the moved caravan.");
        AuditGc(component);
    }

    private static void Preserve(ImmortalProbeComponent component)
    {
        var record = component.Records[0];
        var map = record.Parent.Map;
        map.TileInfo.PrimaryBiome = DefDatabase<BiomeDef>.GetNamed("GU_ImmortalProbeClimate");
        map.weatherManager.TransitionTo(WeatherDefOf.Clear);
        var owner = record.Owner;
        var resident = FixturePawn(component, 1);
        var discoverer = FixturePawn(component, 2);
        var home = owner.Map;
        var fixturePawns = new[] { owner, resident, discoverer };
        foreach (var pawn in fixturePawns) Provision(pawn);
        Channel(owner, map);
        MoveFixturePawn(resident, map);
        var wall = GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.WoodLog), map.Center + new IntVec3(4, 0, 4), map);
        wall.SetFactionDirect(Faction.OfPlayer);
        var cropCell = map.Center + new IntVec3(5, 0, 4);
        map.terrainGrid.SetTerrain(cropCell, TerrainDefOf.Soil);
        var crop = (Plant)GenSpawn.Spawn(ThingDef.Named("Plant_Rice"), cropCell, map);
        crop.Growth = 0.07f;
        var stack = GenSpawn.Spawn(Stack(ThingDefOf.Steel, 23), map.Center + new IntVec3(6, 0, 4), map);
        component.ThingIds.AddRange(new[] { wall, crop, stack }.Select(thing => thing.thingIDNumber));
        var dormant = SpawnGu(map, map.Center + new IntVec3(9, 0, 4));
        var registry = ImmortalProbeComponent.Registry;
        var dormantRecord = registry.Resolve(dormant);
        Require(registry.TryMakeDormant(dormant, dormantRecord.CustodyRevision, dormant.Position, out _, out var reason), reason);
        var active = SpawnGu(map, map.Center + new IntVec3(10, 0, 4));
        component.GuIds.AddRange(new[] { dormantRecord.Id, registry.Resolve(active).Id });

        var aperture = (Hediff_Aperture)owner.health.hediffSet.GetFirstHediffOfDef(GuWorldComponent.ApertureDef);
        var hostRecord = global::LiveLifecycleChecks.StoreImmortalOwnerFixture(owner, aperture);
        component.GuIds.Add(hostRecord.Id);

        var before = ImmortalCensus.Take(component);
        Channel(owner, home);
        for (int i = 0; i < 48; i++)
        {
            // Direct ticks do not run the frame update that refreshes the native sky.
            map.skyManager.SkyManagerUpdate();
            Tick(2500);
            foreach (var pawn in fixturePawns)
                Require(!pawn.Dead, $"Fixture pawn {pawn.thingIDNumber} died during preservation ({string.Join(", ", pawn.health.hediffSet.hediffs)}).");
        }
        Channel(owner, map);
        Require(resident.Map == map && !resident.Dead && crop.Growth > 0.07f,
            $"Resident and crop persisted. Growth {crop.Growth:F3}, temperature {crop.AmbientTemperature:F1}, light {crop.GrowthRateFactor_Light:F2}.");
        var after = ImmortalCensus.Take(component);
        ImmortalCensus.Compare(before, after, allowGrowth: true);
        Require(before.Gu.SequenceEqual(after.Gu), "Preservation kept all Gu placements and revisions.");
        Channel(owner, home);
        component.Note($"Two loaded days grew the crop from 0.070 to {crop.Growth:F3}.");
    }

    private static Pawn_GuWildProjection SpawnGu(Map map, IntVec3 cell)
    {
        var species = DefDatabase<GuSpeciesDef>.GetNamed("GU_DevTestSpringGu");
        Require(ImmortalProbeComponent.Registry.TrySpawnDevelopmentGu(species, map, cell, out var gu),
            "Spawned one registry-backed development Gu.");
        return gu;
    }

    private static void Provision(Pawn pawn)
    {
        Require(!pawn.Dead && !pawn.Downed, $"Fixture pawn {pawn.thingIDNumber} is ready ({string.Join(", ", pawn.health.hediffSet.hediffs)}).");
        if (pawn.needs.food != null) pawn.needs.food.CurLevelPercentage = 1f;
        if (pawn.needs.rest != null) pawn.needs.rest.CurLevelPercentage = 1f;
        Require(pawn.inventory.innerContainer.TryAdd(Stack(ThingDefOf.MealSurvivalPack, 8)), "Added disposable travel rations.");
    }

    private static void KillOwner(ImmortalProbeComponent component, bool inside)
    {
        var record = component.Records[0];
        var owner = record.Owner;
        var caravan = owner.GetCaravan();
        if (inside) Require(ImmortalTransfer.EnterCaravan(record, caravan, owner, out var reason), reason);
        var tile = caravan.Tile;
        owner.Kill(null);
        ImmortalProbeComponent.Registry.ApplyPendingEvents();
        Require(record.DroppedSite?.Tile == tile, "Dropped land used the surface anchor or caravan death tile.");
        AssertDrop(component);
        if (inside)
        {
            var resident = FixturePawn(component, 1);
            Require(ImmortalTransfer.Move(resident, false, out var reason), reason);
            Require(resident.GetCaravan()?.Tile == tile, "Resident exited via the dropped site.");
        }
    }

    private static void AssertDrop(ImmortalProbeComponent component)
    {
        var record = component.Records[0];
        Require(record.Mode == EnvironmentMode.Dropped && record.Parent.HasMap && record.Owner is { Dead: true }
            && Find.WorldObjects.AllWorldObjects.OfType<ImmortalDroppedSite>().Single() == record.DroppedSite,
            "Exactly one dropped marker retains the original environment and owner history.");
        var owner = record.Owner;
        Require(owner.Corpse != null, "The deceased owner has a retained corpse.");
        Require(ImmortalProbeComponent.Registry.Resolve(component.GuIds[2]).Custody.Kind == GuCustodyKind.DeceasedAperture,
            "Owner's aperture Gu remains in deceased custody.");
        AuditGc(component);
    }

    private static void Discover(ImmortalProbeComponent component)
    {
        AssertDrop(component);
        var record = component.Records[0];
        var site = record.DroppedSite;
        var discoverer = FixturePawn(component, 2);
        var caravan = discoverer.GetCaravan();
        Require(caravan.Tile == site.Tile && !site.TryEnter(caravan, out var refused) && !string.IsNullOrEmpty(refused),
            "Undiscovered entry was refused at the site.");
        site.GetFloatMenuOptions(caravan).Single().action();
        Require(site.TryEnter(caravan, out var reason), reason);
        Require(discoverer.Map == record.Parent.Map, "A non-owner entered the discovered land.");
        var stack = ImmortalCensus.FindThing(component.ThingIds[5]);
        stack.DeSpawn();
        Require(discoverer.inventory.innerContainer.TryAdd(stack, false), "Discoverer packed the original stack.");
        Require(ImmortalTransfer.Move(discoverer, false, out reason), reason);
        Require(discoverer.GetCaravan()?.Tile == site.Tile, "Discoverer returned to the site tile with cargo.");
        AuditGc(component);
    }

    private static void Unload(ImmortalProbeComponent component)
    {
        var record = component.Records[0];
        var resident = FixturePawn(component, 1);
        Require(!ImmortalLedger.CanUnload(record.Parent.Map), "Unload precondition refuses occupied maps.");
        var surface = Find.Maps.First(map => map.Tile.Layer.IsRootSurface);
        MoveFixturePawn(resident, surface);
        Require(component.TryCreate(resident, out var other, out var reason), reason);
        ImmortalLedger.Unload(component, record, () =>
        {
            Current.Game.DeinitAndRemoveMap(other.Parent.Map, false);
            Require(other.Parent.HasMap, "An unload token cannot remove a different environment.");
        });
        Require(component.GuIds.Take(2).All(id => ImmortalProbeComponent.Registry.Resolve(id).Custody.Kind == GuCustodyKind.WorldSite),
            "Both environment Gu moved to WorldSite custody.");
    }

    private static void Lift(ImmortalProbeComponent component)
    {
        var record = component.Records[0];
        var map = record.Parent.Map;
        var campfire = GenSpawn.Spawn(ThingDef.Named("Campfire"), map.Center + new IntVec3(9, 0, 9), map);
        var fuel = campfire.TryGetComp<CompRefuelable>();
        fuel.Refuel(7f);
        if (fuel.Fuel > 7f) fuel.ConsumeFuel(fuel.Fuel - 7f);
        Require(fuel.Fuel == 7f, "Lift fixture has a partially fueled campfire.");
        var item = GenSpawn.Spawn(ThingDef.Named("Gun_Revolver"), map.Center + new IntVec3(10, 0, 9), map);
        item.TryGetComp<CompQuality>().SetQuality(QualityCategory.Excellent, null);
        component.ThingIds.AddRange(new[] { campfire.thingIDNumber, item.thingIDNumber });
        var before = ImmortalCensus.Take(component);
        ImmortalLift.CheckThings(component, record, capture: true);
        ImmortalLift.Capture(component, record);
        ImmortalLift.CheckThings(component, record, capture: false);
        ImmortalCensus.Compare(before, ImmortalCensus.Take(component));
    }

    private static void MoveFixturePawn(Pawn pawn, Map map)
    {
        var cell = ImmortalTransfer.Landing(map, map.Center, pawn);
        if (!cell.IsValid) cell = map.AllCells.First(candidate => JobDriver_GuPocketProbeTravel.CanLand(map, candidate, pawn));
        Require(JobDriver_GuPocketProbeTravel.TryMove(pawn, map, cell, () => true, out var reason), reason);
    }

    private static void AuditGc(ImmortalProbeComponent component)
    {
        var before = ImmortalCensus.Take(component);
        Find.WorldPawns.gc.RunGC();
        ImmortalCensus.Compare(before, ImmortalCensus.Take(component));
    }

    internal static void Tick(int ticks)
    {
        for (int i = 0; i < ticks; i++) Find.TickManager.DoSingleTick();
    }

    private static void TickUntil(Func<bool> ready, int limit, string message)
    {
        for (int i = 0; i < limit && !ready(); i++) Find.TickManager.DoSingleTick();
        Require(ready(), message);
    }
}
