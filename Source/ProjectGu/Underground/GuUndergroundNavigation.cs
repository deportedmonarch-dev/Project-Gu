using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Underground
{
    [StaticConstructorOnStartup]
    internal static class GuUndergroundNavigation
    {
        static GuUndergroundNavigation()
        {
            var harmony = new Harmony("projectgu.livingcultivation.undergroundnavigation");
            harmony.Patch(AccessTools.Method(typeof(WorldCameraDriver), nameof(WorldCameraDriver.JumpTo), new[] { typeof(PlanetTile) }),
                prefix: new HarmonyMethod(typeof(GuUndergroundNavigation), nameof(ResolveHiddenAddress)));
            harmony.Patch(AccessTools.Method(typeof(MainButtonWorker_ToggleWorld), nameof(MainButtonWorker_ToggleWorld.Activate)),
                prefix: new HarmonyMethod(typeof(GuUndergroundNavigation), nameof(GetOpeningTile)),
                postfix: new HarmonyMethod(typeof(GuUndergroundNavigation), nameof(CenterOnAssociatedSurface)));
        }

        private static PlanetTile SurfaceFor(PlanetTile tile) => Current.Game?.GetComponent<GuPocketProbeComponent>()
            ?.SurfaceNavigationTile(tile) ?? PlanetTile.Invalid;

        private static void ResolveHiddenAddress(ref PlanetTile tile)
        {
            if (!tile.Valid || tile.Layer is not GuUndergroundAddressLayer) return;
            var surface = SurfaceFor(tile);
            if (!surface.Valid) return;
            tile = surface;
            Find.WorldInterface.SelectedTile = surface;
        }

        private static void GetOpeningTile(out PlanetTile __state)
        {
            __state = PlanetTile.Invalid;
            if (Find.World.renderer.wantedMode == WorldRenderMode.Planet || Find.CurrentMap is not { } map) return;
            __state = SurfaceFor(map.Tile);
        }

        private static void CenterOnAssociatedSurface(PlanetTile __state)
        {
            if (!__state.Valid || Find.World.renderer.wantedMode != WorldRenderMode.Planet) return;
            Find.WorldSelector.ClearSelection();
            Find.WorldInterface.SelectedTile = __state;
            Find.WorldCameraDriver.JumpTo(__state);
            Find.WorldCameraDriver.ResetAltitude();
        }
    }
}
