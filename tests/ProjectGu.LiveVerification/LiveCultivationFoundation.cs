using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using ProjectGu;
using ProjectGu.Cultivation;
using RimWorld;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private sealed record CultivationApertureEvidence(int HediffId, string ApertureId, int Aptitude, int Rank,
        GuMinorStage Stage, long Nourishment, int WorkTicks, long[] Stock);

    private static string CultivationFoundationStage => CommandValue("-gucultivationfoundation=");

    private static void VerifyCultivationFoundationSave()
    {
        var stage = CultivationFoundationStage;
        Check(stage is "migration" or "reload", "A cultivation foundation stage was selected");
        bool reload = stage == "reload";
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        var saveData = GenFilePaths.SaveDataFolderPath;
        var source = XDocument.Load(Path.Combine(saveData, "cultivation-input.rws"));
        var expected = source.Descendants("li").Where(node => (string)node.Element("def") == "GU_Aperture")
            .Select(ReadSourceAperture).OrderBy(row => row.HediffId).ToArray();
        var actual = PawnsFinder.All_AliveOrDead.Distinct().SelectMany(Apertures).OrderBy(aperture => aperture.loadID).ToArray();
        Check(expected.Length > 0 && actual.Length == expected.Length, "Every saved mortal aperture is present");
        if (Environment.GetCommandLineArgs().Contains("-guc6breakthroughmigration"))
            Check(!source.Descendants(GuBreakthroughSave.ScribeKey).Any() && actual.All(aperture =>
                aperture.ApertureIntegrity == 1 && aperture.Breakthrough == null),
                "Historical apertures without a breakthrough child retain full integrity and have no attempt");
        if (Environment.GetCommandLineArgs().Contains("-guc6autonomymigration"))
            Check(actual.All(aperture => aperture.AutonomousCultivationAllowed && !aperture.AutonomousBreakthroughAllowed
                && !aperture.AutonomousRareAidsAllowed && GuStoneAbsorption.Settings.ForPawn(aperture.pawn.GetUniqueLoadID()).Automatic
                && (aperture.pawn.timetable == null || aperture.pawn.timetable.times.All(assignment =>
                    assignment != null && !GuCultivationSchedule.IsCultivate(assignment)))),
                "Historical apertures use the default permissions and their schedules contain only existing assignments");
        foreach (var pair in expected.Zip(actual))
        {
            var saved = pair.First;
            var aperture = pair.Second;
            Check(aperture.loadID == saved.HediffId && (string.IsNullOrEmpty(saved.ApertureId) || aperture.ApertureId == saved.ApertureId)
                && aperture.Aptitude == saved.Aptitude && aperture.Rank == saved.Rank && aperture.CultivationState.Stage == saved.Stage,
                $"Aperture {saved.HediffId} kept its identity, aptitude, rank and minor stage");
            Check(aperture.WallNourishment == (double)saved.Nourishment / IGuEssenceStock.UnitsPerEssence
                && aperture.WallWorkTicks == saved.WorkTicks && ReadEssences(aperture).SequenceEqual(saved.Stock),
                $"Aperture {saved.HediffId} kept each exact quality, paid nourishment and partial work");
            Check(aperture.PracticeHours == 0, "Legacy saves start with an empty progression store");
        }

        Check(Cultivators.CultivationPacing.Pace == GuCultivationPace.Accelerated,
            "The imported colony defaults to Accelerated pacing");
        string[] conservation = CaptureC3Conservation();
        string receipt = Path.Combine(saveData, "cultivation-conservation.json");
        if (reload)
        {
            Check(conservation.SequenceEqual(JsonSerializer.Deserialize<string[]>(File.ReadAllText(receipt))),
                "Fresh-process reload preserves Gu identity, custody, nourishment and spring resources");
            AssertNoErrors("cultivation-foundation-reload");
            return;
        }

        GameDataSaveLoader.SaveGame(SaveName);
        var output = XDocument.Load(GenFilePaths.FilePathForSavedGame(SaveName));
        var migrated = output.Descendants("li").Where(node => (string)node.Element("def") == "GU_Aperture").ToArray();
        Check(migrated.Length == expected.Length && migrated.All(node => (int?)node.Element("guEssenceSchema") == 2
            && node.Element("guEssenceByQuality")?.Elements("li").Count() == GuPrimevalStock.QualityCount),
            "Migrated save writes a complete schema two stock for every original aperture");
        Check(output.Descendants("guCultivationPacingSchema").Count() == 1 && output.Descendants("guProgressionSchema").Count() == 1,
            "Pacing and personal progression have separate versioned save children");
        AssertNoErrors("cultivation-foundation-migration");
        File.WriteAllText(receipt, JsonSerializer.Serialize(conservation));
    }

    private static CultivationApertureEvidence ReadSourceAperture(XElement node)
    {
        var stock = new long[GuPrimevalStock.QualityCount];
        var stage = GuMinorStage.Initial;
        int version = (int?)node.Element("guEssenceSchema") ?? 0;
        if (version == 0)
        {
            float volume = (float?)node.Element("guEssence") ?? 0f;
            stock[0] = (long)Math.Round((double)volume * IGuEssenceStock.UnitsPerEssence, MidpointRounding.AwayFromZero);
        }
        else
        {
            Check(version == 1, "A historical fixture uses a supported earlier schema");
            stage = Enum.Parse<GuMinorStage>((string)node.Element("guRankOneStage") ?? "Initial");
            string[] names = ["guEssenceInitial", "guEssenceMiddle", "guEssenceUpper", "guEssencePeak"];
            for (int slot = 0; slot < names.Length; slot++) stock[slot] = (long?)node.Element(names[slot]) ?? 0;
        }
        return new(int.Parse((string)node.Element("loadID"), CultureInfo.InvariantCulture), (string)node.Element("guApertureId"),
            (int?)node.Element("guAptitude") ?? 40, (int?)node.Element("guRank") ?? 1, stage,
            (long?)node.Element("guWallNourishment") ?? 0, (int?)node.Element("guWallWorkTicks") ?? 0, stock);
    }
}
