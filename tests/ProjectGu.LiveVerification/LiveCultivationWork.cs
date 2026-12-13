using System.Security.Cryptography;
using System.Xml.Linq;
using ProjectGu;
using ProjectGu.Clan;
using ProjectGu.Springs;
using RimWorld;
using RimWorld.Planet;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static string CultivationWorkPawns => Path.Combine(GenFilePaths.SaveDataFolderPath, "cultivation-work-pawns.txt");
    private static string CultivationWorkOtherPriorities => Path.Combine(GenFilePaths.SaveDataFolderPath, "cultivation-work-other-priorities.txt");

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
        Report($"Fresh simple mode: awakened elder 3, {disciples.Count + workers.Count} mortals 0.");

        Pawn restricted = disciples[0];
        Pawn grown = disciples[1];
        Pawn passenger = workers[0];
        Pawn caravaner = workers[1];
        Pawn mortal = workers[2];
        Find.PlaySettings.useWorkPriorities = true;
        var stories = DefDatabase<BackstoryDef>.AllDefsListForReading;
        WorkTags growingTags = WorkTypeDefOf.Growing.workTags;
        grown.story.Childhood = stories.First(story => story.slot == BackstorySlot.Childhood && (story.workDisables & growingTags) == 0);
        grown.story.Adulthood = stories.First(story => story.slot == BackstorySlot.Adulthood && (story.workDisables & growingTags) == 0);
        foreach (var trait in grown.story.traits.allTraits.Where(trait => trait.GetDisabledWorkTypes().Contains(WorkTypeDefOf.Growing)).ToArray())
            grown.story.traits.RemoveTrait(trait);
        grown.Notify_DisabledWorkTypesChanged();
        Check(!grown.WorkTypeIsDisabled(WorkTypeDefOf.Growing), "The first disciple can Grow");
        grown.workSettings.SetPriority(WorkTypeDefOf.Growing, 2);
        passenger.workSettings.SetPriority(WorkTypeDefOf.Growing, 0);
        caravaner.workSettings.SetPriority(WorkTypeDefOf.Growing, 0);
        restricted.story.Adulthood = stories.First(story =>
            story.slot == BackstorySlot.Adulthood && (story.workDisables & growingTags) != 0);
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
        Report("Awakening assignments: Growing 2 copied to Cultivate 2, Growing-incapable cultivator initialized at 3.");
        var recruit = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        Check(!recruit.workSettings.WorkIsActive(GuCultivationWork.Type), "Generated player mortal starts with Cultivate off");
        recruit.SetFaction(Faction.OfAncients);
        recruit.SetFaction(Faction.OfPlayer);
        Check(!recruit.workSettings.WorkIsActive(GuCultivationWork.Type), "Native recruitment also leaves a mortal off");
        recruit.Destroy();

        Map home = Home;
        var entry = Pits(home).Single();
        EnterFixtureSpring(restricted, entry);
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
        // A later work type with a distinctive value exposes positional priority shifts on upgrade.
        var later = DefDatabase<WorkTypeDef>.GetNamed("GU_UndergroundHauling");
        Check(later.index > GuCultivationWork.Type.index && !grown.WorkTypeIsDisabled(later),
            "Underground hauling follows Cultivate in work type order and the first disciple can do it");
        grown.workSettings.SetPriority(later, 4);
        // The fixture work type stands in for a third-party mod loaded after Project GU.
        var laterMod = DefDatabase<WorkTypeDef>.GetNamed("GU_FixtureLaterModWork");
        Check(DefDatabase<WorkTypeDef>.AllDefsListForReading.All(def => def == laterMod || def.index < laterMod.index) &&
            !grown.WorkTypeIsDisabled(laterMod), "The later-mod fixture work type is last in work type order and the first disciple can do it");
        grown.workSettings.SetPriority(laterMod, 1);
        File.WriteAllLines(CultivationWorkOtherPriorities, DefDatabase<WorkTypeDef>.AllDefsListForReading
            .Where(def => def != GuCultivationWork.Type)
            .Select(def => $"{def.defName}={grown.workSettings.GetPriority(def)}"));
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

    private static List<string> ShiftedOtherPriorities(Pawn pawn) => File.ReadAllLines(CultivationWorkOtherPriorities)
        .Select(line => line.Split('='))
        .Where(pair => pawn.workSettings.GetPriority(DefDatabase<WorkTypeDef>.GetNamed(pair[0])) != int.Parse(pair[1]))
        .Select(pair => $"{pair[0]} {pawn.workSettings.GetPriority(DefDatabase<WorkTypeDef>.GetNamed(pair[0]))} expected {pair[1]}").ToList();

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
        var shifted = ShiftedOtherPriorities(pawns[0]);
        Check(shifted.Count == 0, $"Upgrade kept every other work priority in place, including the later-mod work type: {string.Join("; ", shifted)}");
        Check(pawns[0].workSettings.GetPriority(WorkTypeDefOf.Growing) == 2 &&
            pawns[1].WorkTypeIsDisabled(WorkTypeDefOf.Growing) && pawns[1].Map != Home &&
            pawns[3].GetCaravan() != null && PawnUtility.IsTravelingInTransportPodWorldObject(pawns[4]),
            "Upgrade covered Growing preservation, underground incapacity, caravan and transporter");
        Check(pawns.Where((_, index) => index != 2).All(pawn =>
            Cultivators.FindCultivator(pawn)?.CultivationWorkInitialized == true),
            "Each upgraded cultivator recorded its one-time assignment");
        Report($"Migrated surface, Growing-disabled underground, mortal, caravan and transporter priorities: {string.Join(", ", actual)}.");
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
        var reshifted = ShiftedOtherPriorities(pawns[0]);
        Check(reshifted.Count == 0, $"Reloading the migrated save did not shift any other work priority again: {string.Join("; ", reshifted)}");
        var saved = XDocument.Load(Path.Combine(GenFilePaths.SaveDataFolderPath, "Saves", SaveName + ".rws"));
        Check((bool?)saved.Descendants("guCultivationWorkMigrated").Single() == true,
            "The saved migration-complete flag is present");
        pawns[0].workSettings.EnableAndInitialize();
        pawns[1].workSettings.EnableAndInitialize();
        Check(pawns[0].workSettings.GetPriority(GuCultivationWork.Type) == 0 &&
            pawns[1].workSettings.GetPriority(GuCultivationWork.Type) == 1,
            "Native work-initialization resets preserve both player choices");
        Report($"Fresh-process priorities after manual 0 and 1, including the off-map pawns: {string.Join(", ", actual)}.");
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

        // The historical save predates GU_Cultivation, so its positional priority lists are one entry
        // short. Every other work type must load with the value the old build saved for it.
        var raw = XDocument.Load(Path.Combine(GenFilePaths.SaveDataFolderPath, "Saves", "autostart.rws"))
            .Descendants("workSettings")
            .Where(node => node.Parent?.Element("id") != null && node.Element("priorities")?.Element("vals") != null)
            .ToDictionary(node => node.Parent.Element("id").Value,
                node => node.Element("priorities").Element("vals").Elements("li").Select(li => int.Parse(li.Value)).ToArray());
        int cultivation = GuCultivationWork.Type.index;
        var mismatches = new List<string>();
        int compared = 0;
        foreach (var pawn in colonists)
        {
            if (!raw.TryGetValue(pawn.ThingID, out var saved)) continue;
            Check(saved.Length == DefDatabase<WorkTypeDef>.DefCount - 1,
                $"{pawn.LabelShort}'s historical priority list lacks exactly the Cultivate slot ({saved.Length} entries)");
            compared++;
            foreach (var def in DefDatabase<WorkTypeDef>.AllDefsListForReading.Where(def => def != GuCultivationWork.Type))
            {
                int expected = pawn.WorkTypeIsDisabled(def) ? 0 : saved[def.index > cultivation ? def.index - 1 : def.index];
                if (pawn.workSettings.GetPriority(def) != expected)
                    mismatches.Add($"{pawn.LabelShort} {def.defName} {pawn.workSettings.GetPriority(def)} expected {expected}");
            }
        }
        Check(compared == colonists.Length && mismatches.Count == 0,
            $"Historical upgrade kept every other saved work priority for {compared}/{colonists.Length} colonists: {string.Join("; ", mismatches)}");
        var laterMod = DefDatabase<WorkTypeDef>.GetNamed("GU_FixtureLaterModWork");
        Report($"Historical save: all non-Cultivate priorities match the old save for {compared} colonists, " +
            $"including later-mod work ({string.Join(", ", colonists.Select(pawn => pawn.workSettings.GetPriority(laterMod)))}) " +
            $"and underground hauling ({string.Join(", ", colonists.Select(pawn => pawn.workSettings.GetPriority(DefDatabase<WorkTypeDef>.GetNamed("GU_UndergroundHauling"))))}).");
    }
}
