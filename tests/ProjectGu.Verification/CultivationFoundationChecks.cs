using System.Xml.Linq;
using ProjectGu;
using ProjectGu.Cultivation;
using ProjectGu.Interface;
using ProjectGu.Progression;
using RimWorld;
using Verse;

internal static class CultivationFoundationChecks
{
    private const long Unit = IGuEssenceStock.UnitsPerEssence;

    internal static void Run(string root)
    {
        LoadWallDef(root);
        CheckStock();
        CheckMixedRankLayers();
        CheckLadderAndPacing();
        CheckProgression();
        CheckStonePolicy();
        Console.WriteLine("PASS mortal cultivation foundation: 20 qualities, reservation and cast conservation, minor walls at every rank, pacing, and separate progression kinds.");
    }

    private static void LoadWallDef(string root)
    {
        var definition = XDocument.Load(Path.Combine(root, "Defs/GuCultivationDefs/GU_CultivationWalls.xml"))
            .Root!.Element("ProjectGu.Cultivation.GuCultivationWallDef")!;
        var walls = new GuCultivationWallDef
        {
            defName = (string)definition.Element("defName")!,
            canonInspiredPercent = (int)definition.Element("canonInspiredPercent")!,
            customMinimumPercent = (int)definition.Element("customMinimumPercent")!,
            customMaximumPercent = (int)definition.Element("customMaximumPercent")!,
            ranks = definition.Element("ranks")!.Elements("li").Select(row => new GuCultivationRankWalls
            {
                initial = (double)row.Element("initial")!,
                middle = (double)row.Element("middle")!,
                upper = (double)row.Element("upper")!
            }).ToList()
        };
        Check(!walls.ConfigErrors().Any(), "The normal wall Def is complete");
        DefDatabase<GuCultivationWallDef>.Add(walls);
    }

    private static void CheckStock()
    {
        var stock = new GuPrimevalStock(() => 20 * Unit);
        var low = new GuEssenceQuality(1, GuMinorStage.Initial);
        var high = new GuEssenceQuality(5, GuMinorStage.Peak);
        for (int slot = 0; slot < GuPrimevalStock.QualityCount; slot++)
            Check(stock.TryDeposit(GuPrimevalStock.QualityAt(slot), Unit), $"Shared capacity admitted quality slot {slot}");

        Check(!stock.TryDeposit(high, 1) && stock.TotalUnits == 20 * Unit, "All ranks share one stock limit");
        Check(stock.TryReserve("cast", Unit, new(Minimum: high)) && stock.UnitsAt(high, includeReserved: false) == 0,
            "A reservation holds exactly its eligible mixture");
        Check(!stock.TryReserve("cast", Unit, default) && !stock.TrySpend(Unit, new(Minimum: high)),
            "A reserved portion is unavailable to other payments");
        Check(stock.TrySpend(1, default) && stock.UnitsAt(low) == Unit - 1 && stock.UnitsAt(high) == Unit,
            "General payments draw the lowest quality without touching the hold");
        var original = stock.CaptureStock();
        Check(!stock.TrySpendForCast(2 * Unit, () => stock.TryReleaseReservation("cast"))
            && stock.CaptureStock().SequenceEqual(original), "Rejected cast leaves all quality amounts and holds intact");
        Check(stock.TryCommitReservation("cast") && !stock.TryCommitReservation("cast") && stock.UnitsAt(high) == 0,
            "The exact held quality is debited once");
        Check(stock.TryReserve("practice", Unit, new(GuEssenceSpendOrder.HighestFirst)) && stock.TryReleaseReservation("practice")
            && stock.TotalUnits == 19 * Unit - 1, "Releasing a hold leaves its original amount in stock");
        var legacyOverCapacity = new GuPrimevalStock(() => Unit);
        legacyOverCapacity.RestoreStock(stock.CaptureStock());
        Check(!legacyOverCapacity.TryDeposit(low, 1) && legacyOverCapacity.TotalUnits == stock.TotalUnits,
            "A stock restored over the current capacity retains its original contents");
    }

    private static void CheckLadderAndPacing()
    {
        var changedPace = new GuCultivationPacing();
        var state = new GuCultivationState(1, GuMinorStage.Initial);
        Check(changedPace.TryGetWallGoal(state, out long normal) && normal > 0, "Accelerated is the default pace");
        Check(changedPace.TrySetPace(GuCultivationPace.CanonInspired)
            && changedPace.TryGetWallGoal(state, out long slower) && slower == normal * 25, "Canon-inspired pacing uses the approved interim factor");
        Check(changedPace.TrySetPace(GuCultivationPace.Custom, 50)
            && changedPace.TryGetWallGoal(state, out long custom) && custom == normal / 2, "Custom pacing applies the selected multiplier");

        var walls = GuCultivationWallDef.Current;
        var rankProperty = typeof(Hediff_Aperture).GetProperty(nameof(Hediff_Aperture.Rank))!;
        var nourishmentField = typeof(Hediff_Aperture).GetField("wallNourishment",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        for (int rank = 1; rank <= GuPrimevalStock.RankCount; rank++)
        {
            var aperture = new Hediff_Aperture();
            aperture.Initialize(80);
            rankProperty.SetValue(aperture, rank);
            var initial = new GuEssenceQuality(rank, GuMinorStage.Initial);
            double before = aperture.EssenceOfQuality(initial);
            aperture.RecoverEssence();
            Check(aperture.EssenceOfQuality(initial) > before, $"Regeneration credits the achieved rank {rank}");
            for (var stage = GuMinorStage.Initial; stage < GuMinorStage.Peak; stage++)
            {
                var expected = new GuCultivationState(rank, stage);
                Check(!aperture.CanAdvanceMinorStage && walls.TryGetWallGoal(expected, 100, out _), "A minor wall requires practice");
                walls.TryGetWallGoal(expected, 100, out long goal);
                nourishmentField.SetValue(aperture, goal + Unit);
                float held = aperture.Essence;
                Check(aperture.CultivationState == expected && aperture.CanAdvanceMinorStage && aperture.TryAdvanceMinorStage(expected)
                    && aperture.CultivationState == new GuCultivationState(rank, stage + 1) && aperture.Essence == held,
                    "Excess saved nourishment makes the wall ready while the explicit action preserves rank and stock");
            }
            Check(!aperture.CanAdvanceMinorStage && aperture.CultivationState.AtPeak, "Each rank has a Peak and three minor walls");
        }
    }

    private static void CheckMixedRankLayers()
    {
        int count = GuPrimevalStock.QualityCount;
        var rows = Enumerable.Repeat(1f, 100).ToArray();
        var amounts = new double[count];
        var boundaries = new float[count + 1];
        amounts[0] = 20;
        amounts[18] = 20;
        float surface = PrimevalSeaLayout.Layers(rows, amounts, 40, boundaries, qualityCount: count);
        Check(surface == 0 && PrimevalSeaLayout.QualityAt(25, boundaries, count) == 0
            && PrimevalSeaLayout.QualityAt(50, boundaries, count) == 18 && PrimevalSeaLayout.QualityAt(99, boundaries, count) == 18,
            "Mixed-rank orb layers skip empty slots and draw the higher quality lower in the sea");
    }

    private static void CheckProgression()
    {
        var store = new GuPersonalProgressionStore();
        var proficiency = new GuProgressionDef { defName = GuProgressionDef.CultivationProficiencyDefName, category = GuProgressionCategory.Proficiency };
        var knowledge = new GuProgressionDef { defName = "GU_TestKnowledge", category = GuProgressionCategory.Knowledge };
        Check(store.GetValue("Thing_Human1", proficiency) == 0, "A missing progression row reads as zero");
        Check(store.TrySetValue("Thing_Human1", proficiency, 250) && store.TrySetValue("Thing_Human1", knowledge, 1)
            && !store.TrySetValue("Thing_Human1", proficiency, double.NaN) && store.GetValue("Thing_Human1", proficiency) == 250
            && store.GetValue("Thing_Human2", proficiency) == 0 && store.GetValue("Thing_Human1", knowledge) == 1,
            "Progression keeps independent pawn and Def values and rejects invalid updates");
    }

    private static void CheckStonePolicy()
    {
        var rules = new GuStoneAbsorptionDef
        {
            baseEssence = 15,
            absorptionTicks = 1250,
            aptitudeOffsetPercent = 30,
            automaticBelowPercent = 25
        };
        var aperture = new Hediff_Aperture();
        foreach (var (aptitude, yield) in new[] { (30, 9), (39, 10), (50, 12), (70, 15), (90, 18) })
        {
            aperture.Initialize(aptitude);
            Check(rules.YieldUnits(aperture) == yield * Unit, $"Stone yield rounds down at aptitude {aptitude}");
        }
        rules.baseEssence = 1;
        aperture.Initialize(30);
        Check(rules.YieldUnits(aperture) == Unit, "Stone yield has a minimum of one whole essence");
        var thresholdStock = new GuPrimevalStock(() => 40 * Unit);
        Check(rules.BelowAutomaticThreshold(thresholdStock)
            && thresholdStock.TryDeposit(new(1, GuMinorStage.Initial), 10 * Unit)
            && !rules.BelowAutomaticThreshold(thresholdStock), "The automatic threshold is strictly below a quarter of capacity");

        const string firstPawn = "Thing_Human1";
        const string secondPawn = "Thing_Human2";
        var policy = new GuStonePolicySettings { TreasuryReserve = 4 };
        var selected = new GuPawnStoneSettings(true, false, 2, 3, GuEssenceSpendOrder.HighestFirst);
        policy.SetForPawn(firstPawn, selected);
        policy.RecordStone(firstPawn, 10);
        policy.RecordStone(firstPawn, 10);
        Check(policy.ForPawn(firstPawn) == selected && policy.ForPawn(secondPawn) == GuPawnStoneSettings.Default
            && policy.SpentToday(firstPawn, 10) == 2 && policy.SpentToday(firstPawn, 11) == 0
            && policy.SpentToday(secondPawn, 10) == 0 && policy.TreasuryReserve == 4,
            "Treasury, pawn settings, and daily usage remain independent");
        policy.RecordStone(firstPawn, 11);
        Check(policy.SpentToday(firstPawn, 11) == 1, "The next day starts a new usage count");

        var stock = new GuPrimevalStock(() => 3 * Unit);
        var initial = new GuEssenceQuality(1, GuMinorStage.Initial);
        var upper = new GuEssenceQuality(1, GuMinorStage.Upper);
        var peak = new GuEssenceQuality(1, GuMinorStage.Peak);
        Check(stock.TryDeposit(initial, Unit) && stock.TryDeposit(upper, Unit) && stock.TryDeposit(peak, Unit),
            "Prepared exact mixed stock for the selected spend policy");
        Check(stock.TrySpend(Unit, selected.SpendPolicy) && stock.UnitsAt(upper) == 0
            && stock.UnitsAt(initial) == Unit && stock.UnitsAt(peak) == Unit
            && !stock.TrySpend(2 * Unit, selected.SpendPolicy), "Highest-first spending preserves the selected cutoff and rejects an unfunded debit");
        Console.WriteLine("PASS primeval stone aptitude scaling, daily ledger and essence reserve policies.");
    }

    internal static void CheckScribe(string directory)
    {
        string input = Path.Combine(directory, "cultivation-v1.xml");
        string output = Path.Combine(directory, "cultivation-v2.xml");
        try
        {
            CheckScribe(input, output);
            CheckAutonomyPresentation(input);
        }
        finally
        {
            File.Delete(input);
            File.Delete(output);
        }
        Console.WriteLine("PASS schema one to two Scribe migration, exact mixed-rank stock, saved wall overage and partial work, and independent pacing and proficiency persistence.");
    }

    private static void CheckAutonomyPresentation(string input)
    {
        var newAperture = new Hediff_Aperture();
        newAperture.Initialize(40);
        Check(!newAperture.AutonomousRareAidsAllowed && !newAperture.ShowsAbandonedAssault(100),
            "A new cultivator has rare aids off and no abandonment label");

        const int settled = 100;
        foreach (var (rank, stage, status, outcome, expected) in new[]
        {
            (1, "Peak", "Resolved", "Abandoned", true),
            (1, "Initial", "Resolved", "Abandoned", false),
            (2, "Peak", "Resolved", "Abandoned", false),
            (1, "Peak", "Active", "None", false),
            (1, "Peak", "Resolved", "OrdinaryFailure", false)
        })
        {
            File.WriteAllText(input, $"""
                <verification><aperture>
                  <guRank>{rank}</guRank><guEssenceSchema>1</guEssenceSchema><guRankOneStage>{stage}</guRankOneStage>
                  <guAutonomousRareAidsAllowed>True</guAutonomousRareAidsAllowed>
                  <guCultivationBreakthrough>
                    <guCultivationBreakthroughSchema>1</guCultivationBreakthroughSchema>
                    <guCultivationBreakthroughAttempt>
                      <guCultivationSessionStatus>{status}</guCultivationSessionStatus>
                      <guCultivationSessionOutcome>{outcome}</guCultivationSessionOutcome>
                      <guCultivationSessionSettledTick>{settled}</guCultivationSessionSettledTick>
                      <guCultivationBreakthroughSourceRank>1</guCultivationBreakthroughSourceRank>
                      <guCultivationBreakthroughSourceStage>Peak</guCultivationBreakthroughSourceStage>
                    </guCultivationBreakthroughAttempt>
                  </guCultivationBreakthrough>
                </aperture></verification>
                """);
            Hediff_Aperture loaded = null;
            Scribe.loader.InitLoading(input);
            Scribe_Deep.Look(ref loaded, "aperture");
            Scribe.loader.FinalizeLoading();
            Check(loaded.AutonomousRareAidsAllowed, "A saved rare-aid opt-in is restored");
            Check(loaded.ShowsAbandonedAssault(settled) == expected
                && loaded.ShowsAbandonedAssault(settled + GenDate.TicksPerHour - 1) == expected
                && !loaded.ShowsAbandonedAssault(settled + GenDate.TicksPerHour),
                $"Abandonment visibility for Rank {rank} {stage}, {status}, {outcome}, including expiry");
        }
        Console.WriteLine("PASS abandonment label visibility and new, missing, and saved rare-aid settings.");
    }

    private static void CheckScribe(string input, string output)
    {
        File.WriteAllText(input, """
            <verification><aperture><guAptitude>40</guAptitude><guEssence>4.5</guEssence></aperture></verification>
            """);
        Hediff_Aperture aperture = null;
        Scribe.loader.InitLoading(input);
        Scribe_Deep.Look(ref aperture, "aperture");
        Scribe.loader.FinalizeLoading();
        Check(aperture != null && aperture.CultivationState == new GuCultivationState(1, GuMinorStage.Initial)
            && aperture.PrimevalEssence.TotalUnits == 4500000000 && aperture.PrimevalEssence.UnitsAt(new(1, GuMinorStage.Initial)) == 4500000000,
            "Schema zero scalar essence keeps its exact amount as Rank 1 Initial");
        Check(!aperture.AutonomousRareAidsAllowed, "An absent rare-aid setting loads as off");

        File.WriteAllText(input, """
            <verification><aperture>
              <guAptitude>40</guAptitude><guRank>1</guRank><guEssenceSchema>1</guEssenceSchema>
              <guAutonomousRareAidsAllowed>False</guAutonomousRareAidsAllowed>
              <guRankOneStage>Middle</guRankOneStage><guEssenceInitial>500000000</guEssenceInitial>
              <guEssenceMiddle>2123456789</guEssenceMiddle><guEssencePeak>100</guEssencePeak>
              <guWallNourishment>90000000000</guWallNourishment><guWallWorkTicks>127</guWallWorkTicks>
            </aperture></verification>
            """);
        Scribe.loader.InitLoading(input);
        Scribe_Deep.Look(ref aperture, "aperture");
        Scribe.loader.FinalizeLoading();
        Check(aperture != null && aperture.CultivationState == new GuCultivationState(1, GuMinorStage.Middle)
            && aperture.CanAdvanceMinorStage && aperture.WallNourishment == 90 && aperture.WallWorkTicks == 127,
            "Schema one reading preserves excess wall nourishment and the partial pulse without advancing");
        Check(!aperture.AutonomousRareAidsAllowed, "A saved rare-aid opt-out is restored");
        Check(aperture.PrimevalEssence.TotalUnits == 2623456889 && aperture.PrimevalEssence.TryDeposit(new(4, GuMinorStage.Upper), Unit),
            "The exact fixed-point Rank 1 mixture migrates and can coexist with other ranks");

        var data = new GuCultivationSave();
        var stonePolicy = data.Stones;
        stonePolicy.TreasuryReserve = 3;
        const string pawnId = "Thing_Human1";
        var preferences = new GuPawnStoneSettings(true, false, 2, 6, GuEssenceSpendOrder.HighestFirst);
        int day = GuStoneAbsorption.Day;
        stonePolicy.SetForPawn(pawnId, preferences);
        stonePolicy.RecordStone(pawnId, day);
        stonePolicy.RecordStone("Thing_Human2", day - 1);
        var proficiency = new GuProgressionDef { defName = GuProgressionDef.CultivationProficiencyDefName, category = GuProgressionCategory.Proficiency };
        Check(data.Pacing.TrySetPace(GuCultivationPace.Custom, 50) && data.Progression.TrySetValue("Thing_Human1", proficiency, 1250),
            "Prepared separable pacing and proficiency data");
        Scribe.saver.InitSaving(output, "verification");
        Scribe_Deep.Look(ref aperture, "aperture");
        Scribe_Deep.Look(ref data, "guCultivationProgression");
        Scribe.saver.FinalizeSaving();
        string saved = File.ReadAllText(output);
        Check(saved.Contains("<guCultivationStonePolicySchema>1</guCultivationStonePolicySchema>", StringComparison.Ordinal)
            && saved.Contains(pawnId, StringComparison.Ordinal)
            && !saved.Contains("Thing_Human2", StringComparison.Ordinal),
            "A default policy with an expired ledger entry occupies no save row");
        Scribe.loader.InitLoading(output);
        Scribe_Deep.Look(ref aperture, "aperture");
        Scribe_Deep.Look(ref data, "guCultivationProgression");
        Scribe.loader.FinalizeLoading();
        Check(aperture?.PrimevalEssence.TotalUnits == 3623456889 && aperture.PrimevalEssence.UnitsAt(new(4, GuMinorStage.Upper)) == Unit
            && aperture.PrimevalEssence.UnitsAt(new(1, GuMinorStage.Peak)) == 100 && aperture.WallNourishment == 90 && aperture.WallWorkTicks == 127
            && data?.Pacing.Pace == GuCultivationPace.Custom && data.Pacing.CustomPercent == 50
            && data.Progression.GetValue("Thing_Human1", proficiency) == 1250,
            "Schema two Scribe round trip preserves both saves' independent data and the rank-qualified mixture");
        Check(data.Stones.TreasuryReserve == 3 && data.Stones.ForPawn(pawnId) == GuPawnStoneSettings.Default
            && data.Stones.SpentToday(pawnId, day) == 0,
            "The versioned stone policy preserves the treasury and drops rows for unresolved pawns");
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("Cultivation foundation check failed: " + description);
    }
}
