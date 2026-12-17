using System.Text.Json;
using System.Xml.Linq;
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

    private static void PrepareImmortalEconomy()
    {
        Find.TickManager.DebugSetTicksGame((GenTicks.TicksGame / 250 + 1) * 250 + 10);
        var lands = CreateEconomyFixtureLands(new(2267, GuImmortalGrade.Medium, 0.5, 2), provisionSpring: true);
        int now = GenTicks.TicksGame + GenDate.TicksPerDay * 31 + GenDate.TicksPerDay / 4;
        Find.TickManager.DebugSetTicksGame(now);
        foreach (var land in lands)
        {
            Check(GuImmortalEnvironments.SettleEconomy(land, now, out var reason), reason);
            var essence = land.EssenceProduction;
            Check(essence.TotalUnits == 60 * ImmortalEssenceUnit && essence.LifetimeAccrued == 60 * ImmortalEssenceUnit
                && essence.LifetimeOverflow == 2 * ImmortalEssenceUnit
                && Math.Abs(essence.ReadState().FractionalCycles - 0.5) < 1e-9,
                "Loaded and abstract lands accrue the same stock, overflow and partial cycle while their owners are outside.");
            Check(essence.TryReserve(EssenceReservation, ImmortalEssenceUnit, default), "Reserve one fixture essence unit.");
            Check(land.Spring.TryRecordOutput(3), "Prepare paid spring output for the native harvest fixture.");
        }

        File.WriteAllText(ImmortalEconomyCensus, JsonSerializer.Serialize(lands.Select(SnapshotEconomy)));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyImmortalEconomyReload()
    {
        var directory = GuImmortalEnvironments.Instance;
        var saved = JsonSerializer.Deserialize<EconomySnapshot[]>(File.ReadAllText(ImmortalEconomyCensus));
        foreach (var expected in saved)
        {
            var land = directory.Record(new(expected.Land));
            Check(land != null && SnapshotEconomy(land) == expected,
                "The fresh process restores the stock, reserved essence, partial cycle, watermark and lost output.");
            Check(GuImmortalEnvironments.SettleEconomy(land, expected.Watermark, out var reason)
                && SnapshotEconomy(land) == expected, reason ?? "Replaying the saved watermark changes nothing.");
            Check(land.Spring.Reserve == 37 && land.Spring.StoredStones == 3 && land.Spring.LifetimeProduced == 3
                && (land.Spring.Anchor?.Spawned == true) == (land.Representation == GuImmortalRepresentation.Loaded),
                "Fresh load preserves the seeded spring reserve, paid stones and only one live anchor.");
        }

        var abstractLand = directory.Records.Single(land => land.Representation == GuImmortalRepresentation.Abstract);
        Check(GuImmortalEnvironments.SettleEconomy(abstractLand, GenTicks.TicksGame, out var settleReason), settleReason);
        var before = SnapshotEconomy(abstractLand);
        directory.LoadedAllowance = 2;
        Check(directory.TryMaterialize(abstractLand, out var refusal), refusal);
        Check(SnapshotEconomy(abstractLand) == before with { Representation = GuImmortalRepresentation.Loaded },
            "Materialization preserves the accounting and does not credit output twice.");
        VerifyBlessedSpringHarvest(abstractLand);
    }

    private static void VerifyBlessedSpringHarvest(GuImmortalEnvironmentRecord land)
    {
        var spring = land.Spring;
        var anchor = spring.Anchor;
        Check(anchor is { Spawned: true } && anchor.Map == land.LiveMap && spring.StoredStones == 3,
            "Materialization binds the physical spring to its original ledger and stored stones.");
        var worker = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        var map = anchor.Map;
        var workingCell = anchor.OccupiedRect().ExpandedBy(1).EdgeCells.First(cell =>
            cell.Standable(map) && cell.GetThingList(map).Count == 0);
        GenSpawn.Spawn(worker, workingCell, map);
        var option = anchor.TryGetComp<CompGuBlessedLandSpring>().CompFloatMenuOptions(worker)
            .SingleOrDefault(entry => entry.Label == "Harvest primeval stones");
        Check(option?.action != null, "A standing colony worker can order the native harvest job.");
        option.action();
        AdvanceEnvironmentUntil(() => spring.StoredStones == 0, 1000, "The worker harvested the three paid stones.");

        var def = DefDatabase<ThingDef>.GetNamed("GU_PrimevalStone");
        int physical = map.listerThings.ThingsOfDef(def).Sum(thing => thing.stackCount);
        Check(physical == 3 && spring.Reserve == 37 && spring.LifetimeProduced == 3,
            "Harvest delivers native haulable stacks and debits only undelivered output, with no second reserve charge.");
    }

    private static void PrepareLegacyImmortalEconomy()
    {
        var lands = CreateEconomyFixtureLands(new(2268, GuImmortalGrade.Low, 1, 2));
        int saveTick = (GenTicks.TicksGame / GenDate.TicksPerDay + 5) * GenDate.TicksPerDay + 10;
        Find.TickManager.DebugSetTicksGame(saveTick);
        File.WriteAllText(ImmortalEconomyCensus, JsonSerializer.Serialize(saveTick));
        GameDataSaveLoader.SaveGame(SaveName);

        // The archived pre-B1 save has no lands. Remove only the economy children from this generated disposable fixture.
        string path = GenFilePaths.FilePathForSavedGame(SaveName);
        var fixture = XDocument.Load(path);
        var children = fixture.Descendants("guImmortalEssenceProduction").ToArray();
        Check(children.Length == lands.Length, "The generated fixture has an essence child per land to remove.");
        foreach (var child in children) child.Remove();
        fixture.Save(path);
    }

    private static void VerifyLegacyImmortalEconomy()
    {
        int loadTick = JsonSerializer.Deserialize<int>(File.ReadAllText(ImmortalEconomyCensus));
        var lands = GuImmortalEnvironments.Instance.Records;
        Check(lands.Count == 2, "The B1-shaped fixture retained both blessed lands.");
        foreach (var land in lands)
        {
            var initialized = SnapshotEconomy(land);
            Check(initialized.Watermark == loadTick && initialized.Stock == 0 && initialized.Progress == 0
                && initialized.Accrued == 0 && initialized.Overflow == 0,
                "The missing essence ledger initializes at the saved tick with no retroactive essence.");
            Check(GuImmortalEnvironments.SettleEconomy(land, loadTick + GenDate.TicksPerDay, out var reason), reason);
            var advanced = SnapshotEconomy(land);
            Check(advanced.Stock == 2 * ImmortalEssenceUnit && advanced.Accrued == advanced.Stock && advanced.Overflow == 0,
                "After migration, one outside day produces two internal days of ordinary accrual.");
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
}
