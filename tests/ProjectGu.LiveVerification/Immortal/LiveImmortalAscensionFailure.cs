using System.Text.Json;
using ProjectGu;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using ProjectGu.Interface;
using ProjectGu.Jobs;
using RimWorld;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static string FailedAscensionCensus => Path.Combine(GenFilePaths.SaveDataFolderPath, "ascension-failure.json");
    private sealed record ReleasedGu(AscensionGuState State, int Revision, GuPlacementKind Placement,
        string Container, string Projection, string Location);
    private sealed record FailedAscensionState(string Attempt, string Pawn, AscensionOutcome Outcome,
        int PlantsHarvested, int PlantsSkill, float Bruises, ReleasedGu[] Gu);

    private static IEnumerable<Func<bool>> PrepareFailedAscension(string scenario, bool rendered = false)
    {
        DisableFixtureAutosave();
        var (pawn, _) = PrepareAscensionPawns();
        var owner = GuImmortalEnvironments.Instance;
        var aperture = GuApertureActions.FindAperture(pawn);
        var held = StoreAscensionFixtureGu(pawn, aperture, "GU_MoonlightGu");
        var carried = StoreAscensionFixtureGu(pawn, aperture, "GU_MoonlightGu");
        Check(IndividualRegistry.TryWithdrawDormant(carried.Id, carried.CustodyRevision, pawn, aperture, out _, out var reason), reason);
        var gu = new[] { held, carried };
        SustainColonists();
        CameraJumper.TryJumpAndSelect(pawn, CameraJumper.MovementMode.Cut);
        if (rendered)
        {
            Find.CameraDriver.SetRootPosAndSize(pawn.DrawPos, 15f);
            var readiness = Dialog_GuAscensionReadiness.Open(pawn);
            readiness.ShowContributors = true;
            foreach (var frame in CaptureSpringScreen("ascension-contributors", requireOutput: true)) yield return frame;
            readiness.Close(doCloseSound: false);
        }

        Check(owner.TryCommitAscension(new(pawn, pawn.Tile, pawn.Map, pawn.Position), true, out reason), reason);
        var session = owner.AscensionFor(pawn);
        session.Seed = scenario == "death" ? 12 : 3;
        session.HumanAvailable = 100;
        session.HeavenAvailable = 3;
        session.EarthAvailable = 50;
        session.Physique = scenario is "catastrophe" or "death" ? 15f : 0f;
        Messages.Clear();
        TickUntil(() => session.ShatteringTicks >= 800 && pawn.IsHashIntervalTick(JobDriver_GuAscension.EffectInterval),
            1000, "Phase 1 reaches its shattering pulse.");
        if (rendered)
            foreach (var frame in CaptureSpringScreen("ascension-shattering", requireOutput: true)) yield return frame;
        TickUntil(() => session.ApertureDestroyed, 1300, "The aperture shatters at the point of no return.");
        if (rendered)
            foreach (var frame in CaptureSpringScreen("ascension-point-of-no-return", requireOutput: true)) yield return frame;

        if (scenario == "damage")
        {
            var torso = pawn.RaceProps.body.corePart;
            pawn.TakeDamage(new DamageInfo(DamageDefOf.Blunt, 8f, armorPenetration: 100f, hitPart: torso));
            TickUntil(() => session.Damage > 0f, 31, "Native health loss is sampled during Phase 2.");
        }
        if (scenario == "mental")
        {
            var sadWander = DefDatabase<MentalBreakDef>.GetNamed("Wander_Sad");
            Check(pawn.mindState.mentalBreaker.TryDoMentalBreak("Ascension disruption fixture", sadWander)
                && session.MentalBreak == GuAscension.Balance.mentalBreakPoints,
                "A native mental break adds the configured instability during Phase 2.");
        }
        if (rendered)
        {
            TickUntil(() => session.BalancingTicks >= 950 && pawn.IsHashIntervalTick(JobDriver_GuAscension.EffectInterval),
                1100, "Phase 2 reaches its balancing pulse with instability.");
            foreach (var frame in CaptureSpringScreen("ascension-balancing", requireOutput: true)) yield return frame;
        }

        TickUntil(() => session.Phase == AscensionPhase.Pending, 3100, "The attempt saves its seeded outcome.");
        var expected = scenario switch
        {
            "death" => AscensionOutcome.Death,
            "catastrophe" or "mental" => AscensionOutcome.Catastrophe,
            "damage" when session.Instability(GuAscension.Balance) >= GuAscension.Balance.extremeAt => AscensionOutcome.Catastrophe,
            _ => AscensionOutcome.Failure
        };
        Check(session.Outcome == expected, $"Saved outcome {session.Outcome}, expected {expected} at {session.Instability(GuAscension.Balance):R}.");
        var before = gu.Select(SnapshotReleasedGu).ToArray();
        int count = IndividualRegistry.Records.Count;
        int plants = (int)pawn.records.GetValue(RecordDefOf.PlantsHarvested);
        int skill = pawn.skills.GetSkill(SkillDefOf.Plants).Level;
        float bruises = AscensionBruises(pawn);
        if (expected == AscensionOutcome.Death)
        {
            var deepWater = TerrainDef.Named("WaterDeep");
            foreach (var cell in GenRadial.RadialCellsAround(session.Cell, 6f, true).Where(cell => cell.InBounds(session.Map)))
                session.Map.terrainGrid.SetTerrain(cell, deepWater);
        }

        Check(owner.TryResolveAscension(session) && owner.TryResolveAscension(session), "Resolution commits and replays idempotently.");
        var after = gu.Select(SnapshotReleasedGu).ToArray();
        Check(IndividualRegistry.Records.Count == count && after.Length == 2 && after.Select(row => row.State.Id).Distinct().Count() == 2,
            "Both canonical Gu identities survive without additional records.");
        for (int i = 0; i < before.Length; i++)
        {
            Check(before[i].State.Allegiance != null && before[i].State.Nourishment >= 0
                && after[i].State == before[i].State with { Allegiance = null, Condition = GuCondition.Active }
                && after[i].Revision == before[i].Revision + 1,
                "The release changes custody once and clears the bond while preserving exact nourishment.");
        }
        Check(AscensionBruises(pawn) >= bruises + (expected == AscensionOutcome.Failure ? 6f : 18f),
            "The saved band applies the corresponding vanilla bruise.");
        var proof = new FailedAscensionState(session.AttemptId, pawn.GetUniqueLoadID(), expected, plants, skill, AscensionBruises(pawn), after);
        CheckFailedAscension(pawn, proof);

        if (rendered)
        {
            var letter = Find.LetterStack.LettersListForReading.Single(entry => entry.Label.ToString() == "Ascension failed");
            var windows = Find.WindowStack.Windows.ToArray();
            letter.OpenLetter();
            foreach (var frame in CaptureSpringScreen("ascension-failure-letter", requireOutput: true)) yield return frame;
            foreach (var window in Find.WindowStack.Windows.Except(windows).ToArray()) window.Close(doCloseSound: false);
            var released = IndividualRegistry.ProjectionOf(held);
            CameraJumper.TryJumpAndSelect(released, CameraJumper.MovementMode.Cut);
            Find.CameraDriver.SetRootPosAndSize(released.DrawPos, 15f);
            foreach (var frame in CaptureSpringScreen("ascension-released-gu", requireOutput: true)) yield return frame;
            yield break;
        }
        File.WriteAllText(FailedAscensionCensus, JsonSerializer.Serialize(proof));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static ReleasedGu SnapshotReleasedGu(GuRecord record)
    {
        var projection = IndividualRegistry.ProjectionOf(record);
        return new(AscensionGu(record), record.CustodyRevision, record.Placement, record.ContainerId,
            projection?.GetUniqueLoadID(), projection is { Spawned: true }
                ? $"{projection.Map.GetUniqueLoadID()}:{projection.Position}" : record.LastKnown?.Describe());
    }

    private static float AscensionBruises(Pawn pawn) =>
        pawn.health.hediffSet.hediffs.Where(hediff => hediff.def.defName == "Bruise").Sum(hediff => hediff.Severity);

    private static void CheckFailedAscension(Pawn pawn, FailedAscensionState proof)
    {
        var owner = GuImmortalEnvironments.Instance;
        Check(pawn != null && pawn.Dead == (proof.Outcome == AscensionOutcome.Death)
            && owner.AscensionFor(pawn) == null && owner.FindOwnedBy(pawn) == null && owner.Records.Count == 0
            && GuApertureActions.FindAperture(pawn) == null && !GuImmortalEnvironments.IsImmortal(pawn),
            "Failure leaves no aperture, immortal marker, land, or immortal essence ledger.");
        Check((int)pawn.records.GetValue(RecordDefOf.PlantsHarvested) == proof.PlantsHarvested
            && pawn.skills.GetSkill(SkillDefOf.Plants).Level == proof.PlantsSkill && AscensionBruises(pawn) == proof.Bruises,
            "The original pawn keeps unrelated development and the recorded injury.");
        foreach (var item in proof.Gu)
        {
            var record = IndividualRegistry.FindRecord(item.State.Id);
            Check(record != null && SnapshotReleasedGu(record) == item
                && IndividualRegistry.Records.Count(other => other.Id == item.State.Id) == 1
                && IndividualRegistry.Resolve(item.State.Id) == record, "The exact masterless Gu and placement are present.");
            var projection = IndividualRegistry.ProjectionOf(record);
            int projections = ActuallyProjectedGu().Count(thing => thing.GuTag()?.GuId == record.Id);
            Check(proof.Outcome == AscensionOutcome.Death
                ? projection == null && projections == 0 && record.ContainerKind == GuContainerKind.WorldSite
                    && record.LastKnown.IsAt(Find.CurrentMap)
                : projection is Pawn_GuWildProjection { Spawned: true } && projections == 1
                    && IndividualRegistry.Resolve(projection) == record,
                "The site has one authorized wild Gu or one recoverable storage claim.");
        }
    }

    private static void VerifyFailedAscensionReload()
    {
        Find.TickManager.Pause();
        DisableFixtureAutosave();
        var proof = JsonSerializer.Deserialize<FailedAscensionState>(File.ReadAllText(FailedAscensionCensus));
        var map = Find.CurrentMap;
        var pawn = map.mapPawns.AllPawns.Concat(map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse)
            .OfType<Corpse>().Select(corpse => corpse.InnerPawn)).SingleOrDefault(item => item.GetUniqueLoadID() == proof.Pawn);
        CheckFailedAscension(pawn, proof);
        Check(GuImmortalEnvironments.Instance.TryResolveAscension(new GuAscensionSession { AttemptId = proof.Attempt }),
            "A fresh process recognizes the completed attempt receipt.");
        CheckFailedAscension(pawn, proof);
    }
}
