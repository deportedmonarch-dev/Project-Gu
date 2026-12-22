using System.Text.Json;
using System.Xml.Linq;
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

// CM-1 Slice 4 (CM1-9): automatic Gu feeding as a mortal and immortal policy setting. Starts from a copy of a real Slice 3 save
// (30 cultivators, schema 1, two old feeding switches): migration, one cultivator's failed food search never blocking another's,
// inheritance and overrides through the normal sweep with exact food, alerts by cause, an interrupted manual feeding, rendered
// evidence, and a fresh-process reload with a feeding in progress. A second unit covers ascension.
public sealed partial class LiveLifecycleChecks
{
    private static string CultivationFeedingStage => CommandValue("-gucm1feeding=");
    private static string CultivationFeedingStatePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "cultivation-feeding.json");
    private const string FeedingOwnerSave = "GU-OwnerTest-Cultivation-Feeding";

    private sealed record CultivationFeedingState(int Tick, string[] Assignments, string[] Policies, NourishmentValues[] Gu, int Stones,
        int TreasuryReserve, string Feeder, string FeedingGu, int FeedingMeals, int Petals);

    private static void DispatchCultivationFeeding(string stage)
    {
        switch (stage)
        {
            case "feeding":
                shotFolderName = "cultivation-feeding-screenshots";
                Directory.CreateDirectory(ShotFolder);
                visualScript = CultivationFeedingRun().GetEnumerator();
                break;
            case "feedingreload": Run(VerifyCultivationFeedingReload, stage); break;
            case "feedingowner": Run(VerifyCultivationFeedingOwnerSave, stage); break;
            default: Run(() => throw new InvalidOperationException($"Unknown cultivation feeding stage '{stage}'."), stage); break;
        }
    }

    private static int PetalsHeld(Pawn pawn) => pawn.inventory.innerContainer.Where(t => t.def == Petals).Sum(t => t.stackCount);

    private static int AllPetals() => Find.Maps.Sum(map => TotalItems(map, Petals));

    private static NourishmentValues[] AllGuValues() => IndividualRegistry.Records.Where(r => r.GetState<GuNourishment>() != null)
        .Select(Values).OrderBy(v => v.Id, StringComparer.Ordinal).ToArray();

    private static string[] PolicyDump() => TabPolicies.Policies.Select(p => $"{p.Id}|{p.Category}|{p.Label}|{p.Mortal}|{p.Immortal}")
        .Order(StringComparer.Ordinal).ToArray();

    /// <summary>Every tracked Gu is visited at least once.</summary>
    private static void SweepOnce(IEnumerable<Pawn> rest)
    {
        for (int tick = 0; tick < GuSustenanceComponent.SweepPeriod + GuSustenanceComponent.SweepInterval; tick++) Find.TickManager.DoSingleTick();
        RestNeeds(rest);
    }

    private static GuRecord HungryGuOf(Pawn pawn) => IndividualRegistry.ApertureOccupants(Apertures(pawn).Single())
        .Where(r => r.Species.defName == "GU_MoonlightGu").OrderBy(r => r.Id, StringComparer.Ordinal).First();

    /// <summary>A refined Moonlight Gu carried by an immortal, who has no mortal aperture to keep it in.</summary>
    private static GuRecord CarriedFixtureGu(Pawn pawn)
    {
        EnsureInventoryFixtureSpace(pawn);
        var registry = IndividualRegistry;
        var cell = OpenInventoryCell(pawn);
        Prefs.DevMode = true;
        Check(registry.TrySpawnDevelopmentGu(DefDatabase<GuSpeciesDef>.GetNamed("GU_MoonlightGu"), pawn.Map, cell, configuredSpecies: true, out var wild),
            "Spawned a Gu for an immortal");
        var record = registry.Resolve(wild);
        Check(registry.TryCaptureWild(wild, record.CustodyRevision, pawn, cell, out var dormant, out string reason), reason);
        Check(registry.TryTakeDormant(dormant, dormant.GuRevision, pawn, out reason), reason);
        BindFixtureRefinement(record, pawn);
        Prefs.DevMode = false;
        return record;
    }

    private static void VerifyFeedingMigration()
    {
        var source = XDocument.Load(GenFilePaths.FilePathForSavedGame(SaveName));
        var disabled = source.Descendants("autoTendDisabled").Single().Elements("li").Select(e => e.Value).ToHashSet();
        var pawnOf = source.Descendants("guCultivatorRecordsV1").Single().Elements("li").ToDictionary(e => e.Element("id").Value, e => e.Element("pawnLoadId").Value);
        var offPawns = disabled.Select(id => pawnOf[id]).ToHashSet();
        Check(source.Descendants("guCultivationPolicySchema").Single().Value == "1" && disabled.Count == 2, "The source is a real Slice 3 save (schema 1) with two old feeding switches");
        var policies = TabPolicies;
        GuCultivationTable.MarkDirty();
        var rows = GuCultivationTable.AllRows.ToList();
        Check(rows.Count == 30 && rows.All(row => row.AutoFeed != offPawns.Contains(row.PawnId)
                && GuSustenanceComponent.Instance.AutoTendEnabled(row.Pawn) == row.AutoFeed),
            $"Migration keeps every cultivator's effective feeding: off for the same {offPawns.Count}, on for the other {rows.Count - offPawns.Count}");
        Check(rows.Where(row => offPawns.Contains(row.PawnId)).All(row => (row.Overrides & GuPolicyField.AutoFeed) != 0 && row.PolicyAutoFeed)
            && policies.Policies.All(p => p.AutoFeed), "The old switches became individual settings; no shared policy changed");
        Report($"Migrated off: {string.Join(", ", rows.Where(r => offPawns.Contains(r.PawnId)).Select(r => $"{r.Pawn.LabelShort} ({r.Category})"))}");
        var savedMasks = source.Descendants("guCultivationPolicyAssignments").Single().Elements("li")
            .ToDictionary(e => e.Element("guPolicyPawn").Value, e => (GuPolicyField)int.Parse(e.Element("guPolicyOverrideMask")?.Value ?? "0"));
        Check(rows.All(row => (policies.OverridesFor(row.PawnId) & ~GuPolicyField.AutoFeed) == savedMasks.GetValueOrDefault(row.PawnId)),
            "Every other individual setting is exactly what the save held");
        var savedFood = source.Descendants("nourishmentTicks").Select(e => int.Parse(e.Value)).Order().ToList();
        var loadedFood = IndividualRegistry.Records.Select(r => r.GetState<GuNourishment>()?.nourishmentTicks ?? 0).Where(v => v != 0).Order().ToList();
        Check(savedFood.Where(v => v != 0).SequenceEqual(loadedFood), $"Migration changed no Gu's nourishment ({loadedFood.Count} fed Gu)");
        Check(GuSustenanceComponent.Instance.TakeLegacyAutoTendDisabled().Count == 0, "The old switches were handed over completely");
    }

    private static IEnumerable<Func<bool>> CultivationFeedingRun()
    {
        Prefs.DevMode = false;
        DebugSettings.enableStoryteller = false;
        DisableFixtureAutosave();
        Find.TickManager.Pause();
        var registry = IndividualRegistry;
        var sustenance = GuSustenanceComponent.Instance;
        var policies = TabPolicies;
        VerifyFeedingMigration();

        var rows = GuCultivationTable.AllRows.ToList();
        var everyone = rows.Select(row => row.Pawn).ToList();
        var home = Find.CurrentMap;
        RestNeeds(everyone);
        foreach (var pawn in everyone)
            foreach (var stack in pawn.inventory.innerContainer.Where(t => t.def == Petals).ToList()) stack.Destroy();
        foreach (var stack in home.listerThings.ThingsOfDef(Petals).ToList()) stack.Destroy();
        var usable = rows.Where(row => row.IsMortal && row.ManageRefusal == null && row.AutoFeed && row.GuStarving == 0
            && registry.ApertureOccupants(Apertures(row.Pawn).Single()).Any(r => r.Species.defName == "GU_MoonlightGu")).Select(row => row.Pawn).ToList();
        Check(usable.Count >= 6, $"Enough mortal cultivators with a Moonlight Gu ({usable.Count})");
        int stones = PhysicalStoneCount();
        int reserve = GuStoneAbsorption.Settings.TreasuryReserve;

        // 1. One cultivator who cannot reach the stockpile never hides it from another (upkeep audit G2).
        var walled = usable[0];
        var free = usable[1];
        var storeCell = GenRadial.RadialCellsAround(free.Position, 20, true).First(c => c.InBounds(home) && c.Standable(home) && c.GetThingList(home).Count == 0
            && home.zoneManager.ZoneAt(c) == null && free.CanReach(c, PathEndMode.OnCell, Danger.Deadly));
        var stockpile = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, home.zoneManager);
        home.zoneManager.RegisterZone(stockpile);
        stockpile.AddCell(storeCell);
        stockpile.settings.filter.SetAllow(Petals, true);
        var stored = SpawnItemAt(home, Petals, 40, storeCell);
        stored.SetForbidden(false, false);
        var cell = EnclosedCell(home, free.Position, out var walls);
        var walledHome = walled.Position;
        walled.jobs.StopAll();
        walled.pather.StopDead();
        walled.Position = cell;
        home.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
        var walledGu = HungryGuOf(walled);
        var freeGu = HungryGuOf(free);
        MakeHungry(walledGu, starving: false);
        MakeHungry(freeGu, starving: false);
        GuProvisioning.ResetCaches();
        var blocked = GuProvisioning.TryProvision(registry, walledGu, walledGu.GetState<GuNourishment>(), Now);
        Check(!blocked.Fed && stored.stackCount == 40, $"{walled.LabelShort}, walled in, cannot reach the stockpile ({blocked.Reason})");
        var reached = GuProvisioning.TryProvision(registry, freeGu, freeGu.GetState<GuNourishment>(), Now);
        Check(reached.Fed && reached.Items > 0 && stored.stackCount == 40 - reached.Items,
            $"{free.LabelShort} is still fed from that stockpile in the same tick, using exactly {reached.Items} petals ({reached.Reason ?? "fed"})");
        foreach (var wall in walls) wall.Destroy(DestroyMode.Vanish);
        walled.Position = walledHome;
        walled.Notify_Teleported();
        home.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
        stored.SetForbidden(true, false);

        // 2. Policy inheritance and individual overrides through the normal sweep, for mortals and immortals.
        var frugal = policies.Create(GuPolicyCategory.Mortal, "Hand-fed");
        policies.EditMortal(frugal.Id, GuMortalCultivationSettings.Default with { AutoFeed = false });
        var hermits = policies.Create(GuPolicyCategory.Immortal, "Hermits");
        policies.EditImmortal(hermits.Id, new GuImmortalCultivationSettings(false));
        var mortals = usable.Skip(2).Take(3).ToList();
        var immortals = rows.Where(row => !row.IsMortal && row.ManageRefusal == null).Select(row => row.Pawn).ToList();
        Check(immortals.Count >= 2, "Two immortals can be managed");
        var gu = new Dictionary<Pawn, GuRecord>();
        foreach (var pawn in mortals) gu[pawn] = HungryGuOf(pawn);
        foreach (var pawn in immortals.Take(2)) gu[pawn] = CarriedFixtureGu(pawn);
        var following = new[] { mortals[0], mortals[1], immortals[0] };
        var overriding = new[] { mortals[2], immortals[1] };
        GuBulkTarget Target(Pawn pawn) => GuCultivationTable.Row(pawn).Target;
        GuCultivationTable.MarkDirty();
        GuCultivationBulk.FollowPolicy(policies, gu.Keys.Select(Target), GuPolicyField.AutoFeed);
        Check(GuCultivationBulk.AssignPolicy(policies, mortals.Select(Target), frugal).Changed.Count == 3
            && GuCultivationBulk.AssignPolicy(policies, immortals.Take(2).Select(Target), hermits).Changed.Count == 2, "Assigned the feeding-off policies in both categories");
        Check(GuCultivationBulk.SetAutoFeed(policies, overriding.Select(Target), true).Changed.Count == 2, "One mortal and one immortal keep feeding as an individual setting");
        foreach (var (pawn, record) in gu)
        {
            GivePetals(pawn, 20);
            MakeHungry(record, starving: false);
        }
        var meals = gu.ToDictionary(p => p.Key, p => p.Value.GetState<GuNourishment>().MealsEaten);
        int petals = AllPetals();
        SweepOnce(everyone);
        Check(following.All(p => gu[p].GetState<GuNourishment>().MealsEaten == meals[p] && PetalsHeld(p) == 20),
            "Mortals and an immortal whose policy has feeding off are not fed and lose no food");
        Check(overriding.All(p => gu[p].GetState<GuNourishment>().MealsEaten > meals[p] && PetalsHeld(p) < 20),
            "The mortal and the immortal with an individual setting are fed from what they carry");
        int eaten = overriding.Sum(p => (gu[p].GetState<GuNourishment>().MealsEaten - meals[p]) * 2);
        Check(AllPetals() == petals - eaten, $"Exactly the eaten petals left the world ({eaten})");

        // 3. Alerts: a deliberate choice is named as one, grouped by policy with one fix; ordinary hunger stays silent.
        GuCultivationTable.MarkDirty();
        GuCultivationAlerts.RefreshNow();
        var off = GuCultivationAlerts.Blocked.Where(e => e.Concern == GuFeedingConcern.FeedingOff).ToList();
        string text = new Alert_GuFeedingBlocked().GetExplanation().Resolve();
        Report("Feeding alert explanation:\n" + text);
        Check(following.All(p => off.Any(e => e.Holder == p)) && !off.Any(e => overriding.Contains(e.Holder)),
            "Hungry Gu left unfed by a policy are listed; those fed by an individual setting are not");
        Check(text.Split("To fix: turn automatic feeding on in the policy \"Hand-fed\"").Length == 2
            && text.Split("To fix: turn automatic feeding on in the policy \"Hermits\"").Length == 2,
            "Each shared policy gives one fix, however many cultivators follow it");
        Check(GuCultivationTable.Row(mortals[0]).Attention.Any(a => a.Contains("policy \"Hand-fed\"", StringComparison.Ordinal)), "The tab row names the policy too");

        Find.CameraDriver.SetRootPosAndSize(home.Center.ToVector3Shifted(), 30f);
        yield return Frames(30);
        var pane = new AlertPaneWindow(new Alert_GuFeedingBlocked());
        Find.WindowStack.Add(pane);
        yield return Frames(8);
        foreach (var wait in RequiredTabShot("20-feeding-alert-by-policy")) yield return wait;
        pane.Close(false);
        GuCultivationTable.AttentionOnly = false;
        GuCultivationTable.Search = "";
        foreach (var wait in OpenCultivationTab()) yield return wait;
        SortTab("GU_CultivationAutoFeed", descending: true);
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("21-tab-feeding-column")) yield return wait;
        foreach (var (policy, shot) in new[] { (frugal, "22-editor-mortal-feeding"), (hermits, "23-editor-immortal-feeding") })
        {
            Find.WindowStack.Add(new Dialog_GuCultivationPolicies(policy));
            yield return Frames(10);
            foreach (var wait in RequiredTabShot(shot)) yield return wait;
            Find.WindowStack.TryRemove(typeof(Dialog_GuCultivationPolicies));
        }
        Find.MainTabsRoot.EscapeCurrentTab(false);
        Find.Selector.ClearSelection();
        Find.Selector.Select(mortals[2], false, false);
        InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Aperture));
        var apertureTab = (ITab_Pawn_Aperture)InspectTabManager.GetSharedInstance(typeof(ITab_Pawn_Aperture));
        apertureTab.Page = ApertureTabPage.Gu;
        yield return Frames(10);
        foreach (var wait in RequiredTabShot("24-aperture-tab-feeding")) yield return wait;
        Find.Selector.ClearSelection();
        PublishCultivationOwnerSaveNow(FeedingOwnerSave);

        // 4. Editing the two policies feeds every follower on the next sweep, with no per-cultivator work.
        var before4 = gu.Keys.ToDictionary(p => p, p => policies.OverridesFor(p.GetUniqueLoadID(), GuCultivationRules.CategoryOf(p)));
        policies.EditMortal(frugal.Id, frugal.Mortal with { AutoFeed = true });
        policies.EditImmortal(hermits.Id, new GuImmortalCultivationSettings(true));
        SweepOnce(everyone);
        Check(following.All(p => gu[p].GetState<GuNourishment>().MealsEaten > meals[p]), "Turning feeding on in the policies feeds every follower");
        string left = string.Join("; ", gu.Keys.Select(p => $"{p.LabelShort} {before4[p]} -> {policies.OverridesFor(p.GetUniqueLoadID(), GuCultivationRules.CategoryOf(p))}"));
        Report("Individual settings before and after the policy edits: " + left);
        Check(gu.Keys.All(p => policies.OverridesFor(p.GetUniqueLoadID(), GuCultivationRules.CategoryOf(p)) == (before4[p] & ~GuPolicyField.AutoFeed)),
            $"Feeding settings that now match their policy are gone; every other individual setting stays ({left})");
        Check(PhysicalStoneCount() == stones && GuStoneAbsorption.Settings.TreasuryReserve == reserve, $"No primeval stone was touched ({stones}; reserve {reserve})");

        // 5. Manual feeding with automatic feeding off: an interruption loses nothing; the next one is saved in progress.
        var feeder = mortals[0];
        policies.SetIndividualAutoFeed(feeder.GetUniqueLoadID(), GuPolicyCategory.Mortal, false);
        foreach (var stack in feeder.inventory.innerContainer.Where(t => t.def == Petals).ToList()) stack.Destroy();
        stored.SetForbidden(false, false);
        var target = gu[feeder];
        MakeHungry(target, starving: false);
        var state = target.GetState<GuNourishment>();
        int before = state.MealsEaten, revision = state.FeedRevision;
        petals = AllPetals();
        int eatenBefore = AllGuValues().Sum(v => v.Items);
        Check(GuSustenance.TryOrderFeed(feeder, target, out string reason), reason ?? "ordered a feeding by hand while automatic feeding is off");
        TickUntil(() => feeder.carryTracker.CarriedThing?.def == Petals, 3000, $"{feeder.LabelShort} fetched petals");
        feeder.drafter.Drafted = true;
        TickUntil(() => false, 2);
        feeder.drafter.Drafted = false;
        // Other cultivators keep feeding their own Gu from the same stockpile meanwhile: petals left plus petals eaten is constant.
        int othersAte = AllGuValues().Sum(v => v.Items) - eatenBefore;
        string counts = $"{petals} petals before, {AllPetals()} after, {othersAte} eaten by others; meals {before} -> {state.MealsEaten}";
        Check(AllPetals() == petals - othersAte && state.MealsEaten == before && state.FeedRevision == revision,
            $"Drafting mid-feeding loses no petal and feeds nothing ({counts})");
        Report("Interrupted feeding by hand: " + counts);
        foreach (var stack in home.listerThings.ThingsOfDef(Petals)) stack.SetForbidden(false, false);
        Check(GuSustenance.TryOrderFeed(feeder, target, out reason), reason ?? "ordered the feeding again");
        TickUntil(() => feeder.carryTracker.CarriedThing?.def == Petals, 3000, "Petals are in hand again; the game is saved here");

        var saved = new CultivationFeedingState(Now, TabAssignments(), PolicyDump(), AllGuValues(), PhysicalStoneCount(), reserve,
            feeder.GetUniqueLoadID(), target.Id, state.MealsEaten, AllPetals());
        File.WriteAllText(CultivationFeedingStatePath, JsonSerializer.Serialize(saved, new JsonSerializerOptions { WriteIndented = true }));
        GameDataSaveLoader.SaveGame(SaveName);
        string written = File.ReadAllText(GenFilePaths.FilePathForSavedGame(SaveName));
        Check(!written.Contains("<autoTendDisabled", StringComparison.Ordinal) && written.Contains("<guCultivationPolicySchema>2<", StringComparison.Ordinal),
            "The new save holds feeding only in the policies (schema 2)");
        AssertNoErrors("cultivation-feeding-run");
        Report("PASS feeding");
    }

    private static void VerifyCultivationFeedingReload()
    {
        DebugSettings.enableStoryteller = false;
        DisableFixtureAutosave();
        var saved = JsonSerializer.Deserialize<CultivationFeedingState>(File.ReadAllText(CultivationFeedingStatePath));
        Check(Now == saved.Tick && TabAssignments().SequenceEqual(saved.Assignments) && PolicyDump().SequenceEqual(saved.Policies),
            "A fresh process keeps every policy, assignment, individual setting and effective feeding choice");
        Check(AllGuValues().SequenceEqual(saved.Gu), $"All {saved.Gu.Length} Gu keep identical nourishment and meal history");
        Check(PhysicalStoneCount() == saved.Stones && GuStoneAbsorption.Settings.TreasuryReserve == saved.TreasuryReserve && AllPetals() == saved.Petals,
            "Stones, the treasury reserve and food are identical");
        var feeder = PawnsFinder.AllMaps_FreeColonistsSpawned.Single(p => p.GetUniqueLoadID() == saved.Feeder);
        var state = IndividualRegistry.Resolve(saved.FeedingGu).GetState<GuNourishment>();
        Check(feeder.jobs.curDriver is JobDriver_GuFeedGu driver && driver.GuId == saved.FeedingGu, "The feeding by hand resumes for the same Gu");
        int others = AllGuValues().Where(v => v.Id != saved.FeedingGu).Sum(v => v.Items);
        TickUntil(() => feeder.CurJobDef != GuSustenance.FeedJob, 1500, "The resumed feeding finished");
        int meals = state.MealsEaten - saved.FeedingMeals;
        int otherItems = AllGuValues().Where(v => v.Id != saved.FeedingGu).Sum(v => v.Items) - others;
        Check(meals >= 1 && AllPetals() == saved.Petals - 2 * meals - otherItems, $"It committed once, using exactly {2 * meals} petals (automatic feeding of others used {otherItems})");
        AssertNoErrors("cultivation-feeding-reload");
        File.Copy(GenFilePaths.FilePathForSavedGame(FeedingOwnerSave), GenFilePaths.FilePathForSavedGame(SaveName), overwrite: true);
    }

    /// <summary>The stripped owner save: both feeding-off policies, one exception in each category, and the alert that names them.</summary>
    private static void VerifyCultivationFeedingOwnerSave()
    {
        DebugSettings.enableStoryteller = false;
        Find.TickManager.Pause();
        Check(!File.ReadAllText(GenFilePaths.FilePathForSavedGame(FeedingOwnerSave)).Contains("priority0test", StringComparison.Ordinal), "The owner save has no test mod reference");
        GuCultivationTable.MarkDirty();
        var rows = GuCultivationTable.AllRows.ToList();
        GuCultivationAlerts.RefreshNow();
        foreach (var label in new[] { "Hand-fed", "Hermits" })
        {
            var followers = rows.Where(r => r.Policy?.Label == label).ToList();
            Check(followers.Any(r => !r.AutoFeed && (r.Overrides & GuPolicyField.AutoFeed) == 0) && followers.Any(r => r.AutoFeed && (r.Overrides & GuPolicyField.AutoFeed) != 0)
                && GuCultivationAlerts.Blocked.Any(e => e.Kind.Contains($"\"{label}\"", StringComparison.Ordinal)),
                $"The owner save opens with followers of \"{label}\", one individual exception, and its alert");
        }
        AssertNoErrors("cultivation-feeding-owner-save");
    }

    private static IEnumerable<Func<bool>> AscendWithFeedingOff() =>
        PrepareSuccessfulAscension(GuImmortalGrade.Medium, beforeCommit: pawn =>
        {
            GuSustenanceComponent.Instance.SetAutoTend(pawn, false);
            Check(!GuSustenanceComponent.Instance.AutoTendEnabled(pawn)
                && TabPolicies.OverridesFor(pawn.GetUniqueLoadID()) == GuPolicyField.AutoFeed, "The mortal's feeding is switched off individually");
        }, afterSuccess: VerifyFeedingAfterAscension);

    private static void VerifyFeedingAfterAscension()
    {
        var pawn = GuImmortalEnvironments.Instance.Records.Single().Owner;
        Check(GuCultivationRules.CategoryOf(pawn) == GuPolicyCategory.Immortal && !GuSustenanceComponent.Instance.AutoTendEnabled(pawn)
            && TabPolicies.OverridesFor(pawn.GetUniqueLoadID(), GuPolicyCategory.Immortal) == GuPolicyField.AutoFeed
            && TabPolicies.DefaultFor(GuPolicyCategory.Immortal).AutoFeed,
            "After ascension the individual choice still applies, as an exception to the immortal policy");
    }

    private static void VerifyAscendedFeedingReload()
    {
        VerifySuccessfulAscensionReload();
        VerifyFeedingAfterAscension();
        AssertNoErrors("ascended-feeding-reload");

        // The next stage loads this save as the Slice 3 build would have written it: schema 1 and the old switch, by cultivator id.
        string path = GenFilePaths.FilePathForSavedGame(SaveName);
        var pawn = GuImmortalEnvironments.Instance.Records.Single().Owner;
        var old = XDocument.Load(path);
        old.Descendants("guCultivationPolicySchema").Single().Value = "1";
        foreach (var added in old.Descendants().Where(e => e.Name.LocalName is "guPolicyImmortalOverrideMask" or "guPolicyAutoFeed" or "guOverrideAutoFeed"
            or "guPolicyImmortalAutoFeed" or "guOverrideImmortalAutoFeed").ToList()) added.Remove();
        foreach (var row in old.Descendants("guCultivationPolicyAssignments").ToList()) row.Remove();
        old.Descendants("feedIntents").Single().AddBeforeSelf(new XElement("autoTendDisabled", new XElement("li", Cultivators.FindCultivator(pawn).CultivatorId)));
        old.Save(path);
    }

    /// <summary>An immortal's old feeding switch becomes their individual setting in the immortal category.</summary>
    private static void VerifyImmortalFeedingMigration()
    {
        VerifyFeedingAfterAscension();
        var pawn = GuImmortalEnvironments.Instance.Records.Single().Owner;
        Check(TabPolicies.OverridesFor(pawn.GetUniqueLoadID()) == GuPolicyField.None, "Nothing was written to the immortal's mortal settings");
        AssertNoErrors("ascended-feeding-legacy");
    }
}
