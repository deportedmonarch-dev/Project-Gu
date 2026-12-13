using System.Security.Cryptography;
using System.Xml.Linq;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Springs;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static string CultivationWorkPawns => Path.Combine(GenFilePaths.SaveDataFolderPath, "cultivation-work-pawns.txt");

    private static void PrepareCultivationWorkMigration()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        TickUntil(() => FoundingDone, 600, "Clan founding opened the elder's aperture");
        var elder = Clan(GuClanRole.Elder).Single();
        var disciples = Clan(GuClanRole.Disciple);
        var workers = Clan(GuClanRole.MortalWorker);
        Check(elder.workSettings.GetPriority(GuCultivationWork.Type) == 3 &&
            disciples.Concat(workers).All(pawn => !pawn.workSettings.WorkIsActive(GuCultivationWork.Type)),
            "Fresh simple mode enabled Cultivate for the awakened elder only");

        Pawn grown = disciples.First(pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing));
        Pawn restricted = disciples.Single(pawn => pawn != grown);
        Pawn passenger = workers[0];
        Pawn caravaner = workers[1];
        Pawn mortal = workers[2];
        Find.PlaySettings.useWorkPriorities = true;
        grown.workSettings.SetPriority(WorkTypeDefOf.Growing, 2);
        restricted.story.Adulthood = DefDatabase<BackstoryDef>.AllDefsListForReading.First(story =>
            story.slot == BackstorySlot.Adulthood && (story.workDisables & WorkTypeDefOf.Growing.workTags) != 0);
        restricted.Notify_DisabledWorkTypesChanged();
        Check(restricted.WorkTypeIsDisabled(WorkTypeDefOf.Growing) && !restricted.WorkTypeIsDisabled(GuCultivationWork.Type),
            "The second disciple is permanently incapable of Growing and capable of Cultivate");
        foreach (Pawn pawn in new[] { grown, restricted, passenger, caravaner })
        {
            Cultivators.GetOrCreate(pawn).LatentAptitude = 72;
            Check(Cultivators.TryAwaken(pawn, out string reason), $"Awakened fixture colonist {pawn.LabelShort}. {reason}");
        }
        Check(grown.workSettings.GetPriority(GuCultivationWork.Type) == 2 &&
            restricted.workSettings.GetPriority(GuCultivationWork.Type) == 3,
            "Awakening assigned the original Growing priority and the Growing-disabled default immediately");
        var recruit = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        Check(!recruit.workSettings.WorkIsActive(GuCultivationWork.Type), "Generated player mortal starts with Cultivate off");
        recruit.SetFaction(Faction.OfAncients);
        recruit.SetFaction(Faction.OfPlayer);
        Check(!recruit.workSettings.WorkIsActive(GuCultivationWork.Type), "Native recruitment also leaves a mortal off");
        recruit.Destroy();

        Map home = Home;
        var entry = Pits(home).Single();
        TransferToFixture(restricted, home, entry.Position + East);
        Check(JobDriver_GuPocketProbeTravel.TryTravel(restricted, entry, out string failure), failure);
        caravaner.DeSpawn();
        CaravanMaker.MakeCaravan(new[] { caravaner }, Faction.OfPlayer, home.Tile, addToWorldPawnsIfNotAlready: true);
        if (passenger.Spawned) passenger.DeSpawn();
        var flight = (TravellingTransporters)WorldObjectMaker.MakeWorldObject(WorldObjectDefOf.TravellingTransporters);
        flight.Tile = home.Tile;
        flight.destinationTile = home.Tile;
        flight.SetFaction(Faction.OfPlayer);
        Find.WorldObjects.Add(flight);
        var pod = new ActiveTransporterInfo();
        Check(pod.innerContainer.TryAdd(passenger), "Placed the awakened passenger in a native travelling transporter");
        flight.AddTransporter(pod, justLeftTheMap: true);
        File.WriteAllLines(CultivationWorkPawns, new[] { grown, restricted, mortal, caravaner, passenger }
            .Select(pawn => pawn.GetUniqueLoadID()));
        GameDataSaveLoader.SaveGame("cultivation-work-before-migration");
        var source = Path.Combine(GenFilePaths.SaveDataFolderPath, "Saves", "cultivation-work-before-migration.rws");
        var save = XDocument.Load(source);
        foreach (var flag in save.Descendants().Where(node =>
                     node.Name.LocalName is "guCultivationWorkMigrated" or "cultivationWorkInitialized").ToList())
            flag.Remove();
        int removed = 0;
        foreach (var priorities in save.Descendants("workSettings").Elements("priorities").Elements("vals"))
        {
            var values = priorities.Elements("li").ToArray();
            if (values.Length <= GuCultivationWork.Type.index) continue;
            values[GuCultivationWork.Type.index].Remove();
            removed++;
        }
        Check(removed >= 6, $"Removed the Cultivate slot from {removed} native priority lists in the generated upgrade copy");
        string oldSave = Path.Combine(GenFilePaths.SaveDataFolderPath, "Saves", SaveName + ".rws");
        save.Save(oldSave);
        Report($"Pre-work-type fixture SHA-256 {Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(oldSave)))}.");
    }

    private static Pawn[] WorkMigrationPawns()
    {
        var pawns = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive;
        return File.ReadAllLines(CultivationWorkPawns)
            .Select(id => pawns.Single(pawn => pawn.GetUniqueLoadID() == id)).ToArray();
    }

    private static void VerifyCultivationWorkUpgrade()
    {
        DisableFixtureAutosave();
        var pawns = WorkMigrationPawns();
        var actual = pawns.Select(pawn => pawn.workSettings.GetPriority(GuCultivationWork.Type)).ToArray();
        Check(actual.SequenceEqual(new[] { 2, 3, 0, 3, 3 }),
            $"Upgrade gave Cultivate priorities 2, 3, 0, 3, 3. Actual {string.Join(", ", actual)}");
        Check(pawns[0].workSettings.GetPriority(WorkTypeDefOf.Growing) == 2 &&
            pawns[1].WorkTypeIsDisabled(WorkTypeDefOf.Growing) && pawns[1].Map != Home &&
            pawns[3].GetCaravan() != null && PawnUtility.IsTravelingInTransportPodWorldObject(pawns[4]),
            "Upgrade covered Growing preservation, underground incapacity, caravan and transporter");
        Check(pawns.Where((_, index) => index != 2).All(pawn =>
            Cultivators.FindCultivator(pawn)?.CultivationWorkInitialized == true),
            "Each upgraded cultivator recorded its one-time assignment");
        pawns[0].workSettings.SetPriority(GuCultivationWork.Type, 0);
        pawns[1].workSettings.SetPriority(GuCultivationWork.Type, 1);
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyCultivationWorkPersistence()
    {
        DisableFixtureAutosave();
        var pawns = WorkMigrationPawns();
        Check(pawns[3].GetCaravan() != null && PawnUtility.IsTravelingInTransportPodWorldObject(pawns[4]),
            "Caravan and transporter placements survived the second reload");
        TickUntil(() => Now % 600 == 0, 600);
        var actual = pawns.Select(pawn => pawn.workSettings.GetPriority(GuCultivationWork.Type)).ToArray();
        Check(actual.SequenceEqual(new[] { 0, 1, 0, 3, 3 }), $"Fresh process retained manual priorities. Actual {string.Join(", ", actual)}");
        var saved = XDocument.Load(Path.Combine(GenFilePaths.SaveDataFolderPath, "Saves", SaveName + ".rws"));
        Check((bool?)saved.Descendants("guCultivationWorkMigrated").Single() == true,
            "The saved migration-complete flag is present");
        pawns[0].workSettings.EnableAndInitialize();
        pawns[1].workSettings.EnableAndInitialize();
        Check(pawns[0].workSettings.GetPriority(GuCultivationWork.Type) == 0 &&
            pawns[1].workSettings.GetPriority(GuCultivationWork.Type) == 1,
            "Native work-initialization resets preserve both player choices");
    }

    private static void VerifyHistoricalCultivationWork()
    {
        DisableFixtureAutosave();
        var colonists = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction
            .Where(pawn => pawn.IsColonist && pawn.workSettings is { Initialized: true }).ToArray();
        var eligible = colonists.Where(pawn => Apertures(pawn).Count != 0 && !pawn.WorkTypeIsDisabled(GuCultivationWork.Type)).ToArray();
        Check(eligible.Length > 0 && eligible.All(pawn => pawn.workSettings.WorkIsActive(GuCultivationWork.Type)),
            "Historical save enabled Cultivate for existing awakened colonists");
        var mortals = colonists.Where(pawn => Apertures(pawn).Count == 0).ToArray();
        Check(mortals.Length > 0 && mortals.All(pawn => !pawn.workSettings.WorkIsActive(GuCultivationWork.Type)),
            "Historical save kept mortals off");
        Report($"Historical save: {eligible.Length} eligible active cultivators, {mortals.Length} mortals off.");
    }
}
