using HarmonyLib;
using ProjectGu;
using ProjectGu.Domain;
using ProjectGu.Presentation;
using ProjectGu.Springs;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static HediffDef ApertureDef => DefDatabase<HediffDef>.GetNamed("GU_Aperture");
    private static GuWorldComponent Cultivation => Current.Game.GetComponent<GuWorldComponent>();
    private static Action OnApertureAdded;

    private static void ExerciseAwakening()
    {
        Map map = Find.CurrentMap;
        Pawn[] colonists = map.mapPawns.FreeColonistsSpawned.Take(2).ToArray();
        Pawn candidate = colonists[0];
        Pawn noAptitude = colonists[1];
        Cultivation.GetOrCreate(candidate).LatentAptitude = 63;
        Cultivation.GetOrCreate(noAptitude).LatentAptitude = 0;
        var spring = SpawnAwakeningSpring(map, map.Center + East * 4);
        var contested = SpawnAwakeningSpring(map, map.Center - East * 4);
        var hope = HopeCohort(spring);
        var depletedHope = HopeCohort(contested);
        hope.AdvanceDaily(4, true, 1);
        depletedHope.AdvanceDaily(4, true, 1);
        int startingAdults = spring.HopeGuAvailable;
        int juveniles = spring.HopeGuJuvenile;
        Check(startingAdults == 3 && juveniles == 1 && DisplayedAdults(spring) == 3
            && spring.MatureCountFor("GU_MoonlightGu") == 0, "Legacy founding has adult Hope Gu and no Moonlight Gu, and juveniles stay hidden");
        var initial = hope.Preimage;
        var ritual = DefDatabase<JobDef>.GetNamed("GU_AwakenAtSpring");
        var approach = spring.parent.OccupiedRect().ExpandedBy(1).EdgeCells.First(cell => cell.Standable(map));
        TransferToFixture(candidate, map, approach);
        candidate.jobs.StartJob(JobMaker.MakeJob(ritual, spring.parent), JobCondition.InterruptForced);
        TickUntil(() => candidate.CurJobDef == ritual && candidate.jobs.curDriver.CurToilIndex == 1, 300,
            "The native awakening reached its wait toil");
        TickUntil(() => false, 260);
        candidate.jobs.EndCurrentJob(JobCondition.InterruptForced);
        Check(hope.Preimage == initial && DisplayedAdults(spring) == 3, "Interrupting the ritual spends no adult or spirit");
        AssertAwakening(candidate, AwakeningState.Unattempted, false);
        int recoveryDeadline = depletedHope.NextEcologyTick;
        Check(recoveryDeadline > Now, "The native spring has a future ecology deadline");

        Type originalClass = ApertureDef.hediffClass;
        try
        {
            ApertureDef.hediffClass = typeof(Hediff);
            Check(!GuAwakeningService.TryAwakenAtSpring(candidate, spring, out _)
                && hope.Preimage == initial && DisplayedAdults(spring) == 3, "Unavailable aperture creation leaves the cohort intact");
            AssertAwakening(candidate, AwakeningState.Unattempted, false);
        }
        finally
        {
            ApertureDef.hediffClass = originalClass;
        }

        new Harmony("projectgu.verification.awakening").Patch(AccessTools.Method(typeof(Hediff), nameof(Hediff.PostAdd)),
            postfix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(AfterTestHediffAdded)));
        try
        {
            OnApertureAdded = () => throw new InvalidOperationException("Injected awakening PostAdd failure");
            Check(!GuAwakeningService.TryAwakenAtSpring(candidate, spring, out _)
                && hope.Preimage == initial && DisplayedAdults(spring) == 3, "Native PostAdd failure leaves the cohort intact");
            AssertAwakening(candidate, AwakeningState.Unattempted, false);

            int externalDebits = 0;
            OnApertureAdded = () =>
            {
                while (contested.TryConsumeHopeGu()) externalDebits++;
            };
            Check(!GuAwakeningService.TryAwakenAtSpring(candidate, contested, out _)
                && externalDebits == startingAdults && contested.HopeGuAvailable == 0 && contested.HopeGuJuvenile == 1
                && DisplayedAdults(contested) == 0 && depletedHope.NextEcologyTick == recoveryDeadline,
                "Loss of the last adult during native callbacks rolls back the provisional aperture");
            AssertAwakening(candidate, AwakeningState.Unattempted, false);
            Check(!GuAwakeningService.TryAwakenAtSpring(candidate, contested, out _)
                && !GuAwakeningService.TryAwakenAtSpring(noAptitude, contested, out _),
                "An empty cohort blocks both positive- and zero-aptitude attempts");
            AssertAwakening(candidate, AwakeningState.Unattempted, false);
            AssertAwakening(noAptitude, AwakeningState.Unattempted, false);

            int reentriesBlocked = 0;
            OnApertureAdded = () =>
            {
                if (!GuAwakeningService.TryAwakenAtSpring(candidate, spring, out _)) reentriesBlocked++;
                if (!Cultivation.TryAwaken(candidate, out _)) reentriesBlocked++;
            };
            candidate.jobs.StartJob(JobMaker.MakeJob(ritual, spring.parent), JobCondition.InterruptForced);
            TickUntil(() => Cultivation.GetOrCreate(candidate).State == AwakeningState.Awakened, 900,
                "The native ritual completed successfully");
            Check(reentriesBlocked == 2 && spring.HopeGuAvailable == startingAdults - 1 && DisplayedAdults(spring) == 2
                && hope.Revision == initial.Revision + 1 && hope.JuvenileCount == juveniles,
                "Success debits one adult and one spirit, and both reentrant entry points are blocked");
            AssertAwakening(candidate, AwakeningState.Awakened, true);
        }
        finally
        {
            OnApertureAdded = null;
        }

        Check(GuAwakeningService.TryAwakenAtSpring(noAptitude, spring, out string failure)
            && spring.HopeGuAvailable == startingAdults - 2 && spring.HopeGuJuvenile == juveniles
            && DisplayedAdults(spring) == 1 && hope.Revision == initial.Revision + 2,
            $"A completed failure consumes one adult and one spirit and preserves juveniles. {failure}");
        var completed = hope.Preimage;
        AssertAwakening(noAptitude, AwakeningState.Failed, false);
        Check(!GuAwakeningService.TryAwakenAtSpring(candidate, spring, out _)
            && !GuAwakeningService.TryAwakenAtSpring(noAptitude, spring, out _)
            && hope.Preimage == completed && DisplayedAdults(spring) == 1, "Repeated attempts cause no debit");
        GameDataSaveLoader.SaveGame(SaveName);
        Report("Awakening conserved adults and Pawn state through rejection, callback failure, late depletion and reentry.");
    }

    private static void VerifyAwakeningReload()
    {
        Map map = Find.CurrentMap;
        var springDef = DefDatabase<ThingDef>.GetNamed("GU_SpiritSpring");
        var springs = map.listerThings.ThingsOfDef(springDef).Select(thing => thing.TryGetComp<CompGuSpiritSpring>()).ToArray();
        var spring = springs.Single(comp => comp.HopeGuAvailable == 1);
        var depleted = springs.Single(comp => comp.HopeGuAvailable == 0);
        Check(springs.Length == 2 && spring.HopeGuJuvenile == 1 && DisplayedAdults(spring) == 1
            && depleted.HopeGuJuvenile == 1 && DisplayedAdults(depleted) == 0,
            "Both debited cohorts survived a fresh-process reload");
        var pawns = map.mapPawns.FreeColonistsSpawned;
        Pawn awakened = pawns.Single(pawn => Cultivation.GetOrCreate(pawn).State == AwakeningState.Awakened);
        Pawn failed = pawns.Single(pawn => Cultivation.GetOrCreate(pawn).State == AwakeningState.Failed);
        AssertAwakening(awakened, AwakeningState.Awakened, true);
        AssertAwakening(failed, AwakeningState.Failed, false);
        Check(!GuAwakeningService.TryAwakenAtSpring(awakened, spring, out _)
            && !GuAwakeningService.TryAwakenAtSpring(failed, spring, out _)
            && spring.HopeGuAvailable == 1, "Reload preserves once-only awakening");

        var hope = HopeCohort(depleted);
        int originalTick = Now;
        int due = hope.NextEcologyTick;
        Check(due > originalTick + 1, "Reload retained the future ecology deadline");
        try
        {
            Find.TickManager.DebugSetTicksGame(due - 1);
            depleted.CompTickRare();
            Check(hope.NextEcologyTick == due && DisplayedAdults(depleted) == 0 && depleted.HopeGuJuvenile == 1,
                "A juvenile-only cohort remains invisible before its saved deadline");
            Find.TickManager.DebugSetTicksGame(due);
            depleted.CompTickRare();
            Check(depleted.HopeGuAvailable == 1 && DisplayedAdults(depleted) == 1 && hope.NextEcologyTick == due + 60000,
                "The scheduled ecology step matured a juvenile and restored one visible spirit");
            for (int adult = 1; adult < 16; adult++)
                Check(hope.TryRecruitMature(30, 0), "The fixture can exercise stock above the presentation cap");
            Check(depleted.HopeGuAvailable == 16 && DisplayedAdults(depleted) == 14,
                "The habitat presentation cap does not change adult availability");
        }
        finally { Find.TickManager.DebugSetTicksGame(originalTick); }
    }

    private static GuPopulationRecord HopeCohort(CompGuSpiritSpring spring) =>
        ((IGuCohortHabitat)spring).CohortFor("GU_HopeGu");

    private static int DisplayedAdults(CompGuSpiritSpring spring) => GuSpringAmbience.SpiritCount(spring, spring.AmbientProfiles.Single());

    private static CompGuSpiritSpring SpawnAwakeningSpring(Map map, IntVec3 cell)
    {
        var thing = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("GU_SpiritSpring"));
        var spring = thing.TryGetComp<CompGuSpiritSpring>();
        spring.AuthorizeLegacyFounding();
        GenSpawn.Spawn(thing, cell, map);
        return spring;
    }

    private static void AfterTestHediffAdded(Hediff __instance)
    {
        if (__instance is Hediff_Aperture) OnApertureAdded?.Invoke();
    }

    private static void AssertAwakening(Pawn pawn, AwakeningState state, bool hasAperture)
    {
        Check(Cultivation.GetOrCreate(pawn).State == state, $"Pawn has awakening state {state}");
        var apertures = pawn.health.hediffSet.hediffs.Where(hediff => hediff.def == ApertureDef).ToArray();
        Check(hasAperture ? apertures is [Hediff_Aperture { Aptitude: 63, Rank: 1, Essence: 31.5f }] : apertures.Length == 0,
            "Pawn has the expected aperture count and initialized stats");
    }
}
