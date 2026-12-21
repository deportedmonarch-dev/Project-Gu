using System.Reflection;
using ProjectGu;
using ProjectGu.Cultivation;
using RimWorld;
using Verse;

/// <summary>CM-1 Slice 1: shared cultivation policies, effective rules, migration and the external-authority seam.</summary>
internal static class CultivationPolicyChecks
{
    private static readonly ThingDef Human = new() { defName = "Human", race = new RaceProperties { intelligence = Intelligence.Humanlike } };
    private static readonly GuMortalCultivationSettings Default = GuMortalCultivationSettings.Default;

    internal static void Run(string root)
    {
        CheckResolution();
        CheckSharedPolicyEditing();
        CheckMigrationTable();
        CheckStoneDelegation();
        CheckRules();

        CheckStructure(root);
        Console.WriteLine("PASS CM-1 cultivation policies: resolution, overrides, shared edits, migration table (16 cases), stone delegation, "
            + "rules conjunction, ascension exclusion and Society Core independence (Scribe runs in the engine harness).");
    }

    private static void CheckResolution()
    {
        var store = new GuCultivationPolicies();
        Check(Default == new GuMortalCultivationSettings(true, false, false, GuPawnStoneSettings.Default),
            "The mortal default policy carries the pre-CM-1 defaults");
        Check(store.EffectiveMortal("Thing_Human1") == Default && store.AssignmentRowCount == 0
            && store.PolicyFor("Thing_Human1", GuPolicyCategory.Mortal).Id == GuCultivationPolicies.MortalDefaultId
            && store.PolicyFor("Thing_Human1", GuPolicyCategory.Immortal).Id == GuCultivationPolicies.ImmortalDefaultId,
            "A new cultivator follows the category defaults and occupies no row");

        store.SetIndividualMortal("Thing_Human1", Default with { Breakthrough = true });
        Check(store.EffectiveMortal("Thing_Human1").Breakthrough && store.OverridesFor("Thing_Human1") == GuPolicyField.Breakthrough
            && store.DefaultFor(GuPolicyCategory.Mortal).Mortal == Default,
            "An individual change becomes an override of exactly that field and never edits the shared policy");
        store.SetIndividualMortal("Thing_Human1", Default);
        Check(store.AssignmentRowCount == 0, "Returning to the policy's values removes the individual row");
    }

    private static void CheckSharedPolicyEditing()
    {
        var store = new GuCultivationPolicies();
        var disciple = store.Create(GuPolicyCategory.Mortal, "Disciple");
        Check(store.Assign("Thing_Human1", GuPolicyCategory.Mortal, disciple.Id) && store.Assign("Thing_Human2", GuPolicyCategory.Mortal, disciple.Id)
            && !store.Assign("Thing_Human3", GuPolicyCategory.Immortal, disciple.Id),
            "Pawns are assigned within the policy's own category only");
        store.SetIndividualMortal("Thing_Human2", store.EffectiveMortal("Thing_Human2") with { Cultivate = false });

        var edited = Default with { Breakthrough = true, Stones = GuPawnStoneSettings.Default with { DailyLimit = 2 } };
        Check(store.EditMortal(disciple.Id, edited)
            && store.EffectiveMortal("Thing_Human1") == edited
            && store.EffectiveMortal("Thing_Human2") == edited with { Cultivate = false }
            && store.EffectiveMortal("Thing_Human3") == Default,
            "Editing a shared policy changes its pawns except their overrides, and no one else");

        Check(store.EditMortal(disciple.Id, edited with { Cultivate = false }) && store.OverridesFor("Thing_Human2") == GuPolicyField.None,
            "An override that the policy now matches stops being an exception");

        store.SetIndividualMortal("Thing_Human1", store.EffectiveMortal("Thing_Human1") with { RareAids = true });
        Check(!store.Delete(GuCultivationPolicies.MortalDefaultId) && store.Delete(disciple.Id)
            && store.PolicyFor("Thing_Human1", GuPolicyCategory.Mortal).Id == GuCultivationPolicies.MortalDefaultId
            && store.EffectiveMortal("Thing_Human1") == Default with { RareAids = true },
            "Deleting a policy returns its pawns to the category default and keeps their overrides; defaults cannot be deleted");

        var elder = store.Create(GuPolicyCategory.Mortal, "Elder", store.DefaultFor(GuPolicyCategory.Mortal));
        Check(store.SetDefault(GuPolicyCategory.Mortal, elder.Id) && store.EditMortal(elder.Id, Default with { Breakthrough = true })
            && store.EffectiveMortal("Thing_Human9").Breakthrough && !store.SetDefault(GuPolicyCategory.Immortal, elder.Id),
            "Unassigned and newly awakened cultivators follow the chosen category default");

        Check(store.Assign("Thing_Human5", GuPolicyCategory.Mortal, null, GuAssignmentSource.Delegated, "society.example")
            && store.SourceFor("Thing_Human5") == GuAssignmentSource.Delegated && store.Assign("Thing_Human5", GuPolicyCategory.Mortal, null)
            && store.SourceFor("Thing_Human5") == GuAssignmentSource.Player,
            "An assignment records who set it, reserving explicitly delegated authority without building it");
    }

    private static void CheckMigrationTable()
    {
        var stoneCustom = new GuPawnStoneSettings(true, false, 2, 3, GuEssenceSpendOrder.HighestFirst);
        int cases = 0;
        for (int bits = 0; bits < 8; bits++)
        {
            foreach (bool hasStoneRow in new[] { false, true })
            {
                var store = GuCultivationPolicies.PendingMigration();
                var flags = new GuLegacyCultivationFlags("Thing_Human1", (bits & 1) != 0, (bits & 2) != 0, (bits & 4) != 0);
                if (hasStoneRow) store.NoteLegacyStone("Thing_Human1", stoneCustom);
                Check(store.MigrationPending && store.EffectiveMortal("Thing_Human1").Stones == (hasStoneRow ? stoneCustom : GuPawnStoneSettings.Default),
                    "While migration is pending the legacy stone row stays the authority");
                store.CompleteMigration([flags, new GuLegacyCultivationFlags("Thing_Human2", true, false, false)]);
                var expected = new GuMortalCultivationSettings(flags.Cultivate, flags.Breakthrough, flags.RareAids,
                    hasStoneRow ? stoneCustom : GuPawnStoneSettings.Default);
                bool differs = expected != Default;
                Check(!store.MigrationPending && store.EffectiveMortal("Thing_Human1") == expected
                    && store.EffectiveMortal("Thing_Human2") == Default
                    && store.AssignmentRowCount == (differs ? 1 : 0)
                    && store.PolicyFor("Thing_Human1", GuPolicyCategory.Mortal).Mortal == Default,
                    $"Migration preserves flags {bits} with stone row {hasStoneRow} exactly, as overrides of the unchanged default");
                cases++;
            }
        }
        var stoneOnly = GuCultivationPolicies.PendingMigration();
        stoneOnly.NoteLegacyStone("Thing_Human7", stoneCustom);
        stoneOnly.CompleteMigration([]);
        Check(cases == 16 && stoneOnly.EffectiveMortal("Thing_Human7").Stones == stoneCustom,
            "A stone row of a pawn without a loaded aperture is preserved too");
        Check(stoneOnly.CompleteMigration([]) == 0, "Migration runs once");
    }

    private static void CheckStoneDelegation()
    {
        var stones = new GuStonePolicySettings();
        var custom = new GuPawnStoneSettings(false, false, 0, -1, GuEssenceSpendOrder.LowestFirst);
        stones.SetForPawn("Thing_Human1", custom);
        Check(stones.ForPawn("Thing_Human1") == custom && stones.Policies.EffectiveMortal("Thing_Human1").Stones == custom
            && stones.Policies.OverridesFor("Thing_Human1") == (GuPolicyField.StoneAllowed | GuPolicyField.StoneAutomatic | GuPolicyField.StoneDailyLimit),
            "Stone settings are stored in the policy store, as overrides of only the fields that differ");
    }

    private sealed class StubAuthority(string answer, bool fail = false) : IGuCultivationAuthority
    {
        internal int Calls;

        public string Refusal(GuCultivationOperation operation, Pawn pawn, bool manual)
        {
            Calls++;
            if (fail) throw new InvalidOperationException("stub failure");
            return answer;
        }
    }

    private static void CheckRules()
    {
        var pawn = new Pawn { def = Human, thingIDNumber = 41 };
        var aperture = new Hediff_Aperture { pawn = pawn };
        Check(GuCultivationRules.Refusal(pawn, GuCultivationOperation.Cultivate, aperture: aperture) == null
            && GuCultivationRules.Refusal(pawn, GuCultivationOperation.Breakthrough, aperture: aperture) is { } off && off.Contains("not permitted"),
            "Without a policy store the pre-CM-1 defaults apply: cultivation allowed, breakthroughs not");
        aperture.AutonomousBreakthroughAllowed = true;
        Check(GuCultivationRules.Permits(pawn, GuCultivationOperation.Breakthrough, aperture: aperture),
            "An allowed breakthrough below the final mortal rank is permitted");

        typeof(Hediff_Aperture).GetProperty(nameof(Hediff_Aperture.Rank))!.GetSetMethod(true)!.Invoke(aperture, [GuPrimevalStock.RankCount]);
        Check(GuCultivationRules.Refusal(pawn, GuCultivationOperation.Breakthrough, aperture: aperture) == GuCultivationRules.AscensionRefusal
            && GuCultivationRules.Refusal(pawn, GuCultivationOperation.Breakthrough, manual: true, aperture: aperture) == GuCultivationRules.AscensionRefusal
            && !Enum.GetNames(typeof(GuCultivationOperation)).Any(name => name.Contains("Ascen", StringComparison.OrdinalIgnoreCase)),
            "At the final mortal rank no breakthrough permission authorizes ascension, and ascension is not a policy operation");

        var allow = new StubAuthority(null);
        var deny = new StubAuthority("forbidden by the clan elders");
        var broken = new StubAuthority(null, fail: true);
        Check(GuCultivationRules.AuthorityRefusal(null, pawn, GuCultivationOperation.Cultivate, false) == null
            && GuCultivationRules.AuthorityRefusal(allow, pawn, GuCultivationOperation.Cultivate, false) == null
            && GuCultivationRules.AuthorityRefusal(deny, pawn, GuCultivationOperation.Cultivate, true) == "forbidden by the clan elders"
            && GuCultivationRules.AuthorityRefusal(broken, pawn, GuCultivationOperation.Cultivate, false) is { Length: > 0 },
            "An external authority can only add refusals; a failing authority refuses (fail closed)");
    }

    /// <summary>Runs inside the managed engine harness (Prefs and save paths prepared).</summary>
    internal static void CheckScribe(string directory)
    {

        string output = Path.Combine(directory, "policies.xml");
        var store = new GuCultivationPolicies();
        var disciple = store.Create(GuPolicyCategory.Mortal, "Disciple");
        var edited = new GuMortalCultivationSettings(false, true, true, new GuPawnStoneSettings(false, false, 4, 2, GuEssenceSpendOrder.HighestFirst));
        store.EditMortal(disciple.Id, edited);
        store.SetDefault(GuPolicyCategory.Mortal, disciple.Id);
        store.SetIndividualMortal("Thing_Human1", edited with { Cultivate = true });
        var row = new GuPolicyAssignment
        {
            PawnId = "Thing_Human1", MortalPolicyId = disciple.Id, OverrideMask = GuPolicyField.Cultivate | GuPolicyField.StoneDailyLimit,
            Overrides = edited with { Cultivate = true, Stones = edited.Stones with { DailyLimit = 0 } },
            Source = GuAssignmentSource.Delegated, SourceAuthority = "society.example"
        };
        try
        {
            Scribe.saver.InitSaving(output, "verification");
            Scribe_Deep.Look(ref store, "policies");
            Scribe_Deep.Look(ref row, "row");
            Scribe.saver.FinalizeSaving();
            string saved = File.ReadAllText(output);
            Check(saved.Contains("<guCultivationPolicySchema>1</guCultivationPolicySchema>", StringComparison.Ordinal)
                && saved.Contains("Thing_Human1", StringComparison.Ordinal), "The policy store writes its schema and its individual rows");
            Scribe.loader.InitLoading(output);
            Scribe_Deep.Look(ref store, "policies");
            Scribe_Deep.Look(ref row, "row");
            Scribe.loader.FinalizeLoading();
            var loaded = store.Find(disciple.Id);
            Check(loaded is { Label: "Disciple", Category: GuPolicyCategory.Mortal } && loaded.Mortal == edited
                && store.DefaultFor(GuPolicyCategory.Mortal) == loaded && store.DefaultFor(GuPolicyCategory.Immortal) != null
                && store.Create(GuPolicyCategory.Mortal, "Next").Id != disciple.Id,
                "Policies, the chosen defaults and the id counter survive a Scribe round trip");
            Check(store.AssignmentRowCount == 0, "Assignment rows of pawns that do not exist in the save are dropped, like stone rows");
            Check(row is { PawnId: "Thing_Human1", Source: GuAssignmentSource.Delegated, SourceAuthority: "society.example" }
                && row.MortalPolicyId == disciple.Id && row.OverrideMask == (GuPolicyField.Cultivate | GuPolicyField.StoneDailyLimit)
                && row.Overrides == edited with { Cultivate = true, Stones = edited.Stones with { DailyLimit = 0 } },
                "An assignment row round-trips its policy, overrides and source exactly");
        }
        finally
        {
            Scribe.ForceStop();
            if (File.Exists(output)) File.Delete(output);
        }
    }

    private static void CheckStructure(string root)
    {
        string Read(string path) => File.ReadAllText(Path.Combine(root, path));
        var sources = Directory.GetFiles(Path.Combine(root, "Source", "ProjectGu"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)).ToArray();
        Check(!Read("Source/ProjectGu/ProjectGu.csproj").Contains("Society", StringComparison.OrdinalIgnoreCase)
            && !sources.Any(path => File.ReadAllText(path) is var text
                && (text.Contains("using SocietyCore", StringComparison.Ordinal) || text.Contains("TypeByName(\"Society", StringComparison.Ordinal)
                    || text.Contains("GetType(\"Society", StringComparison.Ordinal))),
            "Project GU has no assembly, namespace or reflective dependency on Society Core");

        string giver = Read("Source/ProjectGu/Jobs/JobGiver_GuCultivate.cs");
        string driver = Read("Source/ProjectGu/Jobs/JobDriver_GuBreakthrough.cs");
        Check(giver.Contains("GuCultivationRules.Permits(pawn, GuCultivationOperation.Cultivate", StringComparison.Ordinal)
            && giver.Contains("GuCultivationRules.Permits(pawn, GuCultivationOperation.Breakthrough", StringComparison.Ordinal)
            && driver.Contains("GuCultivationRules.Permits(pawn, Cultivation.GuCultivationOperation.Breakthrough", StringComparison.Ordinal)
            && !giver.Contains("AutonomousCultivationAllowed", StringComparison.Ordinal)
            && !giver.Contains("AutonomousBreakthroughAllowed", StringComparison.Ordinal),
            "Autonomous cultivation and breakthrough decide through the one rules service");

        foreach (string ascension in new[] { "Source/ProjectGu/Immortal/GuImmortalEnvironments.Ascension.cs", "Source/ProjectGu/Jobs/JobDriver_GuAscension.cs",
                     "Source/ProjectGu/Immortal/GuAscension.cs" })
        {
            string text = Read(ascension);
            Check(!text.Contains("AutonomousBreakthrough", StringComparison.Ordinal) && !text.Contains("GuCultivationRules", StringComparison.Ordinal)
                && !text.Contains("CultivationSettings", StringComparison.Ordinal) && !text.Contains("GuCultivationPolicies", StringComparison.Ordinal),
                $"{Path.GetFileName(ascension)} never consults cultivation policies or autonomous permissions");
        }
    }

    /// <summary>
    /// Runs the real CM-1 migration over the legacy settings stored in a pre-CM-1 save (a disposable copy) and checks that every
    /// pawn's effective settings equal its legacy settings. Read-only: the save is parsed, never loaded into a game.
    /// </summary>
    internal static void ScanSave(string savePath)
    {
        var document = System.Xml.Linq.XDocument.Load(savePath);
        bool Flag(System.Xml.Linq.XElement hediff, string key, bool fallback) =>
            hediff.Element(key) is { } value ? bool.Parse(value.Value) : fallback;
        var flags = new List<GuLegacyCultivationFlags>();
        var ranks = new Dictionary<string, int>();
        foreach (var hediff in document.Descendants("li").Where(li => (string)li.Element("def") == "GU_Aperture"))
        {
            var pawn = hediff.Ancestors().FirstOrDefault(node => node.Element("id") is { } id && id.Value.StartsWith("Human", StringComparison.Ordinal)
                && node.Element("kindDef") != null);
            if (pawn == null) continue;
            string pawnId = "Thing_" + pawn.Element("id")!.Value;
            ranks[pawnId] = int.Parse((string)hediff.Element("guRank") ?? "1");
            flags.Add(new GuLegacyCultivationFlags(pawnId, Flag(hediff, "guAutonomousCultivationAllowed", true),
                Flag(hediff, "guAutonomousBreakthroughAllowed", false), Flag(hediff, "guAutonomousRareAidsAllowed", false)));
        }
        var store = GuCultivationPolicies.PendingMigration();
        var stoneRows = document.Descendants("guCultivationStonePolicyRows").SelectMany(list => list.Elements("li")).ToList();
        foreach (var row in stoneRows)
        {
            var defaults = GuPawnStoneSettings.Default;
            int Int(string key, int fallback) => row.Element(key) is { } value ? int.Parse(value.Value) : fallback;
            bool Bool(string key, bool fallback) => row.Element(key) is { } value ? bool.Parse(value.Value) : fallback;
            var order = row.Element("guCultivationSpendOrder") is { } o ? Enum.Parse<GuEssenceSpendOrder>(o.Value) : defaults.SpendOrder;
            store.NoteLegacyStone(row.Element("guCultivationPolicyPawn")!.Value, new(Bool("guCultivationStoneAllowed", true),
                Bool("guCultivationStoneAutomatic", true), Int("guCultivationStoneDailyBudget", -1), Int("guCultivationProtectQuality", -1), order));
        }
        int rows = store.CompleteMigration(flags);
        foreach (var legacy in flags)
        {
            var effective = store.EffectiveMortal(legacy.PawnId);
            Check(effective.Cultivate == legacy.Cultivate && effective.Breakthrough == legacy.Breakthrough && effective.RareAids == legacy.RareAids,
                $"{legacy.PawnId} (Rank {ranks[legacy.PawnId]}): cultivate {legacy.Cultivate}, breakthrough {legacy.Breakthrough}, rare aids "
                + $"{legacy.RareAids} preserved; overrides [{store.OverridesFor(legacy.PawnId)}], policy \"{store.PolicyFor(legacy.PawnId, GuPolicyCategory.Mortal).Label}\"");
        }
        Console.WriteLine($"PASS owner-save migration scan: {flags.Count} aperture(s), {stoneRows.Count} legacy stone row(s), {rows} individual row(s).");
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("CM-1 cultivation policy check failed: " + description);
        Console.WriteLine("PASS: " + description);
    }
}
