using ProjectGu.Immortal;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static IEnumerable<Func<bool>> ImmortalEconomyVisual()
    {
        Find.TickManager.Pause();
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        var directory = GuImmortalEnvironments.Instance;
        var land = directory.Records.Single(entry => entry.Representation == GuImmortalRepresentation.Loaded);
        var abstractLand = directory.Records.Single(entry => entry.Representation == GuImmortalRepresentation.Abstract);
        var owner = land.Owner;
        var home = owner.Map;
        DismissEconomyNamingPrompts(home);
        var map = land.LiveMap;
        var spring = land.Spring.Anchor;
        var outside = new GuImmortalMapAnchor(home, Near(home, owner.Position, 1.5f));
        var entrance = new GuImmortalEntrance("economy-visual", outside.Location, Near(map, spring.Position, 5f));
        RequireTransfer(directory.Place(new("economy-place"), land.Id, owner, outside.Location));
        RequireTransfer(directory.OpenEntrance(new("economy-open"), land.Id, owner, entrance));
        var route = land.Routes.Single();
        route.Outside.Order(owner);
        AdvanceEnvironmentUntil(() => owner.Map == map, 2000, "The owner enters the loaded blessed land through the native job.");
        Check(land.EssenceProduction.ReadState().SettledThroughOutsideTick == GenTicks.TicksGame,
            "Entry settles essence through the crossing tick.");
        VerifyInsideEconomy(land, abstractLand, owner);

        int noon = 12 * GenDate.TicksPerHour;
        int wait = (noon - GenLocalDate.DayTick(home) + GenDate.TicksPerDay) % GenDate.TicksPerDay;
        Find.TickManager.DebugSetTicksGame(GenTicks.TicksGame + wait);
        foreach (var view in new[] { map, home })
        {
            view.weatherManager.TransitionTo(WeatherDefOf.Clear);
            view.weatherManager.curWeatherAge = (int)WeatherManager.TransitionTicks;
        }
        foreach (var frame in CaptureEconomySelection("spring", spring)) yield return frame;

        int ready = land.Spring.StoredStones;
        Check(ready == 12, "The loaded spring has twelve paid stones ready to harvest.");
        OrderBlessedSpringHarvest(spring, owner);
        AdvanceEnvironmentUntil(() => land.Spring.StoredStones == 0, 1000, "The owner harvests the spring.");
        var stoneDef = DefDatabase<ThingDef>.GetNamed("GU_PrimevalStone");
        var stones = map.listerThings.ThingsOfDef(stoneDef).Single();
        Check(stones.stackCount == ready, "Harvest places the full paid output on the map.");
        foreach (var frame in CaptureEconomySelection("harvest", stones)) yield return frame;

        int initialSurfaceStones = home.listerThings.ThingsOfDef(stoneDef).Sum(stack => stack.stackCount);
        route.Inside.Order(owner, stones);
        AdvanceEnvironmentUntil(() => owner.Map == home, 2000, "The owner hauls the harvested stones through the open entrance.");
        Check(map.listerThings.ThingsOfDef(stoneDef).Count == 0
            && home.listerThings.ThingsOfDef(stoneDef).Sum(stack => stack.stackCount) == initialSurfaceStones + ready,
            "Crossing conserves the harvested output.");
        var delivered = home.listerThings.ThingsOfDef(stoneDef)
            .Single(stack => stack.Position.AdjacentTo8WayOrInside(owner.Position) && stack.stackCount == ready);
        var storage = GenRadial.RadialCellsAround(route.Outside.Position, 5f, false)
            .First(cell => cell.InBounds(home) && cell.Standable(home) && cell.GetThingList(home).Count == 0
                && home.zoneManager.ZoneAt(cell) == null);
        var stockpile = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, home.zoneManager);
        home.zoneManager.RegisterZone(stockpile);
        stockpile.AddCell(storage);
        stockpile.GetStoreSettings().filter.SetAllow(stoneDef, true);
        owner.jobs.TryTakeOrderedJob(HaulAIUtility.HaulToCellStorageJob(owner, delivered, storage, true), JobTag.Misc);
        AdvanceEnvironmentUntil(() => storage.GetThingList(home).Any(thing => thing.def == stoneDef && thing.stackCount == ready),
            2000, "The native haul job deposits the stones in surface storage.");
        var storedStones = storage.GetThingList(home).Single(thing => thing.def == stoneDef && thing.stackCount == ready);
        foreach (var frame in CaptureEconomySelection("storage", storedStones)) yield return frame;

        Find.TickManager.DebugSetTicksGame(GenTicks.TicksGame + 1);
        GuImmortalRemoteView.Inspect(land);
        Check(Find.WindowStack.IsOpen<Dialog_MessageBox>()
            && land.EssenceProduction.ReadState().SettledThroughOutsideTick == GenTicks.TicksGame,
            "The land overview settles and displays the immortal essence stock.");
        foreach (var frame in CaptureSpringScreen("immortal-economy-essence")) yield return frame;

        foreach (string view in new[] { "spring", "harvest", "storage", "essence" })
        {
            string file = Path.Combine(GenFilePaths.SaveDataFolderPath, $"immortal-economy-{view}.png");
            int deadline = Time.frameCount + 600;
            yield return () => Time.frameCount >= deadline || new FileInfo(file) is { Exists: true, Length: > 0 };
            Check(new FileInfo(file) is { Exists: true, Length: > 0 }, $"Captured the economy {view}.");
        }
    }

    private static void DismissEconomyNamingPrompts(Map home)
    {
        if (!Faction.OfPlayer.HasName) Faction.OfPlayer.Name = "Economy test faction";
        if (home.Parent is Settlement { namedByPlayer: false } settlement)
            NamePlayerSettlementDialogUtility.Named(settlement, "Economy test settlement");

        var windows = Find.WindowStack;
        windows.TryRemove(typeof(Dialog_NamePlayerFactionAndSettlement), doCloseSound: false);
        windows.TryRemove(typeof(Dialog_NamePlayerFaction), doCloseSound: false);
        windows.TryRemove(typeof(Dialog_NamePlayerSettlement), doCloseSound: false);
    }

    private static IEnumerable<Func<bool>> CaptureEconomySelection(string view, Thing target)
    {
        CameraJumper.TryJumpAndSelect(target, CameraJumper.MovementMode.Cut);
        Find.CameraDriver.SetRootPosAndSize(target.DrawPos, 13f);
        yield return Frames(30);
        Check(Find.CurrentMap == target.Map && Find.Selector.IsSelected(target),
            $"The economy {view} capture shows the selected object on its map.");
        foreach (var frame in CaptureSpringScreen($"immortal-economy-{view}", settleFrames: 0)) yield return frame;
    }

    private static void VerifyInsideEconomy(GuImmortalEnvironmentRecord land, GuImmortalEnvironmentRecord abstractLand, Pawn owner)
    {
        var map = land.LiveMap;
        var cell = Near(map, owner.Position, 4f);
        var crop = (Plant)GenSpawn.Spawn(ThingDef.Named("Plant_Rice"), cell, map);
        int cropAge = crop.Age;
        long pawnAge = owner.ageTracker.AgeBiologicalTicks;
        float biologicalRate = owner.ageTracker.BiologicalTicksPerTick;
        int start = GenTicks.TicksGame;
        Check(GuImmortalEnvironments.SettleEconomy(abstractLand, start, out var reason), reason);
        long loadedBefore = land.EssenceProduction.LifetimeOverflow;
        long abstractBefore = abstractLand.EssenceProduction.LifetimeOverflow;
        var clockBefore = land.Clock;
        const int nativeTicks = 4000;
        for (int tick = 0; tick < nativeTicks; tick++) Find.TickManager.DoSingleTick();
        Check(GenTicks.TicksGame == start + nativeTicks && crop.Age - cropAge == nativeTicks
            && Math.Abs(owner.ageTracker.AgeBiologicalTicks - pawnAge - nativeTicks * biologicalRate) < 32f,
            "The interior crop and pawn keep native tick cadence under a 2× production clock.");
        Find.TickManager.DebugSetTicksGame(start + GenDate.TicksPerDay);
        foreach (var record in new[] { land, abstractLand })
            Check(GuImmortalEnvironments.SettleEconomy(record, GenTicks.TicksGame, out reason), reason);
        Check(owner.Map == map && abstractLand.Owner.Map != map
            && land.EssenceProduction.LifetimeOverflow - loadedBefore == 2 * ImmortalEssenceUnit
            && abstractLand.EssenceProduction.LifetimeOverflow - abstractBefore == 2 * ImmortalEssenceUnit
            && land.Clock.InternalElapsedTicks - clockBefore.InternalElapsedTicks == 2 * GenDate.TicksPerDay,
            "The loaded land with its owner inside and the abstract land both accrue two essence over one outside day.");
    }
}
