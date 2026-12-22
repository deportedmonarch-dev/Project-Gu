using System.Xml.Linq;
using ProjectGu.Cultivation;

/// <summary>
/// CM-1 Slice 2: Cultivation-tab management changes (single row and bulk) over the policy store, and the tab's structure:
/// native pawn-table defs, every column worker present, changes routed through one path, and no Society Core reference.
/// </summary>
internal static class CultivationTabChecks
{
    private static readonly GuMortalCultivationSettings Default = GuMortalCultivationSettings.Default;

    internal static void Run(string root)
    {
        CheckAssignment();
        CheckPermissions();
        CheckDailyLimitAndFollowPolicy();
        CheckSummary();
        CheckStructure(root);
        Console.WriteLine("PASS CM-1 S2 cultivation tab: bulk assignment, individual settings, follow-policy, refusals and summaries; native table structure.");
    }

    private static List<GuBulkTarget> Colony(int mortals, int immortals = 0, string refusedId = null) =>
        Enumerable.Range(1, mortals).Select(i => new GuBulkTarget($"Thing_Human{i}", $"Mortal{i}", GuPolicyCategory.Mortal,
                $"Thing_Human{i}" == refusedId ? "away from your maps" : null))
            .Concat(Enumerable.Range(1, immortals).Select(i => new GuBulkTarget($"Thing_Immortal{i}", $"Immortal{i}", GuPolicyCategory.Immortal)))
            .ToList();

    private static void CheckAssignment()
    {
        var store = new GuCultivationPolicies();
        var disciple = store.Create(GuPolicyCategory.Mortal, "Disciple");
        store.EditMortal(disciple.Id, Default with { Breakthrough = true });
        store.SetIndividualMortal("Thing_Human2", Default with { RareAids = true });
        var colony = Colony(30, 3, refusedId: "Thing_Human5");

        var result = GuCultivationBulk.AssignPolicy(store, colony, disciple);
        Check(result.Changed.Count == 29 && result.Skipped.Count == 4 && result.Unchanged.Count == 0,
            $"Assigning a policy to 33 shown cultivators changes the 29 eligible mortals and skips 1 away and 3 immortals ({result.Summary})");
        Check(store.PolicyFor("Thing_Human5", GuPolicyCategory.Mortal) == store.DefaultFor(GuPolicyCategory.Mortal)
            && store.PolicyFor("Thing_Immortal1", GuPolicyCategory.Immortal) == store.DefaultFor(GuPolicyCategory.Immortal),
            "Skipped cultivators keep their previous assignment");
        Check(store.EffectiveMortal("Thing_Human2") == Default with { Breakthrough = true, RareAids = true }
            && store.OverridesFor("Thing_Human2") == GuPolicyField.RareAids && store.OverridesFor("Thing_Human1") == GuPolicyField.None,
            "Assignment keeps individual settings and never creates an override");
        Check(store.DefaultFor(GuPolicyCategory.Mortal).Mortal == Default && disciple.Mortal == Default with { Breakthrough = true },
            "Assignment edits no shared policy");

        var again = GuCultivationBulk.AssignPolicy(store, colony.Take(3), disciple);
        Check(again.Unchanged.Count == 3 && again.Changed.Count == 0, "Reassigning the same policy reports the cultivators as already set");
    }

    private static void CheckPermissions()
    {
        var store = new GuCultivationPolicies();
        var colony = Colony(4, 1);
        store.SetIndividualMortal("Thing_Human1", Default with { Breakthrough = true });

        var on = GuCultivationBulk.SetPermission(store, colony, GuPolicyField.Breakthrough, true);
        Check(on.Changed.Count == 3 && on.Unchanged.Count == 1 && on.Skipped.Single().Reason == GuCultivationBulk.ImmortalSkip
            && Enumerable.Range(1, 4).All(i => store.EffectiveMortal($"Thing_Human{i}").Breakthrough
                && store.OverridesFor($"Thing_Human{i}") == GuPolicyField.Breakthrough)
            && store.DefaultFor(GuPolicyCategory.Mortal).Mortal == Default,
            "A labelled bulk toggle sets individual settings for the shown mortals only, skips immortals, and leaves the policy unchanged");

        var off = GuCultivationBulk.SetPermission(store, colony.Take(2), GuPolicyField.Breakthrough, false);
        Check(off.Changed.Count == 2 && store.OverridesFor("Thing_Human1") == GuPolicyField.None && store.AssignmentRowCount == 2,
            "Setting a value equal to the policy removes the override instead of storing a redundant one");

        store.SetIndividualMortal("Thing_Human3", store.EffectiveMortal("Thing_Human3") with { Stones = GuPawnStoneSettings.Default with { Allowed = false } });
        var automatic = GuCultivationBulk.SetPermission(store, colony.Take(4), GuPolicyField.StoneAutomatic, false);
        Check(automatic.Skipped.Single() == ("Mortal3", GuCultivationBulk.StonesDisallowedSkip) && automatic.Changed.Count == 3,
            "Automatic stone absorption cannot be set for a cultivator whose stone use is disallowed");

        bool threw = false;
        try { GuCultivationBulk.SetPermission(store, colony, GuPolicyField.StoneDailyLimit, true); }
        catch (ArgumentOutOfRangeException) { threw = true; }
        Check(threw, "Only on/off permissions are set by the permission toggles");
    }

    private static void CheckDailyLimitAndFollowPolicy()
    {
        var store = new GuCultivationPolicies();
        var colony = Colony(3);
        var limited = GuCultivationBulk.SetDailyLimit(store, colony, 2);
        Check(limited.Changed.Count == 3 && colony.All(t => store.EffectiveMortal(t.PawnId).Stones.DailyLimit == 2
            && store.OverridesFor(t.PawnId) == GuPolicyField.StoneDailyLimit), "A daily stone limit is set as an individual setting");

        store.SetIndividualMortal("Thing_Human1", store.EffectiveMortal("Thing_Human1") with { Breakthrough = true });
        var follow = GuCultivationBulk.FollowPolicy(store, colony, GuPolicyField.StoneDailyLimit);
        Check(follow.Changed.Count == 3 && store.OverridesFor("Thing_Human1") == GuPolicyField.Breakthrough
            && store.EffectiveMortal("Thing_Human2") == Default,
            "Returning one field to the policy clears only that field's overrides");

        var reset = GuCultivationBulk.FollowPolicy(store, colony, GuPolicyField.All);
        Check(reset.Changed.Count == 1 && reset.Unchanged.Count == 2 && store.AssignmentRowCount == 0,
            "Reset to policy removes every individual setting and the now-default rows");
        Check(!store.ClearOverrides("Thing_Human9", GuPolicyField.All), "Clearing a pawn without overrides reports no change");
    }

    private static void CheckSummary()
    {
        var store = new GuCultivationPolicies();
        var result = GuCultivationBulk.SetPermission(store, Colony(3, 2, refusedId: "Thing_Human2"), GuPolicyField.Cultivate, false);
        Check(result.Summary == "Cultivate off (individual setting): changed 2. Skipped 3: 1 away from your maps, 2 immortal (no mortal cultivation controls).",
            $"The summary counts changes and groups skipped cultivators by reason ({result.Summary})");
        Check(result.Tooltip.Contains("Skipped (away from your maps): Mortal2", StringComparison.Ordinal)
            && result.Tooltip.Contains("Changed: Mortal1, Mortal3", StringComparison.Ordinal),
            "The summary tooltip names every changed and skipped cultivator");
    }

    private static void CheckStructure(string root)
    {
        var defs = XDocument.Load(Path.Combine(root, "Defs/MainButtonDefs/GU_CultivationTab.xml"));
        var button = defs.Descendants("MainButtonDef").Single();
        Check((string)button.Element("defName") == "GU_Cultivation" && (string)button.Element("tabWindowClass") == "ProjectGu.Interface.MainTabWindow_GuCultivation",
            "The Cultivation main button opens the native pawn-table tab");
        var columns = defs.Descendants("PawnTableDef").Single().Element("columns")!.Elements("li").Select(e => e.Value).ToList();
        var columnDefs = defs.Descendants("PawnColumnDef").ToDictionary(e => (string)e.Element("defName")!, e => e);
        // CM1-10: an optional group column (no width while ungrouped) precedes the native clickable portrait and name.
        Check(columns[0] == "GU_CultivationGroup" && (string)columnDefs["GU_CultivationGroup"].Element("groupable") == "true"
            && columns[1] == "GU_CultivationLabel" && (string)columnDefs["GU_CultivationLabel"].Attribute("ParentName") == "LabelWithIcon"
            && columns.Last() == "RemainingSpace",
            "Rows start with the optional native group column, then the native clickable portrait and name");
        Check((string)defs.Descendants("PawnTableDef").Single().Element("workerClass") == "ProjectGu.Interface.PawnTable_GuCultivation",
            "The table keeps each group's rows together through its own pawn table worker");
        var source = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Source/ProjectGu/Interface"), "*.cs").Select(File.ReadAllText));
        foreach (var name in columns.Where(n => n.StartsWith("GU_", StringComparison.Ordinal) && n is not "GU_CultivationGroup" and not "GU_CultivationLabel"))
        {
            Check(columnDefs.TryGetValue(name, out var def) && (string)def.Element("sortable") == "true"
                && source.Contains("class " + ((string)def.Element("workerClass")!).Split('.').Last() + " ", StringComparison.Ordinal),
                $"Column {name} is defined, sortable and has its worker");
        }
        string table = File.ReadAllText(Path.Combine(root, "Source/ProjectGu/Interface/PawnColumnWorker_GuCultivation.cs"));
        Check(!table.Contains("SetIndividualMortal", StringComparison.Ordinal) && !table.Contains(".Assign(", StringComparison.Ordinal)
            && !table.Contains("EditMortal", StringComparison.Ordinal),
            "Table cells change settings only through GuCultivationBulk, never the store directly");
        foreach (var file in new[] { "GuCultivationTable.cs", "PawnColumnWorker_GuCultivation.cs", "MainTabWindow_GuCultivation.cs", "Dialog_GuCultivationPolicies.cs" })
        {
            string text = File.ReadAllText(Path.Combine(root, "Source/ProjectGu/Interface", file));
            Check(!text.Contains("Society", StringComparison.OrdinalIgnoreCase), $"{file} has no Society Core reference");
            Check(!text.Contains("ListerThings.AllThings", StringComparison.Ordinal) && !text.Contains("AllPawns)", StringComparison.Ordinal),
                $"{file} does not scan all things or all pawns");
        }
        string model = File.ReadAllText(Path.Combine(root, "Source/ProjectGu/Interface/GuCultivationTable.cs"));
        Check(model.Contains("RefreshSeconds = 1f", StringComparison.Ordinal), "Row data is cached and rebuilt at most once a second while the tab is open");
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("CM-1 S2 cultivation tab check failed: " + description);
        Console.WriteLine("PASS: " + description);
    }
}
