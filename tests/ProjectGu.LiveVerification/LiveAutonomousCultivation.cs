using System.Diagnostics;
using System.Runtime.InteropServices;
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
        EnsureCultivationEligible(pawn, aperture, "autonomous stone absorption");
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
        // F1 diagnostic: the elder's job changes during the wait, and the gate and stack state if absorption does not happen.
        var timeline = new List<string>();
        string lastJob = null;
        int waited = 0;
        TickUntil(() =>
        {
            string job = pawn.CurJob == null ? "none" : $"{pawn.CurJobDef.defName}@{pawn.CurJob.targetA}";
            if (job != lastJob && timeline.Count < 40) timeline.Add($"{waited}:{job}");
            lastJob = job;
            waited++;
            return stones.SpentToday(pawnId, GuStoneAbsorption.Day) == 1;
        }, 1500 + GuStoneAbsorptionDef.Current.absorptionTicks);
        string StackState() => string.Join(", ", pawn.Map.listerThings.ThingsOfDef(GuStoneAbsorption.StoneDef).Select(stack =>
            $"{stack.stackCount}@{stack.Position} d={stack.Position.DistanceTo(pawn.Position):0.#}"
            + $" refusal={GuStoneAbsorption.StackRefusal(pawn, stack, manual: false, carried: false) ?? "none"}"
            + $" reservedBy={pawn.Map.reservationManager.FirstRespectedReserver(stack, pawn)?.LabelShort ?? "none"}"
            + $" reach={pawn.CanReach(stack, Verse.AI.PathEndMode.Touch, Danger.Some)}"))
            + "; carriers=" + string.Join(", ", pawn.Map.mapPawns.AllPawnsSpawned.Where(other => other.carryTracker?.CarriedThing?.def == GuStoneAbsorption.StoneDef
                || other.CurJob?.targetA.Thing?.def == GuStoneAbsorption.StoneDef || other.CurJob?.targetB.Thing?.def == GuStoneAbsorption.StoneDef)
                .Select(other => $"{other.LabelShort}:{other.CurJobDef?.defName}"));
        Check(stones.SpentToday(pawnId, GuStoneAbsorption.Day) == 1, "Native AI absorbs one stone during Cultivate"
            + $" (diagnostic: waited={waited}; timeline=[{string.Join(" ", timeline)}]"
            + $"; wallRequired={aperture.WallNourishmentRequired:0.###}; canAdvanceMinor={aperture.CanAdvanceMinorStage}"
            + $"; unresolvedBreakthrough={aperture.HasUnresolvedBreakthrough}; drawFromReserve={GuStoneAbsorption.CanDrawFromReserve(pawn.Map, carried: false)}"
            + $"; autoJob60={WorkGiver_GuAbsorbPrimevalStone.FindAutomaticJob(pawn, maxDistance: 60f)?.def.defName ?? "none"}"
            + $"; stacks=[{StackState()}]; drafted={pawn.Drafted}; mental={pawn.MentalStateDef?.defName ?? "none"}"
            + $"; pawnRefusal={GuStoneAbsorption.PawnRefusal(pawn, manual: false) ?? "none"}"
            + $"; cultivateNow={ProjectGu.Jobs.JobGiver_GuCultivate.CanCultivateNow(pawn, aperture)}"
            + $"; cultivateRefusal={ProjectGu.Cultivation.GuCultivationRules.Refusal(pawn, ProjectGu.Cultivation.GuCultivationOperation.Cultivate, aperture: aperture) ?? "none"}"
            + $"; schedule={ProjectGu.Cultivation.GuCultivationSchedule.AllowsCultivation(pawn)}"
            + $"; interruption={Hediff_Aperture.InterruptionReason(pawn) ?? "none"}; danger={pawn.Map.dangerWatcher.DangerRating}"
            + $"; job={pawn.CurJobDef?.defName ?? "none"}; stones={PhysicalStoneCount()}; reserve={stones.TreasuryReserve}"
            + $"; settings={stones.ForPawn(pawnId)}; spent={stones.SpentToday(pawnId, GuStoneAbsorption.Day)})");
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
        if (pawn.CurJob != null) pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, startNewJob: false);

        ScheduleAllHours(pawn, TimeAssignmentDefOf.Anything);
        var cultivation = new JobGiver_GuCultivate();
        Check(cultivation.GetPriority(pawn) > 0
            && cultivation.TryIssueJobPackage(pawn, default).Job?.def == JobDriver_GuNourishAperture.NourishJob,
            "Anything offers voluntary nourishment when the pawn has usable essence");
        ScheduleAllHours(pawn, TimeAssignmentDefOf.Work);
        Check(cultivation.GetPriority(pawn) == 0, "Work time preserves assigned duties");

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
        Find.TickManager.Pause();
        var (pawn, aperture) = AutonomousCultivator();
        Find.MainTabsRoot.SetCurrentTab(DefDatabase<MainButtonDef>.GetNamed("Schedule"));
        yield return Frames(8);
        foreach (var wait in RequiredAutonomousCultivationShot("01-cultivate-timetable")) yield return wait;
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Inspect);
        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn, false, false);
        InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Aperture));
        Find.CameraDriver.SetRootPosAndSize(pawn.DrawPos, 14f);
        yield return Frames(8);
        foreach (var wait in RequiredAutonomousCultivationShot("02-permissions")) yield return wait;

        aperture.AutonomousCultivationAllowed = true;
        ScheduleAllHours(pawn, GuCultivationScheduleDefOf.GU_Cultivate);
        pawn.needs.food.CurLevelPercentage = 1;
        pawn.needs.rest.CurLevelPercentage = 1;
        var stoolDef = DefDatabase<ThingDef>.GetNamed("Stool");
        var stool = ThingMaker.MakeThing(stoolDef, ThingDefOf.WoodLog);
        stool.SetFaction(Faction.OfPlayer);
        var start = pawn.Position;
        var seat = FindTargetCell(pawn.Map, start, 3, 6, emptyCell: true);
        GenSpawn.Spawn(stool, seat, pawn.Map);
        if (pawn.CurJob != null) pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        foreach (var wait in StepUntil(() => pawn.CurJobDef == JobDriver_GuNourishAperture.NourishJob
            && pawn.CurJob.targetA.Cell == seat && pawn.pather.Moving && pawn.Position != start,
            600, "The pawn walks toward the fixture stool without a direct order")) yield return wait;
        // Waylith's pawn tween rate is zero during paused single-stepping.
        pawn.Drawer.tweener.ResetTweenedPosToRoot();
        Check(pawn.DrawPos.ToIntVec3() != start, "The walking frame shows the pawn away from its starting cell");
        foreach (var wait in RequiredAutonomousCultivationShot("03-walking-to-cultivate")) yield return wait;
        foreach (var wait in StepUntil(() => pawn.Position == seat && !pawn.pather.Moving
            && pawn.CurJobDef == JobDriver_GuNourishAperture.NourishJob && pawn.IsHashIntervalTick(100),
            600, "The pawn arrives at the fixture stool and gives the meditation cue")) yield return wait;
        pawn.Drawer.tweener.ResetTweenedPosToRoot();
        Check(pawn.DrawPos.ToIntVec3() == seat, "The seated frame shows the pawn on its stool");
        yield return Frames(8);
        foreach (var wait in RequiredAutonomousCultivationShot("04-seated-cultivation")) yield return wait;

        aperture.AutonomousCultivationAllowed = false;
        TickUntil(() => pawn.CurJobDef != JobDriver_GuNourishAperture.NourishJob, 100, "Disabling cultivation stops autonomous wall nourishment");
        Prefs.DevMode = true;
        Check(aperture.TrySetDevelopmentState(new(1, GuMinorStage.Peak)), "Prepared a Rank 1 Peak cultivator");
        Prefs.DevMode = false;
        const long unit = IGuEssenceStock.UnitsPerEssence;
        var stock = aperture.PrimevalEssence;
        Check(stock.TrySpend(stock.TotalUnits, default) && stock.TryDeposit(PeakQuality, 85 * unit), "Prepared Peak essence for nourishment");
        Check(GuApertureActions.Nourish(pawn, aperture).Execute(out _), "Prepared the rank wall for the visual feasibility check");
        TickUntil(() => aperture.WallNourishment >= aperture.WallNourishmentRequired, 5000, "Nourished the rank wall");
        Check(stock.TrySpend(stock.TotalUnits, default) && stock.TryDeposit(PeakQuality, unit), "Left one usable essence");
        aperture.AutonomousCultivationAllowed = true;
        Check(aperture.BreakthroughRefusal() == null && aperture.AutonomousBreakthroughRefusal() != null && !aperture.HasUnresolvedBreakthrough,
            "The nourished wall is ready, but a hopeless assault remains idle with a feasibility explanation");
        yield return Frames(8);
        foreach (var wait in RequiredAutonomousCultivationShot("05-breakthrough-feasibility")) yield return wait;
        AssertNoErrors("autonomous-cultivation-visual");
    }

    private static IEnumerable<Func<bool>> RequiredAutonomousCultivationShot(string name)
    {
        float requestedAt = UnityEngine.Time.realtimeSinceStartup;
        Note($"Capture request {name}: {AutonomousCultivationCaptureState()}");
        foreach (var wait in Shot(name)) yield return wait;

        string path = Path.Combine(ShotFolder, name + ".png");
        bool HasImage() => new FileInfo(path) is { Exists: true, Length: > 0 };
        // Unity writes the screenshot asynchronously after the frame is rendered.
        float deadline = UnityEngine.Time.realtimeSinceStartup + 2f;
        yield return () => HasImage() || UnityEngine.Time.realtimeSinceStartup >= deadline;
        bool written = HasImage();
        float elapsed = UnityEngine.Time.realtimeSinceStartup - requestedAt;
        Note($"Capture result {name}: written={written}, elapsed={elapsed:F2}s, {AutonomousCultivationCaptureState()}");
        Check(written, $"Autonomous cultivation screenshot missing or empty: {path}");
    }

    private static string AutonomousCultivationCaptureState()
    {
        string screen = $"screen={UnityEngine.Screen.width}x{UnityEngine.Screen.height}, "
            + $"screenMode={UnityEngine.Screen.fullScreenMode}, runInBackground={Prefs.RunInBackground}";
        if (!OperatingSystem.IsWindows()) return screen;

        using var process = Process.GetCurrentProcess();
        IntPtr window = process.MainWindowHandle;
        return $"{screen}, windowFound={window != IntPtr.Zero}, foreground={window != IntPtr.Zero && window == GetForegroundWindow()}, "
            + $"minimized={window != IntPtr.Zero && IsIconic(window)}";
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr window);
}
