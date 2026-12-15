using System.Text.Json;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Cultivation;
using ProjectGu.Interface;
using ProjectGu.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static string BreakthroughStage => CommandValue("-guc6breakthrough=");
    private static string BreakthroughEvidencePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "breakthrough.json");
    private static readonly GuEssenceQuality PeakQuality = new(1, GuMinorStage.Peak);
    private static readonly GuEssenceQuality RetainedQuality = new(2, GuMinorStage.Upper);

    private sealed record BreakthroughEvidence(GuCultivationSessionSnapshot Session, double Nourishment, long[] Stock, double Integrity);

    private static void DispatchBreakthrough(string stage)
    {
        switch (stage)
        {
            case "exercise": Run(ExerciseBreakthrough, stage); break;
            case "reload": Run(VerifyBreakthroughReload, stage); break;
            case "visual":
                shotFolderName = "breakthrough-screenshots";
                Directory.CreateDirectory(ShotFolder);
                visualScript = BreakthroughVisual().GetEnumerator();
                break;
            default: Run(() => throw new InvalidOperationException($"Unknown breakthrough phase '{stage}'."), stage); break;
        }
    }

    private static void ExerciseBreakthrough()
    {
        DebugSettings.enableStoryteller = false;
        TickUntil(() => FoundingDone, 600, "Clan founding opened the elder's aperture");
        var pawn = Clan(GuClanRole.Elder).Single();
        var aperture = Apertures(pawn).Single();
        string id = pawn.GetUniqueLoadID();
        Check(aperture.TrySetDevelopmentState(new(1, GuMinorStage.Peak)), "Prepared a Rank 1 Peak fixture");
        Check(aperture.TryAdjustCondition(id, new("fixture", AptitudePoints: 95 - aperture.Aptitude)) || aperture.Aptitude == 95,
            "Prepared an aptitude with enough capacity for a nourished Rank 1 wall");
        pawn.workSettings.SetPriority(DefDatabase<WorkTypeDef>.GetNamed("GU_Cultivation"), 0);
        pawn.needs.food.CurLevelPercentage = 1;
        pawn.needs.rest.CurLevelPercentage = 1;

        var stock = aperture.PrimevalEssence;
        const long unit = IGuEssenceStock.UnitsPerEssence;
        Check(stock.TrySpend(stock.TotalUnits, default) && stock.TryDeposit(PeakQuality, 85 * unit), "Prepared essence for wall nourishment");
        Check(GuApertureActions.Nourish(pawn, aperture).Execute(out _), "Ordered native Peak nourishment");
        TickUntil(() => aperture.WallNourishment >= aperture.WallNourishmentRequired, 5000, "Nourished the major-rank wall");
        Check(stock.TrySpend(stock.TotalUnits, default) && stock.TryDeposit(new(1, GuMinorStage.Initial), 2 * unit)
            && stock.TryDeposit(PeakQuality, 90 * unit) && stock.TryDeposit(RetainedQuality, unit), "Prepared mixed essence for the assault");
        GuStoneAbsorption.Settings.SetForPawn(id, new(true, true, 1, GuPrimevalStock.Index(RetainedQuality), GuEssenceSpendOrder.LowestFirst));
        Check(GuApertureActions.Breakthrough(pawn, aperture, allowStones: false).Execute(out _), "Started the assault using the player action");
        TickUntil(() => aperture.Breakthrough is { Progress: > 15 }, 4500, "Native assault visibly cracks the wall");
        Check(stock.UnitsAt(new(1, GuMinorStage.Initial)) == 0 && stock.UnitsAt(RetainedQuality) == unit,
            "Assault consumes low essence first and retains protected higher-rank essence");
        Check(!aperture.TryStartBreakthrough(false), "An active pawn cannot start another attempt");

        var active = aperture.Breakthrough.Value;
        pawn.drafter.Drafted = true;
        TickUntil(() => aperture.Breakthrough is { Status: GuCultivationSessionStatus.Paused, Reason: "drafted" }, 500, "Drafting pauses the native job");
        Check(!aperture.TryStartBreakthrough(false), "A pawn with a paused attempt cannot start another attempt");
        TickUntil(() => aperture.Breakthrough.Value.Progress < active.Progress, 500, "The wall repairs while the pawn is drafted");
        pawn.drafter.Drafted = false;
        pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        TickUntil(() => aperture.Breakthrough is { Status: GuCultivationSessionStatus.Active }, 600, "Native AI resumes the same attempt after undrafting");
        Check(aperture.Breakthrough.Value.AttemptId == active.AttemptId, "Resumption retains the original attempt ID");
        File.WriteAllText(BreakthroughEvidencePath, JsonSerializer.Serialize(new BreakthroughEvidence(aperture.Breakthrough.Value,
            aperture.WallNourishment, ReadEssences(aperture), aperture.ApertureIntegrity)));
        GameDataSaveLoader.SaveGame(SaveName);
        AssertNoErrors("breakthrough-exercise");
    }

    private static (Pawn pawn, Hediff_Aperture aperture, BreakthroughEvidence evidence) RestoredBreakthrough()
    {
        DebugSettings.enableStoryteller = false;
        var pawn = Clan(GuClanRole.Elder).Single();
        var aperture = Apertures(pawn).Single();
        var evidence = JsonSerializer.Deserialize<BreakthroughEvidence>(File.ReadAllText(BreakthroughEvidencePath));
        Check(aperture.Breakthrough == evidence.Session && aperture.WallNourishment == evidence.Nourishment
            && aperture.ApertureIntegrity == evidence.Integrity && ReadEssences(aperture).SequenceEqual(evidence.Stock)
            && pawn.CurJobDef == JobGiver_GuBreakthrough.AssaultJob, "A fresh process restored the exact in-flight assault and stock");
        return (pawn, aperture, evidence);
    }

    private static void VerifyBreakthroughReload()
    {
        var (_, aperture, evidence) = RestoredBreakthrough();
        int resolved = 0;
        ((IGuCultivationSession)aperture).Changed += change =>
        {
            if (change.Kind == GuCultivationSessionEventKind.Resolved) resolved++;
        };
        TickUntil(() => aperture.Breakthrough is { Status: GuCultivationSessionStatus.Resolved }, 18000, "Loaded assault reached a terminal outcome");
        Check(aperture.Breakthrough is { Outcome: GuCultivationSessionOutcome.Succeeded } session && session.AttemptId == evidence.Session.AttemptId
            && aperture.CultivationState == new GuCultivationState(2, GuMinorStage.Initial) && resolved == 1,
            "The wall shatters from sufficient sustained pressure and advances exactly once");
        Check(aperture.PrimevalEssence.UnitsAt(RetainedQuality) == IGuEssenceStock.UnitsPerEssence
            && aperture.PrimevalEssence.UnitsAt(PeakQuality) > 0 && !aperture.TryAbandon("late"),
            "Advancement retains mixed quality stock and cannot resolve a second time");
        AssertNoErrors("breakthrough-reload");
    }

    private static IEnumerable<Func<bool>> BreakthroughVisual()
    {
        var (pawn, aperture, evidence) = RestoredBreakthrough();
        Prefs.DevMode = false;
        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn, false, false);
        Find.CameraDriver.SetRootPosAndSize(pawn.DrawPos, 14f);
        InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Aperture));
        TickUntil(() => aperture.Breakthrough.Value.Progress > evidence.Session.Progress + 2, 1250, "Cracks continue to spread after reload");
        foreach (var wait in Shot("01-assault-and-cracks")) yield return wait;

        var meal = ThingMaker.MakeThing(ThingDefOf.MealSimple);
        GenSpawn.Spawn(meal, FindTargetCell(pawn.Map, pawn.Position, 2, 4, emptyCell: true), pawn.Map);
        pawn.needs.food.CurLevelPercentage = 0.17f;
        TickUntil(() => pawn.CurJobDef == JobDefOf.Ingest && aperture.Breakthrough is { Status: GuCultivationSessionStatus.Paused, Reason: "hunger" },
            2000, "The assault yields to the pawn's native eating job");
        double cracks = aperture.Breakthrough.Value.Progress;
        foreach (var wait in Shot("02-paused-to-eat")) yield return wait;
        TickUntil(() => aperture.Breakthrough is { Status: GuCultivationSessionStatus.Active }, 3000, "The pawn resumes after eating");
        Check(aperture.Breakthrough.Value.Progress < cracks && aperture.Breakthrough.Value.AttemptId == evidence.Session.AttemptId,
            "The same attempt resumes with repaired cracks");
        Find.CameraDriver.SetRootPosAndSize(pawn.DrawPos, 14f);
        foreach (var wait in Shot("03-return-to-assault")) yield return wait;
        TickUntil(() => aperture.Breakthrough is { Status: GuCultivationSessionStatus.Resolved }, 18000, "The resumed assault resolves");
        Check(aperture.Breakthrough is { Outcome: GuCultivationSessionOutcome.Succeeded }, "The nourished wall shatters after the pause");
        foreach (var wait in Shot("04-wall-shattered")) yield return wait;
        AssertNoErrors("breakthrough-visual");
    }
}
