using System.Diagnostics;
using System.Text.Json;
using HarmonyLib;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using ProjectGu.Interface;
using ProjectGu.Sustenance;
using RimWorld;
using Verse;
using Verse.AI;

// CM-1 Slice 2: the Cultivation main tab on a small clan colony and on a larger cultivator population (24+ mortals of mixed
// ranks, 3 immortals, 60+ Gu), with rendered evidence, bulk management through the tab's own change path, and a
// fresh-process reload that keeps every assignment and individual setting.
public sealed partial class LiveLifecycleChecks
{
    private static string CultivationTabStage => CommandValue("-gucm1tab=");
    private static string CultivationTabStatePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "cultivation-tab.json");

    private sealed record CultivationTabState(int Rows, int Mortals, int Immortals, int Gu, string[] Assignments, double RefreshMs);

    private static MainButtonDef CultivationButton => DefDatabase<MainButtonDef>.GetNamed("GU_Cultivation");
    private static GuCultivationPolicies TabPolicies => Current.Game.GetComponent<GuWorldComponent>().Cultivation.Policies;

    private static void DispatchCultivationTab(string stage)
    {
        switch (stage)
        {
            case "small":
            case "large":
                shotFolderName = "cultivation-tab-screenshots";
                Directory.CreateDirectory(ShotFolder);
                visualScript = (stage == "small" ? CultivationTabSmall() : CultivationTabLarge()).GetEnumerator();
                break;
            case "reload": Run(VerifyCultivationTabReload, stage); break;
            case "grouping": DispatchCultivationGrouping(); break;
            default: Run(() => throw new InvalidOperationException($"Unknown cultivation tab stage '{stage}'."), stage); break;
        }
    }

    private static IEnumerable<Func<bool>> CultivationTabSmall()
    {
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        Find.TickManager.Pause();
        TickUntil(() => FoundingDone, 600, "Clan founding opens the elder's aperture");
        var world = Current.Game.GetComponent<GuWorldComponent>();
        var elder = Clan(GuClanRole.Elder).Single();
        var disciples = Clan(GuClanRole.Disciple);
        foreach (var disciple in disciples)
        {
            var record = world.GetOrCreate(disciple);
            if (record.LatentAptitude == 0) record.LatentAptitude = 70;
            Check(world.TryAwaken(disciple, out string outcome), $"Awakened disciple {disciple.LabelShort}: {outcome}");
        }
        Check(Apertures(elder).Count == 1 && disciples.All(d => Apertures(d).Count == 1), "The small colony has an elder and two awakened disciples");

        // The player's first management: a shared policy for the disciples, and one individual setting for the elder.
        var policies = TabPolicies;
        var disciplePolicy = policies.Create(GuPolicyCategory.Mortal, "Disciples");
        Check(policies.EditMortal(disciplePolicy.Id, GuMortalCultivationSettings.Default with
            { Stones = GuPawnStoneSettings.Default with { DailyLimit = 2 } }), "Created the shared Disciples policy");
        GuCultivationTable.MarkDirty();
        var rows = GuCultivationTable.AllRows.ToList();
        string listed = string.Join("; ", rows.Select(row => $"{row.Pawn.LabelShort} {row.Category} {row.RealmLabel} refusal={row.ManageRefusal ?? "none"}"));
        Report($"Small colony rows: {listed}");
        Check(rows.Count == 3 && rows.All(row => row.IsMortal && row.ManageRefusal == null), $"The tab lists the three cultivators, all manageable [{listed}]");
        var assign = GuCultivationBulk.AssignPolicy(policies, disciples.Select(d => GuCultivationTable.Row(d).Target), disciplePolicy);
        Check(assign.Changed.Count == 2 && assign.Skipped.Count == 0, $"Assigned the Disciples policy to both disciples ({assign.Summary})");
        var rare = GuCultivationBulk.SetPermission(policies, new[] { GuCultivationTable.Row(elder).Target }, GuPolicyField.RareAids, true);
        Check(rare.Changed.Count == 1 && policies.OverridesFor(elder.GetUniqueLoadID()) == GuPolicyField.RareAids
            && Apertures(elder).Single().AutonomousRareAidsAllowed, "The elder's individual rare-aid setting reaches the aperture's effective permission");

        Prefs.DevMode = true;
        StoreAscensionFixtureGu(elder, Apertures(elder).Single(), "GU_MoonlightGu");
        var hungry = StoreAscensionFixtureGu(elder, Apertures(elder).Single(), "GU_MoonlightGu");
        Prefs.DevMode = false;
        MakeHungry(hungry, starving: false);
        GuCultivationTable.MarkDirty();
        var elderRow = GuCultivationTable.Row(elder);
        Check(elderRow.GuTotal == 2 && elderRow.GuHungry == 1 && elderRow.GuWorst == GuNourishmentLevel.Hungry,
            $"The elder's row counts two Gu, one hungry ({elderRow.GuTotal}, {elderRow.GuHungry}, {elderRow.GuWorst})");

        foreach (var wait in OpenCultivationTab()) yield return wait;
        foreach (var wait in RequiredTabShot("01-small-colony")) yield return wait;
        Find.WindowStack.Add(new Dialog_GuCultivationPolicies(disciplePolicy));
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("02-small-policy-editor")) yield return wait;
        Find.WindowStack.TryRemove(typeof(Dialog_GuCultivationPolicies));
        Find.MainTabsRoot.EscapeCurrentTab(false);
        GameDataSaveLoader.SaveGame(SaveName);
        PublishCultivationOwnerSave(SmallOwnerSave);
        AssertNoErrors("cultivation-tab-small");
        Report("PASS small");
    }

    private static IEnumerable<Func<bool>> CultivationTabLarge()
    {
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        Find.TickManager.Pause();
        var world = Current.Game.GetComponent<GuWorldComponent>();
        var home = Find.CurrentMap;
        var policies = TabPolicies;
        var disciplePolicy = policies.PoliciesIn(GuPolicyCategory.Mortal).Single(p => p.Label == "Disciples");
        var seniors = policies.Create(GuPolicyCategory.Mortal, "Senior cultivators");
        policies.EditMortal(seniors.Id, GuMortalCultivationSettings.Default with { Breakthrough = true,
            Stones = GuPawnStoneSettings.Default with { DailyLimit = 5, ProtectFromSlot = 12 } });
        var workers = policies.Create(GuPolicyCategory.Mortal, "Mortal workers");
        policies.EditMortal(workers.Id, GuMortalCultivationSettings.Default with { Stones = GuPawnStoneSettings.Default with { Allowed = false } });

        // Grow the colony: 24 more mortal cultivators of mixed ranks and stages, and three immortals.
        Prefs.DevMode = true;
        var mortals = new List<Pawn>();
        for (int i = 0; i < 24; i++)
        {
            var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
            GenSpawn.Spawn(pawn, CellFinder.RandomClosewalkCellNear(home.Center, home, 12), home);
            var record = world.GetOrCreate(pawn);
            record.LatentAptitude = 60 + i % 30;
            Check(world.TryAwaken(pawn, out string outcome), $"Awakened colonist {pawn.LabelShort}: {outcome}");
            var aperture = Apertures(pawn).Single();
            int rank = 1 + i % 5;
            var stage = (GuMinorStage)(i % 4);
            Check(aperture.TrySetDevelopmentState(new(rank, stage)), $"Set {pawn.LabelShort} to Rank {rank} {stage}");
            pawn.needs.food.CurLevelPercentage = 1;
            pawn.needs.rest.CurLevelPercentage = 1;
            mortals.Add(pawn);
        }
        var economy = DefDatabase<GuImmortalEconomyDef>.GetNamed("GU_ImmortalEconomy");
        var immortals = new List<Pawn>();
        for (int i = 0; i < 3; i++)
        {
            var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
            GenSpawn.Spawn(pawn, CellFinder.RandomClosewalkCellNear(home.Center, home, 12), home);
            var formation = new GuImmortalFormation(4100 + i, GuImmortalGrade.Low, 1, 1.5);
            Check(GuImmortalEnvironments.Instance.TryCreate(pawn, formation, economy.ProvisionalSpringReserve, out _, out string reason), reason);
            immortals.Add(pawn);
        }

        // Gu: two per new mortal, one hungry in every fourth aperture and one starving; an immortal keeps one in inventory.
        int gu = 0;
        for (int i = 0; i < mortals.Count; i++)
        {
            var aperture = Apertures(mortals[i]).Single();
            StoreAscensionFixtureGu(mortals[i], aperture, "GU_MoonlightGu");
            var second = StoreAscensionFixtureGu(mortals[i], aperture, "GU_MoonlightGu");
            gu += 2;
            if (i % 4 == 0) MakeHungry(second, starving: i == 8);
        }
        Prefs.DevMode = false;

        // Player management through the tab's own change path: policies by role, a few individual settings, one refused row.
        var allMortals = Clan(GuClanRole.Elder).Concat(Clan(GuClanRole.Disciple)).Concat(mortals).ToList();
        var broken = mortals[5];
        Check(broken.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Wander_Sad, forced: true), "One cultivator is in a mental break");
        GuCultivationTable.MarkDirty();
        var seniorTargets = allMortals.Select(GuCultivationTable.Row).Where(row => row.Rank >= 3).Select(row => row.Target).ToList();
        var seniorResult = GuCultivationBulk.AssignPolicy(policies, seniorTargets, seniors);
        Check(seniorResult.Skipped.Count == (seniorTargets.Any(t => t.PawnId == broken.GetUniqueLoadID()) ? 1 : 0)
            && seniorResult.Changed.Count == seniorTargets.Count - seniorResult.Skipped.Count,
            $"Bulk assignment changes every senior cultivator it can and skips the one in a mental break ({seniorResult.Summary})");
        var workerTargets = mortals.Skip(18).Select(p => GuCultivationTable.Row(p).Target).ToList();
        var workerResult = GuCultivationBulk.AssignPolicy(policies, workerTargets, workers);
        PawnColumnWorker_GuCultivation.Report(workerResult, bulk: true);
        Check(GuCultivationBulk.SetPermission(policies, new[] { GuCultivationTable.Row(mortals[2]).Target }, GuPolicyField.Cultivate, false).Changed.Count == 1
            && GuCultivationBulk.SetDailyLimit(policies, new[] { GuCultivationTable.Row(mortals[7]).Target }, 1).Changed.Count == 1,
            "Two individual settings made from row controls");
        foreach (var pawn in immortals.Take(1).Append(mortals[12]).Append(mortals[13]))
            GuSustenanceComponent.Instance.SetAutoTend(pawn, false);

        GuCultivationTable.MarkDirty();
        var rows = GuCultivationTable.AllRows.ToList();
        Check(rows.Count == 30 && rows.Count(row => row.IsMortal) == 27 && rows.Count(row => !row.IsMortal) == 3,
            $"The tab lists 27 mortal and 3 immortal cultivators ({rows.Count})");
        Check(rows.Where(row => !row.IsMortal).All(row => row.Policy?.Category == GuPolicyCategory.Immortal && row.RealmLabel.StartsWith("Immortal", StringComparison.Ordinal)),
            "Immortal rows follow the immortal category and show their realm");
        Check(GuCultivationTable.Row(broken).ManageRefusal == "in a mental break", "A cultivator in a mental break explains why they cannot be changed");
        string flagged = string.Join("; ", rows.Where(row => row.NeedsAttention).Select(row => $"{row.Pawn.LabelShort}: {string.Join(", ", row.Attention)}"));
        Check(GuCultivationTable.Row(mortals[8]).GuStarving == 1 && GuCultivationTable.Row(mortals[12]).GuStarving == 0, "The upkeep column counts starving Gu separately from hungry Gu");
        Check(GuCultivationTable.Row(mortals[8]).Attention.Any(a => a.StartsWith("a Gu is starving", StringComparison.Ordinal))
            && GuCultivationTable.Row(mortals[12]).Attention.Any(a => a.StartsWith("Gu are hungry and automatic feeding is off", StringComparison.Ordinal))
            && GuCultivationTable.Row(mortals[13]).Attention.Count == 0,
            $"Starving Gu, and hungry Gu with automatic feeding off, are flagged; feeding off with fed Gu is not [{flagged}]");
        int totalGu = rows.Sum(row => row.GuTotal);
        Check(totalGu >= gu + 2, $"Gu upkeep counts every Gu ({totalGu})");

        // Bounded refresh cost with 30 cultivators and their Gu.
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < 20; i++)
        {
            GuCultivationTable.MarkDirty();
            GuCultivationTable.RefreshIfDue();
        }
        watch.Stop();
        double refreshMs = watch.Elapsed.TotalMilliseconds / 20;
        Report($"Cultivation tab refresh: {refreshMs:F2} ms per rebuild for {rows.Count} cultivators and {totalGu} Gu (rebuilt at most once a second while open)");
        Check(refreshMs < 50, $"A row rebuild stays well under a frame budget at 30 cultivators ({refreshMs:F2} ms)");

        foreach (var wait in OpenCultivationTab()) yield return wait;
        // Native PawnTable: descending=true lists in Compare order (lowest first, the first header click); false lists highest first.
        SortTab("GU_CultivationRealm", descending: false);
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("03-large-sorted-by-realm")) yield return wait;
        var table = CurrentTabTable();
        var order = table.PawnsListForReading.Select(p => GuCultivationTable.Row(p).RealmSort).ToList();
        Check(order.SequenceEqual(order.OrderByDescending(v => v)), "Sorting by realm orders rows from immortals down to Rank 1");

        GuCultivationTable.AttentionOnly = true;
        SetTabDirty();
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("04-large-needs-attention")) yield return wait;
        Check(CurrentTabTable().PawnsListForReading.Count >= 2 && CurrentTabTable().PawnsListForReading.All(p => GuCultivationTable.Row(p).NeedsAttention), "The attention filter shows only flagged cultivators");
        GuCultivationTable.AttentionOnly = false;

        GuCultivationTable.Filter = GuCultivationFilter.Mortal;
        SortTab("GU_CultivationPolicy", descending: true);
        var shownResult = GuCultivationBulk.SetPermission(policies, GuCultivationTable.ShownRows().Select(row => row.Target).ToList(), GuPolicyField.RareAids, false);
        PawnColumnWorker_GuCultivation.Report(shownResult, bulk: true);
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("05-large-mortals-bulk-result")) yield return wait;
        Check(shownResult.Skipped.Count == 1 && shownResult.Skipped[0].Reason == "in a mental break",
            $"The bulk result names the one cultivator it skipped ({shownResult.Summary})");

        GuCultivationTable.Filter = GuCultivationFilter.Immortal;
        SetTabDirty();
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("06-large-immortals")) yield return wait;
        GuCultivationTable.Filter = GuCultivationFilter.All;
        SetTabDirty();

        Find.WindowStack.Add(new Dialog_GuCultivationPolicies(seniors));
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("07-policy-editor-shared")) yield return wait;
        Find.WindowStack.TryRemove(typeof(Dialog_GuCultivationPolicies));
        var immortalEditor = new Dialog_GuCultivationPolicies(policies.DefaultFor(GuPolicyCategory.Immortal));
        Find.WindowStack.Add(immortalEditor);
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("08-policy-editor-immortal")) yield return wait;
        Find.WindowStack.TryRemove(typeof(Dialog_GuCultivationPolicies));

        // The Aperture tab agrees with the table for a cultivator with individual settings.
        Find.MainTabsRoot.EscapeCurrentTab(false);
        var focus = mortals[2];
        Find.Selector.ClearSelection();
        Find.Selector.Select(focus, false, false);
        InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Aperture));
        Find.CameraDriver.SetRootPosAndSize(focus.DrawPos, 14f);
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("09-aperture-tab-consistent")) yield return wait;
        var focusRow = GuCultivationTable.Row(focus);
        Check(Apertures(focus).Single().AutonomousCultivationAllowed == focusRow.Settings.Cultivate && !focusRow.Settings.Cultivate,
            "The Aperture tab's permission matches the table's individual setting");

        var state = new CultivationTabState(rows.Count, rows.Count(r => r.IsMortal), rows.Count(r => !r.IsMortal), totalGu,
            TabAssignments(), refreshMs);
        File.WriteAllText(CultivationTabStatePath, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
        broken.mindState.mentalStateHandler.Reset();
        GameDataSaveLoader.SaveGame(SaveName);
        PublishCultivationOwnerSave(LargeOwnerSave);
        AssertNoErrors("cultivation-tab-large");
        Report("PASS large");
    }

    private static void VerifyCultivationTabReload()
    {
        var expected = JsonSerializer.Deserialize<CultivationTabState>(File.ReadAllText(CultivationTabStatePath));
        GuCultivationTable.MarkDirty();
        var rows = GuCultivationTable.AllRows.ToList();
        Check(rows.Count == expected.Rows && rows.Count(r => r.IsMortal) == expected.Mortals && rows.Count(r => !r.IsMortal) == expected.Immortals,
            $"A fresh process lists the same {expected.Rows} cultivators");
        Check(TabAssignments().SequenceEqual(expected.Assignments),
            "A fresh process keeps every policy assignment, individual setting and automatic-feeding choice");
        Check(rows.Sum(r => r.GuTotal) == expected.Gu, "A fresh process counts the same Gu");
        Check(new[] { SmallOwnerSave, LargeOwnerSave }.All(name => File.Exists(GenFilePaths.FilePathForSavedGame(name))),
            "Both prepared owner saves exist; this stage loaded the stripped large-colony save with only the Project GU payload");
        AssertNoErrors("cultivation-tab-reload");
    }

    private const string SmallOwnerSave = "GU-OwnerTest-Cultivation-Small";
    private const string LargeOwnerSave = "GU-OwnerTest-Cultivation-Large";

    /// <summary>Strips the test mod and test components from the stage save (the next stage loads it), then keeps a named copy.</summary>
    private static void PublishCultivationOwnerSave(string name)
    {
        string path = GenFilePaths.FilePathForSavedGame(SaveName);
        StripOwnerTestSave(path);
        File.Copy(path, GenFilePaths.FilePathForSavedGame(name), overwrite: true);
        Report($"Prepared owner save {name}");
    }

    private static string[] TabAssignments()
    {
        var policies = TabPolicies;
        GuCultivationTable.MarkDirty();
        return GuCultivationTable.AllRows.Select(row =>
                $"{row.PawnId}|{row.Category}|{row.Policy?.Label}|{policies.OverridesFor(row.PawnId, row.Category)}|{row.Settings}|{row.AutoFeed}")
            .Order(StringComparer.Ordinal).ToArray();
    }

    private static void MakeHungry(GuRecord record, bool starving)
    {
        var registry = IndividualRegistry;
        int now = Find.TickManager.TicksGame;
        var state = GuSustenance.Settle(registry, record, now);
        Check(state != null && record.Species?.SimulatedFeeding is { } props, $"Gu {record.Id} has a simulated nourishment state");
        var feeding = record.Species.SimulatedFeeding;
        state.nourishmentTicks = starving ? 0 : Math.Max(1, feeding.HungryTicks / 2);
        state.starvingTicks = starving ? Math.Max(1, feeding.ImpairTicks / 3) : 0;
        state.settledTick = now;
    }

    private static IEnumerable<Func<bool>> OpenCultivationTab()
    {
        Find.MainTabsRoot.SetCurrentTab(CultivationButton);
        yield return Frames(12);
        Check(Find.MainTabsRoot.OpenTab == CultivationButton, "The Cultivation main tab opens");
    }

    private static PawnTable CurrentTabTable() =>
        (PawnTable)AccessTools.Field(typeof(MainTabWindow_PawnTable), "table").GetValue(CultivationButton.TabWindow);

    private static void SetTabDirty() => AccessTools.Method(typeof(MainTabWindow_PawnTable), "SetDirty").Invoke(CultivationButton.TabWindow, null);

    private static void SortTab(string column, bool descending)
    {
        CurrentTabTable().SortBy(DefDatabase<PawnColumnDef>.GetNamed(column), descending);
        SetTabDirty();
    }

    private static IEnumerable<Func<bool>> RequiredTabShot(string name)
    {
        foreach (var wait in Shot(name)) yield return wait;
        string path = Path.Combine(ShotFolder, name + ".png");
        float deadline = UnityEngine.Time.realtimeSinceStartup + 3f;
        yield return () => new FileInfo(path) is { Exists: true, Length: > 0 } || UnityEngine.Time.realtimeSinceStartup >= deadline;
        Check(new FileInfo(path) is { Exists: true, Length: > 0 }, $"Cultivation tab screenshot missing or empty: {path}");
    }
}
