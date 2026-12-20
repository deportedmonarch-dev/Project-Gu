using System.Text.Json;
using ProjectGu;
using ProjectGu.Combat;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using ProjectGu.Interface;
using ProjectGu.Jobs;
using ProjectGu.Sustenance;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

// abc-8cc2da9 corrections, player-facing checks (rendered):
// F4 a drafted cultivator, awakened the ordinary way, with a refined and fed Moonlight Gu has the Moonblade command;
// F7 autonomous nourishment with occupied, blocked and competing destinations issues no job its driver refuses;
// F5 after ascension the Aperture tab stays available with retained Gu, allegiance, nourishment, techniques, immortal
//    essence and land access, lawful withdraw/store conserves identity, and mortal controls are gone;
// F6 a carried blessed land shares its owner's local hour and is lit in the morning, dark at midnight, also after reload.
public sealed partial class LiveLifecycleChecks
{
    private static string AbcCensus => Path.Combine(GenFilePaths.SaveDataFolderPath, "abc-corrections.json");
    private const string RefusedReservation = "TryMakePreToilReservations() returned false";

    private sealed record AbcState(string Land, string Owner, string[] Gu, int[] Revisions);

    private static IEnumerable<Func<bool>> AbcCorrections()
    {
        DisableFixtureAutosave();
        var (pawn, risky) = PrepareAscensionPawns();
        var aperture = GuApertureActions.FindAperture(pawn);
        var moonlight = StoreAscensionFixtureGu(pawn, aperture, "GU_MoonlightGu");
        var second = StoreAscensionFixtureGu(pawn, aperture);
        foreach (var gu in new[] { moonlight, second }) _ = GuSustenance.Settle(IndividualRegistry, gu, GenTicks.TicksGame);
        SustainColonists();
        Prefs.DevMode = false;

        // ---- F4: Moonblade on the command bar of a drafted cultivator ------------------------------------------------
        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn);
        pawn.drafter.Drafted = true;
        var blade = pawn.GetGizmos().OfType<Command_GuAbility>().FirstOrDefault(command => command.GuId == moonlight.Id);
        Check(blade != null && blade.Ability.defName == "GU_Moonblade", "A drafted cultivator with a refined, fed Moonlight Gu has the Moonblade command.");
        Check(!blade.Disabled, $"The Moonblade command is usable ({blade.disabledReason}).");
        ApertureTab.View.Refresh(pawn);
        Check(!ApertureTab.View.TechniqueRefusals.ContainsKey(moonlight.Id), "The Techniques page agrees that Moonblade is available.");
        yield return Frames(20);
        yield return Capture("abc-f4-moonblade-command");
        pawn.drafter.Drafted = false;

        // ---- F7: autonomous nourishment destinations -----------------------------------------------------------------
        int refused = 0;
        void CountRefusals(string message, string stack, LogType type)
        {
            if (message != null && message.Contains(RefusedReservation) && message.Contains("GU_NourishAperture")) refused++;
        }
        Application.logMessageReceived += CountRefusals;
        try
        {
            var map = pawn.Map;
            var cultivators = map.mapPawns.FreeColonistsSpawned.Where(other => other != pawn && other != risky && !other.Downed).Take(2).ToArray();
            Check(cultivators.Length == 2, "The clan supplies two more colonists for the destination checks.");
            foreach (var cultivator in cultivators)
            {
                var own = AwakenFixtureCultivator(cultivator, 80);
                own.Initialize(80);
                own.AutonomousCultivationAllowed = true;
                cultivator.needs.food.CurLevelPercentage = 1f;
                cultivator.needs.rest.CurLevelPercentage = 1f;
                // Isolation: an injured or sick cultivator legitimately seeks medical rest instead of cultivating (ABC-15 run
                // pay15-corrections: "interruption medical rest"), which is unrelated to the F7 reservation behaviour under test.
                foreach (var ailment in cultivator.health.hediffSet.hediffs.Where(h => h is Hediff_Injury || h.def.isBad && h.def.tendable).ToList())
                    cultivator.health.RemoveHediff(ailment);
                Check(!HealthAIUtility.ShouldSeekMedicalRest(cultivator), $"{cultivator.LabelShort} is healthy enough to cultivate.");
                for (int hour = 0; hour < 24; hour++) cultivator.timetable.SetAssignment(hour, GuCultivationScheduleDefOf.GU_Cultivate);
                cultivator.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
            var (first, rival) = (cultivators[0], cultivators[1]);
            var giver = new JobGiver_GuCultivate();
            Check(GuApertureActions.FindAperture(first) is { } firstAperture && (firstAperture.CanNourishWalls || firstAperture.CanAdvanceMinorStage),
                "The first cultivator has walls to nourish.");

            // Occupied: another pawn holds the cultivator's own cell. The giver picks another reservable cell.
            var open = FindOpenArea(map, first.Position, 2);
            first.Position = open;
            first.Notify_Teleported();
            rival.Position = Near(map, open, 3f);
            rival.Notify_Teleported();
            var hold = JobMaker.MakeJob(JobDefOf.Wait, open);
            Check(rival.Reserve(open, hold), "The rival holds the first cultivator's cell.");
            var occupied = giver.TryIssueJobPackage(first, default).Job;
            Check(occupied?.def == JobDriver_GuNourishAperture.NourishJob && occupied.targetA.Cell != open,
                $"With its own cell held, the cultivator is sent to another cell ({occupied?.targetA}; {CultivateDiagnosis(first)}).");
            Check(StartAutonomous(first, occupied),
                "The driver accepts the occupied-destination job.");
            first.jobs.EndCurrentJob(JobCondition.InterruptForced);
            map.reservationManager.ReleaseAllClaimedBy(rival);

            // Blocked: walled into one cell whose spot is held by someone else. Nothing is offered.
            rival.Position = FindOpenArea(map, open + new IntVec3(6, 0, 0), 1);
            rival.Notify_Teleported();
            var walls = GenAdj.CellsAdjacent8Way(new TargetInfo(open, map)).Where(cell => cell.InBounds(map))
                .Select(cell => GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.BlocksGranite), cell, map, WipeMode.Vanish)).ToList();
            Check(GenAdj.CellsAdjacent8Way(new TargetInfo(open, map)).All(cell => !cell.InBounds(map) || !cell.Walkable(map)),
                "The first cultivator is walled into its cell.");
            Check(rival.Reserve(open, JobMaker.MakeJob(JobDefOf.Wait, open)), "The rival holds the walled-in cell.");
            Check(giver.TryIssueJobPackage(first, default).Job == null, "A walled-in cultivator whose spot is held is offered no nourishment job.");
            map.reservationManager.ReleaseAllClaimedBy(rival);
            foreach (var wall in walls) if (!wall.Destroyed) wall.Destroy();

            // Competing: one chair beside both cultivators. The first takes it; the rival is sent elsewhere.
            var chair = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("DiningChair"), ThingDefOf.WoodLog);
            chair.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(chair, Near(map, open, 2f), map);
            rival.Position = Near(map, chair.Position, 2f);
            rival.Notify_Teleported();
            var seated = giver.TryIssueJobPackage(first, default).Job;
            Check(seated?.targetA.Cell == chair.Position && StartAutonomous(first, seated), "The first cultivator takes the chair.");
            var other = giver.TryIssueJobPackage(rival, default).Job;
            Check(other?.def == JobDriver_GuNourishAperture.NourishJob && other.targetA.Cell != chair.Position && StartAutonomous(rival, other),
                $"The competing cultivator is sent to another place ({other?.targetA}) and its driver accepts it.");

            // Six hours of ordinary autonomous play for both: no refused nourishment job.
            first.jobs.EndCurrentJob(JobCondition.InterruptForced);
            rival.jobs.EndCurrentJob(JobCondition.InterruptForced);
            for (int tick = 0; tick < GenDate.TicksPerDay / 4; tick += 250)
            {
                SustainColonists();
                for (int i = 0; i < 250; i++) Find.TickManager.DoSingleTick();
            }
            Check(refused == 0, $"No nourishment job was refused by its driver during six hours of autonomous cultivation ({refused}).");
        }
        finally { Application.logMessageReceived -= CountRefusals; }

        // ---- F5: ascension, then the immortal aperture interface -----------------------------------------------------
        var directory = GuImmortalEnvironments.Instance;
        var context = new AscensionContext(pawn, pawn.Tile, pawn.Map, pawn.Position);
        Check(directory.TryCommitAscension(context, false, out var reason), reason);
        var session = directory.AscensionFor(pawn);
        session.HumanAvailable = session.HeavenAvailable = session.EarthAvailable = 55;
        session.Physique = 0f;
        TickUntil(() => session.Phase == AscensionPhase.Pending, 5100, "The ascension reaches its outcome.");
        Check(session.Outcome == AscensionOutcome.Success, "The medium ascension succeeded.");
        TickUntil(() => directory.AscensionFor(pawn) == null, 121, "The ascension completes.");
        var land = directory.Record(new(session.AttemptId));
        Check(land != null && GuImmortalEnvironments.IsImmortal(pawn) && GuApertureActions.FindAperture(pawn) == null, "The pawn is an immortal with no mortal aperture.");
        SustainColonists();
        foreach (var gu in new[] { moonlight, second }) _ = GuSustenance.Settle(IndividualRegistry, gu, GenTicks.TicksGame);

        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn);
        Check(ApertureTab.IsVisible, "The Aperture tab stays available after ascension.");
        var view = ApertureTab.View;
        view.Refresh(pawn);
        Check(view.Valid && view.IsImmortal && view.CanManage && view.NourishAction == null && view.AdvanceAction == null && view.ChannelActions.Count == 0,
            "The immortal view offers management and no mortal cultivation controls.");
        var stored = view.Gu.Where(entry => entry.Placement == GuApertureGuPlacement.Aperture).Select(entry => entry.Record.Id).OrderBy(id => id).ToArray();
        Check(stored.SequenceEqual(new[] { moonlight.Id, second.Id }.OrderBy(id => id)), $"Both retained Gu are listed ({string.Join(", ", stored)}).");
        var moonEntry = view.Gu.Single(entry => entry.Record.Id == moonlight.Id);
        Check(moonEntry.RecognizesHost && moonEntry.FeedAction != null && moonEntry.Actions.Any(action => action.Kind == GuApertureActionKind.Withdraw),
            "The retained Moonlight Gu shows allegiance, feeding and withdrawal.");
        Check(!view.TechniqueRefusals.TryGetValue(moonlight.Id, out var note),
            $"ABC-14: Moonblade is usable from the immortal aperture ({note ?? "no refusal"}).");
        Check(land.EssenceProduction == null || view.ImmortalBeads == GuImmortalBeads.BeadsOf(land.EssenceProduction.TotalUnits), "Immortal essence is shown as beads.");

        int revision = moonlight.CustodyRevision;
        Check(IndividualRegistry.TryWithdrawImmortal(moonlight.Id, revision, pawn, land, out var withdrawn, out reason) && withdrawn != null, reason);
        Check(IndividualRegistry.Resolve(withdrawn) == moonlight && moonlight.Placement == GuPlacementKind.Manifested,
            "Withdrawal puts the same individual into the immortal's inventory.");
        Check(IndividualRegistry.TryStoreImmortal(withdrawn, withdrawn.GuRevision, pawn, land, out reason), reason);
        Check(moonlight.ContainerKind == GuContainerKind.ImmortalAperture && moonlight.ContainerId == land.Id.Value
            && moonlight.CustodyRevision == revision + 2 && IndividualRegistry.Records.Count(record => record?.Id == moonlight.Id) == 1,
            "Storing it again restores immortal custody with one identity and two custody revisions.");

        InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Aperture));
        foreach (var (page, label) in new[] { (ApertureTabPage.Cultivation, "overview"), (ApertureTabPage.Gu, "gu"), (ApertureTabPage.Techniques, "techniques") })
        {
            ApertureTab.Page = page;
            ApertureTab.View.Invalidate();
            yield return Frames(20);
            yield return Capture($"abc-f5-immortal-{label}");
        }
        Find.Selector.ClearSelection();

        // ---- F6: a carried land follows its owner's day ----------------------------------------------------------------
        Check(land.Placement.Kind == GuImmortalPlacementKind.Carried, "The new land is carried, not placed.");
        foreach (var step in AbcDaylight(land, "fresh")) yield return step;

        File.WriteAllText(AbcCensus, JsonSerializer.Serialize(new AbcState(land.Id.Value, pawn.GetUniqueLoadID(),
            new[] { moonlight.Id, second.Id }, new[] { moonlight.CustodyRevision, second.CustodyRevision })));
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static IEnumerable<Func<bool>> AbcCorrectionsReload()
    {
        Find.TickManager.Pause();
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        Prefs.DevMode = false;
        var saved = JsonSerializer.Deserialize<AbcState>(File.ReadAllText(AbcCensus));
        var land = GuImmortalEnvironments.Instance.Record(new(saved.Land));
        Check(land?.Owner != null && land.Owner.GetUniqueLoadID() == saved.Owner, "The fresh process restores the land and its owner.");
        for (int i = 0; i < saved.Gu.Length; i++)
        {
            var record = IndividualRegistry.FindRecord(saved.Gu[i]);
            Check(record is { ContainerKind: GuContainerKind.ImmortalAperture, Placement: GuPlacementKind.Contained } && record.ContainerId == land.Id.Value
                && record.CustodyRevision == saved.Revisions[i] && IndividualRegistry.Records.Count(other => other?.Id == record.Id) == 1,
                $"Retained Gu {saved.Gu[i]} keeps immortal custody and its revision after reload.");
        }
        var owner = land.Owner;
        Find.Selector.ClearSelection();
        Find.Selector.Select(owner);
        Check(ApertureTab.IsVisible, "After reload the Aperture tab is available to the immortal.");
        ApertureTab.View.Refresh(owner);
        Check(ApertureTab.View.IsImmortal && ApertureTab.View.Gu.Count(entry => entry.Placement == GuApertureGuPlacement.Aperture) == saved.Gu.Length,
            "After reload the immortal view lists the retained Gu.");
        InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Aperture));
        ApertureTab.Page = ApertureTabPage.Gu;
        yield return Frames(20);
        yield return Capture("abc-f5-immortal-gu-reload");
        Find.Selector.ClearSelection();
        foreach (var step in AbcDaylight(land, "reload")) yield return step;
    }

    private static IEnumerable<Func<bool>> AbcDaylight(GuImmortalEnvironmentRecord land, string phase)
    {
        var map = land.LiveMap;
        var surface = land.Owner.Map;
        Check(map != null && surface != null, "The land interior and the owner's surface map are loaded.");
        GuImmortalEnvironments.Instance.RememberOwnerLocation(land.Owner);
        GuImmortalRemoteView.Open(land, map);
        yield return Frames(30);
        Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(), 32f);
        map.weatherManager.TransitionTo(WeatherDefOf.Clear);
        map.weatherManager.curWeatherAge = (int)WeatherManager.TransitionTicks;
        foreach (var (hour, label, lit) in new[] { (8, "morning", true), (12, "noon", true), (0, "midnight", false) })
        {
            int localTick = hour * GenDate.TicksPerHour + GenDate.TicksPerHour / 2;
            int wait = (localTick - GenLocalDate.DayTick(surface) + GenDate.TicksPerDay) % GenDate.TicksPerDay;
            Find.TickManager.DebugSetTicksGame(GenTicks.TicksGame + wait);
            yield return Frames(30);
            Check(GenLocalDate.HourOfDay(map) == GenLocalDate.HourOfDay(surface),
                $"The carried land shares its owner's local hour at {label} ({GenLocalDate.HourOfDay(map)} vs {GenLocalDate.HourOfDay(surface)}).");
            float glow = map.skyManager.CurSkyGlow;
            Check(lit ? glow > 0.8f : glow < 0.15f, $"The carried land's sky glow at {label} is {(lit ? "bright" : "dark")} ({glow:0.00}).");
            yield return Capture($"abc-f6-daylight-{phase}-{label}");
        }
        CameraJumper.TryJump(land.Owner);
    }

    private static Func<bool> Capture(string name)
    {
        string path = Path.Combine(GenFilePaths.SaveDataFolderPath, name + ".png");
        ScreenCapture.CaptureScreenshot(path);
        int deadline = Time.frameCount + 600;
        return () =>
        {
            if (Time.frameCount < deadline && !(File.Exists(path) && new FileInfo(path).Length > 0)) return false;
            Check(File.Exists(path) && new FileInfo(path).Length > 0, $"Captured {name}.");
            return true;
        };
    }

    private static IntVec3 FindOpenArea(Map map, IntVec3 near, int radius) =>
        GenRadial.RadialCellsAround(near, 20f, true).First(cell => CellRect.CenteredOn(cell, radius).Cells.All(spot =>
            spot.InBounds(map) && spot.Standable(map) && !spot.Fogged(map) && spot.GetFirstPawn(map) == null
            && spot.GetEdifice(map) == null && !spot.Roofed(map)));

    /// <summary>Starts a job the way the think tree does (not an ordered job) and reports whether the driver kept it.</summary>
    private static bool StartAutonomous(Pawn pawn, Job job)
    {
        pawn.jobs.StartJob(job, JobCondition.InterruptForced);
        return pawn.CurJob == job;
    }
}

public sealed partial class LiveLifecycleChecks
{
    /// <summary>Why JobGiver_GuCultivate might refuse, for failure messages.</summary>
    private static string CultivateDiagnosis(Pawn pawn)
    {
        var aperture = GuApertureActions.FindAperture(pawn);
        return $"interruption {Hediff_Aperture.InterruptionReason(pawn) ?? "none"}, danger {pawn.Map.dangerWatcher.DangerRating}, "
            + $"schedule {GuCultivationSchedule.AllowsCultivation(pawn)}, allowed {aperture?.AutonomousCultivationAllowed}, "
            + $"breakthrough {aperture?.HasUnresolvedBreakthrough}, nourish {aperture?.CanNourishWalls}/{aperture?.CanAdvanceMinorStage}, "
            + $"spot {JobGiver_GuCultivate.FindCultivationSpot(pawn)}";
    }
}
