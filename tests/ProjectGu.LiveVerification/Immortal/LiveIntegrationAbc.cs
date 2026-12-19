using System.Text.Json;
using ProjectGu;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using ProjectGu.Interface;
using ProjectGu.Jobs;
using ProjectGu.Sustenance;
using RimWorld;
using Verse;
using Verse.AI;

// I1B-14 integration check for the combined A+B+C build: Track A autonomous cultivation running into an I-1b ascension,
// ImmortalAperture custody conservation, essence over one outside day, Track C commands on the new land, a fresh-process
// reload and owner death into a sealed land. Vital Gu relationships are not implemented (IM7 "where implemented").
public sealed partial class LiveLifecycleChecks
{
    private static string IntegrationAbcCensus => Path.Combine(GenFilePaths.SaveDataFolderPath, "integration-abc.json");

    private sealed record IntegrationGu(string Id, string Allegiance, GuCondition Condition, GuPlacementKind Placement,
        GuContainerKind Container, string ContainerId, string Anchor, bool Projected);
    private sealed record IntegrationAbcState(string Land, string Pawn, GuImmortalGrade Grade, double Flow, int Records,
        IntegrationGu[] Gu, long EssenceUnits, bool Placed, string Route);

    private static IntegrationGu IntegrationGuState(GuRecord record) =>
        new(record.Id, record.Refinement?.CultivatorId, record.Condition, record.Placement, record.ContainerKind, record.ContainerId,
            record.AnchorHint, IndividualRegistry.ProjectionOf(record) != null);

    private static IntegrationAbcState IntegrationState(GuImmortalEnvironmentRecord land, IEnumerable<GuRecord> gu) =>
        new(land.Id.Value, land.OwnerId, land.Grade, land.EffectiveTimeFlow, IndividualRegistry.Records.Count,
            gu.Select(IntegrationGuState).ToArray(), land.EssenceProduction.TotalUnits, land.PlacedSite != null,
            GuImmortalLandPanel.FirstOpenRoute(land)?.Id);

    private static void RequireSingleRecords(IEnumerable<string> ids, string moment)
    {
        foreach (var id in ids)
            Check(IndividualRegistry.Records.Count(record => record?.Id == id) == 1 && IndividualRegistry.Resolve(id) is { } resolved
                && Find.Maps.SelectMany(map => map.listerThings.AllThings).OfType<Thing_GuDormantProjection>()
                    .Count(thing => thing.GuId == id) == 0
                && IndividualRegistry.ProjectionOf(resolved) == null,
                $"{moment}: Gu {id} exists exactly once with no duplicate record, dormant item or projection.");
    }

    private static void AdvanceIntegrationTicks(int ticks)
    {
        for (int i = 0; i < ticks; i++) Find.TickManager.DoSingleTick();
    }

    private static void RequireNoMortalCultivationJob(Pawn pawn, string moment)
    {
        var job = pawn.CurJobDef;
        Check(job == null || (job != JobDriver_GuNourishAperture.NourishJob && job != JobGiver_GuBreakthrough.AssaultJob
            && job.driverClass != typeof(JobDriver_GuAbsorbPrimevalStone)),
            $"{moment}: autonomous cultivation gives the immortal no mortal cultivation job (current {job?.defName ?? "none"}).");
    }

    private static IEnumerable<Func<bool>> IntegrationAbcAscension()
    {
        DisableFixtureAutosave();
        var (pawn, _) = PrepareAscensionPawns();
        var directory = GuImmortalEnvironments.Instance;
        var aperture = GuApertureActions.FindAperture(pawn);
        var held = new[] { StoreAscensionFixtureGu(pawn, aperture, "GU_MoonlightGu"), StoreAscensionFixtureGu(pawn, aperture) };
        foreach (var gu in held) _ = GuSustenance.Settle(IndividualRegistry, gu, GenTicks.TicksGame);
        SustainColonists();

        // Track A: the pawn is on the Cultivate timetable with autonomous cultivation and breakthroughs allowed.
        aperture.AutonomousCultivationAllowed = true;
        aperture.AutonomousBreakthroughAllowed = true;
        for (int hour = 0; hour < 24; hour++) pawn.timetable.SetAssignment(hour, GuCultivationScheduleDefOf.GU_Cultivate);
        Check(GuCultivationSchedule.IsCultivate(pawn.timetable.CurrentAssignment) && JobGiver_GuCultivate.CanCultivateNow(pawn, aperture),
            "Track A autonomous cultivation is active for the ascending pawn.");

        var before = held.Select(IntegrationGuState).ToArray();
        var priorIds = IndividualRegistry.Records.Where(record => record != null).Select(record => record.Id).ToArray();
        var context = new AscensionContext(pawn, pawn.Tile, pawn.Map, pawn.Position);
        Check(directory.TryCommitAscension(context, false, out var reason), reason);
        var session = directory.AscensionFor(pawn);
        session.HumanAvailable = session.HeavenAvailable = session.EarthAvailable = 55;
        session.Physique = 0f;
        int shattering = 0, balancing = 0;
        TickUntil(() =>
        {
            Check(pawn.CurJobDef == JobDriver_GuAscension.Def, $"Autonomous cultivation never replaces the ascension job (tick {GenTicks.TicksGame}, job {pawn.CurJobDef?.defName}).");
            shattering = Math.Max(shattering, session.ShatteringTicks);
            balancing = Math.Max(balancing, session.BalancingTicks);
            return session.Phase == AscensionPhase.Pending;
        }, 5100, "The ascension reaches its outcome while Track A's Cultivate schedule is active.");
        Check(shattering > 0 && balancing > 0 && session.Outcome == AscensionOutcome.Success, "Both phases ran and the medium attempt succeeded.");
        TickUntil(() => directory.AscensionFor(pawn) == null, 121, "The normal tick path completes the ascension.");
        var land = directory.Record(new(session.AttemptId));

        Check(land != null && land.Grade == GuImmortalGrade.Medium && land.EffectiveTimeFlow == 2d && land.MapSize == 60
            && land.AscensionCustodyCommitted && GuImmortalEnvironments.IsImmortal(pawn) && GuApertureActions.FindAperture(pawn) == null,
            "Exactly one medium land with 2x time flow exists and the pawn is immortal with no mortal aperture.");
        var added = IndividualRegistry.Records.Where(record => record != null && !priorIds.Contains(record.Id))
            .Select(record => $"{record.Id}:{record.Species?.defName}:{record.Placement}:{record.ContainerKind}").ToArray();
        Log.Message($"[IntegrationAbc] records before {priorIds.Length}, after {IndividualRegistry.Records.Count}, new: {string.Join(", ", added)}");
        foreach (var id in priorIds)
            Check(IndividualRegistry.Records.Count(record => record?.Id == id) == 1, $"Record {id} that existed before ascension still exists exactly once.");
        RequireSingleRecords(held.Select(gu => gu.Id), "After ascension");
        for (int i = 0; i < held.Length; i++)
        {
            var after = IntegrationGuState(held[i]);
            Check(after.Container == GuContainerKind.ImmortalAperture && after.ContainerId == land.Id.Value
                && after.Anchor == pawn.GetUniqueLoadID() && after.Allegiance == before[i].Allegiance && after.Allegiance != null
                && after.Condition == before[i].Condition && IndividualRegistry.SustenanceModeOf(held[i]) == GuSustenanceMode.Advancing,
                $"Gu {after.Id} moved into the immortal aperture with the same identity, allegiance, condition and feeding care.");
        }

        // Essence: base 2 per internal day x 2x time flow x ecological 1.0 x qi balance 1.0 = 4 per outside day.
        Check(GuImmortalEnvironments.SettleEconomy(land, GenTicks.TicksGame, out reason), reason);
        var essence = land.EssenceProduction;
        double start = (double)essence.LifetimeAccrued / ImmortalEssenceUnit + essence.ReadState().FractionalCycles;
        Check(GuImmortalEnvironments.SettleEconomy(land, GenTicks.TicksGame + GenDate.TicksPerDay, out reason), reason);
        double accrued = (double)essence.LifetimeAccrued / ImmortalEssenceUnit + essence.ReadState().FractionalCycles - start;
        Check(Math.Abs(accrued - 4d) < 1e-6, $"One outside day produced {accrued} immortal essence (expected 4 = 2/internal day x 2x flow).");
        Check(GuImmortalEnvironmentRecord.EssenceRate(2d, 0.5d, 0.8d) * GenDate.TicksPerDay is var scaled && Math.Abs(scaled - 0.8d) < 1e-9,
            "The production formula multiplies the ecological and qi-balance efficiencies.");

        // Track A keeps running on the immortal without assigning mortal cultivation.
        for (int i = 0; i < 2500; i += 250)
        {
            AdvanceIntegrationTicks(250);
            RequireNoMortalCultivationJob(pawn, "After ascension");
        }

        // Track C commands on a land created by B: place, open an entrance, enter and exit.
        var route = OpenDeathEntrance(directory, land, place: true);
        Check(land.PlacedSite is { Spawned: true } && route.IsOpen(land), "Track C placement and entrance work on the ascended land.");
        Check(GuImmortalLandCommands.CrossingRefusal(route.Outside, pawn) == null, "The owner may enter the placed land.");
        GuImmortalLandCommands.OrderCrossing(route.Outside, pawn);
        TickUntil(() => pawn.Map == land.LiveMap, 2500, "The owner walks in through the entrance.");
        Check(GuImmortalLandCommands.CrossingRefusal(route.Inside, pawn) == null, "The owner may exit.");
        GuImmortalLandCommands.OrderCrossing(route.Inside, pawn);
        TickUntil(() => pawn.Map == route.Outside.Map, 2500, "The owner walks out through the entrance.");
        RequireSingleRecords(held.Select(gu => gu.Id), "After entering and exiting");

        File.WriteAllText(IntegrationAbcCensus, JsonSerializer.Serialize(IntegrationState(land, held)));
        GameDataSaveLoader.SaveGame(SaveName);
        yield break;
    }

    private static void IntegrationAbcReload()
    {
        Find.TickManager.Pause();
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        var saved = JsonSerializer.Deserialize<IntegrationAbcState>(File.ReadAllText(IntegrationAbcCensus));
        var directory = GuImmortalEnvironments.Instance;
        var land = directory.Record(new(saved.Land));
        var held = saved.Gu.Select(gu => IndividualRegistry.FindRecord(gu.Id)).ToArray();
        Check(land != null && held.All(gu => gu != null), "The fresh process restores the land and both held Gu.");
        var loaded = IntegrationState(land, held);
        Check(loaded with { Gu = null } == saved with { Gu = null } && loaded.Gu.SequenceEqual(saved.Gu),
            $"Fresh-process census matches. Saved {JsonSerializer.Serialize(saved)}, loaded {JsonSerializer.Serialize(loaded)}.");
        RequireSingleRecords(saved.Gu.Select(gu => gu.Id), "After reload");

        var owner = land.Owner;
        Check(owner != null && GuImmortalEnvironments.IsImmortal(owner), "The reloaded owner is still immortal.");
        for (int i = 0; i < 2500; i += 250)
        {
            AdvanceIntegrationTicks(250);
            RequireNoMortalCultivationJob(owner, "After reload");
        }

        var recordIds = IndividualRegistry.Records.Where(record => record != null).Select(record => record.Id).ToArray();
        KillDeathOwner(directory, land, owner);
        Check(land.IsSealed && recordIds.All(id => IndividualRegistry.Records.Count(record => record?.Id == id) == 1), "Owner death seals the land and keeps every record exactly once.");
        foreach (var id in saved.Gu.Select(gu => gu.Id))
            Check(IndividualRegistry.Records.Count(record => record?.Id == id) == 1
                && Find.Maps.SelectMany(map => map.listerThings.AllThings).OfType<Thing_GuDormantProjection>().Count(thing => thing.GuId == id) <= 1,
                $"After owner death, Gu {id} still exists exactly once.");
        GameDataSaveLoader.SaveGame(SaveName);
    }
}
