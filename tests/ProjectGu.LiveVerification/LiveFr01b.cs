using System.Text.Json;
using HarmonyLib;
using ProjectGu;
using ProjectGu.Contracts;
using ProjectGu.Domain;
using ProjectGu.Springs;
using ProjectGu.Sustenance;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static bool Fr01bFixture => GenCommandLine.CommandLineArgPassed("gufr01b");
    private static bool Fr01bCoreProbe => GenCommandLine.CommandLineArgPassed("gufr01bcore");
    private static string Fr01bStatePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "fr01b.json");
    private sealed record Fr01bState(string HeldId, string HabitatId, string GuId, int Revision, int Nourishment,
        int Starving, int GuCount, string Cohorts);

    private static string CohortStock(CompGuSpiritSpring spring) => string.Join(";", spring.Resource.Cohorts.Select(cohort =>
        $"{cohort.SpeciesDefName}:{cohort.MatureCount}:{cohort.JuvenileCount}:{cohort.Revision}"));

    private sealed class Fr01bPickupPolicy : IGuAccessPolicy
    {
        public bool Allows(GuAccessOperation operation, Pawn actor, string guId) => operation != GuAccessOperation.Pickup;
    }

    private static void ExerciseFr01b()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        var registry = IndividualRegistry;
        Map home = Find.CurrentMap;
        var actor = home.mapPawns.FreeColonistsSpawned.First();
        MeasureTransientCultivators(home, actor.Position);
        var spring = SpringOn(OpenIndependentSite(actor, home).Levels.Single().LiveMap);
        Map map = spring.parent.Map;
        map.fogGrid.ClearAllFog();
        Current.Game.CurrentMap = map;
        var cells = GenRadial.RadialCellsAround(spring.parent.Position, 6f, false)
            .Where(cell => GuIndividualRegistry.CanPlaceDormant(map, cell, null)).ToArray();
        var actorCell = cells.First(cell => cell.GetThingList(map).Count == 0 && cells.Any(cell.AdjacentToCardinal));
        TransferToFixture(actor, map, actorCell);
        var wildCell = cells.First(actorCell.AdjacentToCardinal);
        var moon = Species("GU_MoonlightGu");
        Check(registry.TrySpawnDevelopmentGu(moon, map, wildCell, configuredSpecies: true, out var wild), "Spawned one Moonlight Gu for the rate fixture");
        Check(registry.TryCaptureWild(wild, wild.GuRevision, actor, wildCell, out var dormant, out string failure), $"Captured the rate fixture Gu. {failure}");
        var fed = registry.Resolve(dormant);
        EnsureInventoryFixtureSpace(actor);
        actor.Position = wildCell;
        Check(registry.CanOrderDormantPickup(dormant, actor), "Pickup is physically available before installing the policy");
        var priorPolicy = registry.AccessPolicy;
        try
        {
            registry.AccessPolicy = new Fr01bPickupPolicy();
            Check(!registry.CanOrderDormantPickup(dormant, actor)
                && !registry.TryPickUpDormant(dormant, dormant.GuRevision, actor, out failure)
                && failure.Contains("access policy") && registry.Resolve(dormant) == fed, $"Denied pickup is revalidated before a move. {failure}");
        }
        finally { registry.AccessPolicy = priorPolicy; }
        actor.Position = actorCell;

        var holder = (Fr01bRateHolder)GenSpawn.Spawn(DefDatabase<ThingDef>.GetNamed("GU_FixtureRateHolder"), actorCell, map);
        var state = GuSustenance.Settle(registry, fed, Now);
        int initial = state.NourishmentTicks;
        state.settledTick = Now - 3;
        dormant.DeSpawn();
        Check(holder.GetDirectlyHeldThings().TryAdd(dormant, false) && state.NourishmentTicks == initial - 3,
            "Entering the holder settles three elapsed ticks at the old default rate");
        state.settledTick = Now - 3;
        Check(holder.GetDirectlyHeldThings().Remove(dormant) && state.NourishmentTicks == initial - 4
            && state.fractionalHungerTick == 0.5d, "Leaving the holder settles three elapsed ticks at half rate");
        GenSpawn.Spawn(dormant, wildCell, map);
        state.settledTick = Now - 2;
        dormant.DeSpawn();
        Check(holder.GetDirectlyHeldThings().TryAdd(dormant, false) && state.NourishmentTicks == initial - 6
            && state.fractionalHungerTick == 0.5d, "Re-entry settles at the default rate and preserves the remainder");

        var founder = SpawnDormant(Species("GU_DevTestSpringGu"), map, wildCell);
        var individual = registry.Resolve(founder);
        int revision = individual.CustodyRevision;
        int count = registry.Records.Count;
        string cohorts = CohortStock(spring);
        var harmony = new Harmony("projectgu.verification.fr01b");
        harmony.Patch(AccessTools.DeclaredMethod(typeof(GuTransactionProbe), nameof(GuTransactionProbe.Reach)),
            prefix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(InterruptFr01bHabitat)));
        try
        {
            Check(!registry.TryDepositHabitat(spring, founder, revision, out _, out _)
                && founder.Spawned && registry.Resolve(founder) == individual && individual.CustodyRevision == revision,
                "Interrupted deposit restores the same native Thing and old revision");
        }
        finally { harmony.UnpatchAll(harmony.Id); }
        Check(!registry.TryDepositHabitat(spring, founder, revision - 1, out _, out _), "Stale deposit refuses");
        Check(registry.TryDepositHabitat(spring, founder, revision, out var deposit, out failure)
            && deposit.RevisionAfter == revision + 1 && deposit.GuId == individual.Id && founder.Destroyed
            && registry.HabitatMembers(spring.HabitatId).Single() == individual && registry.ProjectionOf(individual) == null,
            $"Deposit retains the individual as record-only custody. {failure}");

        Check(!registry.TryWithdrawHabitat(spring, individual.Id, deposit.RevisionAfter, IntVec3.Invalid, out _, out _, out _),
            "Withdrawal without a clear nearby cell refuses");
        harmony.Patch(AccessTools.DeclaredMethod(typeof(GuTransactionProbe), nameof(GuTransactionProbe.Reach)),
            prefix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(InterruptFr01bHabitat)));
        try
        {
            Check(!registry.TryWithdrawHabitat(spring, individual.Id, deposit.RevisionAfter, wildCell, out _, out _, out _)
                && registry.Resolve(individual.Id) == individual && individual.CustodyRevision == deposit.RevisionAfter
                && !wildCell.GetThingList(map).OfType<Thing_GuDormantProjection>().Any(),
                "Interrupted withdrawal cleans up the provisional Thing and retains habitat custody");
        }
        finally { harmony.UnpatchAll(harmony.Id); }
        Check(registry.Records.Count == count && CohortStock(spring) == cohorts, "Transfers and rollbacks conserve records and cohorts");
        File.WriteAllText(Fr01bStatePath, JsonSerializer.Serialize(new Fr01bState(fed.Id, spring.HabitatId, individual.Id,
            individual.CustodyRevision, state.NourishmentTicks, state.StarvingTicks, count, cohorts)));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void InterruptFr01bHabitat(GuTransactionPoint __0)
    {
        if (__0 != GuTransactionPoint.HabitatStaged) return;
        Check(IndividualRegistry.CustodyTransitionInProgress, "Habitat staging is guarded");
        throw new InvalidOperationException("FR-01b fixture interrupted habitat staging.");
    }

    private static void VerifyFr01bReload()
    {
        var proof = JsonSerializer.Deserialize<Fr01bState>(File.ReadAllText(Fr01bStatePath));
        var registry = IndividualRegistry;
        var spring = Find.Maps.SelectMany(map => map.listerThings.ThingsOfDef(SpringAnchorDef))
            .Select(thing => thing.TryGetComp<CompGuSpiritSpring>()).Single(comp => comp.HabitatId == proof.HabitatId);
        Map map = spring.parent.Map;
        var fed = registry.Resolve(proof.HeldId);
        var state = fed.GetState<GuNourishment>();
        var held = (Thing_GuDormantProjection)registry.ProjectionOf(fed);
        Check(held.ParentHolder is Fr01bRateHolder && state.fractionalHungerTick == 0.5d
            && state.NourishmentTicks == proof.Nourishment && state.StarvingTicks == proof.Starving,
            "Fractional hunger and the native rate holder survive fresh-process reload");
        state.settledTick = Now - 1;
        Check(held.holdingOwner.Remove(held) && state.NourishmentTicks == proof.Nourishment - 1 && state.fractionalHungerTick == 0d,
            "One more half-rate tick combines with the persisted fractional tick");

        var individual = registry.Resolve(proof.GuId);
        Check(individual is { ContainerKind: GuContainerKind.Habitat } && individual.CustodyRevision == proof.Revision
            && registry.HabitatMembers(proof.HabitatId).Single() == individual && registry.ProjectionOf(individual) == null
            && individual.History.Last().Kind == GuLifecycleEventKind.HabitatDeposit && CohortStock(spring) == proof.Cohorts,
            "Reload resolves one contained individual, preserves its history and leaves the cohorts unchanged");
        var cell = GenRadial.RadialCellsAround(spring.parent.Position, 6f, false)
            .First(candidate => GuIndividualRegistry.CanPlaceDormant(map, candidate, null));
        Check(!registry.TryWithdrawHabitat(spring, individual.Id, proof.Revision - 1, cell, out _, out _, out _), "Stale withdrawal refuses after reload");
        Check(registry.TryWithdrawHabitat(spring, individual.Id, proof.Revision, cell, out var withdrawn, out var receipt, out string failure)
            && registry.Resolve(withdrawn) == individual && receipt.RevisionAfter == proof.Revision + 1
            && !registry.HabitatMembers(proof.HabitatId).Any() && CohortStock(spring) == proof.Cohorts && registry.Records.Count == proof.GuCount,
            $"Withdrawal authorizes one new projection of the same Gu and leaves the cohorts unchanged. {failure}");
        Check(registry.TryDepositHabitat(spring, withdrawn, receipt.RevisionAfter, out _, out failure), $"Returned the Gu before map removal. {failure}");
        var home = Find.Maps.Single(candidate => candidate.IsPlayerHome);
        var actor = map.mapPawns.FreeColonistsSpawned.Single();
        TransferToFixture(actor, home, home.Center);
        Current.Game.CurrentMap = home;
        GuUndergroundLifecycleGuards.CleanupRejectedLevel((GuUndergroundLevelParent)map.Parent);
        Check(map.Disposed, "Native cleanup removed the managed spring map");
        registry.ApplyPendingEvents();
        registry.Sweep(int.MaxValue);
        Check(individual is { IsActionable: true, ContainerKind: GuContainerKind.WorldSite }
            && individual.History.Last().Cause == "HabitatLost" && individual.TerminalOutcome == GuTerminalOutcome.None,
            "Map removal preserves the habitat individual at a world site without an aperture escape or a death");
    }

    private static void MeasureTransientCultivators(Map map, IntVec3 cell)
    {
        const int sampleSize = 12;
        var world = Current.Game.GetComponent<GuWorldComponent>();
        Pawn SpawnTransient()
        {
            var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist);
            GenSpawn.Spawn(pawn, cell, map);
            Check(!pawn.IsColonist && GuCultivatorPlan.IsCandidate(pawn), "Transient humanlike is eligible under the original candidate rule");
            return pawn;
        }
        var sample = Enumerable.Range(0, sampleSize).Select(_ => SpawnTransient()).ToArray();
        TickUntil(() => Now % 600 == 0, 600);
        world.GameComponentTick();
        int discovered = sample.Count(pawn => world.FindCultivator(pawn) != null);
        var baseline = sample.Select(pawn => world.GetOrCreate(pawn).CultivatorId).ToArray();
        foreach (var pawn in sample)
        {
            pawn.DeSpawn();
            Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
        }
        world.ApplyNativeCultivatorObservations();
        int retained = baseline.Count(id => world.FindCultivator(id)?.NativeAssociation == GuNativeAssociation.Detached);
        string measurement = $"Transient pawn growth: periodic scan published {discovered}/{sampleSize}; replaying the old unfiltered creation path left {retained}/{sampleSize} detached records after discard";
        Check(discovered == 0 && retained == sampleSize, measurement);
        Report(measurement);
    }

    private static void ExerciseFr01bCore()
    {
        var map = Find.CurrentMap;
        Check(!ModLister.BiotechInstalled && !ModsConfig.RoyaltyActive && !ModsConfig.IdeologyActive && !ModsConfig.BiotechActive
            && !ModsConfig.AnomalyActive && !ModsConfig.OdysseyActive, "Core-only experiment has no Biotech installation and no active DLCs");
        var pawn = map.mapPawns.FreeColonistsSpawned.First(p => !StatDefOf.ResearchSpeed.Worker.IsDisabledFor(p));
        var research = DefDatabase<ResearchProjectDef>.GetNamed("GU_FixtureAnalysisResearch");
        var bookDef = DefDatabase<ThingDef>.GetNamed("GU_FixtureAnalysisBook");
        var book = (Book)GenSpawn.Spawn(bookDef, pawn.Position, map);
        var analysis = book.GetComp<CompAnalyzableUnlockResearch>();
        Check(!MechanitorUtility.IsMechanitor(pawn) && analysis.CanInteract(pawn).Accepted,
            "A non-mechanitor can analyze the book in Core");
        Check(research.RequiredAnalyzedThingCount == 0 && research.CanStartNow,
            "Core drops requiredAnalyzed at Def load and the research can start before analysis");
        analysis.OrderForceTarget(pawn);
        TickUntil(() => Find.AnalysisManager.IsAnalysisComplete(analysis.AnalysisID), 2000, "Native analysis job completed in Core");
        Check(research.CanStartNow && !book.Destroyed && book.Spawned && !analysis.CanInteract(pawn).Accepted,
            "Research is available, the book survives and repeat analysis is blocked");
        var outcome = book.GetComp<CompBook>().GetDoer<Fr01bBookOutcome>();
        book.PawnReadNow(pawn);
        TickUntil(() => outcome.ReadTicks > 0, 3000, "Native reading job called the custom CompBook outcome");
        pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        Check(book.Spawned, "The native reading job returned the physical book to the map");
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyFr01bCoreReload()
    {
        var research = DefDatabase<ResearchProjectDef>.GetNamed("GU_FixtureAnalysisResearch");
        var book = Find.CurrentMap.listerThings.ThingsOfDef(DefDatabase<ThingDef>.GetNamed("GU_FixtureAnalysisBook")).Single() as Book;
        Check(!ModLister.BiotechInstalled && research.CanStartNow && research.RequiredAnalyzedThingCount == 0
            && book?.GetComp<CompBook>().GetDoer<Fr01bBookOutcome>().ReadTicks > 0
            && Find.AnalysisManager.IsAnalysisComplete(book.GetComp<CompAnalyzableUnlockResearch>().AnalysisID),
            "Core-only reload keeps the book, custom outcome state and completed analysis; the research gate is still absent");
    }
}

public sealed class Fr01bRateHolder : ThingWithComps, IThingHolder
{
    private ThingOwner<Thing> contents;
    public Fr01bRateHolder() => contents = new(this);
    public ThingOwner GetDirectlyHeldThings() => contents;
    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, contents);
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref contents, "contents", this);
    }
}

public sealed class Fr01bRateProperties : CompProperties
{
    public Fr01bRateProperties() => compClass = typeof(Fr01bHalfRate);
}

public sealed class Fr01bHalfRate : ThingComp, IGuSustenanceRate
{
    public double SustenanceRateMultiplier => 0.5d;
}

public sealed class Fr01bBookOutcomeProperties : BookOutcomeProperties
{
    public override Type DoerClass => typeof(Fr01bBookOutcome);
}

public sealed class Fr01bBookOutcome : BookOutcomeDoer
{
    private int readTicks;
    public int ReadTicks => readTicks;
    public override bool DoesProvidesOutcome(Pawn reader) => true;
    public override void OnReadingTick(Pawn reader, float factor) => readTicks++;
    public override void PostExposeData() => Scribe_Values.Look(ref readTicks, "fr01bReadTicks");
}
