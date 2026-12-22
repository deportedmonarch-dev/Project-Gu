using System.Diagnostics;
using HarmonyLib;
using ProjectGu.Interface;
using RimWorld;
using Verse;

// CM1-10 follow-up: optional collapsible grouping of the Cultivation tab by realm and by assigned policy, on the 30-cultivator
// colony the S2 large stage prepared. The ordinary ungrouped table stays the default and is unchanged; groups are drawn the
// native way (a groupable column spanning the group's rows); collapsing leaves one placeholder row per hidden group.
public sealed partial class LiveLifecycleChecks
{
    private static void DispatchCultivationGrouping()
    {
        shotFolderName = "cultivation-grouping-screenshots";
        Directory.CreateDirectory(ShotFolder);
        visualScript = CultivationGroupingRun().GetEnumerator();
    }

    private static PawnColumnDef GroupColumn => DefDatabase<PawnColumnDef>.GetNamed("GU_CultivationGroup");

    private static float GroupColumnWidth(PawnTable table)
    {
        var widths = (List<float>)AccessTools.Field(typeof(PawnTable), "cachedColumnWidths").GetValue(table);
        return widths[table.Columns.IndexOf(GroupColumn)];
    }

    private static IEnumerable<Func<bool>> RefreshTab()
    {
        SetTabDirty();
        yield return Frames(8);
    }

    /// <summary>Group keys in table order, each listed once; a key seen again after another group means the rows were split.</summary>
    private static List<string> GroupRuns(PawnTable table)
    {
        var runs = new List<string>();
        foreach (var pawn in table.PawnsListForReading)
        {
            string key = GuCultivationTable.GroupKey(GuCultivationTable.Row(pawn));
            if (runs.Count == 0 || runs[^1] != key) runs.Add(key);
        }
        return runs;
    }

    private static IEnumerable<Func<bool>> CultivationGroupingRun()
    {
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        Find.TickManager.Pause();
        GuCultivationTable.MarkDirty();
        var rows = GuCultivationTable.AllRows.ToList();
        Check(rows.Count == 30, $"The prepared colony lists 30 cultivators ({rows.Count})");
        GuCultivationTable.Filter = GuCultivationFilter.All;
        GuCultivationTable.AttentionOnly = false;
        GuCultivationTable.Search = "";
        Check(GuCultivationTable.Grouping == GuCultivationGrouping.None, "The table opens ungrouped by default");
        foreach (var wait in OpenCultivationTab()) yield return wait;
        var table = CurrentTabTable();
        Check(table is PawnTable_GuCultivation, "The Cultivation table uses its own pawn table worker");
        Check(table.PawnsListForReading.Count == 30 && GroupColumnWidth(table) == 0f,
            $"Ungrouped: all 30 rows and the group column takes no width ({GroupColumnWidth(table)})");
        var ungroupedOrder = table.PawnsListForReading.ToList();
        var initialSort = table.SortingBy;
        bool initialDescending = table.SortingDescending;

        // Realm: highest realm first, every group contiguous, the column sort kept inside each group.
        GuCultivationTable.Grouping = GuCultivationGrouping.Realm;
        foreach (var wait in RefreshTab()) yield return wait;
        var runs = GroupRuns(table);
        int realmGroups = rows.Select(GuCultivationTable.GroupKey).Distinct().Count();
        Report($"Realm groups in order: {string.Join(", ", runs.Select(key => $"{key} ({GuCultivationTable.GroupCount(key)})"))}");
        Check(runs.Count == realmGroups && runs.Distinct().Count() == runs.Count, $"Each of the {realmGroups} realm groups is one contiguous block");
        Check(runs[0] == "immortal" || rows.All(row => row.IsMortal), "Immortals lead the realm grouping");
        var ranks = runs.Where(key => key.StartsWith("rank", StringComparison.Ordinal)).Select(key => int.Parse(key[4..])).ToList();
        Check(ranks.SequenceEqual(ranks.OrderByDescending(rank => rank)), $"Mortal ranks run from highest to lowest ({string.Join(", ", ranks)})");
        Check(GroupColumnWidth(table) > 100f, $"Grouped: the group column is shown ({GroupColumnWidth(table)})");
        SortTab("GU_CultivationEssence", descending: false);
        foreach (var wait in RefreshTab()) yield return wait;
        Check(GroupRuns(table).SequenceEqual(runs), "Sorting by essence keeps the realm groups intact");
        var essenceWorker = (PawnColumnWorker_GuCultivation)DefDatabase<PawnColumnDef>.GetNamed("GU_CultivationEssence").Worker;
        foreach (var run in runs)
        {
            var essence = table.PawnsListForReading.Select(GuCultivationTable.Row).Where(row => GuCultivationTable.GroupKey(row) == run)
                .Select(row => essenceWorker.Key(row)).ToList();
            Check(essence.SequenceEqual(essence.OrderByDescending(value => value)), $"Within {run}, rows follow the essence sort");
        }
        foreach (var wait in RequiredTabShot("20-grouped-by-realm-sorted-essence")) yield return wait;

        // Collapse the largest group: one placeholder row remains, naming how many are hidden; nothing else changes.
        string largest = runs.OrderByDescending(GuCultivationTable.GroupCount).First();
        int largestCount = GuCultivationTable.GroupCount(largest);
        GuCultivationTable.ToggleGroup(largest);
        foreach (var wait in RefreshTab()) yield return wait;
        var placeholder = table.PawnsListForReading.Where(GuCultivationTable.IsPlaceholder).ToList();
        Check(table.PawnsListForReading.Count == 30 - largestCount + 1 && placeholder.Count == 1
            && GuCultivationTable.GroupKey(GuCultivationTable.Row(placeholder[0])) == largest,
            $"Collapsing {largest} leaves one placeholder for its {largestCount} cultivators ({table.PawnsListForReading.Count} rows)");
        Check(GuCultivationTable.GroupCount(largest) == largestCount, "The collapsed group still reports its size");
        foreach (var wait in RequiredTabShot("21-realm-group-collapsed")) yield return wait;
        GuCultivationTable.ToggleGroup(largest);
        foreach (var wait in RefreshTab()) yield return wait;
        Check(table.PawnsListForReading.Count == 30 && !table.PawnsListForReading.Any(GuCultivationTable.IsPlaceholder), "Expanding restores every row");

        // Policy: each assigned policy is a group; mortal policies first, each category's default first.
        GuCultivationTable.ExpandAll();
        GuCultivationTable.Grouping = GuCultivationGrouping.Policy;
        SortTab("GU_CultivationRealm", descending: false);
        foreach (var wait in RefreshTab()) yield return wait;
        runs = GroupRuns(table);
        int policyGroups = rows.Select(row => (row.IsMortal, row.Policy?.Id)).Distinct().Count();
        Report($"Policy groups in order: {string.Join(", ", runs.Select(key => $"{key} ({GuCultivationTable.GroupCount(key)})"))}");
        Check(runs.Count == policyGroups && runs.Distinct().Count() == runs.Count && policyGroups >= 3,
            $"Each of the {policyGroups} assigned policies is one contiguous block");
        Check(runs.TakeWhile(key => key.StartsWith("m:", StringComparison.Ordinal)).Count() == runs.Count(key => key.StartsWith("m:", StringComparison.Ordinal)),
            "Mortal policies come before immortal ones");
        var defaultMortal = TabPolicies.DefaultFor(ProjectGu.Cultivation.GuPolicyCategory.Mortal);
        Check(runs[0] == "m:" + defaultMortal.Id, $"The colony's default mortal policy leads ({defaultMortal.Label})");
        foreach (var wait in RequiredTabShot("22-grouped-by-policy")) yield return wait;

        // Hide every group: one row per group, the large colony fits on one screen.
        GuCultivationTable.SetAllCollapsed(true);
        foreach (var wait in RefreshTab()) yield return wait;
        Check(table.PawnsListForReading.Count == policyGroups && table.PawnsListForReading.All(GuCultivationTable.IsPlaceholder),
            $"Hiding every group leaves one row per policy ({table.PawnsListForReading.Count})");
        foreach (var wait in RequiredTabShot("23-policy-groups-all-collapsed")) yield return wait;

        // An alert that opens the tab shows every affected cultivator, so hidden groups open.
        GuCultivationAlerts.OpenTabNeedingAttention();
        foreach (var wait in RefreshTab()) yield return wait;
        int attention = rows.Count(row => row.NeedsAttention);
        Check(!table.PawnsListForReading.Any(GuCultivationTable.IsPlaceholder) && table.PawnsListForReading.Count == attention,
            $"Opening the tab from an alert expands the groups and lists the {attention} cultivators needing attention");
        foreach (var wait in RequiredTabShot("24-policy-groups-needs-attention")) yield return wait;

        // Back to the ordinary table, exactly as before.
        GuCultivationTable.AttentionOnly = false;
        GuCultivationTable.Grouping = GuCultivationGrouping.None;
        table.SortBy(initialSort, initialDescending);
        foreach (var wait in RefreshTab()) yield return wait;
        Check(table.PawnsListForReading.SequenceEqual(ungroupedOrder) && GroupColumnWidth(table) == 0f,
            "No grouping restores the ordinary table: same rows, same order, no group column");

        // Cost: grouping adds an ordering pass over the shown rows only.
        var recache = AccessTools.Method(typeof(PawnTable), "RecachePawns");
        var watch = Stopwatch.StartNew();
        GuCultivationTable.Grouping = GuCultivationGrouping.Policy;
        for (int i = 0; i < 100; i++)
        {
            recache.Invoke(table, null);
        }
        watch.Stop();
        GuCultivationTable.Grouping = GuCultivationGrouping.None;
        Report($"Grouped table rebuild: {watch.Elapsed.TotalMilliseconds / 100:F3} ms for 30 cultivators");
        foreach (var wait in RefreshTab()) yield return wait;
        foreach (var wait in RequiredTabShot("25-ungrouped-restored")) yield return wait;
        AssertNoErrors("cultivation-grouping");
        Report("PASS grouping");
    }
}
