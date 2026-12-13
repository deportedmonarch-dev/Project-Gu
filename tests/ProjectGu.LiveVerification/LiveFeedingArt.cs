using System.Text.Json;
using HarmonyLib;
using LudeonTK;
using ProjectGu;
using ProjectGu.Domain;
using ProjectGu.Sustenance;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

public sealed partial class LiveLifecycleChecks
{
    private sealed record FurnitureGu(string Id, int Revision, int X, int Z, int Hunger, int Meals);
    private sealed record FurnitureBowl(string Id, FurnitureGu[] Contents);
    private sealed record FurnitureSnapshot(FurnitureBowl[] Bowls, string Altar, int Petals);
    private static string FeedingArtState => Path.Combine(GenFilePaths.SaveDataFolderPath, "feeding-art.json");
    private static Vector3 furnitureMousePosition;

    private static IEnumerable<Func<bool>> FeedingArtVisual()
    {
        DisableFixtureAutosave();
        Find.TickManager.Pause();
        Prefs.DevMode = true;
        Map map = Home;
        Current.Game.CurrentMap = map;
        map.fogGrid.ClearAllFog();
        Find.Selector.ClearSelection();
        // Frames are evidence only if nothing covers the scene. Close a log window left over from
        // loading, then fail on any error the fixture itself logs (the log auto-opens on errors and
        // draws even in screenshot mode).
        Find.WindowStack.TryRemove(typeof(EditWindow_Log), doCloseSound: false);
        EditWindow_Log.wantsToOpen = false;
        var priorErrors = ErrorTally();

        // The display area must not contain things the map cannot destroy (geysers, the spring pit
        // entrance): destroying them logs an error, and leaving them would put them under furniture.
        IntVec3 center = GenRadial.RadialCellsAround(map.Center, 40f, useCenter: true)
            .FirstOrDefault(candidate => FixtureArea(candidate).ExpandedBy(1).FullyContainedWithin(CellRect.WholeMap(map).ContractedBy(2))
                && !FixtureArea(candidate).Cells.Any(cell => cell.GetThingList(map).Any(thing => !thing.def.destroyable)));
        Check(center.IsValid && center != IntVec3.Zero, "Found a furniture display area free of non-destroyable things");
        Report($"Furniture display centre {center} (map centre {map.Center}).");
        CellRect display = FixtureArea(center);
        var soil = DefDatabase<TerrainDef>.GetNamed("Soil");
        foreach (IntVec3 cell in display.Cells)
        {
            foreach (Thing thing in cell.GetThingList(map).ToArray())
                if (thing.Spawned && thing is not Pawn && thing.def.destroyable) thing.Destroy();
            map.roofGrid.SetRoof(cell, null);
            map.terrainGrid.SetTerrain(cell, soil);
        }

        var empty = (Building_GuStorageBowl)Furniture("GU_SmallStorageBowl", -7, 2);
        var small = (Building_GuStorageBowl)Furniture("GU_SmallStorageBowl", -6, 2);
        var single = (Building_GuStorageBowl)Furniture("GU_LargeStorageBowl", -4, 2);
        var four = (Building_GuStorageBowl)Furniture("GU_LargeStorageBowl", -1, 2);
        var ten = (Building_GuStorageBowl)Furniture("GU_LargeStorageBowl", 2, 2);
        var full = (Building_GuStorageBowl)Furniture("GU_LargeStorageBowl", 5, 2);
        var mixed = (Building_GuStorageBowl)Furniture("GU_LargeStorageBowl", 1, -3);
        var altar = (Building_GuFeedingPillar)Furniture("GU_FeedingPillar", 5, -1);
        var shelf = (Building_Storage)Furniture("Shelf", -5, -3, ThingDefOf.WoodLog);
        Furniture("Table2x2c", -7, -4, ThingDefOf.WoodLog);
        Furniture("PlantPot", -2, -3, ThingDefOf.WoodLog);
        Furniture("TorchLamp", -4, 4);
        Furniture("TorchLamp", 1, 4);
        Furniture("TorchLamp", 6, 4);
        Furniture("TorchLamp", 3, -2);

        // Moonlight Gu is not a development species, so dormant forms come from native capture by an
        // adjacent colonist, as in the FR-01b and managed production fixtures.
        Pawn captor = map.mapPawns.FreeColonistsSpawned.First(pawn => !pawn.Downed);
        captor.jobs.StopAll();
        SetOnlyHaulingWork(captor, WorkTypeDefOf.Hauling);
        var hauled = CaptureGu();
        var hauledRecord = IndividualRegistry.Resolve(hauled);
        IntVec3 shelfCell = shelf.AllSlotCells().First();
        OrderHaul(hauled, small.Position);
        Check(Building_GuStorageBowl.TryGetSprite(hauled, out var carriedIn) && carriedIn.Visible,
            "Native hauling into an empty bowl creates its presentation");
        OrderHaul(hauled, shelfCell);
        Check(!Building_GuStorageBowl.TryGetSprite(hauled, out _) && small.GetSlotGroup().HeldThingsCount == 0
            && IndividualRegistry.Resolve(hauled) == hauledRecord, "Native hauling back out clears the bowl and preserves the individual");
        PlaceGu(shelfCell);
        PlaceGu(shelfCell);
        VerifyNativeShelf(shelfCell, map);
        PlaceGu(small.Position);
        FillBowl(single, 1);
        FillBowl(four, 1, 1, 1, 1);
        FillBowl(ten, 10);
        FillBowl(full, 10, 10, 10, 10);
        FillBowl(mixed, 4);
        var mixedCells = mixed.AllSlotCells().ToArray();
        // Late-arriving species make diversity win over older IDs, including from another cell of the bowl.
        for (int i = 0; i < 3; i++)
            PlaceGu(mixedCells[0], "GU_LiquorWorm");
        for (int i = 0; i < 3; i++)
            PlaceGu(mixedCells[2], "GU_WhiteBoarGu");
        foreach (var pawn in map.mapPawns.AllPawnsSpawned.Where(pawn => display.Contains(pawn.Position)).ToArray())
        {
            pawn.Position = GenRadial.RadialCellsAround(center, 17f, false).First(cell =>
                !display.Contains(cell) && cell.InBounds(map) && cell.Standable(map) && cell.GetFirstPawn(map) == null);
            pawn.Notify_Teleported();
        }
        var bowls = new[] { (empty, 0), (small, 1), (single, 1), (four, 4), (ten, 10), (full, 40), (mixed, 10) };
        foreach (var (bowl, expected) in bowls)
            Check(bowl.GetSlotGroup().HeldThingsCount == expected, $"{bowl.LabelCap} holds {expected} captured Gu");
        var visibleMixed = mixed.GetSlotGroup().HeldThings.OfType<Thing_GuDormantProjection>()
            .Where(gu => Building_GuStorageBowl.TryGetSprite(gu, out var sprite) && sprite.Visible).ToArray();
        Check(visibleMixed.Select(gu => gu.def).Distinct().Count() == 3, "The mixed bowl shows all three captured species");
        VerifyLegibleFigures(bowls.Select(entry => entry.Item1));
        VerifyBowlSelection(bowls.Select(entry => entry.Item1));
        Check(altar.DisplayFill == GuAltarFill.Empty, "An empty altar draws no feed");
        CheckNoNewErrors(priorErrors, "furniture fixture setup");

        SetLight(0.52f);
        foreach (var step in CloseUp(altar, "altar-empty")) yield return step;
        var petals = DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidPetals");
        var oldFeed = Deposit(petals, 12);
        altar.GetStoreSettings().filter.SetAllow(ThingDefOf.Beer, true);
        var drink = Deposit(ThingDefOf.Beer, 3);
        Check(altar.DisplayFill == GuAltarFill.Partial, "A physical petal and beer deposit shows partial fill");
        foreach (var step in CloseUp(altar, "altar-partial")) yield return step;
        Unload();
        Check(oldFeed.Spawned && oldFeed.stackCount == 12 && drink.Spawned && drink.stackCount == 3,
            "Unloading the mixed feed conserved both physical quantities");
        foreach (var unloaded in new[] { oldFeed, drink })
        {
            var cell = EmptyCargoCell(map, center, null, 11);
            unloaded.DeSpawn();
            GenSpawn.Spawn(unloaded, cell, map);
        }
        for (int i = 0; i < 3; i++) Deposit(petals, petals.stackLimit);
        Deposit(petals, petals.stackLimit - 1);
        Check(altar.DisplayFill == GuAltarFill.Partial, "One petal below four full stacks stays partial");
        Deposit(petals, 1);
        Check(altar.GetDirectlyHeldThings().Count == 4 && altar.DisplayFill == GuAltarFill.Heavy,
            "A deposit that merges into an existing stack reaches heavy fill");
        foreach (var step in CloseUp(altar, "altar-heavy")) yield return step;

        var slate = DefDatabase<TerrainDef>.GetNamed("FlagstoneSlate");
        foreach (var (terrain, ground) in new[] { (soil, "soil"), (slate, "slate") })
        {
            foreach (var cell in display.Cells) map.terrainGrid.SetTerrain(cell, terrain);
            foreach (var (hour, light) in new[] { (0.52f, "day"), (0.02f, "lamplight") })
            {
                SetLight(hour);
                Report($"Furniture visual {ground}, {light}, local day fraction {GenLocalDate.DayPercent(map):F2}, sky glow {map.skyManager.CurSkyGlow:F2}.");
                foreach (var (size, zoom) in new[] { (23f, "ordinary"), (9.5f, "close") })
                {
                    Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted(), size);
                    foreach (var step in CaptureFurnitureScreen($"5b-art-{ground}-{light}-{zoom}")) yield return step;
                }
            }
        }
        SetLight(0.52f);
        // Each occupancy class at close zoom, and the bowl row at ordinary gameplay zoom.
        foreach (var step in CloseUpAt((empty.DrawPos + small.DrawPos) / 2, "bowl-small-empty-and-occupied")) yield return step;
        foreach (var step in CloseUpAt((single.DrawPos + four.DrawPos) / 2, "bowl-light-1-and-4")) yield return step;
        foreach (var step in CloseUp(ten, "bowl-10")) yield return step;
        foreach (var step in CloseUp(full, "bowl-40")) yield return step;
        foreach (var step in CloseUp(mixed, "bowl-mixed")) yield return step;
        Find.CameraDriver.SetRootPosAndSize((empty.DrawPos + full.DrawPos) / 2, 12f);
        foreach (var step in CaptureFurnitureScreen("5b-art-bowl-row-ordinary")) yield return step;

        Check(full.TryGetComp<CompAffectedByFacilities>().LinkedFacilitiesListForReading.Contains(altar),
            "The full bowl is linked to the test altar through native facilities");
        var fed = IndividualRegistry.Resolve((Thing_GuDormantProjection)full.GetSlotGroup().HeldThings.First());
        var identities = bowls.SelectMany(entry => entry.Item1.GetSlotGroup().HeldThings)
            .Cast<Thing_GuDormantProjection>().ToDictionary(gu => gu.GuId, gu => IndividualRegistry.Resolve(gu));
        var otherGuBefore = bowls.SelectMany(entry => SnapshotBowl(entry.Item1).Contents)
            .Where(gu => gu.Id != fed.Id).ToArray();
        var state = MakeHungry(fed);
        int meals = state.FeedRevision;
        GuSustenanceComponent.Instance.Visit(IndividualRegistry, fed, Now);
        int remaining = 4 * petals.stackLimit - 1;
        Check(state.FeedRevision == meals + 1 && state.NourishmentTicks > 0 && state.LastFeedSource == "feeding altar"
            && FeedCount(altar, petals) == remaining && altar.DisplayFill == GuAltarFill.Partial,
            "Canonical feeding used one real petal and immediately changed heavy fill to partial");
        Check(identities.Count == 66 && identities.Values.All(record => record != null)
            && identities.All(pair => IndividualRegistry.Resolve(pair.Key) == pair.Value),
            "Canonical feeding conserved all bowl Gu identities");
        var snapshot = new FurnitureSnapshot(bowls.Select(entry => SnapshotBowl(entry.Item1)).ToArray(), altar.ThingID, remaining);
        Check(snapshot.Bowls.SelectMany(bowl => bowl.Contents).Where(gu => gu.Id != fed.Id).SequenceEqual(otherGuBefore),
            "Canonical feeding only updated the chosen Gu's nourishment");
        File.WriteAllText(FeedingArtState, JsonSerializer.Serialize(snapshot));
        GameDataSaveLoader.SaveGame(SaveName);

        int beforeUnload = map.listerThings.ThingsOfDef(petals).Sum(thing => thing.stackCount);
        Unload();
        Check(map.listerThings.ThingsOfDef(petals).Sum(thing => thing.stackCount) == beforeUnload + remaining
            && state.FeedRevision == meals + 1 && state.NourishmentTicks > 0,
            "Unloading restored every remaining petal to the map and preserved nourishment");
        foreach (var step in CloseUp(altar, "altar-unloaded")) yield return step;
        CheckNoNewErrors(priorErrors, "completed furniture fixture");

        void OrderHaul(Thing gu, IntVec3 destination)
        {
            captor.jobs.StopAll();
            var job = HaulAIUtility.HaulToCellStorageJob(captor, gu, destination, fitInStoreCell: false);
            Check(captor.jobs.TryTakeOrderedJob(job), $"Issued native hauling to {destination}");
            TickUntil(() => gu.Spawned && gu.Position == destination, 2200, $"Colonist hauled the same Gu to {destination}");
            captor.jobs.StopAll();
        }

        Thing_GuDormantProjection CaptureGu(string species = "GU_MoonlightGu")
        {
            var source = EmptyCargoCell(map, center, null, 11);
            captor.Position = GenAdjFast.AdjacentCellsCardinal(source)
                .First(cell => cell.InBounds(map) && cell.Standable(map) && cell.GetFirstPawn(map) == null);
            captor.Notify_Teleported();
            Check(IndividualRegistry.TrySpawnDevelopmentGu(Species(species), map, source, configuredSpecies: true,
                out var wild), $"Created a registered {species} for the render fixture");
            foreach (var condition in wild.health.hediffSet.hediffs.ToArray()) wild.health.RemoveHediff(condition);
            Check(IndividualRegistry.TryCaptureWild(wild, wild.GuRevision, captor, source, out var gu, out string reason),
                $"A colonist captured the render fixture {species}. {reason}");
            return gu;
        }

        void PlaceGu(IntVec3 cell, string species = "GU_MoonlightGu")
        {
            var gu = CaptureGu(species);
            gu.DeSpawn();
            GenSpawn.Spawn(gu, cell, map);
        }

        void FillBowl(Building_GuStorageBowl bowl, params int[] counts)
        {
            foreach (var (cell, count) in bowl.AllSlotCells().Zip(counts))
                for (int i = 0; i < count; i++) PlaceGu(cell);
        }

        Thing Deposit(ThingDef def, int count)
        {
            var thing = ThingMaker.MakeThing(def);
            thing.stackCount = count;
            Check(altar.Accepts(thing) && altar.GetDirectlyHeldThings().TryAdd(thing), $"Deposited {count} real {def.label}");
            return thing;
        }

        void Unload()
        {
            altar.GetGizmos().OfType<Command_Action>().Single(gizmo => gizmo.defaultLabel == "Unload feed").action();
            Check(altar.DisplayFill == GuAltarFill.Empty && altar.GetDirectlyHeldThings().Count == 0,
                "The Unload feed command emptied the physical container and its display");
        }

        void SetLight(float hour)
        {
            float delta = (hour - GenLocalDate.DayPercent(map) + 1) % 1;
            Find.TickManager.DebugSetTicksGame(Now + (int)(delta * GenDate.TicksPerDay));
            map.skyManager.SkyManagerUpdate();
        }

        IEnumerable<Func<bool>> CloseUp(Thing thing, string name) => CloseUpAt(thing.DrawPos, name);

        IEnumerable<Func<bool>> CloseUpAt(Vector3 focus, string name)
        {
            Find.CameraDriver.SetRootPosAndSize(focus, 5f);
            foreach (var step in CaptureFurnitureScreen($"5b-art-{name}")) yield return step;
        }

        IEnumerable<Func<bool>> CaptureFurnitureScreen(string name)
        {
            // Settle first so that a queued log window would have opened, then require a clear scene.
            yield return Frames(24);
            CheckNoNewErrors(priorErrors, $"frame {name}");
            Check(!EditWindow_Log.wantsToOpen && !Find.WindowStack.IsOpen(typeof(EditWindow_Log)),
                $"No log window covers frame {name}");
            foreach (var step in CaptureSpringScreen(name, settleFrames: 1)) yield return step;
        }

        Building Furniture(string name, int x, int z, ThingDef material = null)
        {
            var building = (Building)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(name), material);
            building.SetFaction(Faction.OfPlayer);
            return (Building)GenSpawn.Spawn(building, center + new IntVec3(x, 0, z), map);
        }
    }

    private static FurnitureBowl SnapshotBowl(Building_GuStorageBowl bowl) => new(bowl.ThingID,
        bowl.GetSlotGroup().HeldThings.Cast<Thing_GuDormantProjection>().OrderBy(gu => gu.GuId, StringComparer.Ordinal)
            .Select(gu =>
            {
                var record = IndividualRegistry.Resolve(gu);
                Check(record != null && record.Id == gu.GuId, "Bowl Gu resolves to its own registry record");
                var nourishment = record.GetState<GuNourishment>();
                return new FurnitureGu(record.Id, gu.GuRevision, gu.Position.x, gu.Position.z,
                    nourishment?.NourishmentTicks ?? -1, nourishment?.FeedRevision ?? -1);
            }).ToArray());

    private static void VerifyFeedingArtReload()
    {
        var priorErrors = ErrorTally();
        var snapshot = JsonSerializer.Deserialize<FurnitureSnapshot>(File.ReadAllText(FeedingArtState));
        var bowls = snapshot.Bowls.Select(saved => Home.listerThings.ThingsOfDef(DefDatabase<ThingDef>.GetNamed("GU_SmallStorageBowl"))
            .Concat(Home.listerThings.ThingsOfDef(DefDatabase<ThingDef>.GetNamed("GU_LargeStorageBowl")))
            .OfType<Building_GuStorageBowl>().Single(bowl => bowl.ThingID == saved.Id)).ToArray();
        for (int i = 0; i < bowls.Length; i++)
            Check(SnapshotBowl(bowls[i]).Contents.SequenceEqual(snapshot.Bowls[i].Contents),
                "Fresh process preserved bowl cells, Gu identities, revisions and nourishment");

        Current.Game.CurrentMap = Home;
        VerifyBowlSelection(bowls);
        var altar = Home.listerThings.ThingsOfDef(DefDatabase<ThingDef>.GetNamed("GU_FeedingPillar")).OfType<Building_GuFeedingPillar>()
            .Single(building => building.ThingID == snapshot.Altar);
        var petals = DefDatabase<ThingDef>.GetNamed("GU_MoonOrchidPetals");
        Check(FeedCount(altar, petals) == snapshot.Petals
            && altar.GetDirectlyHeldThings().All(feed => feed.ParentHolder == altar)
            && altar.DisplayFill == GuAltarFill.Partial, "Fresh process rebuilt the display from the exact saved feed");
        CheckNoNewErrors(priorErrors, "fresh-process furniture verification");
    }

    private static void VerifyBowlSelection(IEnumerable<Building_GuStorageBowl> bowls)
    {
        // Native comparators read the mouse position separately from ThingsUnderMouse's click argument.
        // Supply both positions to the engine without moving the real pointer on the host.
        var harmony = new Harmony("projectgu.verification.furniture-pointer");
        var mouse = AccessTools.Method(typeof(UI), nameof(UI.MouseMapPosition));
        var hook = AccessTools.Method(typeof(LiveLifecycleChecks), nameof(FurnitureMouse));
        harmony.Patch(mouse, prefix: new HarmonyMethod(hook));
        var targeting = new TargetingParameters
        {
            mustBeSelectable = true,
            canTargetPawns = true,
            canTargetBuildings = true,
            canTargetItems = true,
            mapObjectTargetsMustBeAutoAttackable = false
        };
        try
        {
            foreach (var bowl in bowls)
            {
                var contents = bowl.GetSlotGroup().HeldThings.OfType<Thing_GuDormantProjection>().ToArray();
                var reachable = new HashSet<Thing_GuDormantProjection>();
                foreach (var gu in contents)
                {
                    Check(Building_GuStorageBowl.TryGetSprite(gu, out var sprite)
                        && bowl.OccupiedRect().Contains(IntVec3.FromVector3(sprite.Center)) && gu.DrawPos == sprite.Center
                        && gu.DrawPosHeld == sprite.Center && gu.TrueCenter() == sprite.Center && gu.Position.GetSlotGroup(bowl.Map)?.parent == bowl,
                        $"Projection {gu.GuId} keeps its storage cell {gu.Position} and uses one presentation centre on its bowl");
                    if (!sprite.Visible) continue;
                    furnitureMousePosition = sprite.Center;
                    var candidates = GenUI.ThingsUnderMouse(sprite.Center, 1f, targeting);
                    var represented = contents.Where(other => Building_GuStorageBowl.TryGetSprite(other, out var shared)
                        && !shared.Visible && shared.Representative == gu).ToArray();
                    Check(candidates.FirstOrDefault() == gu && candidates.Skip(1).Take(represented.Length).ToHashSet().SetEquals(represented)
                        && gu.GetInspectString().Contains($"Individual identity: {gu.GuId}\n"),
                        $"Clicking the figure of {gu.GuId} selects it first, then the Gu it represents, and inspects its own identity");
                    reachable.Add(gu);
                    reachable.UnionWith(represented);
                }
                Check(reachable.SetEquals(contents), $"{bowl.LabelCap}: every stored Gu is reachable by clicking a drawn figure");
            }
        }
        finally
        {
            harmony.Unpatch(mouse, HarmonyPatchType.Prefix, harmony.Id);
        }
    }

    // Regression floor for legible figures; human review of the native frames remains the acceptance criterion.
    private static void VerifyLegibleFigures(IEnumerable<Building_GuStorageBowl> bowls)
    {
        foreach (var bowl in bowls)
        foreach (var gu in bowl.GetSlotGroup().HeldThings.OfType<Thing_GuDormantProjection>())
        {
            Check(Building_GuStorageBowl.TryGetSprite(gu, out var sprite), $"{gu.GuId} has a bowl presentation");
            float visible = 2 * Mathf.Max(sprite.Half.x, sprite.Half.y);
            Check(visible >= 0.24f, $"{gu.LabelCap} in {bowl.LabelCap} draws a legible {visible:F2}-cell figure");
        }
    }

    private static bool FurnitureMouse(ref Vector3 __result)
    {
        __result = furnitureMousePosition;
        return false;
    }

    private static void VerifyNativeShelf(IntVec3 cell, Map map)
    {
        var nativeCenter = AccessTools.Method(typeof(GenThing), "ItemCenterAt");
        var section = new Section(new IntVec3(cell.x / Section.Size, 0, cell.z / Section.Size), map);
        var actual = new SectionLayer_ThingsGeneral(section);
        var expected = new SectionLayer_ThingsGeneral(section);
        try
        {
            var contents = cell.GetThingList(map).OfType<Thing_GuDormantProjection>().ToArray();
            Check(contents.Length == 3, "A native shelf holds three same-species captured Gu in one cell");
            foreach (var gu in contents)
            {
                Check(gu.TrueCenter() == (Vector3)nativeCenter.Invoke(null, new object[] { gu }),
                    "A shelf Gu retains native TrueCenter fan-out");
                gu.Print(actual);
                gu.Graphic.Print(expected, gu, 0f);
            }
            Check(actual.subMeshes.Count == expected.subMeshes.Count && actual.subMeshes.Zip(expected.subMeshes).All(pair =>
                pair.First.material == pair.Second.material && pair.First.verts.SequenceEqual(pair.Second.verts)
                && pair.First.uvs.SequenceEqual(pair.Second.uvs) && pair.First.colors.SequenceEqual(pair.Second.colors)
                && pair.First.tris.SequenceEqual(pair.Second.tris)), "Shelf Gu print the same materials, vertices and UVs as native");
        }
        finally
        {
            actual.Dispose();
            expected.Dispose();
            section.Dispose();
        }
    }

    private static CellRect FixtureArea(IntVec3 center) => CellRect.CenteredOn(center, 10);

    // Error messages and their repeat counts, so a repeated error also counts as new.
    private static Dictionary<LogMessage, int> ErrorTally() => Log.Messages
        .Where(message => message.type == LogMessageType.Error)
        .ToDictionary(message => message, message => message.repeats);

    private static void CheckNoNewErrors(Dictionary<LogMessage, int> prior, string stage)
    {
        var fresh = Log.Messages.Where(message => message.type == LogMessageType.Error
            && (!prior.TryGetValue(message, out int repeats) || message.repeats > repeats)).ToList();
        Check(fresh.Count == 0, $"No errors were logged during {stage}"
            + (fresh.Count == 0 ? "" : ": " + string.Join(" | ", fresh.Take(3).Select(message => message.text.Split('\n')[0]))));
    }
}
