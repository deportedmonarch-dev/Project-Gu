using System.Diagnostics;
using System.Text.Json;
using HarmonyLib;
using ProjectGu;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Interface;
using ProjectGu.Sustenance;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

// CM-1 Slice 3: actionable alerts on the 30-cultivator colony prepared by the Slice 2 large stage. Covers the CM1-9 feeding
// rules (starving always; hungry only when feeding is off or persistently blocked; ordinary hunger never), consolidated
// warnings (no per-Gu messages, one alert per concern), idle-cultivator alerts (deliberate limits are shown, never alerted: CM1-11), one-click
// actions, clearing after the fix, bounded refresh cost, rendered evidence and a fresh-process reload.
public sealed partial class LiveLifecycleChecks
{
    private static string CultivationAlertsStage => CommandValue("-gucm1alerts=");
    private static string CultivationAlertsStatePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "cultivation-alerts.json");
    private const string AlertsOwnerSave = "GU-OwnerTest-Cultivation-Alerts";

    private sealed record CultivationAlertsState(string[] FeedingOffGu, string[] BlockedByFoodGu, string FedHolder, double RefreshMs);

    private static int feedingMessages;
    private static int criticalMessages;

    private static void DispatchCultivationAlerts(string stage)
    {
        switch (stage)
        {
            case "alerts":
                shotFolderName = "cultivation-alerts-screenshots";
                Directory.CreateDirectory(ShotFolder);
                visualScript = CultivationAlertsRun().GetEnumerator();
                break;
            case "alertsreload": Run(VerifyCultivationAlertsReload, stage); break;
            case "alertsowner": Run(VerifyCultivationAlertsOwnerSave, stage); break;
            default: Run(() => throw new InvalidOperationException($"Unknown cultivation alerts stage '{stage}'."), stage); break;
        }
    }

    /// <summary>Counts every message the game shows: per-Gu hunger warnings must be gone; the critical alert announces once.</summary>
    private static void CountAlertMessages(Message msg)
    {
        string text = msg?.text ?? "";
        if (text.Contains(" is hungry", StringComparison.Ordinal) || text.Contains(" is starving", StringComparison.Ordinal)
            || text.Contains(" is withering", StringComparison.Ordinal)) feedingMessages++;
        if (text.Contains("Gu starving", StringComparison.Ordinal)) criticalMessages++;
    }

    private static void WatchMessages()
    {
        var harmony = new Harmony("projectgu.priority0test.cm1alerts");
        var target = AccessTools.Method(typeof(Messages), nameof(Messages.Message), new[] { typeof(Message), typeof(bool) });
        harmony.Patch(target, prefix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(CountAlertMessages)));
    }

    private static ThingDef Petals => DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidPetals");

    private static void GivePetals(Pawn pawn, int count)
    {
        var petals = ThingMaker.MakeThing(Petals);
        petals.stackCount = count;
        Check(pawn.inventory.innerContainer.TryAdd(petals), $"Gave {pawn.LabelShort} {count} moon orchid petals");
    }

    private static IEnumerable<GuFeedingAttentionEntry> AllConcernEntries() => GuCultivationAlerts.Starving.Concat(GuCultivationAlerts.Blocked);

    private static void RestNeeds(IEnumerable<Pawn> pawns)
    {
        foreach (var pawn in pawns)
        {
            pawn.needs.food.CurLevelPercentage = 1;
            pawn.needs.rest.CurLevelPercentage = 1;
        }
    }

    private static IEnumerable<Func<bool>> CultivationAlertsRun()
    {
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        Find.TickManager.Pause();
        WatchMessages();
        var registry = IndividualRegistry;
        var sustenance = GuSustenanceComponent.Instance;
        var policies = TabPolicies;
        GuCultivationTable.MarkDirty();
        var rows = GuCultivationTable.AllRows.ToList();
        Check(rows.Count == 30, $"The prepared colony lists 30 cultivators ({rows.Count})");
        RestNeeds(rows.Select(row => row.Pawn));

        var starvingHolder = rows.Single(row => row.GuStarving > 0).Pawn;
        var offHolder = rows.Single(row => row.IsMortal && !row.AutoFeed && row.GuHungry > 0).Pawn;
        var onHungry = rows.Where(row => row.AutoFeed && row.GuHungry > 0 && row.GuStarving == 0).Select(row => row.Pawn).ToList();
        Check(onHungry.Count >= 4, $"Several cultivators with automatic feeding on keep a hungry Gu ({onHungry.Count})");

        // 1. Fresh load, before any provisioning attempt: starving always; hungry only with feeding off; ordinary hunger never.
        GuCultivationAlerts.RefreshNow();
        string Describe(IEnumerable<GuFeedingAttentionEntry> entries) =>
            string.Join("; ", entries.Select(e => $"{e.Name} {e.Where} {e.Concern} [{e.Obstacle ?? "-"}]"));
        Report($"After load: starving [{Describe(GuCultivationAlerts.Starving)}]; blocked [{Describe(GuCultivationAlerts.Blocked)}]");
        Check(GuCultivationAlerts.Starving.Count == 1 && GuCultivationAlerts.Starving[0].Holder == starvingHolder,
            "The starving Gu raises the critical alert at once, before any feeding attempt");
        Check(GuCultivationAlerts.Blocked.Count == 1 && GuCultivationAlerts.Blocked[0].Holder == offHolder
            && GuCultivationAlerts.Blocked[0].Concern == GuFeedingConcern.FeedingOff
            && GuCultivationAlerts.Blocked[0].Obstacle == $"automatic feeding is off for {offHolder.LabelShort} (individual setting)",
            "A hungry Gu whose cultivator's automatic feeding is off is flagged with that obstacle");
        Check(!AllConcernEntries().Any(e => onHungry.Contains(e.Holder)),
            "Hungry Gu whose automatic feeding has not failed raise no alert (CM1-9: ordinary hunger never alerts)");
        Check(sustenance.Concerns(registry).Count >= onHungry.Count + 2, "After load the alert cache seeded every hungry Gu once");

        // 2. Ordinary hunger with working feeding: food within reach, so the next attempt feeds it and nothing is ever flagged.
        var fedHolder = onHungry[0];
        GivePetals(fedHolder, 20);
        var fedGu = registry.ApertureOccupants(Apertures(fedHolder).Single())
            .Single(r => GuSustenance.Snapshot(registry, r).Level >= GuNourishmentLevel.Hungry);

        // 3. Two in-game hours: every hungry Gu is visited twice. Without food the obstacle becomes persistent.
        int messagesBefore = feedingMessages;
        int start = Find.TickManager.TicksGame;
        bool fedEverFlagged = false;
        for (int tick = 0; tick < 2 * GuSustenanceComponent.SweepPeriod + 2 * GuSustenanceComponent.SweepInterval; tick++)
        {
            Find.TickManager.DoSingleTick();
            if (tick % GuCultivationAlerts.RefreshTicks == 0)
            {
                GuCultivationAlerts.RefreshIfDue();
                fedEverFlagged |= AllConcernEntries().Any(e => e.Record == fedGu);
            }
        }
        RestNeeds(rows.Select(row => row.Pawn));
        GuCultivationAlerts.RefreshNow();
        Report($"After {Find.TickManager.TicksGame - start} ticks: starving [{Describe(GuCultivationAlerts.Starving)}]; blocked [{Describe(GuCultivationAlerts.Blocked)}]");
        Check(!fedEverFlagged && GuSustenance.Snapshot(registry, fedGu).Level < GuNourishmentLevel.Hungry
            && sustenance.LastProvision.TryGetValue(fedGu.Id, out var fed) && fed.Fed,
            $"{fedHolder.LabelShort}'s hungry Gu was fed automatically from inventory and never flagged");
        var foodBlocked = GuCultivationAlerts.Blocked.Where(e => e.Concern == GuFeedingConcern.FeedingBlocked).ToList();
        var expectedBlocked = onHungry.Skip(1).ToList();
        Check(expectedBlocked.All(p => foodBlocked.Any(e => e.Holder == p && e.Obstacle == $"no moon orchid petals in {p.LabelShort}'s inventory or reachable stockpiles")),
            $"Hungry Gu with no food in reach are flagged after two failed attempts, naming the food and the cultivator ({foodBlocked.Count})");
        Check(GuCultivationAlerts.Blocked.Count == expectedBlocked.Count + 1 && GuCultivationAlerts.Starving.Count == 1,
            "All of them share one feeding alert, and the starving Gu stays in the one critical alert");
        Check(feedingMessages == messagesBefore,
            $"No per-Gu hunger or starvation message was sent while {AllConcernEntries().Count()} Gu needed attention ({feedingMessages - messagesBefore})");
        string blockedText = new Alert_GuFeedingBlocked().GetExplanation().Resolve();
        Report("Feeding alert explanation:\n" + blockedText);
        Check(expectedBlocked.All(p => blockedText.Contains(p.LabelShort + "'s aperture", StringComparison.Ordinal))
            && blockedText.Split("To fix: store moon orchid petals in a stockpile").Length == 2
            && blockedText.Contains("No moon orchid petals within reach (", StringComparison.Ordinal)
            && blockedText.Contains("To fix: turn automatic feeding on for them in the Cultivation tab", StringComparison.Ordinal),
            "The feeding alert names every affected cultivator and obstacle, and lists each distinct action once");

        // 4. CM1-11: deliberate limits (held breakthrough, daily limit, treasury reserve) are shown, never alerted; obstacles alert.
        Prefs.DevMode = true;
        var used = new HashSet<Pawn>(onHungry.Append(starvingHolder).Append(offHolder));
        var candidates = rows.Where(row => row.IsMortal && row.ManageRefusal == null && !used.Contains(row.Pawn) && row.Rank < 5).ToList();
        var breaker = candidates.First(row => row.Stage == 3 && !row.Settings.Breakthrough).Pawn;
        var breakerAperture = Apertures(breaker).Single();
        long goal = (long)AccessTools.Property(typeof(Hediff_Aperture), "WallGoal").GetValue(breakerAperture);
        AccessTools.Field(typeof(Hediff_Aperture), "wallNourishment").SetValue(breakerAperture, goal);
        var stock = breakerAperture.PrimevalEssence;
        var peak = new GuEssenceQuality(breakerAperture.Rank, GuMinorStage.Peak);
        long unit = IGuEssenceStock.UnitsPerEssence;
        stock.TrySpend(stock.TotalUnits, default);
        for (long amount = 90; amount > 0 && !stock.TryDeposit(peak, amount * unit); amount /= 2) { }
        Check(breakerAperture.BreakthroughRefusal() == null, $"{breaker.LabelShort} is ready to break through ({breakerAperture.BreakthroughRefusal() ?? "ready"})");

        var idleRows = candidates.Where(row => row.Stage < 3 && row.Pawn != breaker && row.Settings.Stones.Allowed && row.Settings.Stones.Automatic).ToList();
        var limited = idleRows[0].Pawn;
        var reserved = idleRows[1].Pawn;
        foreach (var pawn in new[] { limited, reserved })
        {
            var aperture = Apertures(pawn).Single();
            aperture.PrimevalEssence.TrySpend(aperture.PrimevalEssence.TotalUnits, default);
            ScheduleAllHours(pawn, GuCultivationScheduleDefOf.GU_Cultivate);
            if (pawn.CurJob != null) pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, startNewJob: false);
        }
        Check(GuCultivationBulk.SetDailyLimit(policies, new[] { GuCultivationTable.Row(limited).Target }, 1).Changed.Count == 1, "Set a daily stone limit of 1");
        GuStoneAbsorption.Settings.RecordStone(limited.GetUniqueLoadID(), GuStoneAbsorption.Day);
        int oldReserve = GuStoneAbsorption.Settings.TreasuryReserve;
        GuStoneAbsorption.Settings.TreasuryReserve = 1000;
        Prefs.DevMode = false;
        RestNeeds(rows.Select(row => row.Pawn));
        GuCultivationTable.MarkDirty();
        GuCultivationAlerts.RefreshNow();
        string IdleList() => string.Join("; ", GuCultivationAlerts.Idle.Select(row => $"{row.Pawn.LabelShort}: {row.IdleCause} -> {row.IdleAction}"));
        string idleList = IdleList();
        Report($"Deliberate limits in place; idle alert: [{idleList}]");
        // CM1-11: a deliberately prohibited breakthrough and the player's own stone limits are shown in the tab, never alerted.
        var breakerRow = GuCultivationTable.Row(breaker);
        Check(breakerRow.BreakthroughHeld != null && breakerRow.ProgressLabel == "Ready · held"
            && breakerRow.ProgressTip.Contains("not permitted", StringComparison.Ordinal) && !breakerRow.NeedsAttention,
            $"The ready cultivator whose policy forbids breakthroughs shows 'Ready · held' with the reason, without needing attention ({breakerRow.BreakthroughHeld})");
        Check(!typeof(Alert_GuStarving).Assembly.GetTypes().Any(t => t.Name.Contains("Breakthrough") && typeof(Alert).IsAssignableFrom(t)),
            "No breakthrough alert exists: every current case is a deliberate prohibition or ordinary progress");
        foreach (var (pawn, limit) in new[] { (limited, "daily stone budget"), (reserved, "treasury reserve (1000)") })
        {
            var row = GuCultivationTable.Row(pawn);
            Check(!GuCultivationAlerts.Idle.Any(r => r.Pawn == pawn) && !row.NeedsAttention
                && row.Activity.StartsWith("Held by your limits: ", StringComparison.Ordinal) && row.Activity.Contains(limit, StringComparison.Ordinal)
                && row.ActivityTip.Contains("To change it: ", StringComparison.Ordinal),
                $"{pawn.LabelShort}, held by the {limit}, is shown as held with how to change it, and raises no alert ({row.Activity})");
        }
        // Restoring the reserve uncovers a real obstacle for the reserve fixture: every stone on this map is forbidden.
        GuStoneAbsorption.Settings.TreasuryReserve = oldReserve;
        GuCultivationTable.MarkDirty();
        GuCultivationAlerts.RefreshNow();
        idleList = IdleList();
        var stoneStacks = Find.CurrentMap.listerThings.ThingsOfDef(GuStoneAbsorption.StoneDef);
        Report($"Stones on the map: {string.Join(", ", stoneStacks.Select(t => $"{t.stackCount}{(t.IsForbidden(Faction.OfPlayer) ? " forbidden" : "")}"))}; idle alert: [{idleList}]");
        Check(stoneStacks.All(t => t.IsForbidden(Faction.OfPlayer)), "Precondition: no usable primeval stone on the map");
        Check(GuCultivationAlerts.Idle.Any(row => row.Pawn == reserved && row.IdleCause.Contains("no usable primeval stones")
                && row.IdleAction.StartsWith("bring primeval stones to this map, or unforbid", StringComparison.Ordinal)),
            $"An obstacle to permitted cultivation (no usable stones) raises the idle alert with its action [{idleList}]");
        Check(!GuCultivationAlerts.Idle.Any(row => row.Pawn == limited), "The daily-limit cultivator still raises no alert");

        // Bounded cost: one alert rebuild covers 30 cultivators and every hungry Gu.
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < 20; i++) GuCultivationAlerts.RefreshNow();
        watch.Stop();
        double refreshMs = watch.Elapsed.TotalMilliseconds / 20;
        Report($"Alert cache rebuild: {refreshMs:F2} ms for {rows.Count} cultivators and {sustenance.Concerns(registry).Count} hungry Gu (at most once per {GuCultivationAlerts.RefreshTicks} ticks)");
        Check(refreshMs < 10, $"An alert rebuild is cheap enough for once every 250 ticks ({refreshMs:F2} ms)");

        // 5. Rendered: the native alert readout, each explanation, and one-click actions.
        Find.CameraDriver.SetRootPosAndSize(Find.CurrentMap.Center.ToVector3Shifted(), 30f);
        yield return Frames(80);
        var readout = (AlertsReadout)AccessTools.Field(typeof(UIRoot_Play), "alerts").GetValue(Find.UIRoot);
        var active = (List<Alert>)AccessTools.Field(typeof(AlertsReadout), "activeAlerts").GetValue(readout);
        Check(active.OfType<Alert_GuStarving>().Count() == 1 && active.OfType<Alert_GuFeedingBlocked>().Count() == 1
            && active.OfType<Alert_GuCultivatorsIdle>().Count() == 1,
            $"The native readout shows each cultivation alert exactly once ({string.Join(", ", active.Select(a => a.GetType().Name))})");
        Check(criticalMessages <= 1 && feedingMessages == messagesBefore,
            $"The critical alert announced itself at most once and no per-Gu message appeared ({criticalMessages} critical)");
        foreach (var wait in RequiredTabShot("10-alerts-readout")) yield return wait;
        int shot = 11;
        foreach (var alert in new Alert[] { active.OfType<Alert_GuStarving>().Single(), active.OfType<Alert_GuFeedingBlocked>().Single(),
                     active.OfType<Alert_GuCultivatorsIdle>().Single() })
        {
            var pane = new AlertPaneWindow(alert);
            Find.WindowStack.Add(pane);
            yield return Frames(8);
            foreach (var wait in RequiredTabShot($"{shot++}-explanation-{alert.GetType().Name}")) yield return wait;
            pane.Close(false);
            yield return Frames(2);
        }

        // The tab shows the deliberate limits (held breakthrough, daily limit) that raise no alert, beside the real obstacles.
        GuCultivationTable.AttentionOnly = false;
        GuCultivationTable.Search = "";
        foreach (var wait in OpenCultivationTab()) yield return wait;
        SortTab("GU_CultivationActivity", descending: true);
        yield return Frames(8);
        foreach (var wait in RequiredTabShot("14-tab-held-limits-not-alerted")) yield return wait;
        Find.MainTabsRoot.EscapeCurrentTab(false);
        yield return Frames(4);

        // One owner save for gameplay acceptance (alerts, grouping on 30 cultivators, spring work): spring research done.
        if (DefDatabase<ResearchProjectDef>.GetNamedSilentFail("GU_SpringCultivation") is { IsFinished: false } spring)
            Find.ResearchManager.FinishProject(spring, doCompletionLetter: false);
        PublishCultivationOwnerSaveNow(AlertsOwnerSave);

        var feedingAlert = active.OfType<Alert_GuFeedingBlocked>().Single();
        Find.Selector.ClearSelection();
        AccessTools.Method(typeof(Alert), "OnClick").Invoke(feedingAlert, null);
        yield return Frames(6);
        Check(Find.Selector.SelectedPawns.Any(p => GuCultivationAlerts.Blocked.Any(e => e.Holder == p)),
            "Clicking the feeding alert selects a cultivator whose Gu need food");
        GuCultivationTable.Search = "zzz";
        var idleAlert = active.OfType<Alert_GuCultivatorsIdle>().Single();
        AccessTools.Method(typeof(Alert_GuCultivatorsIdle), "OnClick", Type.EmptyTypes).Invoke(idleAlert, null);
        yield return Frames(12);
        Check(Find.MainTabsRoot.OpenTab == CultivationButton && GuCultivationTable.AttentionOnly && GuCultivationTable.Search.Length == 0,
            "Clicking the idle alert opens the Cultivation tab filtered to cultivators needing attention");
        var shown = CurrentTabTable().PawnsListForReading;
        Check(new[] { reserved, offHolder, starvingHolder }.All(shown.Contains) && !shown.Contains(breaker) && !shown.Contains(limited),
            "The filtered tab lists every cultivator the alerts name, and not those held only by deliberate limits");
        foreach (var wait in RequiredTabShot("15-tab-opened-from-alert")) yield return wait;
        Find.MainTabsRoot.EscapeCurrentTab(false);
        GuCultivationTable.AttentionOnly = false;

        // 6. Fixing each cause clears it: permission and limit (tab state), the stone obstacle, feeding, food for the starving Gu.
        Check(GuCultivationBulk.SetPermission(policies, new[] { GuCultivationTable.Row(breaker).Target }, GuPolicyField.Breakthrough, true).Changed.Count == 1,
            "Allowed the breakthrough from the tab's change path");
        Check(GuCultivationBulk.SetDailyLimit(policies, new[] { GuCultivationTable.Row(limited).Target }, 5).Changed.Count == 1, "Raised the daily limit");
        GuCultivationTable.MarkDirty();
        GuCultivationAlerts.RefreshNow();
        Check(GuCultivationTable.Row(breaker).BreakthroughHeld == null, "Allowing the breakthrough removes the held state");
        Check(GuCultivationAlerts.Idle.Any(row => row.Pawn == limited && row.IdleCause.Contains("no usable primeval stones")),
            "With the daily limit raised, the real obstacle behind it (no usable stones) now alerts");
        foreach (var stack in stoneStacks) stack.SetForbidden(false, warnOnFail: false);
        sustenance.SetAutoTend(offHolder, true);
        GivePetals(offHolder, 20);
        GivePetals(starvingHolder, 20);
        GuCultivationTable.MarkDirty();
        GuCultivationAlerts.RefreshIfDue();
        Check(!GuCultivationAlerts.Idle.Any(row => row.Pawn == limited || row.Pawn == reserved),
            $"Unforbidding the stones clears the idle alert for both cultivators [{IdleList()}]");
        Check(GuCultivationAlerts.Blocked.All(e => e.Holder != offHolder || e.Concern != GuFeedingConcern.FeedingOff),
            "Turning automatic feeding on removes the feeding-off obstacle at once");
        for (int tick = 0; tick < GuCultivationAlerts.RefreshTicks + GuSustenanceComponent.SweepPeriod; tick++) Find.TickManager.DoSingleTick();
        GuCultivationAlerts.RefreshIfDue();
        Check(GuCultivationAlerts.Starving.Count == 0, "Once food is in reach the starving Gu is fed automatically and the critical alert clears");
        Check(!GuCultivationAlerts.Blocked.Any(e => e.Holder == offHolder || e.Holder == starvingHolder), "Their Gu leave the feeding alert");
        Check(feedingMessages == messagesBefore, "Still no per-Gu hunger message");
        yield return Frames(60);
        foreach (var wait in RequiredTabShot("16-alerts-after-fixes")) yield return wait;

        var state = new CultivationAlertsState(
            GuCultivationAlerts.Blocked.Where(e => e.Concern == GuFeedingConcern.FeedingOff).Select(e => e.Record.Id).Order().ToArray(),
            GuCultivationAlerts.Blocked.Where(e => e.Concern == GuFeedingConcern.FeedingBlocked).Select(e => e.Record.Id).Order().ToArray(),
            fedHolder.GetUniqueLoadID(), refreshMs);
        File.WriteAllText(CultivationAlertsStatePath, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
        GameDataSaveLoader.SaveGame(SaveName);
        AssertNoErrors("cultivation-alerts-run");
        Report("PASS alerts");
    }

    /// <summary>A fresh process: feeding-off concerns and starving Gu appear at once; food obstacles return after two attempts.</summary>
    private static void VerifyCultivationAlertsReload()
    {
        DebugSettings.enableStoryteller = false;
        var expected = JsonSerializer.Deserialize<CultivationAlertsState>(File.ReadAllText(CultivationAlertsStatePath));
        GuCultivationAlerts.RefreshNow();
        Check(GuCultivationAlerts.Starving.Count == 0, "No Gu is starving after reload");
        Check(GuCultivationAlerts.Blocked.Where(e => e.Concern == GuFeedingConcern.FeedingOff).Select(e => e.Record.Id).Order().SequenceEqual(expected.FeedingOffGu),
            "Feeding-off concerns reappear immediately after a fresh load");
        Check(!GuCultivationAlerts.Blocked.Any(e => e.Concern == GuFeedingConcern.FeedingBlocked),
            "Food obstacles are not assumed after a load: provisioning must fail again first");
        for (int tick = 0; tick < 2 * GuSustenanceComponent.SweepPeriod + 2 * GuSustenanceComponent.SweepInterval; tick++) Find.TickManager.DoSingleTick();
        foreach (var pawn in PawnsFinder.AllMaps_FreeColonistsSpawned) { pawn.needs.food.CurLevelPercentage = 1; pawn.needs.rest.CurLevelPercentage = 1; }
        GuCultivationAlerts.RefreshNow();
        // A Gu may have crossed into starvation meanwhile; it must then carry the same obstacle in the critical alert.
        var blocked = GuCultivationAlerts.Blocked.Where(e => e.Concern == GuFeedingConcern.FeedingBlocked)
            .Concat(GuCultivationAlerts.Starving.Where(e => e.Obstacle != null)).Select(e => e.Record.Id).ToList();
        Check(expected.BlockedByFoodGu.All(blocked.Contains), $"After two failed attempts the same food obstacles are flagged again ({blocked.Count})");
        Check(File.Exists(GenFilePaths.FilePathForSavedGame(AlertsOwnerSave)), "The prepared alerts owner save exists");
        AssertNoErrors("cultivation-alerts-reload");
        // The next stage loads the exact stripped owner save in a fresh process.
        File.Copy(GenFilePaths.FilePathForSavedGame(AlertsOwnerSave), GenFilePaths.FilePathForSavedGame(SaveName), overwrite: true);
    }

    /// <summary>
    /// The stripped owner save as installed for gameplay acceptance: it loads without the test mod's data and opens with the
    /// acceptance situations in place (a starving Gu, feeding off, an idle cultivator with no usable stones, a held breakthrough
    /// and a held daily limit raising no alert), on the 30-cultivator colony used for grouping, with spring research done.
    /// </summary>
    private static void VerifyCultivationAlertsOwnerSave()
    {
        DebugSettings.enableStoryteller = false;
        Find.TickManager.Pause();
        Check(!File.ReadAllText(GenFilePaths.FilePathForSavedGame(AlertsOwnerSave)).Contains("priority0test", StringComparison.Ordinal),
            "The owner save has no test mod reference");
        GuCultivationTable.MarkDirty();
        var rows = GuCultivationTable.AllRows.ToList();
        GuCultivationAlerts.RefreshNow();
        Report($"Owner save: {rows.Count} cultivators; starving {GuCultivationAlerts.Starving.Count}, blocked {GuCultivationAlerts.Blocked.Count}, "
            + $"idle [{string.Join("; ", GuCultivationAlerts.Idle.Select(r => r.Pawn.LabelShort + ": " + r.IdleCause))}], "
            + $"held breakthroughs {rows.Count(r => r.BreakthroughHeld != null)}, held by limits {rows.Count(r => r.Activity?.StartsWith("Held by your limits", StringComparison.Ordinal) == true)}");
        Check(rows.Count == 30, "The owner save lists the 30 cultivators");
        Check(GuCultivationAlerts.Starving.Count >= 1 && GuCultivationAlerts.Blocked.Any(e => e.Concern == GuFeedingConcern.FeedingOff),
            "The owner save opens with a starving Gu and a Gu whose automatic feeding is off");
        Check(GuCultivationAlerts.Idle.Any(r => r.IdleCause.Contains("no usable primeval stones")), "The owner save opens with an idle cultivator and no usable stones");
        Check(rows.Any(r => r.BreakthroughHeld != null && !r.NeedsAttention), "The owner save has a held breakthrough that needs no attention");
        Check(DefDatabase<ResearchProjectDef>.GetNamed("GU_SpringCultivation").IsFinished, "Spring cultivation research is done in the owner save");
        AssertNoErrors("cultivation-alerts-owner-save");
    }

    /// <summary>Saves the running game, strips the test mod from the copy and keeps it under an owner-save name.</summary>
    private static void PublishCultivationOwnerSaveNow(string name)
    {
        GameDataSaveLoader.SaveGame(name);
        StripOwnerTestSave(GenFilePaths.FilePathForSavedGame(name));
        Report($"Prepared owner save {name}");
    }

    /// <summary>Draws a native alert's own explanation pane (Alert.DrawInfoPane) for the screenshot, as hovering would.</summary>
    private sealed class AlertPaneWindow : Window
    {
        private readonly Alert alert;

        public AlertPaneWindow(Alert alert)
        {
            this.alert = alert;
            doWindowBackground = false;
            drawShadow = false;
            absorbInputAroundWindow = false;
            preventCameraMotion = false;
            layer = WindowLayer.GameUI;
        }

        public override Vector2 InitialSize => new(1f, 1f);

        protected override void SetInitialSizeAndPosition() => windowRect = new Rect(UI.screenWidth - 160f, 80f, 1f, 1f);

        public override void DoWindowContents(Rect inRect) => alert.DrawInfoPane();
    }
}
