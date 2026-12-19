using HarmonyLib;
using ProjectGu.Clan;
using ProjectGu.Immortal;
using ProjectGu.Interface;
using RimWorld;
using UnityEngine;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static LocalTargetInfo usabilityHover;
    private static bool usabilityClick;

    private static IEnumerable<Func<bool>> ImmortalUsability(bool visualOnly = false)
    {
        DebugSettings.enableStoryteller = false;
        Find.TickManager.Pause();
        var owner = Clan(GuClanRole.Elder).Single();
        AdvanceEnvironmentUntil(() => Apertures(owner).Count != 0, 600, "The elder has an aperture to inspect.");
        var home = owner.Map;
        var otherOwners = home.mapPawns.FreeColonistsSpawned.Where(pawn => pawn != owner).Take(2).ToArray();
        Check(otherOwners.Length == 2, "The fixture has two more land owners.");
        Prefs.DevMode = true;
        GuImmortalDevelopment.GiveBlessedLand(owner);
        foreach (var pawn in otherOwners) GuImmortalDevelopment.GiveBlessedLand(pawn);
        Prefs.DevMode = false;
        var environments = GuImmortalEnvironments.Instance;
        var land = (GuImmortalEnvironmentRecord)environments.FindOwnedBy(owner);
        var inside = land.LiveMap;
        Check(inside != null && environments.Records.Count == 3
            && environments.Records.Count(record => record.LiveMap == null) == 1, "The fixture shows both materialized and abstract lands.");
        yield return Frames(8);

        var targeter = Find.Targeter;
        var harmony = new Harmony("projectgu.verification.immortal-usability-targeter");
        var hoverMethod = AccessTools.Method(typeof(Targeter), "CurrentTargetUnderMouse");
        var guiMethod = AccessTools.Method(typeof(Targeter), nameof(Targeter.TargeterOnGUI));
        harmony.Patch(hoverMethod, prefix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(UsabilityTargetUnderMouse)));
        harmony.Patch(guiMethod,
            prefix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(UsabilityPositionCursor)),
            postfix: new HarmonyMethod(typeof(LiveLifecycleChecks), nameof(UsabilityClickOnGui)));
        try
        {
            // With Track A autonomous cultivation the elder may stand in a cramped spot; carried entrances must
            // be beside the owner, so stand the elder in open ground first (the game itself is unchanged).
            owner.Position = GenRadial.RadialCellsAround(owner.Position, 20f, true)
                .First(cell => CellRect.CenteredOn(cell, 1).Cells.All(neighbor =>
                    neighbor == owner.Position || GuImmortalEnvironments.CanBuildEndpoint(home, neighbor)));
            owner.jobs?.StopAll();
            GuImmortalLandPanel.ShowActions(land);
            ChooseUsabilityOption("Open entrance");
            usabilityHover = Near(home, owner.Position, 1.5f);
            usabilityClick = true;
            yield return Frames(8);
            var carried = land.Routes.Single();
            Check(land.PlacedSite == null && carried.IsOpen(land)
                && GuImmortalLandCommands.CrossingRefusal(carried.Outside, owner)?.Contains("before its owner can enter") == true
                && environments.CrossingRefusal(land, carried.Id, GuImmortalCrossingDirection.Inbound, otherOwners[0], out _) == null,
                "Targeting preserves carried access for authorized colonists and the owner's existing restriction.");
            Check(GuImmortalLandPanel.EndLocations(land, carried).StartsWith("Outside:"),
                "A carried land shows its outside entrance location.");
            GuImmortalLandPanel.ShowActions(land);
            ChooseUsabilityOption("Close entrance");

            var placement = GenRadial.RadialCellsAround(owner.Position, 12f, true)
                .First(cell => CellRect.CenteredOn(cell, 1).Cells.All(neighbor =>
                    GuImmortalEnvironments.CanBuildEndpoint(home, neighbor) && !neighbor.Roofed(home)));
            owner.Position = placement + IntVec3.South;
            GuImmortalLandPanel.ShowActions(land);
            ChooseUsabilityOption("Place");
            Check(targeter.IsTargeting && Find.CurrentMap == home, "Place starts on the owner's surface map.");
            Find.CameraDriver.SetRootPosAndSize(owner.DrawPos, 16f);
            usabilityHover = owner.Position;
            usabilityClick = true;
            yield return Frames(16);
            Check(!usabilityClick && targeter.IsTargeting && land.PlacedSite == null, "An occupied cell is refused and targeting remains active.");
            if (!visualOnly)
                foreach (var wait in ImmortalUsabilityShot("target-refused")) yield return wait;

            usabilityHover = placement;
            if (!visualOnly)
                foreach (var wait in ImmortalUsabilityShot("target-accepted")) yield return wait;
            usabilityClick = true;
            yield return Frames(8);
            Check(!targeter.IsTargeting && land.PlacementAnchor?.Cell == placement && land.PlacedSite.Spawned,
                "Placing commits the chosen cell and creates a site.");

            GuImmortalLandPanel.ShowActions(land);
            ChooseUsabilityOption("Open entrance");
            Check(targeter.IsTargeting && Find.CurrentMap == home, "Open entrance starts surface cell targeting.");
            usabilityHover = placement;
            usabilityClick = true;
            yield return Frames(8);
            Check(!targeter.IsTargeting && land.Routes.Single().Outside.Position == placement,
                "The targeted entrance uses the chosen outside end.");
        }
        finally
        {
            harmony.Unpatch(hoverMethod, HarmonyPatchType.Prefix, harmony.Id);
            harmony.Unpatch(guiMethod, HarmonyPatchType.Prefix, harmony.Id);
            harmony.Unpatch(guiMethod, HarmonyPatchType.Postfix, harmony.Id);
        }

        var route = land.Routes.Single();
        string ends = GuImmortalLandPanel.EndLocations(land, route);
        string state = GuImmortalLandPanel.State(land);
        Check(route.IsOpen(land) && ends.StartsWith("Inside:") && !ends.Contains("Outside:")
            && state.Contains($"({route.Outside.Position.x}, {route.Outside.Position.z})") && !state.Contains(", tile "),
            "At a matching placement, the location appears once and omits the tile ID.");
        Prefs.DevMode = true;
        try
        {
            Check(GuImmortalLandPanel.State(land).Contains($", tile {home.Tile.tileId}"),
                "Development mode shows the tile ID.");
        }
        finally { Prefs.DevMode = false; }

        Find.Selector.ClearSelection();
        Check(Find.CurrentMap == route.Outside.Map && !Find.Selector.IsSelected(route.Outside)
            && route.Outside.Position.GetThingList(home).Single() == route.Outside,
            "The unselected outside entrance is unobstructed on the viewed map.");
        const float entranceCameraSize = 12f;
        Find.CameraDriver.SetRootPosAndSize(route.Outside.DrawPos, entranceCameraSize);
        foreach (var wait in ImmortalUsabilityShot("entrance-world")) yield return wait;

        CameraJumper.TryJumpAndSelect(owner);
        yield return Frames(5);
        var aperture = (ITab_Pawn_Aperture)InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Aperture));
        int fills = aperture.FillCount;
        yield return Frames(12);
        Check(aperture.FillCount > fills, "The actual Aperture inspection tab renders.");
        if (!visualOnly)
            foreach (var wait in ImmortalUsabilityShot("aperture-tab")) yield return wait;

        DefDatabase<MainButtonDef>.GetNamed("GU_ImmortalLands").Worker.Activate();
        var overview = Find.WindowStack.WindowOfType<Window_GuImmortalLands>();
        Check(overview != null, "The main button opens the oversight window.");
        if (!visualOnly)
            foreach (var wait in ImmortalUsabilityShot("global-list")) yield return wait;
        overview.Close();

        CameraJumper.TryJumpAndSelect(route.Outside);
        Find.CameraDriver.SetRootPosAndSize(route.Outside.DrawPos, entranceCameraSize);
        yield return Frames(10);
        Check(Find.CurrentMap == home && Find.Selector.IsSelected(route.Outside), "The outside entrance is selected on the surface.");
        Check(route.Outside.GetInspectString() == state + "\n" + ends, "The entrance inspector uses the same location lines.");
        foreach (var wait in ImmortalUsabilityShot("entrance-inspector")) yield return wait;
        if (visualOnly)
        {
            AssertNoErrors("immortal-usability-visual");
            yield break;
        }

        var outsideGizmos = route.Outside.GetGizmos().OfType<Command_Action>().ToArray();
        var cross = outsideGizmos.Single(command => command.defaultLabel == "Enter");
        var close = outsideGizmos.Single(command => command.defaultLabel == "Close entrance");
        var jump = outsideGizmos.Single(command => command.defaultLabel == "Jump to other end");
        Check(!close.Disabled, "The standing owner can close the entrance from the local gizmo.");
        foreach (var wait in ImmortalUsabilityShot("entrance-gizmos")) yield return wait;
        jump.action();
        Check(Find.CurrentMap == inside && Find.Selector.IsSelected(route.Inside), "The gizmo jumps to the other entrance end.");
        CameraJumper.TryJumpAndSelect(route.Outside);
        cross.action();
        ChooseUsabilityOption(owner.LabelShortCap);
        AdvanceEnvironmentUntil(() => owner.Map == inside, 3000, "The owner crosses using the native job from the entrance gizmo.");
        VerifyEnvironmentLocation(owner, inside);

        GuImmortalLandPanel.ShowActions(land);
        ChooseUsabilityOption("Exit");
        AdvanceEnvironmentUntil(() => owner.Map == home, 3000, "The owner exits using the shared aperture action.");
        cross.action();
        ChooseUsabilityOption(owner.LabelShortCap);
        AdvanceEnvironmentUntil(() => owner.Map == inside, 3000, "The owner can reenter before retraction.");
        close.action();
        Check(land.Routes.Count == 0 && route.Inside.Destroyed && route.Outside.Destroyed, "Closing via the gizmo removes both ends.");

        GuImmortalLandPanel.ShowActions(land);
        ChooseUsabilityOption("Retract");
        var dialog = Find.WindowStack.WindowOfType<Dialog_MessageBox>();
        Check(land.PlacedSite.Spawned && dialog?.text.ToString().Contains("all entrances will close") == true
            && dialog.text.ToString().Contains(owner.LabelShort), "Retract explains the route and pawn consequences before committing.");
        dialog.buttonAAction();
        dialog.Close();
        VerifyEnvironmentLocation(owner, home);
        Check(land.LiveMap == inside && land.PlacedSite == null && land.Routes.Count == 0, "Retraction keeps the same materialized land and clears its site and routes.");
        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "immortal-usability-land.txt"), land.Id.Value);
        GameDataSaveLoader.SaveGame(SaveName);
        AssertNoErrors("immortal-usability");
        Report("Usability checked targeted refusal and commit, opening, Enter, Exit, close, retraction confirmation, and both UI surfaces.");
    }

    private static IEnumerable<Func<bool>> ImmortalUsabilityReload()
    {
        Find.TickManager.Pause();
        Prefs.DevMode = false;
        string id = File.ReadAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "immortal-usability-land.txt"));
        var land = GuImmortalEnvironments.Instance.Record(new(id));
        var state = GuImmortalLandPanel.State(land);
        Check(land.Owner.Spawned && land.Owner.Map != land.LiveMap && land.LiveMap != null && land.PlacedSite == null
            && land.Routes.Count == 0 && state.Contains("Carried") && state.Contains("Materialized · Entrance closed"),
            "The shared UI shows the retracted state after a fresh-process reload.");
        DefDatabase<MainButtonDef>.GetNamed("GU_ImmortalLands").Worker.Activate();
        foreach (var wait in ImmortalUsabilityShot("reloaded-global-list")) yield return wait;
        AssertNoErrors("immortal-usability-reload");
    }

    private static void ChooseUsabilityOption(string label)
    {
        var menu = Find.WindowStack.FloatMenu;
        var options = (List<FloatMenuOption>)AccessTools.Field(typeof(FloatMenu), "options").GetValue(menu);
        var option = options.Single(candidate => candidate.Label == label);
        Check(!option.Disabled, $"The {label} command is available.");
        option.action();
        menu.Close();
    }

    private static bool UsabilityTargetUnderMouse(ref LocalTargetInfo __result)
    {
        __result = usabilityHover;
        return false;
    }

    private static void UsabilityPositionCursor(out Vector2 __state)
    {
        __state = Event.current.mousePosition;
        if (usabilityHover.IsValid)
            Event.current.mousePosition = GenMapUI.LabelDrawPosFor(usabilityHover.Cell);
    }

    private static void UsabilityClickOnGui(Targeter __instance, Vector2 __state)
    {
        var current = Event.current;
        if (!usabilityClick || current.type != EventType.Repaint)
        {
            current.mousePosition = __state;
            return;
        }
        usabilityClick = false;
        int button = current.button;
        current.type = EventType.MouseDown;
        current.button = 0;
        try { __instance.ProcessInputEvents(); }
        finally
        {
            current.type = EventType.Repaint;
            current.button = button;
            current.mousePosition = __state;
        }
    }

    private static IEnumerable<Func<bool>> ImmortalUsabilityShot(string name)
    {
        yield return Frames(12);
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath, $"immortal-usability-{name}.png");
        ScreenCapture.CaptureScreenshot(file);
        int deadline = Time.frameCount + 600;
        yield return () => Time.frameCount >= deadline || (File.Exists(file) && new FileInfo(file).Length > 0);
        Check(File.Exists(file) && new FileInfo(file).Length > 0, $"Captured {name}.");
    }
}
