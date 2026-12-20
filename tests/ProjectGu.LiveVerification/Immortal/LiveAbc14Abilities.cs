using System.Text.Json;
using ProjectGu;
using ProjectGu.Combat;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using ProjectGu.Interface;
using ProjectGu.Sustenance;
using RimWorld;
using UnityEngine;
using Verse;

// ABC-14 native verification: Gu abilities through the shared ability host, across ascension and a fresh-process reload.
// 1. abc14-abilities (rendered): a Gu Master with Moonlight Gu (targeted) and Black Boar Gu (bodily channel) in the aperture
//    and refined White Boar, Stone Skin and Liquor Worm Gu in inventory. A Black Boar session runs and is interrupted before
//    ascension. After ascension the same grants return from the immortal aperture with no duplicates; the Black Boar cooldown
//    persists; mortal Gu cost an immortal nothing (Moonblade, White Boar pulses, Stone Skin activation and upkeep leave the
//    bead reserve untouched, even with every bead held elsewhere) while bead pricing stays for Immortal Gu; Liquor Worm is legitimately disabled; withdrawal
//    and storage move the commands with custody. The gizmo bar and the bead display are captured.
// 2. abc14-abilities-reload (rendered): bead stock, uncapped storage, custody, grants, the Black Boar cooldown and the active
//    Stone Skin lease survive the fresh process; upkeep and another Moonblade still cost nothing.
public sealed partial class LiveLifecycleChecks
{
    private static string Abc14Census => Path.Combine(GenFilePaths.SaveDataFolderPath, "abc14-abilities.json");

    private sealed record Abc14State(string Land, string Owner, string Moon, string Stone, string Boar, string WhiteBoar, string Liquor,
        int MoonRevision, int StoneRevision, long Units, long Accrued, int BoarCooldownEnd, int StonePaidUntil);

    private static GuAbilityDef Ability(string defName) => DefDatabase<GuAbilityDef>.GetNamed(defName);

    /// <summary>Settled stock and lifetime accrual, so spending can be measured exactly while the land keeps producing.</summary>
    private static (long Units, long Accrued) Beads(GuImmortalEnvironmentRecord land)
    {
        Check(GuImmortalEnvironments.SettleEconomy(land, GenTicks.TicksGame, out var reason), reason ?? "settled");
        return (land.EssenceProduction.TotalUnits, land.EssenceProduction.LifetimeAccrued);
    }

    private static long Spent((long Units, long Accrued) before, (long Units, long Accrued) after) =>
        before.Units + (after.Accrued - before.Accrued) - after.Units;

    /// <summary>A refined, dormant Gu of this species in the pawn's inventory (not stored).</summary>
    private static (GuRecord Record, Thing_GuDormantProjection Thing) HoldRefinedFixtureGu(Pawn pawn, string speciesName)
    {
        EnsureInventoryFixtureSpace(pawn);
        var registry = IndividualRegistry;
        var cell = OpenInventoryCell(pawn);
        Prefs.DevMode = true;
        Check(registry.TrySpawnDevelopmentGu(DefDatabase<GuSpeciesDef>.GetNamed(speciesName), pawn.Map, cell, configuredSpecies: true, out var wild),
            $"Spawned a {speciesName}.");
        var record = registry.Resolve(wild);
        Check(registry.TryCaptureWild(wild, record.CustodyRevision, pawn, cell, out var dormant, out var reason), reason);
        Check(registry.TryTakeDormant(dormant, dormant.GuRevision, pawn, out reason), reason);
        BindFixtureRefinement(record, pawn);
        Prefs.DevMode = false;
        return (record, dormant);
    }

    private static HashSet<(string, string)> GrantSet(Pawn pawn) =>
        GuAbilityService.GrantsFor(pawn).Select(grant => (grant.Gu.Id, grant.Ability.defName)).ToHashSet();

    private static void CheckGrants(Pawn pawn, bool immortal, string phase, params GuRecord[] stored)
    {
        var grants = GuAbilityService.GrantsFor(pawn).ToList();
        var expected = stored.SelectMany(record => record.Species.abilities.Select(ability => (record.Id, ability.defName))).ToHashSet();
        var actual = grants.Select(grant => (grant.Gu.Id, grant.Ability.defName)).ToList();
        Check(actual.Count == actual.Distinct().Count(), $"{phase}: no duplicate ability grants ({actual.Count}).");
        Check(actual.ToHashSet().SetEquals(expected), $"{phase}: grants match the stored Gu exactly ({string.Join(", ", actual)}).");
        Check(grants.All(grant => grant.Host != null && grant.Host.IsImmortal == immortal),
            $"{phase}: every grant resolves through the {(immortal ? "immortal" : "mortal")} aperture host.");
        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn);
        var commands = pawn.GetGizmos().OfType<Command_GuAbility>().Select(command => (command.GuId, command.Ability.defName)).ToList();
        Check(commands.Count == expected.Count && commands.ToHashSet().SetEquals(expected), $"{phase}: the gizmo bar shows one command per grant.");
        if (immortal) Check(pawn.GetGizmos().OfType<GuImmortalEssenceGizmo>().Count() == 1, $"{phase}: the bead reserve gizmo is shown.");
    }

    private static Command_GuAbility CommandFor(Pawn pawn, GuRecord gu) =>
        pawn.GetGizmos().OfType<Command_GuAbility>().Single(command => command.GuId == gu.Id);

    private static LocalTargetInfo MoonbladeTarget(Pawn pawn)
    {
        var moonblade = Ability("GU_Moonblade");
        var cell = GenRadial.RadialCellsAround(pawn.Position, 6f, false)
            .Where(c => c.DistanceTo(pawn.Position) >= 3f && c.InBounds(pawn.Map) && c.Standable(pawn.Map) && c.GetFirstPawn(pawn.Map) == null)
            .First(c => GuAbilityService.ValidateTarget(pawn, moonblade, c, out _));
        return cell;
    }

    /// <summary>Casts Moonblade through the ordered job; a mortal Gu costs an immortal nothing.</summary>
    private static long CastMoonbladeForBeads(Pawn pawn, GuRecord moon, GuImmortalEnvironmentRecord land, string phase)
    {
        var moonblade = Ability("GU_Moonblade");
        var ledger = GuCombatLedger.Instance;
        var before = Beads(land);
        Check(GuAbilityService.TryOrderCast(pawn, moon.Id, moonblade, MoonbladeTarget(pawn), out var reason), $"{phase}: Moonblade ordered ({reason}).");
        TickUntil(() => ledger.CooldownRemaining(moon.Id, GenTicks.TicksGame) > 0, 400, $"{phase}: Moonblade commits.");
        long spent = Spent(before, Beads(land));
        Check(spent == 0, $"{phase}: Moonblade (a mortal Gu) cost the immortal nothing; beads spent {spent}.");
        return spent;
    }

    private static IEnumerable<Func<bool>> Abc14Abilities()
    {
        DisableFixtureAutosave();
        var (pawn, _) = PrepareAscensionPawns();
        var aperture = GuApertureActions.FindAperture(pawn);
        var moon = StoreAscensionFixtureGu(pawn, aperture, "GU_MoonlightGu");
        var boar = StoreAscensionFixtureGu(pawn, aperture, "GU_BlackBoarGu");
        var white = HoldRefinedFixtureGu(pawn, "GU_WhiteBoarGu");
        var stone = HoldRefinedFixtureGu(pawn, "GU_StoneSkinGu");
        var liquor = HoldRefinedFixtureGu(pawn, "GU_LiquorWorm");
        var all = new[] { moon, boar, white.Record, stone.Record, liquor.Record };
        foreach (var gu in all) _ = GuSustenance.Settle(IndividualRegistry, gu, GenTicks.TicksGame);
        SustainColonists();
        Prefs.DevMode = false;
        var owners = all.ToDictionary(gu => gu.Id, gu => gu.Refinement?.CultivatorId);

        Report("STEP abc14 fixtures ready");
        // ---- Mortal: only aperture Gu grant, through the mortal host -----------------------------------------------------
        CheckGrants(pawn, immortal: false, "Mortal", moon, boar);

        // A Black Boar session runs one pulse, then is interrupted: its 60,000-tick recovery starts and must survive ascension.
        var blackBoar = Ability("GU_BlackBoarCultivation");
        var ledger = GuCombatLedger.Instance;
        // Bounded top-up (SetEssence loops until the target is reached; a target above what recovery can supply never ends).
        for (int i = 0; i < 200 && !aperture.CanSpendEssence(3d); i++) aperture.RecoverEssence();
        Check(aperture.CanSpendEssence(3d), $"The mortal aperture holds essence for Black Boar pulses ({aperture.Essence:0.##}).");
        Check(GuChannelService.TryOrderChannel(pawn, boar.Id, blackBoar, out var reason), $"Black Boar cultivation ordered ({reason}).");
        TickUntil(() => ledger.ChannelFor(boar.Id)?.PulsesDone >= 1, 1200, "A mortal Black Boar pulse completes.");
        var mortalSession = ledger.ChannelFor(boar.Id);
        var blackProps = (GuChannelProperties_BodilyCultivation)blackBoar.channel;
        Check(mortalSession.EssencePaid == blackBoar.essenceCost && mortalSession.PulseEssencePaid == mortalSession.PulsesDone * (double)blackProps.essencePerPulse,
            $"A mortal pays primeval essence as before (activation {mortalSession.EssencePaid}, pulses {mortalSession.PulseEssencePaid}).");
        pawn.jobs.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
        int boarCooldownEnd = GenTicks.TicksGame + ledger.CooldownRemaining(boar.Id, GenTicks.TicksGame);
        Check(boarCooldownEnd - GenTicks.TicksGame > 50_000, "The Black Boar recovery is running.");

        Report("STEP abc14 mortal checks done");
        // ---- Ascension -----------------------------------------------------------------------------------------------------
        var directory = GuImmortalEnvironments.Instance;
        var context = new AscensionContext(pawn, pawn.Tile, pawn.Map, pawn.Position);
        Check(directory.TryCommitAscension(context, false, out reason), reason);
        var session = directory.AscensionFor(pawn);
        session.HumanAvailable = session.HeavenAvailable = session.EarthAvailable = 55;
        session.Physique = 0f;
        TickUntil(() => session.Phase == AscensionPhase.Pending, 5100, "The ascension reaches its outcome.");
        Check(session.Outcome == AscensionOutcome.Success, "The medium ascension succeeded.");
        TickUntil(() => directory.AscensionFor(pawn) == null, 121, "The ascension completes.");
        var land = directory.Record(new(session.AttemptId));
        Check(land?.EssenceProduction != null && GuImmortalEnvironments.IsImmortal(pawn) && GuApertureActions.FindAperture(pawn) == null,
            "The pawn is an immortal with a producing blessed land and no mortal aperture.");
        Check(land.EssenceProduction.CapacityUnits == GuImmortalEssenceProduction.Uncapped, "The bead reserve is uncapped.");
        SustainColonists();
        foreach (var gu in all) _ = GuSustenance.Settle(IndividualRegistry, gu, GenTicks.TicksGame);

        Report("STEP abc14 ascended");
        // ---- Custody, allegiance and nourishment are conserved; the same grants return from the immortal aperture ------------
        foreach (var gu in new[] { moon, boar })
            Check(gu.ContainerKind == GuContainerKind.ImmortalAperture && gu.ContainerId == land.Id.Value && gu.IsActionable
                && IndividualRegistry.Records.Count(record => record?.Id == gu.Id) == 1, $"{gu.Species.label} is in the immortal aperture with one identity.");
        foreach (var gu in all)
            Check(gu.Refinement?.CultivatorId == owners[gu.Id] && IndividualRegistry.StarvationImpairment(gu) == null,
                $"{gu.Species.label} keeps its allegiance and nourishment.");
        CheckGrants(pawn, immortal: true, "Immortal", moon, boar);
        Check(boarCooldownEnd - GenTicks.TicksGame == ledger.CooldownRemaining(boar.Id, GenTicks.TicksGame),
            "The Black Boar recovery persisted through ascension unchanged.");
        var boarCommand = CommandFor(pawn, boar);
        Check(boarCommand.Disabled && boarCommand.disabledReason?.Contains("recovering") == true,
            $"Black Boar is legitimately disabled while recovering ({boarCommand.disabledReason}).");
        Check(!CommandFor(pawn, moon).Disabled, $"Moonblade is usable by the immortal ({CommandFor(pawn, moon).disabledReason}).");

        Report("STEP abc14 immortal grants checked");
        // ---- Moonblade costs an immortal nothing-----------------------------------------------------------------------------------
        if (land.EssenceProduction.UnitsAt(GuImmortalEssenceProduction.GreenGrape, false) < 2 * IGuEssenceStock.UnitsPerEssence)
            Check(land.EssenceProduction.TryDeposit(GuImmortalEssenceProduction.GreenGrape, 2 * IGuEssenceStock.UnitsPerEssence), "Fixture beads added.");
        CastMoonbladeForBeads(pawn, moon, land, "Immortal");

        // Mortal Gu need no beads: with every bead held elsewhere Moonblade stays usable, while the same host still prices an
        // Immortal Gu (Rank 6) in beads and refuses it for lack of them. Expenditure is the one shared rule on the host.
        TickUntil(() => ledger.CooldownRemaining(moon.Id, GenTicks.TicksGame) == 0, 400, "Moonblade recovers.");
        long free = land.EssenceProduction.UnitsAt(GuImmortalEssenceProduction.GreenGrape, false);
        Check(land.EssenceProduction.TryReserve("abc14-hold", free, default), "Held every bead elsewhere.");
        Check(GuAbilityService.CanCast(pawn, moon.Id, Ability("GU_Moonblade"), out _, out reason) && !CommandFor(pawn, moon).Disabled,
            $"With no free beads Moonblade stays usable ({reason ?? "ok"}).");
        Check(IndividualRegistry.TryGetAbilityHost(pawn, out var immortalHost) && immortalHost.IsImmortal, "The immortal host resolves.");
        var immortalGu = new GuSpeciesDef { defName = "ABC14_ImmortalGuProbe", minRank = 6, maxRank = 6 };
        Check(immortalHost.ExpenditureFor(moon.Species, 3d) == 0d && immortalHost.ExpenditureFor(immortalGu, 3d) == 3d
            && !immortalHost.CanSpend(immortalGu, 3d) && immortalHost.Shortfall(immortalGu, 3d).StartsWith("Not enough immortal essence")
            && immortalHost.CostText(moon.Species, 3d).StartsWith("none"),
            "Mortal Gu cost nothing; an Immortal Gu is still priced in beads and refused for lack of them.");
        Check(land.EssenceProduction.TryReleaseReservation("abc14-hold") && immortalHost.CanSpend(immortalGu, 3d),
            "Releasing the hold lets the bead reserve pay an Immortal Gu cost.");

        Report("STEP abc14 moonblade done");
        // ---- Withdrawal and storage move the commands with custody (capacity 2) ---------------------------------------------
        Check(IndividualRegistry.TryWithdrawImmortal(boar.Id, boar.CustodyRevision, pawn, land, out var boarThing, out reason) && boarThing != null, reason);
        Check(!GrantSet(pawn).Any(grant => grant.Item1 == boar.Id), "A withdrawn Black Boar grants nothing from inventory.");
        Check(IndividualRegistry.TryStoreImmortal(liquor.Thing, liquor.Thing.GuRevision, pawn, land, out reason), reason);
        var liquorWorm = Ability("GU_LiquorWormRefinement");
        Check(!GuChannelService.CanChannel(pawn, liquor.Record.Id, liquorWorm, out _, out _, out reason) && reason.Contains("immortal aperture"),
            $"Liquor Worm is legitimately disabled for an immortal ({reason}).");
        Check(CommandFor(pawn, liquor.Record).Disabled, "The Liquor Worm command is shown and disabled.");

        Report("STEP abc14 transfers done");
        // ---- White Boar: bodily cultivation pulses at no cost--------------------------------------------------------
        Check(IndividualRegistry.TryWithdrawImmortal(liquor.Record.Id, liquor.Record.CustodyRevision, pawn, land, out var liquorThing, out reason), reason);
        Check(IndividualRegistry.TryStoreImmortal(white.Thing, white.Thing.GuRevision, pawn, land, out reason), reason);
        CheckGrants(pawn, immortal: true, "After transfers", moon, white.Record);
        var whiteBoar = Ability("GU_WhiteBoarCultivation");
        var props = (GuChannelProperties_BodilyCultivation)whiteBoar.channel;
        pawn.drafter.Drafted = true;
        Check(!GuChannelService.CanChannel(pawn, white.Record.Id, whiteBoar, out _, out _, out reason) && reason.StartsWith("Undraft"),
            $"Channeling is legitimately refused while drafted ({reason}).");
        pawn.drafter.Drafted = false;
        float progress = Hediff_GuBodilyAttainment.Of(pawn, props.attainment)?.Progress ?? 0f;
        var beforePulse = Beads(land);
        Check(GuChannelService.TryOrderChannel(pawn, white.Record.Id, whiteBoar, out reason), $"White Boar cultivation ordered ({reason}).");
        TickUntil(() => ledger.ChannelFor(white.Record.Id)?.PulsesDone >= 2, 2 * props.pulseIntervalTicks + 300, "Two immortal White Boar pulses complete.");
        pawn.jobs.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
        int pulses = ledger.ChannelFor(white.Record.Id).PulsesDone;
        long pulseSpent = Spent(beforePulse, Beads(land));
        Check(pulses >= 2 && pulseSpent == 0 && ledger.ChannelFor(white.Record.Id).PulseEssencePaid == 0d,
            $"{pulses} immortal White Boar pulses cost nothing ({pulseSpent} bead units).");
        Check((Hediff_GuBodilyAttainment.Of(pawn, props.attainment)?.Progress ?? 0f) > progress, "The immortal's bodily attainment grew.");

        Report("STEP abc14 white boar done");
        // ---- Stone Skin: sustained activation and upkeep at no cost---------------------------------------------------
        Check(IndividualRegistry.TryWithdrawImmortal(white.Record.Id, white.Record.CustodyRevision, pawn, land, out var whiteThing, out reason), reason);
        Check(IndividualRegistry.TryStoreImmortal(stone.Thing, stone.Thing.GuRevision, pawn, land, out reason), reason);
        var stoneSkin = Ability("GU_StoneSkin");
        var beforeStone = Beads(land);
        Check(GuAbilityWorker_Sustained.TryActivate(pawn, stone.Record.Id, stoneSkin, out reason), $"Stone Skin activated ({reason}).");
        var effect = Hediff_GuSustainedEffect.Of(pawn, stoneSkin.sustained.condition);
        Check(effect is { IsProtecting: true }, "Stone Skin protects the immortal.");
        Check(Spent(beforeStone, Beads(land)) == 0, "Stone Skin activation cost the immortal nothing.");
        var beforeUpkeep = Beads(land);
        for (int i = 0; i <= stoneSkin.sustained.intervalTicks; i++) Find.TickManager.DoSingleTick();
        Check(effect.IsProtecting && Spent(beforeUpkeep, Beads(land)) == 0,
            $"One Stone Skin upkeep interval renewed the lease at no cost ({Spent(beforeUpkeep, Beads(land))}).");
        CheckGrants(pawn, immortal: true, "Final", moon, stone.Record);
        foreach (var thing in new[] { boarThing, liquorThing, whiteThing })
            Check(!thing.Destroyed && IndividualRegistry.Resolve(thing) is { } held && held.Placement == GuPlacementKind.Manifested,
                $"{thing.LabelCap} stays one manifested individual in inventory.");

        Report("STEP abc14 stone skin done");
        // ---- Rendered player experience ---------------------------------------------------------------------------------------
        SustainColonists();
        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn);
        CameraJumper.TryJump(pawn);
        pawn.drafter.Drafted = true;
        yield return Frames(30);
        yield return Capture("abc14-immortal-gizmos");
        pawn.drafter.Drafted = false;
        InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Aperture));
        foreach (var (page, label) in new[] { (ApertureTabPage.Cultivation, "beads"), (ApertureTabPage.Techniques, "techniques") })
        {
            ApertureTab.Page = page;
            ApertureTab.View.Invalidate();
            yield return Frames(20);
            yield return Capture($"abc14-immortal-{label}");
        }
        ApertureTab.View.Refresh(pawn);
        Check(!ApertureTab.View.TechniqueRefusals.ContainsKey(moon.Id) && !ApertureTab.View.TechniqueRefusals.ContainsKey(stone.Record.Id),
            "The Techniques page agrees that Moonblade and Stone Skin are usable.");
        Find.Selector.ClearSelection();

        var final = Beads(land);
        File.WriteAllText(Abc14Census, JsonSerializer.Serialize(new Abc14State(land.Id.Value, pawn.GetUniqueLoadID(), moon.Id, stone.Record.Id,
            boar.Id, white.Record.Id, liquor.Record.Id, moon.CustodyRevision, stone.Record.CustodyRevision, final.Units, final.Accrued,
            boarCooldownEnd, effect.PaidUntil)));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static IEnumerable<Func<bool>> Abc14AbilitiesReload()
    {
        Find.TickManager.Pause();
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        Prefs.DevMode = false;
        var saved = JsonSerializer.Deserialize<Abc14State>(File.ReadAllText(Abc14Census));
        var land = GuImmortalEnvironments.Instance.Record(new(saved.Land));
        Check(land?.Owner != null && land.Owner.GetUniqueLoadID() == saved.Owner, "The fresh process restores the land and its owner.");
        var essence = land.EssenceProduction;
        Check(essence.CapacityUnits == GuImmortalEssenceProduction.Uncapped
            && essence.TotalUnits - (essence.LifetimeAccrued - saved.Accrued) == saved.Units,
            $"Bead stock is exact after reload ({essence.TotalUnits} units, saved {saved.Units}) and storage is uncapped.");
        var pawn = land.Owner;
        var moon = IndividualRegistry.FindRecord(saved.Moon);
        var stone = IndividualRegistry.FindRecord(saved.Stone);
        Check(moon.ContainerKind == GuContainerKind.ImmortalAperture && moon.CustodyRevision == saved.MoonRevision
            && stone.ContainerKind == GuContainerKind.ImmortalAperture && stone.CustodyRevision == saved.StoneRevision,
            "Moonlight and Stone Skin Gu keep immortal custody and revisions.");
        foreach (string id in new[] { saved.Boar, saved.WhiteBoar, saved.Liquor })
            Check(IndividualRegistry.FindRecord(id) is { Placement: GuPlacementKind.Manifested } held && IndividualRegistry.Records.Count(r => r?.Id == id) == 1,
                $"Held Gu {id} stays one manifested individual.");
        CheckGrants(pawn, immortal: true, "Reload", moon, stone);
        var ledger = GuCombatLedger.Instance;
        Check(ledger.CooldownRemaining(saved.Boar, GenTicks.TicksGame) == saved.BoarCooldownEnd - GenTicks.TicksGame,
            "The Black Boar recovery is exact after reload.");
        var stoneSkin = Ability("GU_StoneSkin");
        var effect = Hediff_GuSustainedEffect.Of(pawn, stoneSkin.sustained.condition);
        Check(effect is { IsProtecting: true } && effect.PaidUntil == saved.StonePaidUntil, "The Stone Skin lease is still active and paid after reload.");
        SustainColonists();
        var beforeUpkeep = Beads(land);
        int wait = effect.PaidUntil - GenTicks.TicksGame;
        for (int i = 0; i <= wait; i++) Find.TickManager.DoSingleTick();
        Check(effect.IsProtecting && effect.PaidUntil > saved.StonePaidUntil && Spent(beforeUpkeep, Beads(land)) == 0,
            "After reload, Stone Skin upkeep renews the lease at no cost.");
        CastMoonbladeForBeads(pawn, moon, land, "Reload");

        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn);
        CameraJumper.TryJump(pawn);
        pawn.drafter.Drafted = true;
        yield return Frames(30);
        yield return Capture("abc14-immortal-gizmos-reload");
        pawn.drafter.Drafted = false;
        Find.Selector.ClearSelection();
    }
}
