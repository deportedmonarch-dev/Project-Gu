using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using ProjectGu.Interface;
using ProjectGu.Jobs;
using ProjectGu.Sustenance;
using RimWorld;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static string AscensionSuccessCensus => Path.Combine(GenFilePaths.SaveDataFolderPath, "ascension-success.json");
    private sealed record AscensionGuState(string Id, string Allegiance, GuCondition Condition, int Nourishment, int Meals);
    private sealed record AscensionSuccessState(string Land, string Pawn, GuImmortalGrade Grade, int Size, double BaseFlow,
        double EffectiveFlow, EconomySnapshot Essence, SpringSnapshot Spring, AscensionGuState Gu, int Revision);

    private static AscensionGuState AscensionGu(GuRecord record)
    {
        var nourishment = record.GetState<GuNourishment>();
        return new(record.Id, record.Refinement?.CultivatorId, record.Condition, nourishment?.NourishmentTicks ?? -1,
            nourishment?.MealsEaten ?? -1);
    }

    private static AscensionSuccessState SuccessState(GuImmortalEnvironmentRecord land, GuRecord gu) =>
        new(land.Id.Value, land.Owner.GetUniqueLoadID(), land.Grade, land.MapSize, land.BaseTimeFlow, land.EffectiveTimeFlow,
            SnapshotEconomy(land), SnapshotSpring(land), AscensionGu(gu), gu.CustodyRevision);

    private static IEnumerable<Func<bool>> PrepareSuccessfulAscension(GuImmortalGrade grade, bool rendered = false,
        Action<Pawn> beforeCommit = null, Action afterSuccess = null)
    {
        DisableFixtureAutosave();
        var (pawn, _) = PrepareAscensionPawns();
        var directory = GuImmortalEnvironments.Instance;
        var aperture = GuApertureActions.FindAperture(pawn);
        var gu = StoreAscensionFixtureGu(pawn, aperture, "GU_MoonlightGu");
        _ = GuSustenance.Settle(IndividualRegistry, gu, GenTicks.TicksGame);
        SustainColonists();
        beforeCommit?.Invoke(pawn);
        var context = new AscensionContext(pawn, pawn.Tile, pawn.Map, pawn.Position);
        Check(directory.TryCommitAscension(context, false, out var reason), reason);
        var session = directory.AscensionFor(pawn);
        int pool = grade switch { GuImmortalGrade.Low => 25, GuImmortalGrade.Medium => 55, _ => 85 };
        session.HumanAvailable = session.HeavenAvailable = session.EarthAvailable = pool;
        session.Physique = 0f;

        if (rendered)
        {
            Messages.Clear();
            CameraJumper.TryJumpAndSelect(pawn, CameraJumper.MovementMode.Cut);
            TickUntil(() => session.ShatteringTicks >= 850 && pawn.IsHashIntervalTick(JobDriver_GuAscension.EffectInterval),
                1000, "Phase 1 reaches its visible pulse.");
            foreach (var step in CaptureSpringScreen("ascension-shattering", requireOutput: true)) yield return step;
            TickUntil(() => session.BalancingTicks >= 1260 && pawn.IsHashIntervalTick(JobDriver_GuAscension.EffectInterval),
                2600, "Phase 2 reaches its visible pulse.");
            foreach (var step in CaptureSpringScreen("ascension-balancing", requireOutput: true)) yield return step;
        }

        TickUntil(() => session.Phase == AscensionPhase.Pending, 5100, "The seeded attempt reaches a pending outcome.");
        Check(session.Outcome == AscensionOutcome.Success && session.Quality == pool && session.ApertureDestroyed,
            "The native channeling sequence yields the seeded successful grade.");
        var before = AscensionGu(gu);
        int lastNourishmentTick = gu.GetState<GuNourishment>()?.SettledTick ?? -1;
        int revision = gu.CustodyRevision;
        if (grade == GuImmortalGrade.Low)
        {
            Check(directory.TryPrepareAscensionLand(session, out var prepared) && !prepared.AscensionCustodyCommitted,
                "Prepare an interruption after forming and funding the land, before custody.");
            Check(directory.TryPrepareAscensionLand(session, out var retry) && retry == prepared
                && prepared.EssenceProduction.TotalUnits == ImmortalEssenceUnit && directory.Records.Count == 1,
                "Repeated preparation reuses the one funded land.");
            File.WriteAllText(AscensionSuccessCensus, JsonSerializer.Serialize(SuccessState(prepared, gu)));
            GameDataSaveLoader.SaveGame(SaveName);
            yield break;
        }

        TickUntil(() => directory.AscensionFor(pawn) == null, 121, "The normal tick path completes successful ascension.");
        var land = directory.Record(new(session.AttemptId));
        Check(directory.TryResolveSuccessfulAscension(session) && directory.TryResolveSuccessfulAscension(session),
            "The completed attempt can be replayed twice.");
        int nourished = AscensionGu(gu).Nourishment;
        Check(lastNourishmentTick >= 0 && nourished <= before.Nourishment
            && nourished >= Math.Max(0, before.Nourishment - (GenTicks.TicksGame - lastNourishmentTick)),
            "Normal ticks may settle hunger, but promotion never grants or resets nourishment.");
        CheckCompletedAscension(land, gu, grade, before with { Nourishment = nourished }, revision + 1);
        if (rendered)
        {
            var letter = Find.LetterStack.LettersListForReading.Single(entry => entry.Label.ToString() == "Ascension succeeded");
            var previousWindows = Find.WindowStack.Windows.ToArray();
            letter.OpenLetter();
            foreach (var step in CaptureSpringScreen("ascension-success-letter", requireOutput: true)) yield return step;
            foreach (var window in Find.WindowStack.Windows.Except(previousWindows).ToArray()) window.Close(doCloseSound: false);
            GuImmortalRemoteView.Open(land, land.LiveMap);
            Find.CameraDriver.SetRootPosAndSize(land.LiveMap.Center.ToVector3Shifted(), 25f);
            foreach (var step in CaptureSpringScreen("ascension-success-land", requireOutput: true)) yield return step;
        }
        afterSuccess?.Invoke();
        SaveCompletedAscension(land, gu);
    }

    private static void ResumePreparedAscension()
    {
        Find.TickManager.Pause();
        DisableFixtureAutosave();
        var saved = ReadSuccessfulAscension();
        var directory = GuImmortalEnvironments.Instance;
        var land = directory.Record(new(saved.Land));
        var gu = IndividualRegistry.FindRecord(saved.Gu.Id);
        var session = directory.AscensionFor(land?.Owner);
        Check(session != null && land != null && gu != null && !land.AscensionCustodyCommitted
            && SuccessState(land, gu) == saved && gu.ContainerKind == GuContainerKind.MortalAperture,
            "Fresh process restores exactly the provisional land, grant and untouched held Gu.");
        Check(directory.TryResolveSuccessfulAscension(session) && directory.TryResolveSuccessfulAscension(session),
            "The interrupted transaction commits once and replay succeeds.");
        CheckCompletedAscension(land, gu, GuImmortalGrade.Low, saved.Gu, saved.Revision + 1);
        SaveCompletedAscension(land, gu);
    }

    private static void CheckCompletedAscension(GuImmortalEnvironmentRecord land, GuRecord gu, GuImmortalGrade grade,
        AscensionGuState source, int revision)
    {
        var directory = GuImmortalEnvironments.Instance;
        int index = (int)grade;
        double flow = new[] { 1.5, 2d, 3d }[index];
        int size = 50 + 10 * index;
        Check(land != null && directory.Records.Count == 1 && land.Grade == grade && land.MapSize == size
            && land.LiveMap is { } map && map.Size.x == size && map.Size.z == size
            && land.BaseTimeFlow == flow && land.EffectiveTimeFlow == flow && land.Clock.TimeRatio == flow
            && land.Spring.Reserve == 20 + 20 * index && land.AscensionCustodyCommitted,
            $"Exactly one {grade} land has the approved map, spring reserve and time flow.");
        var pawn = land.Owner;
        Check(GuImmortalEnvironments.IsImmortal(pawn) && GuApertureActions.FindAperture(pawn) == null
            && directory.FindOwnedBy(pawn) == land && directory.AscensionFor(pawn) == null,
            "The original pawn is immortal, owns the land and has no open attempt or mortal aperture.");
        Check(land.EssenceProduction.TotalUnits == (index + 1) * ImmortalEssenceUnit, "Starting essence was deposited once.");
        Check(gu != null && source.Allegiance != null && source.Nourishment >= 0 && AscensionGu(gu) == source
            && gu.CustodyRevision == revision && gu.ContainerKind == GuContainerKind.ImmortalAperture
            && gu.ContainerId == land.Id.Value && gu.AnchorHint == pawn.GetUniqueLoadID()
            && IndividualRegistry.Resolve(gu.Id) == gu && IndividualRegistry.ProjectionOf(gu) == null
            && IndividualRegistry.SustenanceModeOf(gu) == GuSustenanceMode.Advancing,
            "Exactly one held Gu keeps its identity, allegiance and nourishment and remains in active feeding care.");
        var context = new AscensionContext(pawn, pawn.Tile, pawn.Map, pawn.Position);
        Check(!directory.TryCommitAscension(context, true, out var reason) && reason.Contains("already become immortal"),
            "The new immortal cannot begin an ordinary second ascension.");
        Check(DefDatabase<MainButtonDef>.GetNamed("GU_ImmortalLands").Worker.Visible,
            "The new land is reachable through the Immortal lands button.");
    }

    private static void SaveCompletedAscension(GuImmortalEnvironmentRecord land, GuRecord gu)
    {
        File.WriteAllText(AscensionSuccessCensus, JsonSerializer.Serialize(SuccessState(land, gu)));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static AscensionSuccessState ReadSuccessfulAscension() =>
        JsonSerializer.Deserialize<AscensionSuccessState>(File.ReadAllText(AscensionSuccessCensus));

    private static void VerifySuccessfulAscensionReload()
    {
        var saved = ReadSuccessfulAscension();
        var land = GuImmortalEnvironments.Instance.Record(new(saved.Land));
        var gu = IndividualRegistry.FindRecord(saved.Gu.Id);
        CheckCompletedAscension(land, gu, saved.Grade, saved.Gu, saved.Revision);
        Check(SuccessState(land, gu) == saved, "A fresh process preserves the exact successful ascension census.");
    }

    private static void VerifyPreAscensionLandReload()
    {
        var source = XDocument.Load(GenFilePaths.FilePathForSavedGame(SaveName));
        var rows = source.Descendants("guImmortalRecords").Elements("li").ToArray();
        var directory = GuImmortalEnvironments.Instance;
        Check(rows.Length > 0 && rows.Length == directory.Records.Count, "The pre-I-1b save retains its lands.");
        foreach (var row in rows)
        {
            Check(row.Element("guImmortalMapSize") == null, "The archived save predates I-1b map sizes.");
            var land = directory.Record(new((string)row.Element("guImmortalId")));
            var grade = Enum.Parse<GuImmortalGrade>((string)row.Element("guImmortalGrade") ?? "Low");
            var flow = double.Parse((string)row.Element("guImmortalTimeRatio") ?? "1", CultureInfo.InvariantCulture);
            var condition = double.Parse((string)row.Element("guImmortalCondition") ?? "1", CultureInfo.InvariantCulture);
            Check(land != null && land.Owner.GetUniqueLoadID() == (string)row.Element("guImmortalOwner")
                && land.Grade == grade && land.Condition == condition && land.BaseTimeFlow == flow && land.EffectiveTimeFlow == flow
                && land.MapSize == 75 && (land.LiveMap == null || land.LiveMap.Size.x == 75 && land.LiveMap.Size.z == 75),
                "Saved owner, grade, condition, ratio and legacy map size survive the update.");
        }
    }
}
