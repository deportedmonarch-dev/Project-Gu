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
    private static string AutonomousCultivationStage => CommandValue("-guc6autonomy=");

    private static void DispatchAutonomousCultivation(string stage)
    {
        switch (stage)
        {
            case "exercise": Run(ExerciseAutonomousCultivation, stage); break;
            case "reload": Run(VerifyAutonomousCultivationReload, stage); break;
            case "visual":
                shotFolderName = "autonomous-cultivation-screenshots";
                Directory.CreateDirectory(ShotFolder);
                visualScript = AutonomousCultivationVisual().GetEnumerator();
                break;
            default: Run(() => throw new InvalidOperationException($"Unknown autonomy phase '{stage}'."), stage); break;
        }
    }

    private static (Pawn Pawn, Hediff_Aperture Aperture) AutonomousCultivator()
    {
        DebugSettings.enableStoryteller = false;
        var pawn = Clan(GuClanRole.Elder).Single();
        return (pawn, Apertures(pawn).Single());
    }

    private static void ScheduleAllHours(Pawn pawn, TimeAssignmentDef assignment)
    {
        for (int hour = 0; hour < 24; hour++) pawn.timetable.SetAssignment(hour, assignment);
    }

    private static void ExerciseAutonomousCultivation()
    {
        DebugSettings.enableStoryteller = false;
        TickUntil(() => FoundingDone, 600, "Clan founding opens the elder's aperture");
        var (pawn, aperture) = AutonomousCultivator();
        var cultivate = GuCultivationScheduleDefOf.GU_Cultivate;
        Check(cultivate != null && aperture.AutonomousCultivationAllowed && !aperture.AutonomousBreakthroughAllowed
            && !aperture.AutonomousRareAidsAllowed, "The native assignment exists and the default permissions are set");

        try
        {
            GuCultivationScheduleDefOf.GU_Cultivate = null;
            Check(BackCompatibility.BackCompatibleDefName(typeof(TimeAssignmentDef), cultivate.defName) == TimeAssignmentDefOf.Anything.defName,
                "A missing Cultivate Def resolves its saved name to Anything");
        }
        finally { GuCultivationScheduleDefOf.GU_Cultivate = cultivate; }

        pawn.needs.food.CurLevelPercentage = 1;
        pawn.needs.rest.CurLevelPercentage = 1;
        var work = DefDatabase<WorkTypeDef>.GetNamed("GU_Cultivation");
        pawn.workSettings.SetPriority(work, 0);
        ScheduleAllHours(pawn, cultivate);
        string pawnId = pawn.GetUniqueLoadID();
        var stones = GuStoneAbsorption.Settings;
        stones.SetForPawn(pawnId, GuPawnStoneSettings.Default with { DailyLimit = 1 });
        var stock = aperture.PrimevalEssence;
        Check(stock.TrySpend(stock.TotalUnits, default), "Emptied the sea for an autonomous stone job");
        GenSpawn.Spawn(MakeStack(2), FindTargetCell(pawn.Map, pawn.Position, 1, 4, emptyCell: true), pawn.Map);
        int stockpile = PhysicalStoneCount();
        stones.TreasuryReserve = stockpile;
        Check(WorkGiver_GuAbsorbPrimevalStone.FindAutomaticJob(pawn) == null, "The treasury blocks an autonomous allocation");
        stones.TreasuryReserve = stockpile - 1;
        pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        TickUntil(() => stones.SpentToday(pawnId, GuStoneAbsorption.Day) == 1,
            1500 + GuStoneAbsorptionDef.Current.absorptionTicks, "Native AI absorbs one stone during Cultivate");
        Check(PhysicalStoneCount() == stockpile - 1 && WorkGiver_GuAbsorbPrimevalStone.FindAutomaticJob(pawn) == null,
            "Only one stone leaves the stockpile and the daily allocation stops further spending");

        Prefs.DevMode = true;
        Check(aperture.TrySetDevelopmentState(new(1, GuMinorStage.Peak)), "Prepared a Rank 1 Peak fixture");
        string actor = pawn.GetUniqueLoadID();
        Check(aperture.TryAdjustCondition(actor, new("fixture", AptitudePoints: 95 - aperture.Aptitude)) || aperture.Aptitude == 95,
            "Prepared enough capacity for a Rank 1 assault");
        const long unit = IGuEssenceStock.UnitsPerEssence;
        Check(stock.TrySpend(stock.TotalUnits, default) && stock.TryDeposit(PeakQuality, 85 * unit),
            "Prepared Peak essence for nourishment");
        Check(GuApertureActions.Nourish(pawn, aperture).Execute(out _), "Prepared the wall with the existing nourishment order");
        TickUntil(() => aperture.WallNourishment >= aperture.WallNourishmentRequired, 5000, "Nourished the rank wall");
        Check(stock.TrySpend(stock.TotalUnits, default) && stock.TryDeposit(PeakQuality, unit), "Left one usable essence to test feasibility");
        aperture.AutonomousBreakthroughAllowed = true;
        Check(aperture.BreakthroughRefusal() == null && aperture.AutonomousBreakthroughRefusal() != null,
            "C1 can enter the assault but the pulse projection rules out success with one essence");
        for (int tick = 0; tick < 200; tick++) Find.TickManager.DoSingleTick();
        Check(!aperture.HasUnresolvedBreakthrough, "The native think tree does not start a hopeless attempt");
        Check(stock.TrySpend(stock.TotalUnits, default) && stock.TryDeposit(PeakQuality, 90 * unit), "Prepared enough Peak essence");
        Check(aperture.AutonomousBreakthroughRefusal() == null, "The nourished wall is feasible with stocked essence");
        if (pawn.CurJob != null) pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        TickUntil(() => aperture.HasUnresolvedBreakthrough && pawn.CurJobDef == JobGiver_GuBreakthrough.AssaultJob,
            600, "A permitted and feasible assault starts through the native think tree");
        aperture.AutonomousBreakthroughAllowed = false;
        Check(aperture.TryAbandon("fixture complete") && aperture.TrySetDevelopmentState(new(1, GuMinorStage.Initial)),
            "Prepared an Initial stage for the visual run");
        Check(stock.TrySpend(stock.TotalUnits, default) && stock.TryDeposit(new(1, GuMinorStage.Initial), 50 * unit),
            "Left enough essence for visible nourishment");

        ScheduleAllHours(pawn, TimeAssignmentDefOf.Anything);
        Check(new JobGiver_GuCultivate().GetPriority(pawn) > 0, "Anything admits voluntary cultivation");
        ScheduleAllHours(pawn, TimeAssignmentDefOf.Work);
        Check(new JobGiver_GuCultivate().GetPriority(pawn) == 0, "Work time preserves assigned duties");

        ScheduleAllHours(pawn, cultivate);
        pawn.timetable.SetAssignment(4, TimeAssignmentDefOf.Sleep);
        aperture.AutonomousCultivationAllowed = false;
        aperture.AutonomousBreakthroughAllowed = true;
        aperture.AutonomousRareAidsAllowed = true;
        stones.SetForPawn(pawnId, stones.ForPawn(pawnId) with { Automatic = false });
        GameDataSaveLoader.SaveGame(SaveName);
        AssertNoErrors("autonomous-cultivation-exercise");
    }

    private static void VerifyAutonomousCultivationReload()
    {
        var (pawn, aperture) = AutonomousCultivator();
        Check(pawn.timetable.times.Count == 24 && Enumerable.Range(0, 24).All(hour =>
            pawn.timetable.GetAssignment(hour) == (hour == 4 ? TimeAssignmentDefOf.Sleep : GuCultivationScheduleDefOf.GU_Cultivate)),
            "A fresh process restores Cultivate and Sleep blocks in their exact hours");
        Check(!aperture.AutonomousCultivationAllowed && aperture.AutonomousBreakthroughAllowed && aperture.AutonomousRareAidsAllowed
            && !GuStoneAbsorption.Settings.ForPawn(pawn.GetUniqueLoadID()).Automatic,
            "A fresh process restores all four nondefault permissions");
        AssertNoErrors("autonomous-cultivation-reload");
    }

    private static IEnumerable<Func<bool>> AutonomousCultivationVisual()
    {
        VerifyAutonomousCultivationReload();
        Prefs.DevMode = false;
        var (pawn, aperture) = AutonomousCultivator();
        Find.MainTabsRoot.SetCurrentTab(DefDatabase<MainButtonDef>.GetNamed("Schedule"));
        yield return Frames(8);
        foreach (var wait in Shot("01-cultivate-timetable")) yield return wait;
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Inspect);
        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn, false, false);
        InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Aperture));
        Find.CameraDriver.SetRootPosAndSize(pawn.DrawPos, 14f);
        yield return Frames(8);
        foreach (var wait in Shot("02-permissions")) yield return wait;

        aperture.AutonomousCultivationAllowed = true;
        ScheduleAllHours(pawn, GuCultivationScheduleDefOf.GU_Cultivate);
        pawn.needs.food.CurLevelPercentage = 1;
        pawn.needs.rest.CurLevelPercentage = 1;
        var stoolDef = DefDatabase<ThingDef>.GetNamed("Stool");
        var stool = ThingMaker.MakeThing(stoolDef, ThingDefOf.WoodLog);
        stool.SetFaction(Faction.OfPlayer);
        var seat = FindTargetCell(pawn.Map, pawn.Position, 3, 6, emptyCell: true);
        GenSpawn.Spawn(stool, seat, pawn.Map);
        if (pawn.CurJob != null) pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        TickUntil(() => pawn.CurJobDef == JobDriver_GuNourishAperture.NourishJob && pawn.pather.Moving,
            600, "The pawn starts a native walk to its cultivation seat without a direct order");
        seat = pawn.CurJob.targetA.Cell;
        foreach (var wait in Shot("03-walking-to-cultivate")) yield return wait;
        TickUntil(() => pawn.Position == seat && !pawn.pather.Moving && pawn.CurJobDef == JobDriver_GuNourishAperture.NourishJob,
            600, "The pawn arrives at the seat and cultivates");
        foreach (var wait in Shot("04-seated-cultivation")) yield return wait;

        aperture.AutonomousCultivationAllowed = false;
        TickUntil(() => pawn.CurJobDef != JobDriver_GuNourishAperture.NourishJob, 100, "Disabling cultivation stops autonomous wall nourishment");
        Prefs.DevMode = true;
        Check(aperture.TrySetDevelopmentState(new(1, GuMinorStage.Peak)), "Prepared a Rank 1 Peak cultivator");
        Prefs.DevMode = false;
        aperture.AutonomousCultivationAllowed = true;
        Check(aperture.AutonomousBreakthroughRefusal() != null && !aperture.HasUnresolvedBreakthrough,
            "A hopeless attempt leaves the session idle and has a feasibility explanation");
        yield return Frames(8);
        foreach (var wait in Shot("05-breakthrough-feasibility")) yield return wait;
        AssertNoErrors("autonomous-cultivation-visual");
    }
}
