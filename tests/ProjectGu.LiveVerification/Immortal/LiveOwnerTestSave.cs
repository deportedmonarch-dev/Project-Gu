using System.Text.Json;
using System.Xml.Linq;
using ProjectGu;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using ProjectGu.Interface;
using ProjectGu.Sustenance;
using RimWorld;
using Verse;

// Accelerated owner acceptance save for the combined A+B+C build. The colony starts with:
// - a favorable Rank 5 Peak cultivator beside a spirit spring (projects High grade, Low risk) holding two refined Gu;
// - a risky Rank 5 Peak cultivator under a thick roof (projects Extreme risk) holding one refined Gu, for a failure test;
// - a third cultivator at Rank 4 Peak on the Cultivate timetable with autonomous breakthroughs allowed (Track A path).
// Test-only components and the test mod are stripped so the save loads with only the Project GU payload.
public sealed partial class LiveLifecycleChecks
{
    internal const string OwnerTestSaveName = "GU-OwnerTest-Ascension";
    private static string OwnerTestCensus => Path.Combine(GenFilePaths.SaveDataFolderPath, "owner-test.json");
    private static readonly string[] OwnerTestStrippedClasses =
        { "LiveLifecycleChecks", "GuSlice0Sources", "ImmortalDaylightTickCounter", "ProjectGu.Verification.Immortal.ImmortalProbeComponent" };

    private sealed record OwnerTestState(string Favorable, string Risky, string Progressing, string[] FavorableGu, string[] RiskyGu);

    private static IEnumerable<Func<bool>> PrepareOwnerTestSave()
    {
        DisableFixtureAutosave();
        var (favorable, risky) = PrepareAscensionPawns();
        var favorableAperture = GuApertureActions.FindAperture(favorable);
        var riskyAperture = GuApertureActions.FindAperture(risky);
        var favorableGu = new[] { StoreAscensionFixtureGu(favorable, favorableAperture, "GU_MoonlightGu"), StoreAscensionFixtureGu(favorable, favorableAperture) };
        var riskyGu = new[] { StoreAscensionFixtureGu(risky, riskyAperture, "GU_MoonlightGu") };
        foreach (var gu in favorableGu.Concat(riskyGu)) _ = GuSustenance.Settle(IndividualRegistry, gu, GenTicks.TicksGame);

        var map = favorable.Map;
        var progressing = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(pawn => pawn != favorable && pawn != risky && !pawn.Downed)
            ?? throw new InvalidOperationException("The clan fixture supplies no third colonist for the progression path.");
        Prefs.DevMode = true;
        var progressingAperture = Apertures(progressing).SingleOrDefault();
        if (progressingAperture == null)
        {
            progressingAperture = (Hediff_Aperture)HediffMaker.MakeHediff(GuWorldComponent.ApertureDef, progressing);
            progressing.health.AddHediff(progressingAperture);
        }
        progressingAperture.Initialize(80);
        Check(progressingAperture.TrySetDevelopmentState(new(4, GuMinorStage.Peak)), "Prepared a Rank 4 Peak cultivator.");
        Prefs.DevMode = false;
        progressingAperture.AutonomousCultivationAllowed = true;
        progressingAperture.AutonomousBreakthroughAllowed = true;
        for (int hour = 0; hour < 24; hour++) progressing.timetable.SetAssignment(hour, GuCultivationScheduleDefOf.GU_Cultivate);

        SustainColonists();
        var good = GuAscension.Assess(new AscensionContext(favorable, map.Tile, map, favorable.Position));
        var bad = GuAscension.Assess(new AscensionContext(risky, map.Tile, map, risky.Position));
        Check(good.ProjectedGrade == GuImmortalGrade.High && good.Risk == AscensionRiskBand.Low,
            $"The favorable cultivator projects High grade, Low risk ({good.ProjectedGrade}, {good.Risk}).");
        Check(bad.Risk == AscensionRiskBand.Extreme,
            $"The roofed cultivator projects a dangerous attempt ({bad.Risk}).");

        File.WriteAllText(OwnerTestCensus, JsonSerializer.Serialize(new OwnerTestState(favorable.GetUniqueLoadID(), risky.GetUniqueLoadID(),
            progressing.GetUniqueLoadID(), favorableGu.Select(gu => gu.Id).ToArray(), riskyGu.Select(gu => gu.Id).ToArray())));
        GameDataSaveLoader.SaveGame(SaveName);
        StripOwnerTestSave(GenFilePaths.FilePathForSavedGame(SaveName));
        File.Copy(GenFilePaths.FilePathForSavedGame(SaveName), GenFilePaths.FilePathForSavedGame(OwnerTestSaveName), overwrite: true);
        yield break;
    }

    private static void StripOwnerTestSave(string path)
    {
        var document = XDocument.Load(path, LoadOptions.PreserveWhitespace);
        var meta = document.Root.Element("meta");
        var ids = meta.Element("modIds").Elements("li").ToList();
        int index = ids.FindIndex(element => element.Value == "projectgu.priority0test");
        Check(index >= 0, "The fixture save lists the test mod.");
        foreach (var listName in new[] { "modIds", "modSteamIds", "modNames" })
            meta.Element(listName)?.Elements("li").ElementAtOrDefault(index)?.Remove();
        var stripped = document.Descendants("li")
            .Where(element => OwnerTestStrippedClasses.Contains((string)element.Attribute("Class"))).ToList();
        foreach (var element in stripped) element.Remove();
        document.Save(path);
        string text = File.ReadAllText(path);
        Check(!text.Contains("priority0test") && OwnerTestStrippedClasses.All(name => !text.Contains($"Class=\"{name}\"")),
            $"The owner save contains no test mod reference ({stripped.Count} test components removed).");
    }

    private static void VerifyOwnerTestSave()
    {
        Find.TickManager.Pause();
        var saved = JsonSerializer.Deserialize<OwnerTestState>(File.ReadAllText(OwnerTestCensus));
        var map = Find.CurrentMap;
        Pawn Colonist(string id) => map.mapPawns.FreeColonistsSpawned.Single(pawn => pawn.GetUniqueLoadID() == id);
        var favorable = Colonist(saved.Favorable);
        var risky = Colonist(saved.Risky);
        var progressing = Colonist(saved.Progressing);
        Check(GuApertureActions.FindAperture(favorable) is { Rank: 5 } && GuApertureActions.FindAperture(risky) is { Rank: 5 }
            && GuApertureActions.FindAperture(progressing) is { Rank: 4, AutonomousBreakthroughAllowed: true },
            "The stripped owner save restores both Rank 5 cultivators and the Rank 4 progression cultivator.");
        foreach (var (pawn, gu) in new[] { (favorable, saved.FavorableGu), (risky, saved.RiskyGu) })
        foreach (var id in gu)
            Check(IndividualRegistry.FindRecord(id) is { ContainerKind: GuContainerKind.MortalAperture } record
                && record.Refinement?.CultivatorId != null && IndividualRegistry.Records.Count(other => other?.Id == id) == 1,
                $"Refined Gu {id} is held once by {pawn.LabelShort}.");
        var good = GuAscension.Assess(new AscensionContext(favorable, map.Tile, map, favorable.Position));
        Check(good.ProjectedGrade == GuImmortalGrade.High && good.Risk == AscensionRiskBand.Low,
            "After reload the favorable cultivator still projects High grade, Low risk.");
        Check(GenFilePaths.AllSavedGameFiles.Any(file => Path.GetFileNameWithoutExtension(file.Name) == OwnerTestSaveName),
            "The named owner save exists beside the autostart save.");
    }
}
