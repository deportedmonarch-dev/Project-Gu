using System.Text.Json;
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
        Find.TickManager.Pause();
        DebugSettings.enableStoryteller = false;
        var directory = GuImmortalEnvironments.Instance;
        directory.LoadedAllowance = 1;
        var owners = Find.CurrentMap.mapPawns.FreeColonistsSpawned.OrderBy(pawn => pawn.thingIDNumber).Take(2).ToArray();
        Check(owners.Length == 2, "The immortal economy fixture has two surface colonists.");
        var formation = new GuImmortalFormation(2267, GuImmortalGrade.Medium, 0.5, 2);
        foreach (var owner in owners)
            Check(directory.TryCreate(owner, formation, out _, out var reason), reason);
        var lands = directory.Records.ToArray();
        Check(lands.Select(land => land.Representation).SequenceEqual([GuImmortalRepresentation.Loaded, GuImmortalRepresentation.Abstract]),
            "The fixture includes one loaded land and one abstract land.");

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
        }

        var abstractLand = directory.Records.Single(land => land.Representation == GuImmortalRepresentation.Abstract);
        var before = SnapshotEconomy(abstractLand);
        directory.LoadedAllowance = 2;
        Check(directory.TryMaterialize(abstractLand, out var refusal), refusal);
        Check(SnapshotEconomy(abstractLand) == before with { Representation = GuImmortalRepresentation.Loaded },
            "Materialization preserves the accounting and does not credit output twice.");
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
