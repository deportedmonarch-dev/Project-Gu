using ProjectGu;
using ProjectGu.Cultivation;
using ProjectGu.Sustenance;
using Verse;

/// <summary>
/// CM-1 Slice 4 (CM1-9): automatic Gu feeding as a mortal and immortal policy setting with individual overrides, its bulk
/// changes, the ascension hand-over, the save schema (version 1 stores and the old per-cultivator switch), and the wording that
/// tells a policy choice from an individual one.
/// </summary>
internal static class AutoFeedPolicyChecks
{
    private const GuPolicyCategory Mortal = GuPolicyCategory.Mortal, Immortal = GuPolicyCategory.Immortal;

    internal static void Run(string root)
    {
        CheckInheritance();
        CheckAscension();
        CheckBulk();
        CheckWording();
        CheckStructure(root);
        Console.WriteLine("PASS CM-1 S4 automatic feeding policy: inheritance, overrides, ascension, bulk changes, wording and structure.");
    }

    private static void CheckInheritance()
    {
        foreach (var category in new[] { Mortal, Immortal })
        {
            var store = new GuCultivationPolicies();
            bool Feed(string id) => store.EffectiveAutoFeed(id, category);
            void Edit(string id, bool feed) => Check(category == Mortal
                ? store.EditMortal(id, store.Find(id).Mortal with { AutoFeed = feed })
                : store.EditImmortal(id, new GuImmortalCultivationSettings(feed)), $"Edited the {category} policy {id} (feeding {feed})");
            Check(Feed("A") && store.AssignmentRowCount == 0, $"{category}: feeding is on by default and needs no row");

            var shared = store.Create(category, "Shared");
            Edit(shared.Id, false);
            Check(store.Assign("A", category, shared.Id) && store.Assign("B", category, shared.Id) && !Feed("A") && !Feed("B") && Feed("C")
                && store.OverridesFor("A", category) == GuPolicyField.None,
                $"{category}: cultivators inherit feeding from their shared policy, without overrides, and nobody else changes");
            store.SetIndividualAutoFeed("A", category, true);
            Check(Feed("A") && !Feed("B") && !shared.AutoFeed && store.OverridesFor("A", category) == GuPolicyField.AutoFeed,
                $"{category}: an individual setting changes one cultivator and never the shared policy");
            Edit(shared.Id, true);
            Check(Feed("A") && Feed("B") && store.OverridesFor("A", category) == GuPolicyField.None,
                $"{category}: a policy edit reaches its followers, and an override it now matches is dropped");
            store.SetIndividualAutoFeed("A", category, false);
            Check(store.Delete(shared.Id) && !Feed("A") && Feed("B"), $"{category}: deleting a policy keeps individual settings");
            Check(store.ClearOverrides("A", GuPolicyField.AutoFeed, category) && Feed("A") && store.AssignmentRowCount == 0,
                $"{category}: returning to the policy removes the setting and the row");

            var copy = store.Create(category, "Copy source");
            Edit(copy.Id, false);
            Check(!store.Create(category, "Copy", copy).AutoFeed, $"{category}: duplicating a policy keeps its feeding choice");
            var other = category == Mortal ? Immortal : Mortal;
            store.SetIndividualAutoFeed("D", category, false);
            Check(!Feed("D") && store.EffectiveAutoFeed("D", other) && store.OverridesFor("D", other) == GuPolicyField.None,
                $"{category}: a setting in one category does not leak into the other");
        }

        var mixed = new GuCultivationPolicies();
        mixed.SetIndividualMortal("A", GuMortalCultivationSettings.Default with { Breakthrough = true });
        mixed.SetIndividualAutoFeed("A", Mortal, false);
        Check(mixed.OverridesFor("A") == (GuPolicyField.Breakthrough | GuPolicyField.AutoFeed)
            && mixed.EffectiveMortal("A") == GuMortalCultivationSettings.Default with { Breakthrough = true, AutoFeed = false },
            "Feeding combines with a mortal's other individual settings without changing them");
    }

    private static void CheckAscension()
    {
        var store = new GuCultivationPolicies();
        store.SetIndividualAutoFeed("Off", Mortal, false);
        store.CarryFeedingChoiceToImmortal("Off");
        Check(!store.EffectiveAutoFeed("Off", Immortal), "An individual choice to stop feeding follows the cultivator through ascension");

        var workers = store.Create(Mortal, "Workers");
        store.EditMortal(workers.Id, GuMortalCultivationSettings.Default with { AutoFeed = false });
        store.Assign("ByPolicy", Mortal, workers.Id);
        store.CarryFeedingChoiceToImmortal("ByPolicy");
        store.CarryFeedingChoiceToImmortal("Nobody");
        Check(store.EffectiveAutoFeed("ByPolicy", Immortal) && store.OverridesFor("ByPolicy", Immortal) == GuPolicyField.None,
            "A value that came only from a mortal policy does not become an individual setting; the immortal policy applies");

        store.EditImmortal(GuCultivationPolicies.ImmortalDefaultId, new GuImmortalCultivationSettings(false));
        store.SetIndividualAutoFeed("Kept", Immortal, true);
        store.SetIndividualAutoFeed("Kept", Mortal, false);
        store.CarryFeedingChoiceToImmortal("Kept");
        Check(store.EffectiveAutoFeed("Kept", Immortal), "Ascension never overwrites an immortal setting that already exists");
    }

    private static void CheckBulk()
    {
        var store = new GuCultivationPolicies();
        var targets = new[] { new GuBulkTarget("M1", "M1", Mortal), new GuBulkTarget("M2", "M2", Mortal, "in a mental break"),
            new GuBulkTarget("I1", "I1", Immortal) };
        var off = GuCultivationBulk.SetAutoFeed(store, targets, false);
        Check(off.Changed.SequenceEqual(["M1", "I1"]) && off.Skipped.Single() == ("M2", "in a mental break")
            && off.Action == "Automatic Gu feeding off (individual setting)" && !store.EffectiveAutoFeed("M1", Mortal)
            && !store.EffectiveAutoFeed("I1", Immortal) && store.EffectiveAutoFeed("M2", Mortal),
            $"A bulk feeding change covers mortals and immortals and skips whoever cannot be directed ({off.Summary})");
        Check(GuCultivationBulk.SetAutoFeed(store, targets, false).Unchanged.Count == 2, "Repeating it reports them as already set");
        Check(GuCultivationBulk.FollowPolicy(store, targets, GuPolicyField.Breakthrough).Skipped.Any(s => s.Reason == GuCultivationBulk.ImmortalSkip),
            "Immortals are still skipped for mortal-only settings");
        var follow = GuCultivationBulk.FollowPolicy(store, targets, GuPolicyField.AutoFeed);
        Check(follow.Changed.SequenceEqual(["M1", "I1"]) && store.AssignmentRowCount == 0, "One action returns mortals and immortals to their policies");
        var land = store.Create(Immortal, "Hermits");
        var assigned = GuCultivationBulk.AssignPolicy(store, targets, land);
        Check(assigned.Changed.SequenceEqual(["I1"]) && store.PolicyFor("I1", Immortal) == land, "An immortal policy is assigned to immortals only");
    }

    private static void CheckWording()
    {
        var individual = GuFeedingAttention.DescribeOff("Ana", null);
        var a = GuFeedingAttention.DescribeOff("Ana", "Workers");
        var b = GuFeedingAttention.DescribeOff("Bo", "Workers");
        Check(individual.Obstacle == "automatic feeding is off for Ana (individual setting)" && a.Obstacle == "automatic feeding is off for Ana (policy \"Workers\")",
            "The feeding-off obstacle says whether the policy or an individual setting decides it");
        Check(a.Kind == b.Kind && a.Action == b.Action && a.Kind != individual.Kind && a.Action.Contains("policy \"Workers\"", StringComparison.Ordinal),
            "Every cultivator held by one shared policy shares one alert group with one fix");
    }

    /// <summary>Runs inside the managed engine harness: schema 2 round trip, a version 1 store, and the old feeding switch.</summary>
    internal static void CheckScribe(string directory)
    {
        string path = Path.Combine(directory, "autofeed.xml");
        var store = new GuCultivationPolicies();
        var hermits = store.Create(Immortal, "Hermits");
        store.EditImmortal(hermits.Id, new GuImmortalCultivationSettings(false));
        var workers = store.Create(Mortal, "Workers");
        store.EditMortal(workers.Id, GuMortalCultivationSettings.Default with { AutoFeed = false });
        var row = new GuPolicyAssignment { PawnId = "Thing_Human1", OverrideMask = GuPolicyField.AutoFeed,
            Overrides = GuMortalCultivationSettings.Default with { AutoFeed = false }, ImmortalOverrideMask = GuPolicyField.AutoFeed,
            ImmortalOverrides = new GuImmortalCultivationSettings(false) };
        var sustenance = new GuSustenanceComponent(null);
        void Save()
        {
            Scribe.saver.InitSaving(path, "verification");
            Scribe_Deep.Look(ref store, "policies");
            Scribe_Deep.Look(ref row, "row");
            Scribe.EnterNode("sustenance");
            sustenance.ExposeData();
            Scribe.ExitNode();
            Scribe.saver.FinalizeSaving();
        }
        void Load()
        {
            sustenance = new GuSustenanceComponent(null);
            Scribe.loader.InitLoading(path);
            Scribe_Deep.Look(ref store, "policies");
            Scribe_Deep.Look(ref row, "row");
            Scribe.EnterNode("sustenance");
            sustenance.ExposeData();
            Scribe.ExitNode();
            Scribe.loader.FinalizeLoading();
        }
        try
        {
            Save();
            string saved = File.ReadAllText(path);
            Check(saved.Contains("<guCultivationPolicySchema>2</guCultivationPolicySchema>", StringComparison.Ordinal)
                && !saved.Contains("autoTendDisabled", StringComparison.Ordinal), "New saves use policy schema 2 and no longer write the old feeding switch");
            Load();
            Check(!store.Find(hermits.Id).AutoFeed && !store.Find(workers.Id).AutoFeed && store.DefaultFor(Mortal).AutoFeed && store.DefaultFor(Immortal).AutoFeed,
                "Both categories' feeding choices survive a round trip");
            Check(row.OverrideMask == GuPolicyField.AutoFeed && !row.Overrides.AutoFeed && row.ImmortalOverrideMask == GuPolicyField.AutoFeed
                && !row.ImmortalOverrides.AutoFeed, "A row round-trips its mortal and immortal feeding overrides separately");
            Check(sustenance.TakeLegacyAutoTendDisabled().Count == 0, "A new save hands over no old feeding switches");

            // A Slice 1-3 save: schema 1, no feeding fields anywhere, and the switch in the sustenance component.
            var old = System.Xml.Linq.XDocument.Load(path);
            old.Descendants("guCultivationPolicySchema").Single().Value = "1";
            foreach (var added in old.Descendants().Where(e => e.Name.LocalName.EndsWith("AutoFeed", StringComparison.Ordinal)
                || e.Name.LocalName == "guPolicyImmortalOverrideMask").ToList()) added.Remove();
            old.Descendants("guPolicyOverrideMask").Single().Value = "2";
            old.Descendants("sustenance").Single().Add(System.Xml.Linq.XElement.Parse("<autoTendDisabled><li>cultivator-a</li></autoTendDisabled>"));
            old.Save(path);
            Load();
            Check(store.Policies.All(policy => policy.AutoFeed) && row.OverrideMask == GuPolicyField.Breakthrough && row.Overrides.AutoFeed,
                "A schema 1 store reads with feeding on in every policy and its other overrides intact");
            Save();
            Check(File.ReadAllText(path).Contains("cultivator-a", StringComparison.Ordinal), "An old switch not yet handed over is written back, never lost");
            Load();
            Check(sustenance.TakeLegacyAutoTendDisabled().SequenceEqual(["cultivator-a"]) && sustenance.TakeLegacyAutoTendDisabled().Count == 0,
                "The old switches are handed over exactly once");

            old.Descendants("guCultivationPolicySchema").Single().Value = "3";
            old.Save(path);
            Check(Rejects(path), "A store from a newer, unknown schema is rejected instead of guessed at");
        }
        finally
        {
            Scribe.ForceStop();
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private static bool Rejects(string path)
    {
        try
        {
            Scribe.loader.InitLoading(path);
            Scribe.EnterNode("policies");
            new GuCultivationPolicies().ExposeData();
            return false;
        }
        catch (InvalidOperationException) { return true; }
        finally { Scribe.ForceStop(); }
    }

    private static void CheckStructure(string root)
    {
        string Read(string path) => File.ReadAllText(Path.Combine(root, "Source/ProjectGu", path));
        string component = Read("Sustenance/GuSustenanceComponent.cs");
        Check(!component.Contains("autoTendDisabled.Add", StringComparison.Ordinal) && component.Contains("EffectiveAutoFeed", StringComparison.Ordinal),
            "The policy store is the only place a feeding choice is written");
        string world = Read("GuWorldComponent.Load.cs");
        Check(world.Split("MigrateAutoFeeding();").Length - 1 == 2, "The hand-over runs after either order of registry and world readiness");
        Check(Read("Immortal/GuImmortalEnvironments.AscensionSuccess.cs").Contains("CarryFeedingChoiceToImmortal(", StringComparison.Ordinal),
            "Ascension carries the individual feeding choice");
        Check(Read("Interface/Dialog_GuCultivationPolicies.cs").Split("DrawFeeding(").Length - 1 == 3, "Mortal and immortal policy editors share one feeding control");
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("CM-1 S4 feeding policy check failed: " + description);
        Console.WriteLine("PASS: " + description);
    }
}
