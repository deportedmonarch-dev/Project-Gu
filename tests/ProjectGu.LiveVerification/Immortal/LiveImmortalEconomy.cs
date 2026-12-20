using System.Text.Json;
using System.Xml.Linq;
using HarmonyLib;
using ProjectGu.Cultivation;
using ProjectGu.Immortal;
using RimWorld;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private const string EssenceReservation = "fixture-essence-hold";
    private const long ImmortalEssenceUnit = IGuEssenceStock.UnitsPerEssence;
    private static string ImmortalEconomyCensus => Path.Combine(GenFilePaths.SaveDataFolderPath, "immortal-economy.json");

    private sealed record EconomySnapshot(string Land, GuImmortalRepresentation Representation, int Watermark,
        double Progress, long Stock, long Available, long Accrued, long Overflow);
    private sealed record SpringSnapshot(GuProductionPath Path, int Watermark, double Progress,
        int Reserve, int Stored, int Produced, long Lost);
    private sealed record EconomyCensus(EconomySnapshot Essence, SpringSnapshot Spring, GuImmortalClock Clock);

    private static void PrepareImmortalEconomy()
    {
        Find.TickManager.DebugSetTicksGame((GenTicks.TicksGame / 250 + 1) * 250 + 10);
        var lands = CreateEconomyFixtureLands(new(2267, GuImmortalGrade.Medium, 0.5, 2), provisionSpring: true);
        int now = GenTicks.TicksGame + GenDate.TicksPerDay * 31 + GenDate.TicksPerDay / 4;
        Find.TickManager.DebugSetTicksGame(now);
        foreach (var land in lands)
        {
            Check(land.Clock == new GuImmortalClock(2, 2d * (GenDate.TicksPerDay * 31 + GenDate.TicksPerDay / 4), now),
                "Loaded and abstract lands count the same elapsed internal time at twice the outside rate.");
            Check(GuImmortalEnvironments.SettleEconomy(land, now, out var reason), reason);
            var essence = land.EssenceProduction;
            // 62.5 internal cycles at the approved rate. ABC-14: the bead reserve is uncapped, so all 62 whole beads are kept (the
            // former 60-bead cap stored 60 and recorded 2 as overflow) and the half cycle carries forward.
            Check(essence.TotalUnits == 62 * ImmortalEssenceUnit && essence.LifetimeAccrued == 62 * ImmortalEssenceUnit
                && essence.LifetimeOverflow == 0 && essence.CapacityUnits == GuImmortalEssenceProduction.Uncapped
                && Math.Abs(essence.ReadState().FractionalCycles - 0.5) < 1e-9,
                $"Loaded and abstract lands accrue the same uncapped stock and partial cycle while their owners are outside (stock {essence.TotalUnits}, accrued {essence.LifetimeAccrued}, overflow {essence.LifetimeOverflow}).");
            Check(essence.TryReserve(EssenceReservation, ImmortalEssenceUnit, default), "Reserve one fixture essence unit.");
            bool loaded = land.Representation == GuImmortalRepresentation.Loaded;
            if (loaded)
            {
                Check(land.Spring.LifetimeProduced == 0, "Abstract settlement does not advance the loaded spring.");
                land.Spring.Anchor.TryGetComp<CompGuBlessedLandSpring>().CompTickRare();
            }
            var spring = SnapshotSpring(land);
            Check(spring.Path == (loaded ? GuProductionPath.Native : GuProductionPath.Settlement)
                && spring.Watermark == now && Math.Abs(spring.Progress - 0.25) < 1e-9
                && spring.Reserve == 9 && spring.Stored == 12 && spring.Produced == 31 && spring.Lost == 19,
                "Both paths pay one reserve per timed stone, record overflow and retain a partial cycle.");
        }

        File.WriteAllText(ImmortalEconomyCensus, JsonSerializer.Serialize(
            lands.Select(land => new EconomyCensus(SnapshotEconomy(land), SnapshotSpring(land), land.Clock))));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyImmortalEconomyReload()
    {
        var directory = GuImmortalEnvironments.Instance;
        var saved = JsonSerializer.Deserialize<EconomyCensus[]>(File.ReadAllText(ImmortalEconomyCensus));
        foreach (var expected in saved)
        {
            var land = directory.Record(new(expected.Essence.Land));
            Check(land != null && SnapshotEconomy(land) == expected.Essence,
                "The fresh process restores the stock, reserved essence, partial cycle, watermark and lost output.");
            Check(land.Clock == expected.Clock, "Fresh load restores the elapsed internal clock.");
            Check(GuImmortalEnvironments.SettleEconomy(land, expected.Essence.Watermark, out var reason)
                && SnapshotEconomy(land) == expected.Essence, reason ?? "Replaying the saved watermark changes nothing.");
            Check(SnapshotSpring(land) == expected.Spring
                && (land.Spring.Anchor?.Spawned == true) == (land.Representation == GuImmortalRepresentation.Loaded),
                "Fresh load and replay preserve the spring ledger and only one live anchor.");
        }

        var abstractLand = directory.Records.Single(land => land.Representation == GuImmortalRepresentation.Abstract);
        Check(GuImmortalEnvironments.SettleEconomy(abstractLand, GenTicks.TicksGame, out var settleReason), settleReason);
        var before = SnapshotEconomy(abstractLand);
        var clockBefore = abstractLand.Clock;
        var springBefore = SnapshotSpring(abstractLand);
        directory.LoadedAllowance = 2;
        VerifyRejectedSpringMaterialization(directory, abstractLand, springBefore);
        Check(directory.TryMaterialize(abstractLand, out var refusal), refusal);
        Check(SnapshotEconomy(abstractLand) == before with { Representation = GuImmortalRepresentation.Loaded },
            "Materialization preserves the accounting and does not credit output twice.");
        Check(abstractLand.Clock == clockBefore, "Materialization preserves the elapsed internal clock.");
        Check(SnapshotSpring(abstractLand) == springBefore with { Path = GuProductionPath.Native },
            "Materialization changes the spring path at the settled watermark and keeps fractional progress.");
        VerifyBlessedSpringHarvest(abstractLand);
    }

    private static Thing rejectedSpringAnchor;

    private static void VerifyRejectedSpringMaterialization(GuImmortalEnvironments directory,
        GuImmortalEnvironmentRecord land, SpringSnapshot before)
    {
        var harmony = new Harmony("projectgu.priority0test.immortal-spring-rollback");
        var activate = AccessTools.DeclaredMethod(typeof(GuBlessedLandSpring), nameof(GuBlessedLandSpring.TryActivateNative));
        rejectedSpringAnchor = null;
        harmony.Patch(activate, prefix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(RejectSpringActivation)));
        try
        {
            Check(!directory.TryMaterialize(land, out _), "An exception during spring activation rejects materialization.");
            Check(rejectedSpringAnchor is { Destroyed: true } && land.Spring.Anchor == null && land.LiveMap == null
                && land.Representation == GuImmortalRepresentation.Abstract && SnapshotSpring(land) == before,
                "Rollback destroys the provisional anchor, clears its binding and preserves abstract production.");
        }
        finally
        {
            harmony.Unpatch(activate, HarmonyPatchType.Prefix, harmony.Id);
            rejectedSpringAnchor = null;
        }
    }

    private static void RejectSpringActivation(GuBlessedLandSpring __instance)
    {
        rejectedSpringAnchor = __instance.Anchor;
        throw new InvalidOperationException("Fixture failure after attaching the blessed land spring.");
    }

    private static void VerifyBlessedSpringHarvest(GuImmortalEnvironmentRecord land)
    {
        var spring = land.Spring;
        var anchor = spring.Anchor;
        Check(anchor is { Spawned: true } && anchor.Map == land.LiveMap && spring.StoredStones == 12,
            "Materialization binds the physical spring to its original ledger and stored stones.");
        var worker = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        var map = anchor.Map;
        var workingCell = anchor.OccupiedRect().ExpandedBy(1).EdgeCells.First(cell =>
            cell.Standable(map) && cell.GetThingList(map).Count == 0);
        GenSpawn.Spawn(worker, workingCell, map);
        OrderBlessedSpringHarvest(anchor, worker);
        AdvanceEnvironmentUntil(() => spring.StoredStones == 0, 1000, "The worker harvested the twelve paid stones.");

        var def = DefDatabase<ThingDef>.GetNamed("GU_PrimevalStone");
        int physical = map.listerThings.ThingsOfDef(def).Sum(thing => thing.stackCount);
        Check(physical == 12 && spring.Reserve == 9 && spring.LifetimeProduced == 31,
            "Harvest delivers native haulable stacks and debits only undelivered output, with no second reserve charge.");

        // Let the newly materialized spring run through a native rare tick with enough elapsed time for its remaining qi.
        int later = GenTicks.TicksGame + GenDate.TicksPerDay * 10;
        Find.TickManager.DebugSetTicksGame(later);
        AdvanceEnvironmentUntil(() => spring.Reserve == 0, 500, "The loaded spring depleted its remaining reserve on a native tick.");
        Check(spring.StoredStones == 9 && spring.LifetimeProduced == 40 && spring.LostStones == 19
            && spring.ReadState().FractionalCycles == 0,
            "The loaded spring restocks after harvest, conserves the finite reserve and discards unfunded time.");
    }

    private static void OrderBlessedSpringHarvest(Thing anchor, Pawn worker)
    {
        var option = anchor.TryGetComp<CompGuBlessedLandSpring>().CompFloatMenuOptions(worker)
            .SingleOrDefault(entry => entry.Label == "Harvest primeval stones");
        Check(option?.action != null, "A standing colony worker can order the native harvest job.");
        option.action();
    }

    private static void PrepareLegacyImmortalEconomy()
    {
        var lands = CreateEconomyFixtureLands(new(2268, GuImmortalGrade.Low, 1, 2), provisionSpring: true);
        var loaded = lands.Single(land => land.Representation == GuImmortalRepresentation.Loaded);
        var owner = loaded.Owner;
        var anchor = new GuImmortalMapAnchor(owner.Map, Near(owner.Map, owner.Position, 1.5f));
        RequireTransfer(GuImmortalEnvironments.Instance.Place(new("legacy-economy-place"), loaded.Id, owner, anchor.Location));
        int firstStoneTick = GenTicks.TicksGame + GenDate.TicksPerDay / 2 + 1;
        Find.TickManager.DebugSetTicksGame(firstStoneTick);
        foreach (var land in lands)
        {
            Check(GuImmortalEnvironments.SettleEconomy(land, firstStoneTick, out var reason), reason);
            land.Spring.Anchor?.TryGetComp<CompGuBlessedLandSpring>().CompTickRare();
            Check(land.Spring.Reserve == 19 && land.Spring.StoredStones == 1,
                "Prepare a paid stone in each pre-clock spring ledger.");
        }
        int saveTick = (GenTicks.TicksGame / GenDate.TicksPerDay + 5) * GenDate.TicksPerDay + 10;
        Find.TickManager.DebugSetTicksGame(saveTick);
        File.WriteAllText(ImmortalEconomyCensus, JsonSerializer.Serialize(saveTick));
        GameDataSaveLoader.SaveGame(SaveName);

        // Simulate missing B1 essence and the original spring ledger using a disposable generated save.
        string path = GenFilePaths.FilePathForSavedGame(SaveName);
        var fixture = XDocument.Load(path);
        var children = fixture.Descendants("guImmortalEssenceProduction").ToArray();
        Check(children.Length == lands.Length, "The generated fixture has an essence child per land to remove.");
        foreach (var child in children) child.Remove();
        var springs = fixture.Descendants("guImmortalSpring").ToArray();
        Check(springs.Length == lands.Length, "The generated fixture has a spring ledger per land.");
        string[] timingKeys = ["guImmortalSpringProductionInitialized", "guImmortalSpringProductionPath",
            "guImmortalSpringWatermark", "guImmortalSpringRevision", "guImmortalSpringProgress",
            "guImmortalSpringTimeRatio", "guImmortalSpringCyclesPerInternalTick"];
        foreach (var spring in springs)
            foreach (string key in timingKeys)
                spring.Element(key)?.Remove();
        foreach (string key in new[] { "guImmortalLastKnownTile", "guImmortalDroppedTile", "guImmortalFormerOwner", "guImmortalSealed", "guImmortalUnplaced" })
            foreach (var node in fixture.Descendants(key).ToArray())
                node.Remove();
        fixture.Save(path);
    }

    private static void VerifyLegacyImmortalEconomy()
    {
        int loadTick = JsonSerializer.Deserialize<int>(File.ReadAllText(ImmortalEconomyCensus));
        var lands = GuImmortalEnvironments.Instance.Records;
        Check(lands.Count == 2, "The B1-shaped fixture retained both blessed lands.");
        foreach (var land in lands)
        {
            Check(land.Owner is { Dead: false } && !land.IsOwnerless && !land.IsSealed && land.FormerOwnerId == null
                && land.Placement.Kind == (land.LiveMap != null ? GuImmortalPlacementKind.Placed : GuImmortalPlacementKind.Carried),
                "Before I-1f, placed and carried saves restore their original ownership and placement.");
            var initialized = SnapshotEconomy(land);
            Check(initialized.Watermark == loadTick && initialized.Stock == 0 && initialized.Progress == 0
                && initialized.Accrued == 0 && initialized.Overflow == 0,
                "The missing essence ledger initializes at the saved tick with no retroactive essence.");
            var spring = SnapshotSpring(land);
            Check(spring.Watermark == loadTick && spring.Progress == 0 && spring.Reserve == 19
                && spring.Stored == 1 && spring.Produced == 1 && spring.Lost == 0
                && spring.Path == (land.Representation == GuImmortalRepresentation.Loaded
                    ? GuProductionPath.Native : GuProductionPath.Settlement),
                "The pre-clock spring retains its paid stone and starts timed production at the saved tick.");
            Check(GuImmortalEnvironments.SettleEconomy(land, loadTick + GenDate.TicksPerDay, out var reason), reason);
            var advanced = SnapshotEconomy(land);
            Check(advanced.Stock == 2 * ImmortalEssenceUnit && advanced.Accrued == advanced.Stock && advanced.Overflow == 0,
                "After migration, one outside day produces two internal days of ordinary accrual.");
            if (spring.Path == GuProductionPath.Settlement)
                Check(land.Spring.Reserve == 17 && land.Spring.StoredStones == 3,
                    "The migrated abstract spring produces two more paid stones in one outside day.");
        }
    }

    private static GuImmortalEnvironmentRecord[] CreateEconomyFixtureLands(GuImmortalFormation formation, bool provisionSpring = false)
    {
        Find.TickManager.Pause();
        DebugSettings.enableStoryteller = false;
        var directory = GuImmortalEnvironments.Instance;
        directory.LoadedAllowance = 1;
        var owners = Find.CurrentMap.mapPawns.FreeColonistsSpawned.OrderBy(pawn => pawn.thingIDNumber).Take(2).ToArray();
        Check(owners.Length == 2, "The immortal economy fixture has two surface colonists.");
        var economy = DefDatabase<GuImmortalEconomyDef>.GetNamed("GU_ImmortalEconomy");
        Func<GuImmortalGrade, int> reserveProvider = provisionSpring ? economy.ProvisionalSpringReserve : null;
        foreach (var owner in owners)
            Check(directory.TryCreate(owner, formation, reserveProvider, out _, out var reason), reason);
        var lands = directory.Records.ToArray();
        Check(lands.Select(land => land.Representation).SequenceEqual([GuImmortalRepresentation.Loaded, GuImmortalRepresentation.Abstract]),
            "The fixture includes one loaded land and one abstract land.");
        return lands;
    }

    private static EconomySnapshot SnapshotEconomy(GuImmortalEnvironmentRecord land)
    {
        var essence = land.EssenceProduction;
        var state = essence.ReadState();
        return new(land.Id.Value, land.Representation, state.SettledThroughOutsideTick, state.FractionalCycles,
            essence.TotalUnits, essence.UnitsAt(GuImmortalEssenceProduction.GreenGrape, includeReserved: false),
            essence.LifetimeAccrued, essence.LifetimeOverflow);
    }

    private static SpringSnapshot SnapshotSpring(GuImmortalEnvironmentRecord land)
    {
        var spring = land.Spring;
        var state = spring.ReadState();
        return new(state.Path, state.SettledThroughOutsideTick, state.FractionalCycles,
            spring.Reserve, spring.StoredStones, spring.LifetimeProduced, spring.LostStones);
    }
}
