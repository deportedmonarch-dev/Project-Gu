using System.Diagnostics;
using System.Text;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Domain;
using ProjectGu.Springs;
using ProjectGu.Sustenance;
using ProjectGu.Underground;
using RimWorld;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static bool Qa01LongRun => GenCommandLine.CommandLineArgPassed("guqa01longrun");

    private static void ExerciseQa01LongRun()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        TickUntil(() => FoundingDone, 600, "Clan founding opened the elder's aperture");

        var registry = IndividualRegistry;
        var home = Home;
        var entry = Pits(home).Single();
        var elder = Clan(GuClanRole.Elder).Single();
        var disciple = Clan(GuClanRole.Disciple).First();
        var worker = Clan(GuClanRole.MortalWorker).First(p => !p.WorkTypeIsDisabled(WorkTypeDefOf.PlantCutting)
            && !p.WorkTypeIsDisabled(WorkTypeDefOf.Hauling));

        EnterFixtureSpring(disciple, entry);
        Cultivators.GetOrCreate(disciple).LatentAptitude = 72;
        Check(Cultivators.TryAwaken(disciple, out string awakenReason), $"Disciple awakened: {awakenReason}");
        Map springMap = disciple.Map;
        var spring = springMap.listerThings.AllThings.Select(t => t.TryGetComp<CompGuSpiritSpring>()).First(c => c != null);

        if (worker.Map != springMap)
            TransferToFixture(worker, springMap, EmptyCargoCell(springMap, spring.parent.Position, null, 5));

        Find.PlaySettings.useWorkPriorities = true;
        foreach (var pawn in PawnsFinder.AllMaps_FreeColonistsSpawned)
        {
            if (pawn.workSettings == null) continue;
            foreach (var wt in new[] { WorkTypeDefOf.Hauling, WorkTypeDefOf.PlantCutting, GuCultivationWork.Type, GuPassageHauling.WorkType })
            {
                if (wt != null && !pawn.WorkTypeIsDisabled(wt))
                    pawn.workSettings.SetPriority(wt, 2);
            }
        }

        var orchidDef = DefDatabase<ThingDef>.GetNamed("GU_MoonOrchid");
        if (springMap.listerThings.ThingsOfDef(orchidDef).Count == 0)
        {
            var orchidCell = GenRadial.RadialCellsAround(spring.parent.Position, 5f, false)
                .First(c => c.InBounds(springMap) && spring.HabitatContains(c) && c.Standable(springMap) && !c.GetTerrain(springMap).IsWater);
            orchidCell.GetPlant(springMap)?.Destroy();
            springMap.terrainGrid.SetTerrain(orchidCell, DefDatabase<TerrainDef>.GetNamed("GU_PrimevalQiRichSoil"));
            var orchid = (Plant)GenSpawn.Spawn(orchidDef, orchidCell, springMap);
            orchid.Growth = 1f;
        }
        if (spring.Resource?.Nourishment != null)
            spring.Resource.Nourishment.GuYue = 100;

        string species = CompGuSpiritSpring.ManagedMoonlight;
        for (int i = 0; i < 2; i++)
        {
            var wild = springMap.mapPawns.AllPawnsSpawned.OfType<Pawn_GuWildProjection>()
                .FirstOrDefault(p => registry.Resolve(p)?.SpeciesDefName == species);
            if (wild == null)
            {
                var cell = GenRadial.RadialCellsAround(spring.parent.Position, 5f, false)
                    .First(c => c.InBounds(springMap) && spring.HabitatContains(c) && GuIndividualRegistry.CanPlaceDormant(springMap, c, null));
                Check(GuIndividualRegistry.TryPrepareMaterializationRequest(spring, species, "qa01-founder-" + i, out var request),
                    "Prepared founder materialization request");
                Check(registry.TryMaterializeCohort(spring, request, springMap, cell, out var natural, out string drawFailure), drawFailure);
                wild = (Pawn_GuWildProjection)registry.ProjectionOf(natural);
            }
            Check(wild != null, $"Wild founder {i} projection is non-null");
            var founderRecord = registry.Resolve(wild);
            Check(founderRecord != null, $"Founder {i} record resolved");
            worker.Position = GenAdjFast.AdjacentCellsCardinal(wild.Position)
                .First(c => GuIndividualRegistry.CanPlaceDormant(springMap, c, null));
            Check(registry.TryCaptureWild(wild, wild.GuRevision, worker, wild.Position, out var founder, out string captureFailure),
                $"Captured founder {i}: {captureFailure}");
            OrderFounder(worker, spring, founder, founderRecord);
        }

        TickUntil(() => spring.ManagedBroodFor(species) != null, 6000, "Moonlight Gu brood established at spring");
        var brood = spring.ManagedBroodFor(species);
        brood.Reserve = 2;
        var large = SpawnManagedFurniture<Building_GuStorageBowl>("GU_LargeStorageBowl", springMap, spring.parent.Position);
        var pillar = SpawnManagedFurniture<Building_GuFeedingPillar>("GU_FeedingPillar", springMap, large.Position);
        var petals = DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidPetals");
        FixtureStack(petals, 80, springMap, EmptyCargoCell(springMap, pillar.Position, null, 4));
        Report("Setup complete; starting Day 0..30 sampling.");

        var sb = new StringBuilder();
        sb.AppendLine("day | tick | tps | save_bytes | records | habitat_members | mature | juvenile | debits | ecology_localities | surface_wild | spring_wild | errors");

        int errorBaseline = Log.Messages.Count(m => m.type == LogMessageType.Error);

        void Sample(int day, double tps)
        {
            string saveName = $"qa01-day{day:D2}";
            GameDataSaveLoader.SaveGame(saveName);
            string savePath = Path.Combine(GenFilePaths.SaveDataFolderPath, "Saves", saveName + ".rws");
            long saveBytes = File.Exists(savePath) ? new FileInfo(savePath).Length : -1;

            int records = registry.Records.Count;
            int habitatMembers = registry.HabitatMembers(spring.HabitatId).Count();
            int mature = brood?.Offspring.MatureCount ?? 0;
            int juvenile = brood?.Offspring.JuvenileCount ?? 0;
            long debits = brood?.Offspring.ReceiptDebits ?? 0;
            long ecoBlack = GuSurfaceEcology.Instance.LocalityAt(home, "GU_BlackBoarGu")?.Cohort.TotalCount ?? 0;
            long ecoWhite = GuSurfaceEcology.Instance.LocalityAt(home, "GU_WhiteBoarGu")?.Cohort.TotalCount ?? 0;
            long ecoStone = GuSurfaceEcology.Instance.LocalityAt(home, "GU_StoneSkinGu")?.Cohort.TotalCount ?? 0;
            long ecoTotal = ecoBlack + ecoWhite + ecoStone;
            int surfaceWild = home.mapPawns.AllPawnsSpawned.OfType<Pawn_GuWildProjection>().Count();
            int springWild = springMap.mapPawns.AllPawnsSpawned.OfType<Pawn_GuWildProjection>().Count();
            int errors = Log.Messages.Count(m => m.type == LogMessageType.Error) - errorBaseline;

            string line = $"{day} | {Now} | {tps:F1} | {saveBytes} | {records} | {habitatMembers} | {mature} | {juvenile} | {debits} | {ecoTotal} | {surfaceWild} | {springWild} | {errors}";
            sb.AppendLine(line);
            Report($"Day {day:D2}: {line}");
        }

        Sample(0, 0.0);

        const int ticksPer5Days = 5 * GenDate.TicksPerDay;
        for (int day = 5; day <= 30; day += 5)
        {
            var sw = Stopwatch.StartNew();
            for (int t = 0; t < ticksPer5Days; t++)
            {
                if (t % 2500 == 0)
                {
                    foreach (var p in PawnsFinder.AllMaps_FreeColonistsSpawned)
                    {
                        if (p.needs?.food != null) p.needs.food.CurLevelPercentage = 1f;
                        if (p.needs?.rest != null) p.needs.rest.CurLevelPercentage = 1f;
                    }
                }
                Find.TickManager.DoSingleTick();
            }
            sw.Stop();
            double tps = ticksPer5Days / sw.Elapsed.TotalSeconds;
            Sample(day, tps);
        }

        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "qa01-longrun-metrics.txt"), sb.ToString());
        int totalErrors = Log.Messages.Count(m => m.type == LogMessageType.Error) - errorBaseline;
        Check(totalErrors == 0, $"Zero red errors during 30-day run (observed {totalErrors})");
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyQa01LongRunReload()
    {
        int errorBaseline = Log.Messages.Count(m => m.type == LogMessageType.Error);
        var registry = IndividualRegistry;
        int recordsBefore = registry.Records.Count;
        for (int t = 0; t < 900; t++) Find.TickManager.DoSingleTick();
        int recordsAfter = registry.Records.Count;
        int errors = Log.Messages.Count(m => m.type == LogMessageType.Error) - errorBaseline;
        Check(recordsBefore == recordsAfter, $"Registry count conserved across 900-tick reload ({recordsBefore} == {recordsAfter})");
        Check(errors == 0, $"Zero red errors on Day 30 reload (observed {errors})");
        Report($"Day 30 reload: records={recordsAfter}, errors={errors}");
    }
}
