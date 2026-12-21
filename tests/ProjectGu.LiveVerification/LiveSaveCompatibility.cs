using System.Text.Json;
using System.Xml.Linq;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Cultivation;
using RimWorld;
using RimWorld.Planet;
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
                var savedRows = source.Element("guCultivatorRecordsV1").Elements("li")
                    .ToDictionary(row => (string)row.Element("id"), row => (string)row.Element("pawnLoadId"));
                var saved = input.Descendants("li").Where(node => (string)node.Attribute("Class") == typeof(Hediff_Aperture).FullName).ToArray();
                // The pawn that owns each saved aperture node, by its saved thing id.
                var savedOwner = saved.ToDictionary(node => (int)node.Element("loadID"),
                    node => "Thing_" + (string)node.Ancestors().First(item => item.Element("def") != null && item.Element("id") != null
                        && item.Element("healthTracker") != null).Element("id"));
                var savedPawnIds = input.Descendants("id").Select(item => "Thing_" + item.Value).ToHashSet(StringComparer.Ordinal);

                // F2 diagnostic: every live aperture and every store record, classified against the input save.
                string Origin(string pawnId) => savedPawnIds.Contains(pawnId) ? "in-save" : "not-in-save";
                Report("C3 compat-valid live apertures: " + string.Join("; ", apertures.Select(a =>
                    $"{a.loadID}/{a.pawn.GetUniqueLoadID()}/{a.pawn.LabelShort}/{a.pawn.Faction?.Name ?? "no faction"}"
                    + $"/{(a.pawn.Spawned ? "spawned" : a.pawn.IsWorldPawn() ? "world" : "other")}/{(a.pawn.Dead ? "dead" : "alive")}"
                    + $"/{(savedOwner.ContainsKey(a.loadID) ? "saved-aperture" : "new-aperture")}/{Origin(a.pawn.GetUniqueLoadID())}")));
                Report("C3 compat-valid store records: " + string.Join("; ", C3Store.Records.Select(row =>
                    $"{row.Id}/{row.PawnLoadId}/{row.Association}/{(savedRows.ContainsKey(row.Id) ? "saved-record" : "new-record")}"
                    + $"/{Origin(row.PawnLoadId)}")));

                Check(savedRows.All(pair => C3Store.Records.Any(row => row.Id == pair.Key && row.PawnLoadId == pair.Value)),
                    $"Every saved cultivator identity was published for its saved pawn (saved {savedRows.Count}, store {C3Store.Records.Count})");
                Check(saved.Length > 0 && savedOwner.All(pair => apertures.Count(a => a.loadID == pair.Key && a.pawn.GetUniqueLoadID() == pair.Value) == 1),
                    $"All {saved.Length} saved apertures loaded once, on their saved pawns");
                // F2: the owner save was written before its clan founding completed (guFoundingPending). The first ticks after
                // load complete it: the elder is awakened (one new aperture) and every founder without a record gets one.
                // Nothing else may appear beyond the save.
                var extraApertures = apertures.Where(a => !savedOwner.ContainsKey(a.loadID)).ToArray();
                var extraRecords = C3Store.Records.Where(row => !savedRows.ContainsKey(row.Id)).ToArray();
                bool savedPending = input.Descendants("guFoundingPending").Any(node => node.Value == "True");
                var recordedPawns = savedRows.Values.ToHashSet(StringComparer.Ordinal);
                var newFounders = PawnsFinder.AllMaps_FreeColonistsSpawned.Where(p => GuClanRoles.RoleOf(p) != GuClanRole.None
                    && !recordedPawns.Contains(p.GetUniqueLoadID())).Select(p => p.GetUniqueLoadID()).Order(StringComparer.Ordinal).ToArray();
                var elders = Clan(GuClanRole.Elder);
                Check(savedPending ? FoundingDone && !FoundingPending : extraApertures.Length == 0 && extraRecords.Length == 0,
                    $"Records beyond the save come only from completing the saved pending clan founding (pending in save: {savedPending})");
                Check(extraRecords.Select(row => row.PawnLoadId).Order(StringComparer.Ordinal).SequenceEqual(newFounders)
                    && extraApertures.All(a => elders.Contains(a.pawn) && !savedOwner.ContainsValue(a.pawn.GetUniqueLoadID()))
                    && extraApertures.Length == elders.Count(elder => !recordedPawns.Contains(elder.GetUniqueLoadID())),
                    $"Founding added records only for the {newFounders.Length} unrecorded founders and an aperture only for an unrecorded elder"
                    + $" (records {extraRecords.Length}, apertures {extraApertures.Length})");
                Check(extraApertures.All(a => a.CultivationSettings == GuMortalCultivationSettings.Default && a.AutonomousCultivationAllowed && !a.AutonomousBreakthroughAllowed && !a.AutonomousRareAidsAllowed
                        && a.CultivationSettings.Stones == GuPawnStoneSettings.Default),
                    "A cultivator awakened after migration follows the mortal default policy");
                foreach (var node in saved)
                {
                    int load = (int)node.Element("loadID");
                    var aperture = apertures.Single(item => item.loadID == load && item.pawn.GetUniqueLoadID() == savedOwner[load]);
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
