using System.Text.Json;
using System.Xml.Linq;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Cultivation;
using ProjectGu.Interface;
using RimWorld;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static string StoneAbsorptionStage => CommandValue("-guc6stones=");
    private static string StoneAbsorptionStatePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "stone-absorption.json");
    private static readonly GuEssenceQuality AbsorbedQuality = new(2, GuMinorStage.Middle);
    private static readonly GuEssenceQuality ProtectedQuality = new(3, GuMinorStage.Upper);
    private const string MissingStonePolicyPawnId = "Thing_Human2147483647";

    private sealed record StoneAbsorptionEvidence(string PawnId, string CarriedStoneId, int PhysicalStones,
        int TicksLeft, int Day, int Reserve, long[] Stock, double Practice);

    private sealed class DenyStoneAllocation : IGuCultivationResourcePolicy
    {
        public bool Allows(GuCultivationResourceUse use, Pawn actor, Thing stack, bool manual) => false;
    }

    private static void DispatchStoneAbsorption(string stage)
    {
        switch (stage)
        {
            case "exercise": Run(ExerciseStoneAbsorption, stage); break;
            case "reload": Run(VerifyStoneAbsorptionReload, stage); break;
            case "migration": Run(() => VerifyStonePolicyMigration(reload: false), stage); break;
            case "migration-reload": Run(() => VerifyStonePolicyMigration(reload: true), stage); break;
            case "visual":
                shotFolderName = "stone-absorption-screenshots";
                Directory.CreateDirectory(ShotFolder);
                visualScript = StoneAbsorptionVisual().GetEnumerator();
                break;
            default: Run(() => throw new InvalidOperationException($"Unknown stone test phase '{stage}'."), stage); break;
        }
    }

    private static void VerifyStonePolicyMigration(bool reload)
    {
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        var policy = GuStoneAbsorption.Settings;
        var pawns = PawnsFinder.All_AliveOrDead.Distinct().Where(pawn => Apertures(pawn).Any()).ToArray();
        Check(pawns.Length > 0 && policy != null && policy.TreasuryReserve == 0 && pawns.All(pawn =>
            policy.ForPawn(pawn.GetUniqueLoadID()) == GuPawnStoneSettings.Default
            && policy.SpentToday(pawn.GetUniqueLoadID(), GuStoneAbsorption.Day) == 0),
            "A save from before the stone policy starts with its default settings and empty budgets");

        var original = XDocument.Load(Path.Combine(GenFilePaths.SaveDataFolderPath, "stone-absorption-input.rws"));
        Check(!original.Descendants("guCultivationStonePolicySchema").Any(), "The historical source predates the stone policy");
        var receipt = Path.Combine(GenFilePaths.SaveDataFolderPath, "stone-absorption-migration.json");
        string[] conservation = CaptureC3Conservation();
        if (reload)
        {
            Check(conservation.SequenceEqual(JsonSerializer.Deserialize<string[]>(File.ReadAllText(receipt))),
                "Fresh-process reload kept migrated stone stacks, custody and spring resources");
        }
        else
        {
            GameDataSaveLoader.SaveGame(SaveName);
            var saved = XDocument.Load(GenFilePaths.FilePathForSavedGame(SaveName));
            Check(saved.Descendants("guCultivationStonePolicySchema").Count() == 1
                && !saved.Descendants("guCultivationStonePolicyRows").Any(),
                "The migrated save writes one versioned stone policy without unused pawn rows");
            Check(SerializedStoneStacks(original).SequenceEqual(SerializedStoneStacks(saved)),
                "Migration kept the historical stone stack IDs and counts");
            File.WriteAllText(receipt, JsonSerializer.Serialize(conservation));
        }
        AssertNoErrors(reload ? "stone-absorption-migration-reload" : "stone-absorption-migration");
    }

    private static IEnumerable<string> SerializedStoneStacks(XDocument save) => save.Descendants("def")
        .Where(definition => definition.Value == "GU_PrimevalStone" && definition.Parent.Element("id") != null)
        .Select(definition => $"{(string)definition.Parent.Element("id")}|{(int?)definition.Parent.Element("stackCount") ?? 1}")
        .Order(StringComparer.Ordinal);

    private static void ExerciseStoneAbsorption()
    {
        DebugSettings.enableStoryteller = false;
        TickUntil(() => FoundingDone, 600, "Clan founding opened the elder's aperture");
        var pawn = Clan(GuClanRole.Elder).Single();
        var aperture = Apertures(pawn).Single();
        Check(aperture.TrySetDevelopmentState(new(AbsorbedQuality.Rank, AbsorbedQuality.Stage)), "Prepared a Rank 2 Middle fixture");
        Prefs.DevMode = false;

        var workType = DefDatabase<WorkTypeDef>.GetNamed("GU_Cultivation");
        pawn.workSettings.SetPriority(workType, 0);
        var policy = GuStoneAbsorption.Settings;
        string pawnId = pawn.GetUniqueLoadID();
        Check(policy.ForPawn(pawnId) == GuPawnStoneSettings.Default, "New pawns get the default stone and spend settings");
        var stock = aperture.PrimevalEssence;
        Check(stock.TrySpend(stock.TotalUnits, default), "Prepared a low but mixed reserve");
        Check(stock.TryDeposit(new(1, GuMinorStage.Initial), IGuEssenceStock.UnitsPerEssence)
            && stock.TryDeposit(ProtectedQuality, 2 * IGuEssenceStock.UnitsPerEssence), "Prepared two mixed-rank qualities");
        int protectFrom = GuPrimevalStock.Index(ProtectedQuality);
        policy.SetForPawn(pawnId, new(true, false, 1, protectFrom, GuEssenceSpendOrder.HighestFirst));
        policy.SetForPawn(MissingStonePolicyPawnId, new(false, false, 0, -1, GuEssenceSpendOrder.LowestFirst));
        Check(aperture.TrySpendEssence(1) && !aperture.TrySpendEssence(1)
            && stock.UnitsAt(ProtectedQuality) == 2 * IGuEssenceStock.UnitsPerEssence,
            "Ordinary spending cannot draw from a protected quality");

        var cell = FindTargetCell(pawn.Map, pawn.Position, 1, 4, emptyCell: true);
        var stack = GenSpawn.Spawn(MakeStack(3), cell, pawn.Map);
        int stones = PhysicalStoneCount();
        policy.TreasuryReserve = stones;
        Check(StoneOption(pawn, stack).Label.Contains("reserve", StringComparison.OrdinalIgnoreCase),
            "The native manual option explains why the treasury reserve blocks use");
        policy.TreasuryReserve = stones - 2;
        Cultivators.CultivationResourcePolicy = new DenyStoneAllocation();
        Check(StoneOption(pawn, stack).Label.Contains("restricted", StringComparison.OrdinalIgnoreCase),
            "I8 can deny an otherwise eligible stone");
        Cultivators.CultivationResourcePolicy = null;

        OrderStoneAbsorption(pawn, stack);
        TickUntil(() => StoneWorkTicksLeft(pawn) > 0 && pawn.carryTracker.CarriedThing?.def == StoneDef,
            1000, "Native manual absorption started with one carried stone");
        Check(PhysicalStoneCount() == stones && pawn.carryTracker.CarriedThing.stackCount == 1
            && policy.SpentToday(pawnId, GuStoneAbsorption.Day) == 0, "Picking up a stone conserves inventory and budget");
        pawn.drafter.Drafted = true;
        TickUntil(() => pawn.CurJobDef != GuStoneAbsorption.JobDef, 30, "Drafting interrupted absorption");
        Check(PhysicalStoneCount() == stones && aperture.PracticeHours == 0
            && policy.SpentToday(pawnId, GuStoneAbsorption.Day) == 0, "Interrupted work charges no stone, budget or practice");
        pawn.drafter.Drafted = false;

        OrderStoneAbsorption(pawn, stack);
        int duration = GuStoneAbsorptionDef.Current.absorptionTicks;
        TickUntil(() => StoneWorkTicksLeft(pawn) > 0 && StoneWorkTicksLeft(pawn) <= duration / 2,
            1000 + duration, "The restarted job reached its timed absorption phase");
        var evidence = new StoneAbsorptionEvidence(pawnId, pawn.carryTracker.CarriedThing.GetUniqueLoadID(), stones,
            StoneWorkTicksLeft(pawn), GuStoneAbsorption.Day, policy.TreasuryReserve, ReadEssences(aperture), aperture.PracticeHours);
        File.WriteAllText(StoneAbsorptionStatePath, JsonSerializer.Serialize(evidence));
        GameDataSaveLoader.SaveGame(SaveName);
        AssertNoErrors("stone-absorption-exercise");
    }

    private static void VerifyStoneAbsorptionReload()
    {
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        var evidence = JsonSerializer.Deserialize<StoneAbsorptionEvidence>(File.ReadAllText(StoneAbsorptionStatePath));
        var pawn = Clan(GuClanRole.Elder).Single();
        var aperture = Apertures(pawn).Single();
        var policy = GuStoneAbsorption.Settings;
        var settings = policy.ForPawn(evidence.PawnId);
        Check(pawn.GetUniqueLoadID() == evidence.PawnId && pawn.carryTracker.CarriedThing?.GetUniqueLoadID() == evidence.CarriedStoneId
            && StoneWorkTicksLeft(pawn) == evidence.TicksLeft && PhysicalStoneCount() == evidence.PhysicalStones
            && ReadEssences(aperture).SequenceEqual(evidence.Stock) && aperture.PracticeHours == evidence.Practice,
            "The resumed job, held stone, stock, practice and remaining time all survived the fresh process");
        Check(GuStoneAbsorption.Day == evidence.Day && policy.TreasuryReserve == evidence.Reserve
            && settings is { Allowed: true, Automatic: false, DailyLimit: 1, SpendOrder: GuEssenceSpendOrder.HighestFirst }
            && settings.ProtectFromSlot == GuPrimevalStock.Index(ProtectedQuality)
            && policy.ForPawn(MissingStonePolicyPawnId) == GuPawnStoneSettings.Default,
            "The reserve, limits and selection persisted and the missing pawn's row was discarded");

        CheckOneStoneCommit(pawn, aperture, evidence, policy);
        var remaining = pawn.Map.listerThings.ThingsOfDef(StoneDef).First(thing => !thing.IsForbidden(pawn));
        Check(StoneOption(pawn, remaining).Label.Contains("budget", StringComparison.OrdinalIgnoreCase),
            "The daily limit blocks the next manual use after the first charge");

        var stock = aperture.PrimevalEssence;
        Check(stock.TrySpend(stock.UnitsAt(AbsorbedQuality), new(Minimum: AbsorbedQuality, Maximum: AbsorbedQuality)),
            "Prepared essence below the threshold for autonomous work while keeping protected stock");
        policy.SetForPawn(evidence.PawnId, settings with { Automatic = true, DailyLimit = 2 });
        pawn.workSettings.SetPriority(DefDatabase<WorkTypeDef>.GetNamed("GU_Cultivation"), 1);
        for (int hour = 0; hour < 24; hour++) pawn.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
        pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        int before = PhysicalStoneCount();
        TickUntil(() => policy.SpentToday(evidence.PawnId, evidence.Day) == 2,
            7000, "Native work selected and completed one autonomous absorption");
        Check(PhysicalStoneCount() == before - 1 && !GuStoneAbsorption.CanDrawFromReserve(pawn.Map, carried: false),
            "Automatic absorption consumed exactly one stone and left the configured reserve intact");
        GameDataSaveLoader.SaveGame(SaveName);
        AssertNoErrors("stone-absorption-reload");
    }

    private static void CheckOneStoneCommit(Pawn pawn, Hediff_Aperture aperture, StoneAbsorptionEvidence evidence, GuStonePolicySettings policy)
    {
        var rules = GuStoneAbsorptionDef.Current;
        int duration = rules.absorptionTicks;
        long yieldUnits = rules.YieldUnits(aperture);
        long regeneration = (long)aperture.RegenerationPerHour * (IGuEssenceStock.UnitsPerEssence / 10);
        long before = aperture.PrimevalEssence.UnitsAt(AbsorbedQuality);
        long debitTickCredit = 0;
        for (int tick = 0; tick <= evidence.TicksLeft && policy.SpentToday(evidence.PawnId, evidence.Day) == 0; tick++)
        {
            Find.TickManager.DoSingleTick();
            long after = aperture.PrimevalEssence.UnitsAt(AbsorbedQuality);
            long credit = after - before;
            if (policy.SpentToday(evidence.PawnId, evidence.Day) == 1) debitTickCredit = credit;
            else Check(credit == 0 || credit == regeneration, "Only ordinary recovery credits essence before completion");
            before = after;
        }
        Check(debitTickCredit == yieldUnits || debitTickCredit == yieldUnits + regeneration,
            "Exactly one full stone yield was deposited at the aperture's actual quality");
        Check(PhysicalStoneCount() == evidence.PhysicalStones - 1 && pawn.carryTracker.CarriedThing == null
            && policy.SpentToday(evidence.PawnId, evidence.Day) == 1 && aperture.WallNourishment == 0
            && aperture.PracticeHours == evidence.Practice + duration / 2500d
            && aperture.PrimevalEssence.UnitsAt(ProtectedQuality) == evidence.Stock[GuPrimevalStock.Index(ProtectedQuality)],
            "One commit conserved stone, practice and protected stock without granting wall progress");
    }

    private static IEnumerable<Func<bool>> StoneAbsorptionVisual()
    {
        var pawn = Clan(GuClanRole.Elder).Single();
        var aperture = Apertures(pawn).Single();
        var policy = GuStoneAbsorption.Settings;
        var evidence = JsonSerializer.Deserialize<StoneAbsorptionEvidence>(File.ReadAllText(StoneAbsorptionStatePath));
        Check(policy.SpentToday(evidence.PawnId, evidence.Day) == 2 && PhysicalStoneCount() == evidence.PhysicalStones - 2
            && policy.TreasuryReserve == evidence.Reserve,
            "The next process preserved both successful charges and the remaining treasury");
        Prefs.DevMode = false;
        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn, false, false);
        Find.CameraDriver.SetRootPosAndSize(pawn.DrawPos, 15f);
        yield return Frames(8);
        Check(pawn.GetGizmos().OfType<GuEssenceGizmo>().Count() == 1, "The selected cultivator exposes one native essence gizmo");
        foreach (var wait in Shot("01-mixed-rank-essence-gizmo")) yield return wait;
        Find.WindowStack.Add(new Dialog_GuEssencePolicy(aperture, policy));
        yield return Frames(8);
        foreach (var wait in Shot("02-essence-policy")) yield return wait;
    }

    private static int StoneWorkTicksLeft(Pawn pawn) =>
        pawn.CurJobDef == GuStoneAbsorption.JobDef ? pawn.jobs.curDriver.ticksLeftThisToil : 0;

    private static FloatMenuOption StoneOption(Pawn pawn, Thing stone) =>
        FloatMenuMakerMap.GetOptions(new List<Pawn> { pawn }, stone.TrueCenter(), out _)
            .Single(option => option.Label.StartsWith("Absorb one primeval stone", StringComparison.Ordinal)
                || option.Label.StartsWith("Cannot absorb primeval stone", StringComparison.Ordinal));

    private static void OrderStoneAbsorption(Pawn pawn, Thing stone)
    {
        var option = StoneOption(pawn, stone);
        Check(option.action != null, $"Manual stone order is available: {option.Label}");
        option.action();
        Check(pawn.CurJobDef == GuStoneAbsorption.JobDef, "The native option started the absorption job");
    }
}
