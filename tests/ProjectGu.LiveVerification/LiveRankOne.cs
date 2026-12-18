using System.Text.Json;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Jobs;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static bool RankOne => GenCommandLine.CommandLineArgPassed("gurankone");
    private static string RankOneStatePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "rank-one-state.json");
    private sealed record RankOneState(string ApertureId, int Aptitude, RankOneStage Stage,
        double Nourishment, int WorkTicks, long[] Essences, double PracticeHours, GuCultivationPace Pace);

    private static void ExerciseRankOne(Pawn elder, Hediff_Aperture aperture)
    {
        DebugSettings.enableStoryteller = false;
        Check(!Prefs.DevMode && aperture.Stage == RankOneStage.Initial && aperture.Rank == 1
            && aperture.WallNourishment == 0 && aperture.EssenceOfQuality(RankOneStage.Middle) == 0,
            "The newly founded elder starts at Rank 1 Initial with ordinary essence");
        // This fixture measures player-ordered nourishment and advancement.
        aperture.AutonomousCultivationAllowed = false;
        Check(!GuApertureGizmos.BuildOptions(elder).Any(o => o.Label.StartsWith("Advance to", StringComparison.Ordinal)),
            "The player must nourish the walls to unlock advancement");
        OrderRankOneCultivation(elder, "Nourish aperture walls");
        TickUntil(() => aperture.WallNourishment == 1 && aperture.WallWorkTicks >= 87, 500,
            "A paid nourishment pulse and partial next pulse were earned through the native job");
        Check(aperture.PracticeHours == 0.1, "Exactly one productive pulse added practice to the personal progression store");
        double nourishment = aperture.WallNourishment;
        int work = aperture.WallWorkTicks;
        elder.drafter.Drafted = true;
        TickUntil(() => elder.CurJobDef != JobDriver_GuNourishAperture.NourishJob, 30, "Drafting interrupted nourishment");
        TickUntil(() => false, 300);
        Check(aperture.WallNourishment == nourishment && aperture.WallWorkTicks == work
            && aperture.Stage == RankOneStage.Initial && aperture.PracticeHours == 0.1,
            "Interrupted cultivation paused work, debits and practice");
        elder.drafter.Drafted = false;
        OrderRankOneCultivation(elder, "Nourish aperture walls");
        AdvanceRankOneStage(elder, aperture, RankOneStage.Middle, 6000);

        Check(aperture.EssenceOfQuality(RankOneStage.Initial) > 0 && aperture.EssenceOfQuality(RankOneStage.Middle) == 0,
            "Advancement kept the raw Initial stock at its original quality");
        CheckRankOneRecovery(aperture, RankOneStage.Middle);
        FillThroughNaturalRecovery(aperture);

        OrderRankOneCultivation(elder, "Nourish aperture walls");
        TickUntil(() => aperture.WallNourishment == 2 && aperture.WallWorkTicks >= 111, 550,
            "One pulse of Middle essence delivered two nourishment and the next pulse is in flight");
        Check(aperture.EssenceOfQuality(RankOneStage.Initial) > 0 && aperture.EssenceOfQuality(RankOneStage.Middle) > 0
            && aperture.TipStringExtra.Contains("Rank 1 Middle") && aperture.TipStringExtra.Contains("Wall nourishment"),
            "Both qualities and progress are inspectable while the actual stage remains Middle");
        Check(aperture.TrySpendEssence(1) && aperture.PrimevalEssence.TryDeposit(new(3, GuMinorStage.Upper), IGuEssenceStock.UnitsPerEssence),
            "Prepared one higher-rank reserve in the disposable fixture's mixed stock");
        SaveRankOne(aperture);
        Report($"Saved an active Middle cultivation job after {aperture.WallNourishment} paid nourishment and {aperture.WallWorkTicks} partial ticks. Stock: {string.Join(", ", ReadEssences(aperture))}.");
        AssertNoErrors("rank-one-new");
    }

    private static void VerifyRankOneReload()
    {
        var (elder, aperture) = LoadRankOne();
        Check(aperture.Stage == RankOneStage.Middle && elder.CurJobDef == JobDriver_GuNourishAperture.NourishJob,
            "The Middle-stage nourishment job survived the process restart");
        int partial = aperture.WallWorkTicks;
        TickUntil(() => aperture.WallNourishment == 4, Hediff_Aperture.NourishmentPulseTicks - partial,
            "The loaded job resumed the saved partial pulse and paid for exactly one more pulse");
        AdvanceRankOneStage(elder, aperture, RankOneStage.Upper, 15000);
        CheckRankOneRecovery(aperture, RankOneStage.Upper);
        FillThroughNaturalRecovery(aperture);
        OrderRankOneCultivation(elder, "Nourish aperture walls");
        AdvanceRankOneStage(elder, aperture, RankOneStage.Peak, 23000);
        CheckRankOneRecovery(aperture, RankOneStage.Peak);
        Check(Cultivators.Cultivation.Pacing.TrySetPace(GuCultivationPace.Custom, 180), "Set a custom pace for independent reload");
        SaveRankOne(aperture);
        AssertNoErrors("rank-one-reload");
    }

    private static void VerifyRankOnePeak()
    {
        var (elder, aperture) = LoadRankOne();
        // Ratified master design (S30) and deliverable C: Rank 1 Peak has no further minor stage or essence
        // quality, and the onward route is the Rank 2 breakthrough, which first needs rank-wall nourishment.
        // (The superseded Rank 1 document ended progression at Peak.)
        var options = GuApertureGizmos.BuildOptions(elder).ToList();
        Check(aperture is { Stage: RankOneStage.Peak, Rank: 1, WallNourishment: 0 } && !aperture.CanAdvanceRankOne
            && !options.Any(o => o.Label.StartsWith("Advance to", StringComparison.Ordinal))
            && !aperture.TryUpgradeEssence(RankOneStage.Peak, 1),
            "The original aperture persisted at Rank 1 Peak with no further minor stage or essence quality");
        Check(aperture.WallNourishmentRequired > 0
            && options.Any(o => o.Label.StartsWith("Nourish aperture walls", StringComparison.Ordinal))
            && aperture.BreakthroughRefusal()?.StartsWith("Nourish the rank wall", StringComparison.Ordinal) == true,
            "Rank 1 Peak offers rank-wall nourishment toward the Rank 2 breakthrough, which is refused until nourished");
        Check(Cultivators.Cultivation.Pacing.CustomPercent == 180 && aperture.PracticeHours > 0
            && aperture.PrimevalEssence.UnitsAt(new(3, GuMinorStage.Upper)) == IGuEssenceStock.UnitsPerEssence,
            "A fresh process preserved custom pacing, earned proficiency and the unchanged higher-rank reserve");
        Report($"Fresh-process Peak reload restored exact qualities: {string.Join(", ", ReadEssences(aperture))}.");
        AssertNoErrors("rank-one-peak");
    }

    private static void AdvanceRankOneStage(Pawn pawn, Hediff_Aperture aperture, RankOneStage next, int ticks)
    {
        TickUntil(() => aperture.CanAdvanceRankOne, ticks, $"Nourishment reached the requirement for {next}");
        Check(aperture.Stage == next - 1 && aperture.WallNourishment == aperture.WallNourishmentRequired,
            $"Only the player's advancement action promotes the actual stage to {next}");
        long[] before = ReadEssences(aperture);
        double paid = aperture.WallNourishment;
        OrderRankOneCultivation(pawn, $"Advance to {next}");
        Check(aperture.Stage == next && aperture.Rank == 1 && aperture.WallNourishment == 0
            && ReadEssences(aperture).SequenceEqual(before), "Advancement consumed paid nourishment and preserved every essence quality");
        Report($"Advanced to Rank 1 {next} with {paid} paid nourishment. Stored quantities: {string.Join(", ", before)}.");
    }

    private static void CheckRankOneRecovery(Hediff_Aperture aperture, RankOneStage quality)
    {
        long[] before = ReadEssences(aperture);
        var current = new GuEssenceQuality(1, (GuMinorStage)quality);
        TickUntil(() => aperture.PrimevalEssence.UnitsAt(current) > before[(int)quality], 250,
            $"Native regeneration produced {quality} essence");
        before[(int)quality] += (long)aperture.RegenerationPerHour * (IGuEssenceStock.UnitsPerEssence / 10);
        Check(ReadEssences(aperture).SequenceEqual(before),
            $"Regeneration credited exactly one grade-based increment of {quality} and left older stock unchanged");
    }

    private static void FillThroughNaturalRecovery(Hediff_Aperture aperture)
    {
        TickUntil(() => aperture.Essence == aperture.MaxEssence, 35000, "Natural recovery filled the one shared capacity");
        Check(ReadEssences(aperture).Sum() == (long)aperture.MaxEssence * IGuEssenceStock.UnitsPerEssence,
            "Total across grades equals aptitude capacity");
    }

    private static void OrderRankOneCultivation(Pawn pawn, string label)
    {
        var option = GuApertureGizmos.BuildOptions(pawn).Single(o => o.Label.StartsWith(label, StringComparison.Ordinal));
        Check(option.action != null, $"Ordinary option is available: {option.Label}");
        option.action();
    }

    private static long[] ReadEssences(Hediff_Aperture aperture) => Enumerable.Range(0, GuPrimevalStock.QualityCount)
        .Select(slot => aperture.PrimevalEssence.UnitsAt(GuPrimevalStock.QualityAt(slot))).ToArray();

    private static void SaveRankOne(Hediff_Aperture aperture)
    {
        var state = new RankOneState(aperture.ApertureId, aperture.Aptitude, aperture.Stage,
            aperture.WallNourishment, aperture.WallWorkTicks, ReadEssences(aperture), aperture.PracticeHours, Cultivators.CultivationPacing.Pace);
        File.WriteAllText(RankOneStatePath, JsonSerializer.Serialize(state));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static (Pawn Elder, Hediff_Aperture Aperture) LoadRankOne()
    {
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        var state = JsonSerializer.Deserialize<RankOneState>(File.ReadAllText(RankOneStatePath));
        Pawn elder = Clan(GuClanRole.Elder).Single();
        var aperture = Apertures(elder).Single();
        Check(aperture.ApertureId == state.ApertureId && aperture.Aptitude == state.Aptitude && aperture.Stage == state.Stage
            && aperture.WallNourishment == state.Nourishment && aperture.WallWorkTicks == state.WorkTicks
            && ReadEssences(aperture).SequenceEqual(state.Essences) && aperture.PracticeHours == state.PracticeHours
            && Cultivators.CultivationPacing.Pace == state.Pace,
            "The same clan aperture reloaded its exact aptitude, stage, wall, partial work, stored qualities, proficiency and pacing");
        return (elder, aperture);
    }
}
