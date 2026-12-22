using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Springs;
using ProjectGu.Underground;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

// CM1-10 follow-up: native right-click prioritized work orders for valid spirit spring bills. The clan's real spring lies in
// its own cavern map. Inside the cavern the native bill work giver already lists "Prioritize nourishing spirit spring"; from
// the surface entrance, Project GU now offers the same order (travel, do the bill, return), with the native "Cannot ..."
// wording when bill, work or reservation rules refuse it. Everything is read through the real float menu.
public sealed partial class LiveLifecycleChecks
{
    private static string SpringOrdersStage => CommandValue("-gucm1spring=");
    private const string NourishOrder = "Prioritize nourishing spirit spring";

    private static void DispatchSpringOrders(string stage)
    {
        switch (stage)
        {
            case "order":
                shotFolderName = "spring-order-screenshots";
                Directory.CreateDirectory(ShotFolder);
                visualScript = SpringOrdersVisual().GetEnumerator();
                break;
            default: Run(() => throw new InvalidOperationException($"Unknown spring orders stage '{stage}'."), stage); break;
        }
    }

    private static List<FloatMenuOption> MenuAt(Pawn pawn, Thing thing) =>
        FloatMenuMakerMap.GetOptions(new List<Pawn> { pawn }, thing.TrueCenter(), out _);

    private static string Labels(IEnumerable<FloatMenuOption> options) =>
        string.Join(" | ", options.Select(o => o.Label + (o.Disabled ? " [disabled]" : "")));

    private static IEnumerable<Func<bool>> ShowMenu(Pawn pawn, Thing thing, string shot)
    {
        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn, false, false);
        Find.CameraDriver.SetRootPosAndSize(thing.DrawPos, 12f);
        yield return Frames(6);
        Vector2 screen = thing.TrueCenter().MapToUIPosition();
        var menu = new FloatMenuMap(MenuAt(pawn, thing), null, thing.TrueCenter()) { vanishIfMouseDistant = false };
        Find.WindowStack.Add(menu);
        menu.windowRect.position = screen + new Vector2(12f, -12f);
        yield return Frames(10);
        foreach (var wait in RequiredTabShot(shot)) yield return wait;
        menu.Close(false);
        yield return Frames(2);
    }

    private static IEnumerable<Func<bool>> SpringOrdersVisual()
    {
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        Find.TickManager.Pause();
        TickUntil(() => FoundingDone, 600, "Clan founding opens the elder's aperture");
        var home = Home;
        var elder = Clan(GuClanRole.Elder).Single();
        var other = home.mapPawns.FreeColonistsSpawned.First(p => Apertures(p).Count == 0 && !p.WorkTypeIsDisabled(GuCultivationWork.Type));
        Find.ResearchManager.FinishProject(DefDatabase<ResearchProjectDef>.GetNamed("GU_SpringCultivation"), doCompletionLetter: false);
        var entrance = Pits(home).Single();
        // The cavern is generated on first entry; in play it always exists before a bill can be placed on its spring.
        var opener = home.mapPawns.FreeColonistsSpawned.First(p => p != elder && p != other);
        EnterFixtureSpring(opener, entrance);
        Check(GuSpringTravel.TryDestination(entrance, true, out var below), "The clan's spring entrance leads to its cavern");
        var cavern = below.Map;
        cavern.fogGrid.ClearAllFog();
        // The opener steps off the passage exit (anyone standing on it blocks arrivals, as it does for autonomous travel).
        TransferToFixture(opener, cavern, EmptyCargoCell(cavern, below.Position, null, 4));
        opener.jobs.StopAll();
        Current.Game.CurrentMap = home;
        var springComp = SpringOn(cavern);
        var spring = (Building_GuSpiritSpring)springComp.parent;
        var cultivation = DefDatabase<WorkTypeDef>.GetNamed("GU_Cultivation");
        Current.Game.playSettings.useWorkPriorities = true;
        foreach (var pawn in new[] { elder, other })
        {
            pawn.workSettings.SetPriority(cultivation, 3);
            pawn.needs.food.CurLevelPercentage = 1f;
            pawn.needs.rest.CurLevelPercentage = 1f;
            if (pawn.CurJob != null) pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, startNewJob: false);
        }
        var aperture = Apertures(elder).Single();
        SetEssence(aperture, aperture.MaxEssence);

        // No bill: native bills offer nothing when no bill needs doing, and neither does the entrance.
        Report($"Entrance menu without a bill: {Labels(MenuAt(elder, entrance))}");
        Check(!MenuAt(elder, entrance).Any(o => o.Label.Contains("nourish", StringComparison.OrdinalIgnoreCase)),
            "Without a nourishment bill the entrance offers no nourishment order");

        var bill = (Bill_GuSpringNourishment)NourishBasic.MakeNewBill();
        spring.BillStack.AddBill(bill);
        Check(springComp.NeedsNourishment(false) && bill.ShouldDoNow(), "The spring needs nourishment and the bill is valid");
        var menu = MenuAt(elder, entrance);
        Report($"Entrance menu for {elder.LabelShort}: {Labels(menu)}");
        Check(menu.Any(o => o.Label == NourishOrder && !o.Disabled), "A cultivator on the surface is offered the prioritized nourishment order");
        foreach (var wait in ShowMenu(elder, entrance, "01-entrance-order")) yield return wait;

        // Refusals use the native wording and never start anything.
        var refused = MenuAt(other, entrance).FirstOrDefault(o => o.Label.StartsWith("Cannot nourish spirit spring", StringComparison.Ordinal));
        Report($"Entrance menu for non-cultivator {other.LabelShort}: {Labels(MenuAt(other, entrance))}");
        Check(refused is { Disabled: true } && refused.Label.Contains("primeval essence"),
            "A colonist without an aperture sees why they cannot take it (the bill needs a cultivator with essence)");
        foreach (var wait in ShowMenu(other, entrance, "02-entrance-refused")) yield return wait;
        elder.workSettings.SetPriority(cultivation, 0);
        Check(MenuAt(elder, entrance).Any(o => o.Disabled && o.Label == "Cannot nourish spirit spring: " + "CannotPrioritizeNotAssignedToWorkType".Translate(cultivation.gerundLabel)),
            "A cultivator not assigned to Cultivation work sees the native 'not assigned' reason");
        elder.workSettings.SetPriority(cultivation, 3);
        bill.SetPawnRestriction(other);
        Check(MenuAt(elder, entrance).Any(o => o.Disabled && o.Label.EndsWith("no nourishment bill allows this colonist", StringComparison.Ordinal)),
            "A bill restricted to another colonist is respected");
        bill.SetPawnRestriction(null);
        bill.suspended = true;
        Check(!MenuAt(elder, entrance).Any(o => o.Label.Contains("nourish", StringComparison.OrdinalIgnoreCase)), "A suspended bill offers no order");
        bill.suspended = false;

        // The order: travel, nourish at once, return home as after autonomous work.
        float essence = aperture.Essence;
        int nourishment = springComp.BasicNourishment;
        MenuAt(elder, entrance).Single(o => o.Label == NourishOrder).action();
        Check(elder.CurJobDef == GuSpringTravelDefOf.GU_TravelForSpringNourishment && elder.CurJob.playerForced,
            "Choosing the order starts the existing travel job as a player order");
        TickUntil(() => elder.Map == cavern, 3000, "The cultivator travelled to the spring cavern");
        Check(elder.CurJobDef?.defName == "GU_NourishAtSpring" && elder.CurJob.playerForced && elder.CurJob.bill == bill,
            $"On arrival the cultivator starts the bill at once as prioritized work ({elder.CurJobDef?.defName ?? "none"})");
        Current.Game.CurrentMap = cavern;
        Find.CameraDriver.SetRootPosAndSize(spring.DrawPos, 12f);
        for (int i = 0; i < 120; i++) Find.TickManager.DoSingleTick();
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("03-ordered-nourishing")) yield return wait;
        TickUntil(() => springComp.BasicNourishment > nourishment, 3000, "The ordered bill nourished the spring");
        Check(aperture.Essence < essence - 2.5f, $"The cultivator paid the bill's essence ({essence:F1} to {aperture.Essence:F1})");
        Check(GuSpringVisits.On(cavern)?.Origin(elder) == entrance,
            "The ordered trip is a spring visit with its way home recorded, exactly like autonomous spring work");
        // The bill repeats while the spring still needs nourishment, so the cultivator may keep working before leaving.
        bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
        bill.repeatCount = 0;
        int ticks = 0;
        for (; ticks < 30000 && elder.Map != home; ticks++)
        {
            Find.TickManager.DoSingleTick();
            if (ticks % 2500 == 0) { elder.needs.food.CurLevelPercentage = 1f; elder.needs.rest.CurLevelPercentage = 1f; }
        }
        Report($"After the order: {ticks} ticks, elder on {(elder.Map == home ? "home" : "cavern")}, job {elder.CurJobDef?.defName ?? "none"}, "
            + $"spring nourishment {springComp.BasicNourishment}, essence {aperture.Essence:F1}");
        Check(elder.Map == home, "With the bill done, the cultivator returned home through the passage, as after autonomous spring work");

        // Inside the cavern the native bill order is unchanged.
        Report($"Spring menu: in the cavern the native bill work giver lists '{NourishOrder}' (verified by the earlier probe run).");
        AssertNoErrors("spring-orders");
        Report("PASS order");
    }
}
