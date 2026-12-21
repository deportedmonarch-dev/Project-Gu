using System.Text.Json;
using System.Xml.Linq;
using ProjectGu;
using ProjectGu.Cultivation;
using RimWorld;
using Verse;

// CM-1 Slice 1 and CM1-5 save compatibility on real saves:
//   compat-absent  a save created without Project GU loads with an empty, saveable store (the Standing Table case);
//   compat-valid   an older Project GU save migrates per-pawn cultivation flags into shared policies unchanged;
//   compat-invalid a Project GU save with a broken cultivator envelope stays blocked from saving.
public sealed partial class LiveLifecycleChecks
{
    private static bool C3Compat => C3Case?.StartsWith("compat-", StringComparison.Ordinal) == true;

    private sealed record C3CompatSnapshot(string[] Flags, int Records, int Evidence);

    private static void VerifyC3Compat()
    {
        string inputPath = C3Path("c3-input.rws");
        var input = XDocument.Load(inputPath);
        var source = C3Component(input);
        if (C3Case == "compat-invalid")
        {
            Check(source != null && GuWorldComponent.ClassifyEnvelope(ToC3Node(source)) == GuCultivatorLoadKind.Invalid,
                "Invalid fixture carries Project GU data with a broken cultivator envelope");
            Check(!C3World.CanSaveCultivators && C3Store == null, "Broken serialized data published no cultivator store");
            string inputHash = Sha(inputPath);
            GameDataSaveLoader.SaveGame("c3-rejected-save");
            GameDataSaveLoader.SaveGame(SaveName);
            Check(!File.Exists(GenFilePaths.FilePathForSavedGame("c3-rejected-save"))
                && Sha(GenFilePaths.FilePathForSavedGame(SaveName)) == inputHash && Sha(inputPath) == inputHash,
                "The engine refused both a new save and an overwrite of the broken input");
            Report($"C3 {C3Case}: guarded, source SHA-256 {inputHash}");
            return;
        }

        var policies = C3World.Cultivation?.Policies;
        Check(C3World.CanSaveCultivators && C3Store != null, "Cultivator store published with writable save authority");
        Check(policies != null && !policies.MigrationPending, "Shared cultivation policies are resolved after load");
        var apertures = PawnsFinder.All_AliveOrDead.Where(pawn => pawn?.health?.hediffSet != null)
            .SelectMany(pawn => pawn.health.hediffSet.hediffs.OfType<Hediff_Aperture>()).ToArray();
        var flags = apertures.Select(a => $"{a.pawn.GetUniqueLoadID()}|{a.AutonomousCultivationAllowed}|{a.AutonomousBreakthroughAllowed}"
            + $"|{a.AutonomousRareAidsAllowed}|{a.CultivationSettings.Stones}").Order(StringComparer.Ordinal).ToArray();

        if (C3Stage == "migrate")
        {
            if (C3Case == "compat-absent")
            {
                Check(source == null && !input.Descendants("li").Any(node => ((string)node.Attribute("Class"))?.StartsWith("ProjectGu.", StringComparison.Ordinal) == true),
                    "Input save contains no Project GU data");
                Check(C3Store.Records.Count == 0 && C3Store.Evidence.Count == 0 && apertures.Length == 0,
                    "Absent Project GU data opened as an empty committed store");
            }
            else
            {
                Check(source != null && GuWorldComponent.ClassifyEnvelope(ToC3Node(source)) == GuCultivatorLoadKind.Committed
                    && !input.Descendants("guCultivationPolicies").Any(), "Input is older valid Project GU data without shared policies");
                var savedIds = source.Element("guCultivatorRecordsV1").Elements("li").Select(row => (string)row.Element("id")).ToHashSet();
                Check(savedIds.All(id => C3Store.Records.Any(row => row.Id == id)),
                    $"Every saved cultivator identity was published (saved {savedIds.Count}, store {C3Store.Records.Count}: "
                    + $"{string.Join(", ", C3Store.Records.Select(row => $"{row.Id}/{row.PawnLoadId}/{row.Association}"))})");
                var saved = input.Descendants("li").Where(node => (string)node.Attribute("Class") == typeof(Hediff_Aperture).FullName).ToArray();
                Check(saved.Length == apertures.Length && saved.Length > 0, $"All {saved.Length} saved apertures loaded");
                foreach (var node in saved)
                {
                    int load = (int)node.Element("loadID");
                    var aperture = apertures.Single(item => item.loadID == load);
                    Check(aperture.AutonomousCultivationAllowed == ((bool?)node.Element("guAutonomousCultivationAllowed") ?? true)
                        && aperture.AutonomousBreakthroughAllowed == ((bool?)node.Element("guAutonomousBreakthroughAllowed") ?? false)
                        && aperture.AutonomousRareAidsAllowed == ((bool?)node.Element("guAutonomousRareAidsAllowed") ?? false),
                        $"Aperture {load} kept its saved autonomous cultivation, breakthrough and rare-aid permissions");
                }
            }
        }

        GameDataSaveLoader.SaveGame(SaveName);
        var written = XDocument.Load(GenFilePaths.FilePathForSavedGame(SaveName));
        var component = C3Component(written);
        Check(component != null && GuWorldComponent.ClassifyEnvelope(ToC3Node(component)) == GuCultivatorLoadKind.Committed,
            "Save contains a committed Project GU cultivator envelope");
        Check(written.Descendants("guCultivationPolicies").Count() == 1 && !written.Descendants("guAutonomousCultivationAllowed").Any()
            && !written.Descendants("guAutonomousBreakthroughAllowed").Any() && !written.Descendants("guAutonomousRareAidsAllowed").Any(),
            "Save holds one shared policy store and no per-aperture legacy permission keys");

        var snapshot = new C3CompatSnapshot(flags, C3Store.Records.Count, C3Store.Evidence.Count);
        string checkpoint = C3Path("c3-compat.json");
        if (C3Stage == "migrate")
            File.WriteAllText(checkpoint, JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true }));
        else
        {
            var expected = JsonSerializer.Deserialize<C3CompatSnapshot>(File.ReadAllText(checkpoint));
            Check(snapshot.Flags.SequenceEqual(expected.Flags), $"Independent {C3Stage} preserves every pawn's effective cultivation settings");
            Check(snapshot.Records == expected.Records && snapshot.Evidence == expected.Evidence,
                $"Independent {C3Stage} preserves cultivator identities and evidence");
        }
        Report($"C3 {C3Case}/{C3Stage}: records={C3Store.Records.Count} apertures={apertures.Length} "
            + $"policyRows={policies.AssignmentRowCount} flags=[{string.Join("; ", flags)}]");
    }
}
