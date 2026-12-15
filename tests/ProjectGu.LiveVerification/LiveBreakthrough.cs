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
            case "consequences": Run(VerifyBreakthroughConsequences, stage); break;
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
        TickUntil(() => pawn.IsHashIntervalTick(85), 90, "Capture a visible assault pulse and its progress bar");
        yield return Frames(8);
        foreach (var wait in Shot("01-assault-and-cracks")) yield return wait;

        var meal = ThingMaker.MakeThing(ThingDefOf.MealSimple);
        GenSpawn.Spawn(meal, FindTargetCell(pawn.Map, pawn.Position, 2, 4, emptyCell: true), pawn.Map);
        pawn.needs.food.CurLevelPercentage = 0.17f;
        TickUntil(() => pawn.CurJobDef == JobDefOf.Ingest && aperture.Breakthrough is { Status: GuCultivationSessionStatus.Paused, Reason: "hunger" },
            2000, "The assault yields to the pawn's native eating job");
        foreach (var wait in StepTicks(30)) yield return wait;
        Check(pawn.CurJobDef == JobDefOf.Ingest, "Eating remains visible after the assault bar fades");
        double cracks = aperture.Breakthrough.Value.Progress;
        foreach (var wait in Shot("02-paused-to-eat")) yield return wait;
        TickUntil(() => aperture.Breakthrough is { Status: GuCultivationSessionStatus.Active }, 3000, "The pawn resumes after eating");
        Check(aperture.Breakthrough.Value.Progress < cracks && aperture.Breakthrough.Value.AttemptId == evidence.Session.AttemptId,
            "The same attempt resumes with repaired cracks");
        Find.CameraDriver.SetRootPosAndSize(pawn.DrawPos, 14f);
        TickUntil(() => pawn.IsHashIntervalTick(85), 90, "Capture the resumed assault pulse");
        yield return Frames(8);
        foreach (var wait in Shot("03-return-to-assault")) yield return wait;
        TickUntil(() => aperture.Breakthrough is { Status: GuCultivationSessionStatus.Resolved }, 18000, "The resumed assault resolves");
        Check(aperture.Breakthrough is { Outcome: GuCultivationSessionOutcome.Succeeded }, "The nourished wall shatters after the pause");
        yield return Frames(8);
        foreach (var wait in Shot("04-wall-shattered")) yield return wait;
        AssertNoErrors("breakthrough-visual");
    }

    private static void VerifyBreakthroughConsequences()
    {
        var (pawn, aperture, evidence) = RestoredBreakthrough();
        var stock = aperture.PrimevalEssence;
        const long unit = IGuEssenceStock.UnitsPerEssence;
        Check(pawn.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Wander_Sad, forced: true, transitionSilently: true),
            "Started a native mental break during the assault");
        TickUntil(() => aperture.Breakthrough is { Status: GuCultivationSessionStatus.Paused, Reason: "mental break" },
            500, "A mental break interrupts concentration without resolving the attempt");
        pawn.MentalState.RecoverFromState();
        pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        TickUntil(() => aperture.Breakthrough is { Status: GuCultivationSessionStatus.Active }, 600,
            "The same assault resumes after the mental state ends");
        int integrityEvents = 0;
        ((IGuCultivationEvents)aperture).Changed += change =>
        {
            if (change.Kind == GuCultivationEventKind.IntegrityChanged && change.AttemptId == evidence.Session.AttemptId)
                integrityEvents++;
        };
        TickUntil(() => aperture.Breakthrough.Value.Progress > aperture.Breakthrough.Value.RequiredProgress / 2,
            5500, "Prepared a cracked wall before native incapacitation");
        var anesthesia = pawn.health.AddHediff(HediffDefOf.Anesthetic);
        TickUntil(() => aperture.Breakthrough is { Outcome: GuCultivationSessionOutcome.DamagingFailure }, 500,
            "Incapacitation under pressure causes damaging backlash");
        Check(integrityEvents == 1 && aperture.ApertureIntegrity < 1 && aperture.WallNourishment == evidence.Nourishment,
            "Backlash damages integrity once without erasing nourishment");
        pawn.health.RemoveHediff(anesthesia);

        var lowQuality = new GuEssenceQuality(1, GuMinorStage.Initial);
        Check(stock.TryDeposit(lowQuality, 2 * unit), "Seeded a distinct low quality to measure leakage");
        double damagedIntegrity = aperture.ApertureIntegrity;
        TickUntil(() => stock.UnitsAt(lowQuality) < 2 * unit && aperture.ApertureIntegrity > damagedIntegrity, 1500,
            "Damaged integrity leaks essence and recovers once the pawn is able");

        Check(stock.TrySpend(stock.TotalUnits, default) && stock.TryDeposit(lowQuality, 70 * unit),
            "Prepared low-quality stock that cannot overcome the wall on its own");
        var stoneCell = FindTargetCell(pawn.Map, pawn.Position, 1, 4, emptyCell: true);
        GenSpawn.Spawn(MakeStack(1), stoneCell, pawn.Map);
        int stones = PhysicalStoneCount();
        GuStoneAbsorption.Settings.TreasuryReserve = stones - 1;
        pawn.needs.food.CurLevelPercentage = 1;
        pawn.needs.rest.CurLevelPercentage = 1;
        Check(GuApertureActions.Breakthrough(pawn, aperture, allowStones: true).Execute(out _), "Started a prepared assault with stone resupply");
        string resuppliedAttempt = aperture.Breakthrough.Value.AttemptId;
        TickUntil(() => PhysicalStoneCount() == stones - 1, 28000, "The pawn fetches and absorbs an authorized stone during the attempt");
        Check(aperture.Breakthrough is { Outcome: GuCultivationSessionOutcome.None } session
            && session.AttemptId == resuppliedAttempt && stock.UnitsAt(PeakQuality) > 0,
            "The stone produced current-stage essence while the same attempt remained unresolved");
        Check(stock.TrySpend(stock.TotalUnits, default), "Exhausted the remaining stock to exercise a wall that holds");
        GuStoneAbsorption.Settings.SetForPawn(pawn.GetUniqueLoadID(), new(true, true, 1, 0, GuEssenceSpendOrder.LowestFirst));
        double integrity = aperture.ApertureIntegrity;
        TickUntil(() =>
        {
            // Keep native needs stable so they cannot replenish the sea during this deliberately exhausted case.
            pawn.needs.food.CurLevelPercentage = 1;
            pawn.needs.rest.CurLevelPercentage = 1;
            return aperture.Breakthrough is { Status: GuCultivationSessionStatus.Resolved };
        }, GenDate.TicksPerDay + 8000, "A stalled assault resolves when sustained pressure cannot overcome recovery");
        Check(aperture.Breakthrough is { Outcome: GuCultivationSessionOutcome.OrdinaryFailure }
            && aperture.WallNourishment == evidence.Nourishment && aperture.ApertureIntegrity >= integrity
            && aperture.CultivationState == new GuCultivationState(1, GuMinorStage.Peak),
            "Ordinary failure loses paid resources and cracks while preserving rank, nourishment and integrity");
        AssertNoErrors("breakthrough-consequences");
    }
}
