using System.Text.Json;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Domain;
using ProjectGu.Springs;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private static bool SpringCultivationFixture => GenCommandLine.CommandLineArgPassed("guspringcultivation");
    private static bool MeasureSpringBaseline => Environment.GetEnvironmentVariable("PROJECTGU_5B_BASELINE") == "1";
    private static string SpringCultivationState => Path.Combine(GenFilePaths.SaveDataFolderPath, "spring-cultivation.json");
    private static ThingDef MoonlightManual => DefDatabase<ThingDef>.GetNamed("GU_AncestralMoonlightManual");
    private static RecipeDef NourishBasic => DefDatabase<RecipeDef>.GetNamed("GU_NourishSpring");
    private static RecipeDef NourishGuYue => DefDatabase<RecipeDef>.GetNamed("GU_NourishSpringGuYue");
    private sealed record SpringCultivationSnapshot(string CultivatorId, int Basic, int GuYue, int Stones, int Pulse);

    private static void ExerciseSpringCultivation()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        Check(Find.Scenario == ClanQuickStart.Def.scenario, "Gu Yue started from the actual clan scenario");
        var home = Home;
        var elder = Clan(GuClanRole.Elder).Single();
        var cultivator = MeasureSpringBaseline
            ? new[] { elder }.Concat(Clan(GuClanRole.Disciple)).First(pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing))
            : Clan(GuClanRole.Disciple).First();
        var techprintDef = GuYueTechprint.Techprint;
        Check(ModsConfig.RoyaltyActive == (techprintDef != null), $"The manual techprint exists exactly when Royalty is active ({techprintDef?.defName ?? "none"})");
        var techprint = techprintDef == null ? null : home.listerThings.ThingsOfDef(techprintDef).Single();
        Check(home.listerThings.ThingsOfDef(MoonlightManual).Count == 0, "The scenario no longer supplies the old book form of the manual ("
            + string.Join("; ", home.listerThings.ThingsOfDef(MoonlightManual).Select(book => $"{book.Position} held by {book.ParentHolder?.GetType().Name ?? "map"} faction {book.Faction?.Name ?? "none"} forbidden {book.IsForbidden(Faction.OfPlayer)} spawned tick {book.TickSpawned}")) + ")");
        var reader = home.mapPawns.FreeColonistsSpawned.First(pawn => !StatDefOf.ResearchSpeed.Worker.IsDisabledFor(pawn)
            && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Research));
        int seeds = home.listerThings.ThingsOfDef(DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidSeeds")).Sum(thing => thing.stackCount);
        Check(seeds == 6, "The scenario supplied six Moon Orchid seeds alongside the manual");
        TickUntil(() => FoundingDone, 600, "The scenario founded the clan and opened the elder's aperture");
        var foundation = DefDatabase<ResearchProjectDef>.GetNamed("GU_SpringCultivation");
        var guYue = GuMoonlightStudy.Research;
        var bench = (Building)GenSpawn.Spawn(ThingMaker.MakeThing(
            DefDatabase<ThingDef>.GetNamed("SimpleResearchBench"), ThingDefOf.WoodLog),
            GenRadial.RadialCellsAround(reader.Position, 10f, false).First(cell =>
                GenAdj.OccupiedRect(cell, Rot4.North, new IntVec2(3, 1)).Cells.All(c => c.InBounds(home) &&
                    c.Standable(home) && c.GetThingList(home).Count == 0) && (cell + IntVec3.South).Standable(home)), home);
        bench.SetFaction(Faction.OfPlayer);
        Current.Game.playSettings.useWorkPriorities = true;
        reader.workSettings.SetPriority(WorkTypeDefOf.Research, 1);
        DebugSettings.fastResearch = true;
        Find.ResearchManager.SetCurrentProject(foundation);
        TickUntil(() => foundation.IsFinished, 12000, "Native autonomous colony research completed the foundation");
        if (techprint != null)
        {
            // ABC-1: an ordinary native techprint. Research needs it applied; the native apply job consumes it at a bench.
            Check(guYue.TechprintCount == 1 && !guYue.TechprintRequirementMet && !guYue.CanStartNow && !NourishGuYue.AvailableNow,
                "Foundation alone does not unlock specialized research or the bill: Gu Yue cultivation needs its techprint applied");
            Check(techprint.LabelNoCount.Contains("ancestral Moonlight manual") && techprint.def.graphicData.texPath.Contains("MoonlightManual")
                && !techprint.def.tradeTags.NotNullAndContains(ThingDefGenerator_Techprints.Tag),
                $"The techprint carries the manual's name and artwork and no generic distribution tag ({techprint.LabelNoCount}, {techprint.def.graphicData.texPath})");
            Check(guYue.heldByFactionCategoryTags.SequenceEqual(new[] { "GU_GuYueAncestral" }) && guYue.techprintCommonality == 0f
                && !Find.FactionManager.AllFactions.Any(faction => faction.def.categoryTag == "GU_GuYueAncestral"),
                "No faction holds the manual and random techprint rewards cannot pick it");
            reader.needs.food.CurLevelPercentage = 1f;
            reader.needs.rest.CurLevelPercentage = 1f;
            reader.jobs.StopAll();
            // Research just finished: anyone still at the bench steps away so the native order can reserve it.
            foreach (var user in home.mapPawns.FreeColonistsSpawned.Where(p => p != reader && p.CurJob?.targetA.Thing == bench)) user.jobs.StopAll();
            AllowLikePlayer(techprint);
            var apply = techprint.TryGetComp<CompTechprint>().CompFloatMenuOptions(reader).Single();
            Check(apply.action != null && apply.Label.Contains("ancestral Moonlight manual"), $"Right-clicking the manual offers the native apply order ({apply.Label})");
            apply.action();
            Check(reader.CurJobDef == JobDefOf.ApplyTechprint, $"The reader took the native apply-techprint job ({reader.CurJobDef?.defName}; bench reservable {reader.CanReserve(bench)}, reachable {reader.CanReach(bench, PathEndMode.InteractionCell, Danger.Some)}, reserved by {home.reservationManager.FirstRespectedReserver(bench, reader)?.LabelShort}, techprint reserved by {home.reservationManager.FirstRespectedReserver(techprint, reader)?.LabelShort})");
            TickUntil(() => guYue.TechprintRequirementMet && techprint.Destroyed, 6000, "Applying the techprint at the bench consumed it and met the research's techprint requirement");
            Check(guYue.TechprintsApplied == 1 && guYue.CanStartNow, "Gu Yue cultivation can now be researched");
        }
        else
        {
            // ABC-8: without Royalty, Gu Yue cultivation is ordinary research.
            Check(guYue.TechprintCount == 0 && guYue.CanStartNow && !NourishGuYue.AvailableNow,
                "Without Royalty, Gu Yue cultivation is ordinary research once the foundation is done");
        }
        Find.ResearchManager.SetCurrentProject(guYue);
        TickUntil(() => guYue.IsFinished, 12000, "Native research completed the specialized Gu Yue method");
        DebugSettings.fastResearch = false;

        var entry = Pits(home).Single();
        EnterFixtureSpring(cultivator, entry);
        var map = cultivator.Map;
        if (ManagedProductionFixture)
        {
            TransferToFixture(cultivator, home, EmptyCargoCell(home, entry.Position, null, 4));
            Current.Game.CurrentMap = home;
            Check(map.mapPawns.FreeColonistsSpawnedCount == 0, "The spring map had no player pawns before viewing");
            entry.GetGizmos().OfType<Command_Action>().Single(command => command.defaultLabel == "View spirit spring").action();
            Check(Find.CurrentMap == map && cultivator.Map == home,
                "The entrance command focused the existing spring without sending a pawn");
            TransferToFixture(cultivator, map, EmptyCargoCell(map, SpringOn(map).parent.Position, null, 5));
        }
        map.fogGrid.ClearAllFog();
        Current.Game.CurrentMap = map;
        var spring = SpringOn(map);
        var table = (Building_GuSpiritSpring)spring.parent;
        if (MeasureSpringBaseline)
        {
            foreach (Map origin in new[] { map, home })
            {
                Current.Game.CurrentMap = origin;
                var globe = (MainButtonWorker_ToggleWorld)MainButtonDefOf.World.Worker;
                globe.resetViewNextTime = true;
                globe.Activate();
                Log.Message($"[5B baseline] World from {origin.Tile}: expected={home.Tile}, selected={Find.WorldInterface.SelectedTile}, layer={PlanetLayer.Selected?.Def.defName}, zoom={Find.WorldCameraDriver.AltitudePercent:F3}");
                try { ((Command_Action)WorldGizmoUtility.GetJumpToGizmo()).action(); }
                catch (NullReferenceException error) { Log.Message($"[5B baseline] Jump menu: {error}"); }
                if (Find.WindowStack.WindowOfType<FloatMenu>() is { } menu) menu.Close(false);
                globe.Activate();
            }
            Current.Game.CurrentMap = map;
        }
        else VerifySpringNavigation(home, map);
        if (cultivator != elder)
        {
            if (!MeasureSpringBaseline) InterruptAwakening(cultivator, spring);
            Order(cultivator, table, "Attempt awakening at spirit spring");
            TickUntil(() => Apertures(cultivator).Count > 0, 3500, "The disciple awakened naturally");
        }
        var aperture = Apertures(cultivator).Single();
        var basicBill = (Bill_GuSpringNourishment)NourishBasic.MakeNewBill();
        var guYueBill = (Bill_GuSpringNourishment)NourishGuYue.MakeNewBill();
        table.BillStack.AddBill(basicBill);
        table.BillStack.AddBill(guYueBill);
        if (MeasureSpringBaseline) SetOnlyHaulingWork(cultivator, WorkTypeDefOf.Growing);
        else AssignCultivationWithoutGrowing(cultivator);
        cultivator.needs.food.CurLevelPercentage = 1f;
        cultivator.needs.rest.CurLevelPercentage = 1f;
        int stones = spring.Reserve;
        spring.ProductionDeadline = Now + 60000;
        spring.Resource.NextFloraTick = Now + 60000;
        var orchidDef = DefDatabase<ThingDef>.GetNamed("GU_MoonOrchid");
        var grassDef = DefDatabase<ThingDef>.GetNamed("GU_SpiritGrass");
        Check(orchidDef.plant.neverBlightable && grassDef.plant.neverBlightable, "Both native plant Defs prevent ordinary blight");
        if (MeasureSpringBaseline)
        {
            SetEssence(aperture, aperture.MaxEssence);
            MeasureUnmodifiedHabitat(spring, table, grassDef, orchidDef);
            Find.ResearchManager.FinishProject(DefDatabase<ResearchProjectDef>.GetNamed("GU_GuFeeding"), doCompletionLetter: false);
            GameDataSaveLoader.SaveGame(SaveName);
            return;
        }
        var orchids = map.listerThings.ThingsOfDef(orchidDef).OfType<Plant>().ToArray();
        var orchidCells = orchids.Select(orchid => orchid.Position).ToArray();
        foreach (var orchid in orchids) orchid.Destroy();
        var grassPlants = map.listerThings.ThingsOfDef(grassDef).OfType<Plant>().ToArray();
        var grass = grassPlants.First();
        grass.HitPoints = grass.MaxHitPoints - 12;
        grassPlants.Skip(1).First(plant => grassPlants.Any(source => source != plant &&
            source.Position.DistanceToSquared(plant.Position) <= 9 && source.Growth >= 0.65f)).Destroy();
        int grassBefore = map.listerThings.ThingsOfDef(grassDef).Count;
        SetEssence(aperture, aperture.MaxEssence);
        float before = aperture.Essence;
        TickUntil(() => cultivator.CurJob?.bill == basicBill, 5000,
            $"Cultivator {cultivator.LabelShort} autonomously selected a native basic bill");
        TickUntil(() => spring.BasicNourishment > 0, 3500, "The basic bill filled the persistent reserve");
        Check(spring.Resource.Nourishment.NextPulse > Now && spring.BasicNourishment == 10 &&
            grass.HitPoints > grass.MaxHitPoints - 12 && map.listerThings.ThingsOfDef(grassDef).Count > grassBefore,
            "The first bill paid from its reserve to heal grass and establish a new patch before the scheduled pulse");
        Report($"Basic bill completion: reserve {spring.BasicNourishment}, grass {grassBefore} to " +
            $"{map.listerThings.ThingsOfDef(grassDef).Count} patches, damaged grass {grass.MaxHitPoints - 12} to {grass.HitPoints} HP.");
        float payment = before - aperture.Essence;
        Check(payment <= 3.001f && payment >= 2.999f - aperture.RegenerationPerHour / 10f && basicBill.repeatCount == 0,
            $"A completed bill spent three personal primeval essence, net {payment:F2} after any recovery on the completion tick");
        TickUntil(() => spring.GuYueNourishment > 0, 5000, "The cultivator completed a specialized bill after manual removal");
        int firstPulse = spring.Resource.Nourishment.NextPulse;
        TickUntil(() => spring.Resource.Nourishment.NextPulse != firstPulse, 5500, "A nourishment pulse dissipated and tended vegetation");
        Check(spring.BasicNourishment < 12 && spring.GuYueNourishment < 12 &&
            map.listerThings.ThingsOfDef(orchidDef).Count == 0 && spring.Reserve == stones,
            "Nourishment dissipates without creating unintroduced Orchids or restoring primeval stones");
        int grassAfter = map.listerThings.ThingsOfDef(grassDef).Count;
        Check(grass.HitPoints > grass.MaxHitPoints - 12 && grassAfter > grassBefore,
            $"Basic nourishment healed grass ({grass.HitPoints}/{grass.MaxHitPoints}) and replenished it ({grassBefore} to {grassAfter} patches)");
        var footprint = table.OccupiedRect();
        var approach = GuSpringCavernLayout.MakeDryApproach(spring.Resource.Approach, footprint);
        var planting = orchidCells.SelectMany(source => GenRadial.RadialCellsAround(source, 4.5f, false)
            .Where(cell => cell.InBounds(map) && spring.HabitatContains(cell) && !footprint.ExpandedBy(1).Contains(cell) &&
                !approach.Contains(cell) && cell.Standable(map) && !cell.GetTerrain(map).IsWater &&
                Math.Max(Math.Abs(cell.x - source.x), Math.Abs(cell.z - source.z)) >= 3 &&
                cell.GetThingList(map).All(thing => thing is Plant && thing.def == grassDef))
            .Select(cell => (Source: source, Destination: cell))).First();
        planting.Destination.GetPlant(map)?.Destroy();
        map.terrainGrid.SetTerrain(planting.Destination, DefDatabase<TerrainDef>.GetNamed("GU_PrimevalQiRichSoil"));
        var introduced = (Plant)GenSpawn.Spawn(orchidDef, planting.Source, map);
        introduced.Growth = 0.75f;
        guYueBill.repeatMode = BillRepeatModeDefOf.Forever;
        TickUntil(() => map.listerThings.ThingsOfDef(orchidDef).Count > 1, 11000,
            "The introduced Moon Orchid spread under the specialized bill");
        Check(introduced.Growth > 0.75f && map.listerThings.ThingsOfDef(orchidDef).All(thing =>
            spring.HabitatContains(thing.Position) && GuFloraGrowth.SuitableGround(
                orchidDef.GetCompProperties<CompProperties_GuSpiritFlora>(), thing.Position,
                cell => cell.InBounds(map) ? cell.GetTerrain(map) : null)),
            "The host plant grew and every new Orchid occupied suitable habitat");
        Check(spring.Reserve == stones, "Nourishment never changed the finite primeval reserve");
        File.WriteAllText(SpringCultivationState, JsonSerializer.Serialize(Snapshot(spring, cultivator)));
        if (ManagedProductionFixture) ExerciseManagedProduction(spring);
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void EnterFixtureSpring(Pawn traveler, Building_GuPocketProbeEndpoint entry)
    {
        var home = entry.Map;
        var approach = GenAdjFast.AdjacentCellsCardinal(entry.Position).First(cell =>
            JobDriver_GuPocketProbeTravel.CanLand(home, cell, traveler));
        foreach (var blocker in entry.Position.GetThingList(home).OfType<Pawn>().Where(pawn => pawn != traveler).ToArray())
            TransferToFixture(blocker, home, EmptyCargoCell(home, entry.Position, null, 2));
        TransferToFixture(traveler, home, approach);
        bool entered = JobDriver_GuPocketProbeTravel.TryTravel(traveler, entry, out string failure);
        if (!entered && GuPocketProbeComponent.TryGetIndependentEndpoint(entry, out var site, out _))
        {
            foreach (var end in site.Endpoints.Where(end => end.Anchor?.Spawned == true))
            {
                var endpoint = end.Anchor;
                var occupants = endpoint.Position.GetThingList(endpoint.Map).OfType<Pawn>().Select(pawn => pawn.LabelShort);
                Report($"Passage at {endpoint.Map.Tile} {endpoint.Position}, standable {endpoint.Position.Standable(endpoint.Map)}, " +
                    $"fogged {endpoint.Position.Fogged(endpoint.Map)}, pawns {string.Join(", ", occupants)}.");
            }
        }
        Check(entered, $"Cultivator entered the spring cavern from standable approach {approach}. {failure}");
    }

    private static void VerifySpringResearchExistingSave()
    {
        DisableFixtureAutosave();
        var storage = DefDatabase<ResearchProjectDef>.GetNamed("GU_GuStorage");
        var feeding = DefDatabase<ResearchProjectDef>.GetNamed("GU_GuFeeding");
        Check(storage.prerequisites.NullOrEmpty() && feeding.prerequisites.SequenceEqual(new[] { storage }),
            "Storage is independent and the feeding pillar depends on storage alone");
        Check(storage.IsFinished && feeding.IsFinished && GuMoonlightStudy.Research.IsFinished &&
            DefDatabase<ResearchProjectDef>.GetNamed("GU_SpringCultivation").IsFinished,
            "The fresh process kept all four research completions from the baseline save");
    }

    private static void AssignCultivationWithoutGrowing(Pawn pawn)
    {
        var previous = pawn.story.Adulthood;
        pawn.story.Adulthood = DefDatabase<BackstoryDef>.AllDefsListForReading.First(story =>
            story.slot == BackstorySlot.Adulthood && (story.workDisables & WorkTypeDefOf.Growing.workTags) != 0);
        pawn.Notify_DisabledWorkTypesChanged();
        var cultivation = DefDatabase<WorkTypeDef>.GetNamed("GU_Cultivation");
        Check(pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing) && !pawn.WorkTypeIsDisabled(cultivation),
            $"{pawn.LabelShort} can cultivate despite a native Growing work restriction");
        SetOnlyHaulingWork(pawn, cultivation);
        if (!ManagedProductionFixture) return;
        // The managed production fixture also exercises ordinary crop harvesting later.
        pawn.story.Adulthood = previous;
        pawn.Notify_DisabledWorkTypesChanged();
    }

    private static void InterruptAwakening(Pawn cultivator, CompGuSpiritSpring spring)
    {
        int hope = spring.HopeGuAvailable;
        var record = Cultivators.GetOrCreate(cultivator);
        int originalAptitude = record.LatentAptitude;
        var origin = cultivator.Position;
        var lower = ObserveInterruptedWalk(25);
        var higher = ObserveInterruptedWalk(90);
        record.LatentAptitude = originalAptitude;
        Check(higher.DistanceSquared > lower.DistanceSquared && higher.Duration > lower.Duration,
            $"The A-grade route extends the D-grade walk ({lower.DistanceSquared} to {higher.DistanceSquared} cells squared) and duration ({lower.Duration} to {higher.Duration} ticks)");
        Report($"Interrupted awakening kept aptitude and Hope Gu. D/A distance squared {lower.DistanceSquared}/{higher.DistanceSquared}, " +
            $"ceremony {lower.Duration}/{higher.Duration} ticks.");

        (int DistanceSquared, int Duration) ObserveInterruptedWalk(int aptitude)
        {
            cultivator.Position = origin;
            record.LatentAptitude = aptitude;
            Order(cultivator, spring.parent, "Attempt awakening at spirit spring");
            TickUntil(() => cultivator.jobs.curDriver?.CurToilString == "WalkIntoSpiritSpring", 2500,
                "Awakening began its timed walk at the spring");
            var start = cultivator.Position;
            int distance = start.DistanceToSquared(cultivator.CurJob.targetB.Cell);
            int duration = HarmonyLib.Traverse.Create(cultivator.jobs.curDriver).Field("ceremonyDuration").GetValue<int>();
            TickUntil(() => cultivator.Position != start, 250, "The pawn moved while the awakening was in progress");
            cultivator.jobs.EndCurrentJob(JobCondition.InterruptForced, false);
            Check(record.State == AwakeningState.Unattempted && record.LatentAptitude == aptitude &&
                spring.HopeGuAvailable == hope && Apertures(cultivator).Count == 0,
                "Interrupting an awakening walk retains its aptitude and consumes neither Hope Gu nor the attempt");
            return (distance, duration);
        }
    }

    private static void VerifySpringNavigation(Map surface, Map spring)
    {
        var globe = (MainButtonWorker_ToggleWorld)MainButtonDefOf.World.Worker;
        foreach (Map origin in new[] { surface, spring })
        {
            Current.Game.CurrentMap = origin;
            globe.Activate();
            Check(Find.WorldInterface.SelectedTile == surface.Tile && PlanetLayer.Selected == surface.Tile.Layer &&
                Find.WorldCameraDriver.AltitudePercent < 0.1f, $"The globe from {origin.Tile} centers at native zoom on {surface.Tile}");
            ((Command_Action)WorldGizmoUtility.GetJumpToGizmo()).action();
            var menu = Find.WindowStack.WindowOfType<FloatMenu>();
            Check(menu != null, "The native Jump to locations menu opened");
            var options = (List<FloatMenuOption>)HarmonyLib.AccessTools.Field(typeof(FloatMenu), "options").GetValue(menu);
            var springOption = options.Single(option => option.Label == spring.Parent.LabelCap.ToString());
            menu.Close(false);
            springOption.action();
            Check(Find.WorldInterface.SelectedTile == surface.Tile && PlanetLayer.Selected == surface.Tile.Layer,
                "The spring jump target resolves to the associated surface location");
            Report($"Globe and spring jump from {origin.Tile}: surface {surface.Tile}, zoom {Find.WorldCameraDriver.AltitudePercent:F3}.");
            globe.Activate();
            Check(!WorldRendererUtility.WorldSelected && Find.CurrentMap == origin, "Closing the globe preserves the local map");
        }
        Current.Game.CurrentMap = spring;
    }

    private static void MeasureUnmodifiedHabitat(CompGuSpiritSpring spring, Thing table, ThingDef grass, ThingDef orchid)
    {
        var map = table.Map;
        var sample = CellRect.CenteredOn(table.Position, spring.AmbientHabitatRadius).ClipInsideMap(map);
        var footprint = table.OccupiedRect();
        var approach = GuSpringCavernLayout.MakeDryApproach(spring.Resource.Approach, footprint);
        var ecology = map.GetComponent<GuEcologyMapComponent>();
        var canPlant = HarmonyLib.AccessTools.Method(typeof(CompGuSpiritSpring), "CanPlant")
            .CreateDelegate<Func<Map, IntVec3, ThingDef, CellRect, HashSet<IntVec3>, bool>>();
        int originalTick = Now;
        foreach (var def in new[] { grass, orchid })
        {
            var flora = def.GetCompProperties<CompProperties_GuSpiritFlora>();
            int spacing = Math.Clamp(flora.minimumSpacing - 1, 0, 4);
            float spreadRadius = Math.Max(3f, spacing + 2.5f);
            var cells = sample.Cells.Where(cell => !footprint.ExpandedBy(1).Contains(cell) && !approach.Contains(cell) &&
                GuFloraGrowth.SuitableGround(flora, cell, c => c.InBounds(map) ? c.GetTerrain(map) : null)).ToArray();
            var sources = map.listerThings.ThingsOfDef(def).OfType<Plant>().Where(plant =>
                plant.Growth >= 0.65f && !plant.Blighted && ecology.HabitatOwnerAt(plant.Position, def) == spring &&
                GuFloraGrowth.SuitableGround(flora, plant.Position, c => c.InBounds(map) ? c.GetTerrain(map) : null)).ToArray();
            var candidates = cells.Where(cell => !cell.Fogged(map) && ecology.HabitatOwnerAt(cell, def) == spring &&
                canPlant(map, cell, def, footprint, approach) &&
                !CellRect.CenteredOn(cell, spacing).ClipInsideMap(map).Cells.Any(neighbor => neighbor.GetPlant(map)?.def == def)).ToHashSet();
            int eligible = sources.SelectMany(source => GenRadial.RadialCellsAround(source.Position, spreadRadius, false))
                .Where(candidates.Contains).Distinct().Count();
            Log.Message($"[5B baseline] {def.defName}: {cells.Length} suitable terrain cells, {sources.Length} mature sources, {candidates.Count} spaced unoccupied cells, {eligible} within spread range ({spreadRadius:F1}); one establishment per 5000-tick pulse");
        }
        LogState();
        TickUntil(() => spring.BasicNourishment > 0, 12000, "The baseline basic bill completed");
        LogState();
        TickUntil(() => spring.GuYueNourishment > 0, 12000, "The baseline specialized bill completed");
        LogState();
        for (int pulse = 0; pulse < 4; pulse++)
        {
            int deadline = spring.Resource.Nourishment.NextPulse;
            if (deadline < 0) break;
            TickUntil(() => spring.Resource.Nourishment.NextPulse != deadline, 5100);
            LogState();
        }
        void LogState()
        {
            string Plants(ThingDef def)
            {
                var population = map.listerThings.ThingsOfDef(def).OfType<Plant>().ToArray();
                return $"{def.defName} patches={population.Length} growth={population.Sum(plant => plant.Growth):F2} hp={population.Sum(plant => plant.HitPoints)}";
            }
            Log.Message($"[5B baseline] +{Now - originalTick} ticks reserve={spring.BasicNourishment}/{spring.GuYueNourishment}, {Plants(grass)}, {Plants(orchid)}");
        }
    }

    private static SpringCultivationSnapshot Snapshot(CompGuSpiritSpring spring, Pawn cultivator) =>
        new(cultivator.ThingID, spring.BasicNourishment, spring.GuYueNourishment, spring.Reserve, spring.Resource.Nourishment.NextPulse);

    private static Pawn SpringWorker(SpringCultivationSnapshot snapshot) =>
        PawnsFinder.AllMaps_FreeColonistsSpawned.Single(pawn => pawn.ThingID == snapshot.CultivatorId);

    private static void VerifySpringCultivationReload()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        if (MeasureSpringBaseline)
        {
            Check(GuMoonlightStudy.Research.IsFinished && DefDatabase<ResearchProjectDef>.GetNamed("GU_GuFeeding").IsFinished,
                "The baseline research fixture loaded in a fresh process");
            return;
        }
        var saved = JsonSerializer.Deserialize<SpringCultivationSnapshot>(File.ReadAllText(SpringCultivationState));
        var cultivator = SpringWorker(saved);
        Check(GuSpringTravel.TryDestination(Pits(Home).Single(), true, out var below), "The saved entrance still links to the spring");
        var spring = SpringOn(below.Map);
        VerifySpringNavigation(Home, below.Map);
        var table = (Building_GuSpiritSpring)spring.parent;
        Check(Snapshot(spring, cultivator) == saved && GuMoonlightStudy.Research.IsFinished &&
            (!ModsConfig.RoyaltyActive || GuMoonlightStudy.Research.TechprintRequirementMet) &&
            Find.Maps.All(map => map.listerThings.ThingsOfDef(MoonlightManual).Count == 0 && (GuYueTechprint.Techprint == null || map.listerThings.ThingsOfDef(GuYueTechprint.Techprint).Count == 0)),
            "Fresh process retained exact spring reserves, scheduled dissipation and research with the applied techprint");
        var bill = table.BillStack.Bills.OfType<Bill_GuSpringNourishment>().Single(b => b.recipe == NourishGuYue);
        Check(bill.repeatMode == BillRepeatModeDefOf.Forever, "The native repeat bill survived the fresh process");
        var home = Home;
        var entrance = Pits(home).Single();
        if (cultivator.Map != home)
            TransferToFixture(cultivator, home, EmptyCargoCell(home, entrance.Position, null, 4));
        for (int hour = 0; hour < 24; hour++) cultivator.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
        foreach (var other in PawnsFinder.AllMaps_FreeColonistsSpawned.Where(pawn => pawn != cultivator
            && pawn.workSettings?.Initialized == true && !pawn.WorkTypeIsDisabled(GuCultivationWork.Type)))
            other.workSettings.SetPriority(GuCultivationWork.Type, 0);
        AwaitCultivationBill(cultivator, bill);
        Check(cultivator.Map == below.Map, "The surface cultivator reached the spring autonomously after reload");
        int before = spring.GuYueNourishment;
        TickUntil(() => spring.GuYueNourishment > before, 3500, "Specialized production replenished its reserve after reload");
    }

    private static void AwaitCultivationBill(Pawn cultivator, Bill bill)
    {
        const int MaintenanceWindow = 65000;
        TickUntil(() => bill.ShouldDoNow() || cultivator.CurJob?.bill == bill, MaintenanceWindow,
            "Dissipation and habitat work brought the reserve back to its maintenance threshold");
        cultivator.needs.food.CurLevelPercentage = 1f;
        cultivator.needs.rest.CurLevelPercentage = 1f;
        if (cultivator.CurJob?.bill != bill) cultivator.jobs.StopAll();
        TickUntil(() => cultivator.CurJob?.bill == bill, 6000, "Autonomous specialized work resumed without the manual");
    }

    private static void VerifySpringCultivationUpgrade()
    {
        var spring = SpringOn(Find.Maps.Single(GuPocketSiteDef.IsSpringCavern));
        Check(spring.parent is Building_GuSpiritSpring table && table.BillStack.Count == 0,
            $"The saved {spring.parent.GetType().Name} has an empty native bill stack after migration");
        Check(spring.BasicNourishment == 0 && spring.GuYueNourishment == 0,
            "The migrated spring starts with empty nourishment reserves");
        VerifySpringDiversityLegacy();
    }

    private static IEnumerator<Func<bool>> springCultivationVisual;

    private static void UpdateSpringCultivationVisual()
    {
        if (springCultivationVisual == null) return;
        try
        {
            if (springCultivationVisual.Current?.Invoke() == false || springCultivationVisual.MoveNext()) return;
            Report("PASS visual");
        }
        catch (Exception error) { Report($"FAIL visual {error}"); }
        springCultivationVisual = null;
        Application.Quit();
    }

    private static IEnumerable<Func<bool>> SpringCultivationVisual()
    {
        Find.TickManager.Pause();
        var saved = JsonSerializer.Deserialize<SpringCultivationSnapshot>(File.ReadAllText(SpringCultivationState));
        var cultivator = SpringWorker(saved);
        var map = Find.Maps.Single(GuPocketSiteDef.IsSpringCavern);
        var spring = SpringOn(map);
        var globe = (MainButtonWorker_ToggleWorld)MainButtonDefOf.World.Worker;
        foreach (var origin in new[] { Home, map })
        {
            Current.Game.CurrentMap = origin;
            globe.Activate();
            Check(WorldRendererUtility.WorldSelected, "The visual fixture opened the globe before recording it");
            foreach (var step in CaptureSpringScreen(origin == map ? "5b-globe-spring" : "5b-globe-surface"))
                yield return step;
            ((Command_Action)WorldGizmoUtility.GetJumpToGizmo()).action();
            foreach (var step in CaptureSpringScreen(origin == map ? "5b-jump-menu-spring" : "5b-jump-menu-surface"))
                yield return step;
            Find.WindowStack.WindowOfType<FloatMenu>().Close(false);
            globe.Activate();
        }

        Current.Game.CurrentMap = map;
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Research);
        ((MainTabWindow_Research)MainButtonDefOf.Research.TabWindow).Select(GuMoonlightStudy.Research);
        foreach (var step in CaptureSpringScreen("5b-research-manual")) yield return step;
        Find.MainTabsRoot.EscapeCurrentTab(playSound: false);

        var disciple = Clan(GuClanRole.Disciple).First(pawn => Cultivators.GetOrCreate(pawn).State == AwakeningState.Unattempted);
        TransferToFixture(disciple, map, EmptyCargoCell(map, spring.parent.Position, null, 4));
        Order(disciple, spring.parent, "Attempt awakening at spirit spring");
        TickUntil(() => disciple.jobs.curDriver?.CurToilString == "WalkIntoSpiritSpring", 2800,
            "Rendered awakening reached the spring approach");
        var initialCell = disciple.Position;
        TickUntil(() => disciple.Position != initialCell, 250, "The disciple walked during the ceremony");
        Find.CameraDriver.SetRootPosAndSize(spring.PoolFocalCell.ToVector3Shifted(), 13f);
        foreach (var step in CaptureSpringScreen("5b-awakening-walk")) yield return step;
        disciple.jobs.EndCurrentJob(JobCondition.InterruptForced, false);

        Find.CameraDriver.SetRootPosAndSize(spring.parent.DrawPos, 13f);
        Find.Selector.ClearSelection();
        Find.Selector.Select(spring.parent);
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Inspect);
        ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).OpenTabType = typeof(ITab_Bills);
        yield return Frames(30);
        var bill = ((Building_GuSpiritSpring)spring.parent).BillStack.Bills.Single(b => b.recipe == NourishGuYue);
        AwaitCultivationBill(cultivator, bill);
        TickUntil(() => cultivator.CurJob?.bill == bill && cultivator.jobs.curDriver.CurToilString == "DoRecipeWork",
            4000, "Rendering the spring during native nourishment work");
        TickUntil(() => spring.parent.IsHashIntervalTick(90), 90);
        ((Building_GuSpiritSpring)spring.parent).DrawNourishmentEffect(cultivator);
        foreach (var step in CaptureSpringScreen("spring-cultivation-visual", settleFrames: 3))
            yield return step;
        foreach (var step in ManualArtVisual()) yield return step;
    }

    private static IEnumerable<Func<bool>> CaptureSpringScreen(string name, int settleFrames = 24, bool requireOutput = false)
    {
        yield return Frames(settleFrames);
        var file = Path.Combine(GenFilePaths.SaveDataFolderPath, name + ".png");
        ScreenCapture.CaptureScreenshot(file);
        if (requireOutput || GenCommandLine.CommandLineArgPassed("guspringcultivationvisual")
            || GenCommandLine.CommandLineArgPassed("gumanagedproductionvisual")
            || Environment.GetEnvironmentVariable("PROJECTGU_WAIT_FOR_SCREENSHOTS") == "1")
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            int nextRequestFrame = Time.frameCount + 60;
            yield return () =>
            {
                if (File.Exists(file) && new FileInfo(file).Length > 0) return true;
                Check(timer.Elapsed < TimeSpan.FromSeconds(30), $"The renderer wrote {file}");
                if (Time.frameCount >= nextRequestFrame)
                {
                    ScreenCapture.CaptureScreenshot(file);
                    nextRequestFrame = Time.frameCount + 60;
                }
                return false;
            };
            yield break;
        }
        // Waylith queues the screenshot. The runner checks the files after the process exits.
        yield return Frames(12);
    }
}
