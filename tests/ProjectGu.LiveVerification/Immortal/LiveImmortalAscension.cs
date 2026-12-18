using System.Text.Json;
using ProjectGu;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using ProjectGu.Interface;
using ProjectGu.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static string AscensionCensusPath => Path.Combine(GenFilePaths.SaveDataFolderPath, "ascension-session.json");
    private string loadedAscensionCensus;

    private sealed record AscensionCensus(string Pawn, string Attempt, string Map, string Tile, string Cell,
        string Aperture, string ApertureLoadId, AscensionPhase Phase, int Shattering, int Balancing, bool Destroyed,
        int Human, int Heaven, int Earth, float HumanAbsorbed, float HeavenAbsorbed, float EarthAbsorbed,
        float Imbalance, float Damage, float MentalBreak, float Physique, float Health, int Seed, AscensionOutcome Outcome,
        HeldAscensionGu Gu);

    private sealed record HeldAscensionGu(string Id, int Revision, GuPlacementKind Placement, GuContainerKind Container,
        string ContainerId, string Anchor, GuUnresolvedCause Unresolved, int HistoryCount);

    private static HeldAscensionGu HeldGu(GuRecord record) =>
        new(record.Id, record.CustodyRevision, record.Placement, record.ContainerKind, record.ContainerId, record.AnchorHint,
            record.Unresolved, record.History.Count);

    private static AscensionCensus AscensionState(GuAscensionSession session, GuRecord record) =>
        new(session.Pawn.GetUniqueLoadID(), session.AttemptId, session.Map.GetUniqueLoadID(), session.Tile.ToString(),
            session.Cell.ToString(), session.ApertureId, session.ApertureLoadId, session.Phase, session.ShatteringTicks,
            session.BalancingTicks, session.ApertureDestroyed, session.HumanAvailable, session.HeavenAvailable,
            session.EarthAvailable, session.HumanAbsorbed, session.HeavenAbsorbed, session.EarthAbsorbed, session.Imbalance,
            session.Damage, session.MentalBreak, session.Physique, session.LastHealth, session.Seed, session.Outcome, HeldGu(record));

    private static void SaveAscension(GuAscensionSession session, GuRecord record)
    {
        File.WriteAllText(AscensionCensusPath, JsonSerializer.Serialize(AscensionState(session, record)));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private void CaptureLoadedAscension()
    {
        if (ImmortalFoundationStage is not ("ascension-shattering-reload" or "ascension-balancing-reload" or "ascension-pending-reload"))
            return;
        // Pause-on-load can execute one native tick before the first GameComponentUpdate.
        var saved = ReadAscensionCensus();
        var pawn = Find.CurrentMap.mapPawns.FreeColonistsSpawned.SingleOrDefault(candidate => candidate.GetUniqueLoadID() == saved.Pawn);
        var session = GuImmortalEnvironments.Instance.AscensionFor(pawn);
        var record = IndividualRegistry.FindRecord(saved.Gu.Id);
        if (session != null && record != null)
            loadedAscensionCensus = JsonSerializer.Serialize(AscensionState(session, record));
    }

    private static AscensionCensus ReadAscensionCensus() =>
        JsonSerializer.Deserialize<AscensionCensus>(File.ReadAllText(AscensionCensusPath));

    private (GuAscensionSession Session, GuRecord Record) ReloadAscension(AscensionPhase phase)
    {
        Find.TickManager.Pause();
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        string expected = File.ReadAllText(AscensionCensusPath);
        Check(string.Equals(expected, loadedAscensionCensus, StringComparison.Ordinal),
            $"Fresh-process {phase} census. Expected {expected}, loaded {loadedAscensionCensus}.");
        var census = JsonSerializer.Deserialize<AscensionCensus>(expected);
        var pawn = Find.CurrentMap.mapPawns.FreeColonistsSpawned.Single(candidate => candidate.GetUniqueLoadID() == census.Pawn);
        var session = GuImmortalEnvironments.Instance.AscensionFor(pawn);
        var record = IndividualRegistry.FindRecord(census.Gu.Id);
        Check(session != null && record != null && session.Phase == phase,
            $"The loaded {phase} session and held Gu are available for native progression.");
        return (session, record);
    }

    private static GuRecord StoreAscensionFixtureGu(Pawn pawn, Hediff_Aperture aperture, string speciesName = "GU_DevTestSpringGu")
    {
        EnsureInventoryFixtureSpace(pawn);
        var registry = IndividualRegistry;
        var species = DefDatabase<GuSpeciesDef>.GetNamed(speciesName);
        var cell = OpenInventoryCell(pawn);
        Prefs.DevMode = true;
        Check(registry.TrySpawnDevelopmentGu(species, pawn.Map, cell,
            configuredSpecies: speciesName != "GU_DevTestSpringGu", out var wild), "Spawned a Gu for the custody assertion.");
        var record = registry.Resolve(wild);
        Thing_GuDormantProjection dormant;
        string reason;
        bool captured = speciesName == "GU_DevTestSpringGu"
            ? registry.TryMakeDormant(wild, record.CustodyRevision, cell, out dormant, out reason)
            : registry.TryCaptureWild(wild, record.CustodyRevision, pawn, cell, out dormant, out reason);
        Check(captured, reason);
        Check(registry.TryTakeDormant(dormant, dormant.GuRevision, pawn, out reason), reason);
        BindFixtureRefinement(record, pawn);
        Check(registry.TryStoreDormant(dormant, dormant.GuRevision, pawn, aperture, out reason), reason);
        Prefs.DevMode = false;
        return record;
    }

    private static IEnumerable<Func<bool>> PrepareAscensionLifecycle(bool rendered = true)
    {
        DisableFixtureAutosave();
        var (pawn, _) = PrepareAscensionPawns();
        var owner = GuImmortalEnvironments.Instance;
        var aperture = GuApertureActions.FindAperture(pawn);
        var record = StoreAscensionFixtureGu(pawn, aperture);
        var held = HeldGu(record);

        SustainColonists();
        var context = new AscensionContext(pawn, pawn.Tile, pawn.Map, pawn.Position);
        if (rendered)
        {
            CameraJumper.TryJumpAndSelect(pawn, CameraJumper.MovementMode.Cut);
            var dialog = Dialog_GuAscensionReadiness.Open(pawn);
            dialog.ShowContributors = true;
            foreach (var frame in CaptureSpringScreen("ascension-contributors", requireOutput: true)) yield return frame;
            dialog.Close(doCloseSound: false);
        }

        Check(owner.TryCommitAscension(context, false, out var reason), reason);
        TickUntil(() => owner.AscensionFor(pawn)?.ShatteringTicks >= 150, 300, "Phase 1 channels.");
        owner.CancelShattering(pawn, playerCanceled: true);
        Check(owner.AscensionFor(pawn) == null && GuApertureActions.FindAperture(pawn) == aperture
            && HeldGu(record) == held, "Cancel removes the attempt and preserves the aperture and held Gu.");
        Messages.Clear();
        Check(owner.TryCommitAscension(context, false, out reason), reason);
        var session = owner.AscensionFor(pawn);
        TickUntil(() => session.ShatteringTicks >= 850, 950, "Reached mid-Phase 1.");
        Check(!session.ApertureDestroyed && pawn.jobs.curDriver?.CurToilString == "GuChannelAscension",
            "Phase 1 still has its mortal aperture and is on the channel toil.");
        TickUntil(() => pawn.IsHashIntervalTick(JobDriver_GuAscension.EffectInterval),
            JobDriver_GuAscension.EffectInterval, "The Phase 1 visual pulse is at the pawn.");
        if (rendered)
            foreach (var frame in CaptureSpringScreen("ascension-shattering", requireOutput: true)) yield return frame;
        SaveAscension(session, record);
        TickUntil(() => session.BalancingTicks >= 950, 2300, "Reached mid-Phase 2.");
        Check(session.ApertureDestroyed && pawn.jobs.curDriver?.CurToilString == "GuChannelAscension",
            "Phase 2 stays on the channel toil after aperture destruction.");
        TickUntil(() => pawn.IsHashIntervalTick(JobDriver_GuAscension.EffectInterval),
            JobDriver_GuAscension.EffectInterval, "The Phase 2 visual pulse is at the pawn.");
        if (rendered)
            foreach (var frame in CaptureSpringScreen("ascension-balancing", requireOutput: true)) yield return frame;
    }

    private void ContinueAscensionShattering()
    {
        var (session, record) = ReloadAscension(AscensionPhase.Shattering);
        var pawn = session.Pawn;
        var held = HeldGu(record);
        var aperture = GuApertureActions.FindAperture(pawn);
        Check(aperture != null && !session.ApertureDestroyed, "Mid-Phase 1 reload retains the aperture.");
        TickUntil(() => session.BalancingTicks >= 350, 2300, "Phase 1 resumes and enters Phase 2.");
        var owner = GuImmortalEnvironments.Instance;
        owner.FinishApertureDestruction(session);
        owner.FinishApertureDestruction(session);
        Check(session.ApertureDestroyed && GuApertureActions.FindAperture(pawn) == null
            && !aperture.RemoveForCommittedAscension() && HeldGu(record) == held,
            "Committed removal is idempotent and leaves the held Gu record unchanged.");
        pawn.drafter.Drafted = true;
        if (pawn.CurJobDef == JobDriver_GuAscension.Def)
            pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        var torso = pawn.RaceProps.body.AllParts.First(part => part.def == BodyPartDefOf.Torso);
        float before = pawn.health.summaryHealth.SummaryHealthPercent;
        var priorInjuries = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToHashSet();
        pawn.TakeDamage(new DamageInfo(DamageDefOf.Blunt, 8f, armorPenetration: 100f, hitPart: torso));
        float after = pawn.health.summaryHealth.SummaryHealthPercent;
        Check(after < before, $"Forced blunt damage lowered summary health from {before:R} to {after:R}.");
        TickUntil(() => session.Damage > 0f, 31, "Phase 2 samples the injury while the pawn is drafted.");
        Check(session.Damage <= GuAscension.Balance.damageCap && pawn.CurJobDef != JobDriver_GuAscension.Def,
            $"Accumulated {session.Damage:R} damage instability while the native job was interrupted.");
        foreach (var injury in pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(injury => !priorInjuries.Contains(injury)).ToArray())
            pawn.health.RemoveHediff(injury);
        pawn.drafter.Drafted = false;
        SustainColonists();
        Check(Hediff_Aperture.InterruptionReason(pawn) == null, "The cultivator can channel again after recovery.");
        TickUntil(() => pawn.CurJobDef == JobDriver_GuAscension.Def, 120, "The Phase 2 presentation job returns automatically.");
        TickUntil(() => session.BalancingTicks >= 1050, 800, "Phase 2 progresses through interruption and damage.");
        Check(HeldGu(record) == held, $"Phase 2 preserves the held Gu after damage. Expected {held}, actual {HeldGu(record)}.");
        SaveAscension(session, record);
    }

    private void ContinueAscensionBalancing()
    {
        var (session, record) = ReloadAscension(AscensionPhase.Balancing);
        var held = HeldGu(record);
        var pawn = session.Pawn;
        Check(session.ApertureDestroyed && GuApertureActions.FindAperture(pawn) == null && session.Damage > 0f,
            "Mid-Phase 2 reload retains damage and the destroyed-aperture flag.");
        pawn.drafter.Drafted = true;
        TickUntil(() => session.Phase == AscensionPhase.Pending, 3100, "Phase 2 resolves while the pawn cannot channel.");
        Check(session.BalancingTicks == GuAscensionSession.BalancingDuration && session.Outcome != AscensionOutcome.Unresolved
            && HeldGu(record) == held && GuImmortalEnvironments.Instance.FindOwnedBy(pawn) == null,
            "Pending resolution stores one outcome and preserves the held Gu.");
        SaveAscension(session, record);
    }

    private void VerifyPendingAscension()
    {
        var (session, _) = ReloadAscension(AscensionPhase.Pending);
        var outcome = session.Outcome;
        Find.TickManager.DoSingleTick();
        Check(session.Outcome == outcome && session.Phase == AscensionPhase.Pending,
            "A pending outcome remains immutable after fresh-process reload.");
        var owner = GuImmortalEnvironments.Instance;
        TickUntil(() => owner.AscensionFor(session.Pawn) == null, 121,
            "The saved pending attempt resolves through the normal tick path.");
        Check(session.Outcome == outcome && owner.TryResolveAscension(session),
            "The tick path commits the saved outcome and records a receipt.");
    }
}
