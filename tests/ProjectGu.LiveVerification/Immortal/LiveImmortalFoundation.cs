using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using ProjectGu.Immortal;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private const string ImmortalFoundationFlag = "-guimmortalfoundation=";
    private static readonly string ImmortalFoundationStage = Environment.GetCommandLineArgs()
        .FirstOrDefault(arg => arg.StartsWith(ImmortalFoundationFlag, StringComparison.Ordinal))?[ImmortalFoundationFlag.Length..];

    private sealed record LandSnapshot(string Id, string Owner, int Seed, GuImmortalGrade Grade, double Condition,
        GuImmortalClock Clock, GuImmortalRepresentation Representation, GuImmortalPlacementKind Placement,
        string Address, int? NativeMapId, string TerrainHash, int Steel, bool OwnerDead, bool OwnerWorld);

    private static string ImmortalFoundationCensus => Path.Combine(GenFilePaths.SaveDataFolderPath, "immortal-foundation.json");

    private static IGuImmortalEnvironments ImmortalDirectory => Current.Game.components.OfType<IGuImmortalEnvironments>().Single();

    private bool TryRunImmortalFoundation()
    {
        switch (ImmortalFoundationStage)
        {
            case null: return false;
            case "prepare": Run(PrepareImmortalFoundation, "foundation"); break;
            case "reload": Run(VerifyImmortalFoundationReload, "foundation-reload"); break;
            case "legacy": Run(VerifyOldImmortalFoundationSave, "foundation-legacy"); break;
            case "environment": Run(PrepareImmortalEnvironment, "environment"); break;
            case "environment-reload": Run(VerifyImmortalEnvironmentReload, "environment-reload"); break;
            case "environment-visual": immortalEnvironmentVisual = ImmortalEnvironmentVisual().GetEnumerator(); break;
            case "environment-retracted": Run(VerifyImmortalRetractionReload, "environment-retracted"); break;
            case "economy": Run(PrepareImmortalEconomy, "economy"); break;
            case "economy-reload": Run(VerifyImmortalEconomyReload, "economy-reload"); break;
            case "economy-visual": immortalEnvironmentVisual = ImmortalEconomyVisual().GetEnumerator(); break;
            case "economy-legacy-prepare": Run(PrepareLegacyImmortalEconomy, "economy-legacy-prepare"); break;
            case "economy-legacy-reload": Run(VerifyLegacyImmortalEconomy, "economy-legacy-reload"); break;
            case "daylight": Run(PrepareImmortalDaylight, "daylight"); break;
            case "daylight-reload": Run(VerifyImmortalDaylightReload, "daylight-reload"); break;
            case "daylight-visual": immortalEnvironmentVisual = ImmortalDaylightVisual().GetEnumerator(); break;
            case "death": Run(PrepareImmortalDeath, "death"); break;
            case "death-reload": Run(VerifyImmortalDeathReload, "death-reload"); break;
            case "death-visual": immortalEnvironmentVisual = ImmortalDeathVisual().GetEnumerator(); break;
            case "readiness-visual": immortalEnvironmentVisual = ImmortalReadinessVisual().GetEnumerator(); break;
            case "ascension-prepare": immortalEnvironmentVisual = PrepareAscensionLifecycle().GetEnumerator(); break;
            case "ascension-prepare-headless": immortalEnvironmentVisual = PrepareAscensionLifecycle(rendered: false).GetEnumerator(); break;
            case "ascension-shattering-reload": Run(ContinueAscensionShattering, "ascension-shattering-reload"); break;
            case "ascension-balancing-reload": Run(ContinueAscensionBalancing, "ascension-balancing-reload"); break;
            case "ascension-pending-reload": Run(VerifyPendingAscension, "ascension-pending-reload"); break;
            case "ascension-success-low": immortalEnvironmentVisual = PrepareSuccessfulAscension(GuImmortalGrade.Low).GetEnumerator(); break;
            case "ascension-success-medium": immortalEnvironmentVisual = PrepareSuccessfulAscension(GuImmortalGrade.Medium, rendered: true).GetEnumerator(); break;
            case "ascension-success-medium-headless": immortalEnvironmentVisual = PrepareSuccessfulAscension(GuImmortalGrade.Medium).GetEnumerator(); break;
            case "ascension-success-high": immortalEnvironmentVisual = PrepareSuccessfulAscension(GuImmortalGrade.High).GetEnumerator(); break;
            case "ascension-success-resume": Run(ResumePreparedAscension, "ascension-success-resume"); break;
            case "ascension-feeding": immortalEnvironmentVisual = AscendWithFeedingOff().GetEnumerator(); break;
            case "ascension-feeding-reload": Run(VerifyAscendedFeedingReload, "ascension-feeding-reload"); break;
            case "ascension-feeding-legacy": Run(VerifyImmortalFeedingMigration, "ascension-feeding-legacy"); break;
            case "ascension-success-reload": Run(VerifySuccessfulAscensionReload, "ascension-success-reload"); break;
            case "ascension-land-legacy": Run(VerifyPreAscensionLandReload, "ascension-land-legacy"); break;
            case "ascension-failure-visual": immortalEnvironmentVisual = PrepareFailedAscension("moderate", rendered: true).GetEnumerator(); break;
            case "ascension-failure-reload": Run(VerifyFailedAscensionReload, "ascension-failure-reload"); break;
            case "ascension-failure-moderate":
            case "ascension-failure-catastrophe":
            case "ascension-failure-death":
            case "ascension-failure-damage":
            case "ascension-failure-mental":
                immortalEnvironmentVisual = PrepareFailedAscension(ImmortalFoundationStage["ascension-failure-".Length..]).GetEnumerator();
                break;
            case "usability": immortalEnvironmentVisual = ImmortalUsability().GetEnumerator(); break;
            case "usability-visual": immortalEnvironmentVisual = ImmortalUsability(visualOnly: true).GetEnumerator(); break;
            case "usability-reload": immortalEnvironmentVisual = ImmortalUsabilityReload().GetEnumerator(); break;
            case "integration-abc": immortalEnvironmentVisual = IntegrationAbcAscension().GetEnumerator(); break;
            case "integration-abc-reload": Run(IntegrationAbcReload, "integration-abc-reload"); break;
            case "abc-corrections": immortalEnvironmentVisual = AbcCorrections().GetEnumerator(); break;
            case "abc-corrections-reload": immortalEnvironmentVisual = AbcCorrectionsReload().GetEnumerator(); break;
            case "abc14-abilities": immortalEnvironmentVisual = Abc14Abilities().GetEnumerator(); break;
            case "abc14-abilities-reload": immortalEnvironmentVisual = Abc14AbilitiesReload().GetEnumerator(); break;
            case "abc-techprint": immortalEnvironmentVisual = AbcTechprint().GetEnumerator(); break;
            case "abc-techprint-book": Run(AbcTechprintBookReload, "abc-techprint-book"); break;
            case "abc-techprint-studied": Run(AbcTechprintStudiedReload, "abc-techprint-studied"); break;
            case "abc-ecology": immortalEnvironmentVisual = AbcEcology().GetEnumerator(); break;
            case "abc-ecology-reload": Run(AbcEcologyReload, "abc-ecology-reload"); break;
            case "owner-test-save": immortalEnvironmentVisual = PrepareOwnerTestSave().GetEnumerator(); break;
            case "owner-test-reload": Run(VerifyOwnerTestSave, "owner-test-reload"); break;
            default:
                Run(() => throw new ArgumentException($"Unknown immortal foundation stage {ImmortalFoundationStage}."), "foundation");
                break;
        }
        return true;
    }

    private static void PrepareImmortalFoundation()
    {
        var home = Find.CurrentMap;
        var owners = home.mapPawns.FreeColonistsSpawned.Take(3).ToList();
        while (owners.Count < 3)
        {
            var owner = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
            var cell = home.AllCells.First(cell => cell.Standable(home) && cell.GetFirstPawn(home) == null);
            GenSpawn.Spawn(owner, cell, home);
            owners.Add(owner);
        }

        var lands = new List<IGuImmortalEnvironment>();
        var underground = GuUndergroundAddressLayer.Resolve(Find.WorldGrid, create: true);
        var undergroundAddress = underground.AvailableAddress();
        var undergroundParent = (GuUndergroundLevelParent)WorldObjectMaker.MakeWorldObject(
            DefDatabase<WorldObjectDef>.GetNamed("GU_UndergroundLevel"));
        undergroundParent.LevelId = "foundation-underground-fixture";
        undergroundParent.Tile = undergroundAddress;
        Find.WorldObjects.Add(undergroundParent);
        for (int i = 0; i < owners.Count; i++)
        {
            var pawn = owners[i];
            var formation = new GuImmortalFormation(1007 + i, GuImmortalGrade.Low, 0.95, 1.25);
            Check(ImmortalDirectory.TryCreate(pawn, formation, out var land, out var reason), reason);
            Check(!ImmortalDirectory.TryCreate(pawn, formation, out _, out reason) && !string.IsNullOrEmpty(reason),
                "Duplicate ownership is refused with a reason.");
            Check(ImmortalDirectory.FindOwnedBy(pawn)?.Id == land.Id && pawn.Map == home && Find.CurrentMap == home,
                "Giving an environment preserves the owner's position and the current view.");
            Check(land.Placement.Kind == GuImmortalPlacementKind.Carried && land.OpenEntrances.Count == 0,
                "A new land is carried with all entrances closed, independently of loading.");
            if (i < 2)
            {
                Check(land.Representation == GuImmortalRepresentation.Loaded && land.Address.HasValue,
                    "The first two lands use the default loaded allowance.");
                var map = Current.Game.FindMap(land.Address.Value);
                Check(map != null && map != home && map.Parent.Map == map, "The hidden native parent owns one map.");
                var steel = ThingMaker.MakeThing(ThingDefOf.Steel);
                steel.stackCount = 17 + i;
                GenSpawn.Spawn(steel, map.Center, map);
            }
            else
                Check(land.Representation == GuImmortalRepresentation.Abstract && !land.Address.HasValue,
                    "The third owner's record has no native address or map.");
            lands.Add(land);
        }

        VerifyImmortalPoolIsolation(lands);
        owners[1].DeSpawn();
        Find.WorldPawns.PassToWorld(owners[1]);
        Check(Find.WorldPawns.ForcefullyKeptPawns.Contains(owners[1]), "World custody retains the off-map owner.");

        var census = lands.Select(SnapshotLand).ToArray();
        Check(census[0].Address != census[1].Address && census[0].TerrainHash != census[1].TerrainHash,
            "The native addresses are distinct and different seeds produce different terrain.");
        File.WriteAllText(ImmortalFoundationCensus, JsonSerializer.Serialize(census));
        DebugSettings.enableStoryteller = false;
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyImmortalFoundationReload()
    {
        var before = JsonSerializer.Deserialize<LandSnapshot[]>(File.ReadAllText(ImmortalFoundationCensus));
        foreach (var original in before)
        {
            var land = ImmortalDirectory.Find(new GuImmortalEnvironmentId(original.Id));
            Check(land != null && SnapshotLand(land) == original,
                $"Land {original.Id} preserves its identity, owner, representation, address, terrain and goods.");
            Check(ImmortalDirectory.FindOwnedBy(land.Owner)?.Id == land.Id
                && (!land.Owner.Spawned || land.Owner.Map.Tile.Layer.IsRootSurface),
                "The restored owner remains outside and resolves to the same land.");
        }
        VerifyImmortalPoolIsolation(before.Select(row => ImmortalDirectory.Find(new GuImmortalEnvironmentId(row.Id))).ToArray());
    }

    private static void VerifyImmortalPoolIsolation(IReadOnlyList<IGuImmortalEnvironment> lands)
    {
        var underground = GuUndergroundAddressLayer.Resolve(Find.WorldGrid, create: false);
        var occupied = Find.WorldObjects.MapParents.OfType<GuUndergroundLevelParent>()
            .Single(parent => parent.LevelId == "foundation-underground-fixture");
        var allocator = new GuImmortalAddressAllocator();
        var immortal = GuImmortalAddressAllocator.ResolveLayer(create: false);
        foreach (var land in lands.Where(land => land.Address.HasValue))
        {
            var address = land.Address.Value;
            Check(!underground.Owns(address) && underground.AvailableAddress() != address && immortal.Owns(address),
                "The existing allocator cannot select a blessed land's address.");
            Check(allocator.TryClaim(land.Id, out var retry, out _) && retry == address && retry != occupied.Tile,
                "Replaying a claim preserves the address and never selects the underground parent.");
        }
        Check(!immortal.Owns(occupied.Tile) && immortal.AvailableAddress() != occupied.Tile,
            "The immortal allocator cannot select an underground parent's address.");
    }

    private static void VerifyOldImmortalFoundationSave()
    {
        Check(GuImmortalEnvironments.Instance.Records.Count == 0 && GuImmortalEnvironments.Instance.LoadedAllowance == 2,
            "An old save initializes an empty blessed land component with the default allowance.");
        var source = XDocument.Load(GenFilePaths.FilePathForSavedGame(SaveName));
        var worldObjects = source.Descendants("worldObjects").SelectMany(parent => parent.Elements("li"));
        var caverns = worldObjects.Where(row => (string)row.Element("def") == "GU_UndergroundLevel");
        var expected = caverns.ToDictionary(row => (string)row.Element("guLevelId"), row => (string)row.Element("tile"));
        var actual = Find.WorldObjects.MapParents.OfType<GuUndergroundLevelParent>()
            .ToDictionary(parent => parent.LevelId, parent => parent.Tile.ToString());
        Check(expected.Count > 0 && expected.Count == actual.Count
            && expected.All(pair => actual.GetValueOrDefault(pair.Key) == pair.Value),
            "Every legacy cavern remains at its original saved address.");
        Check(!Log.Messages.Any(message => message.type == LogMessageType.Error && message.text.Contains("guImmortal", StringComparison.OrdinalIgnoreCase)),
            "The new component introduces no load errors in old saves.");
    }

    private static LandSnapshot SnapshotLand(IGuImmortalEnvironment land)
    {
        var map = land.Address.HasValue ? Current.Game.FindMap(land.Address.Value) : null;
        var terrain = map == null ? null : string.Join("\n", map.AllCells.Select(cell => map.terrainGrid.TerrainAt(cell).defName));
        return new LandSnapshot(land.Id.Value, land.Owner.GetUniqueLoadID(), land.Seed, land.Grade, land.Condition,
            land.Clock, land.Representation, land.Placement.Kind, land.Address?.ToString(), map?.uniqueID,
            terrain == null ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(terrain))),
            map?.listerThings.ThingsOfDef(ThingDefOf.Steel).Sum(thing => thing.stackCount) ?? 0,
            land.Owner.Dead, land.Owner.IsWorldPawn());
    }
}
