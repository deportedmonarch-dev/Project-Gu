using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectGu.Immortal
{
    [StaticConstructorOnStartup]
    internal static class GuImmortalDaylight
    {
        private const float FallbackLatitude = 35f;
        private static readonly PlanetLayerDef AddressLayer = DefDatabase<PlanetLayerDef>.GetNamed("GU_ImmortalAddresses");
        private static readonly MethodInfo WorldCoordinates = AccessTools.Method(typeof(WorldGrid), nameof(WorldGrid.LongLatOf));
        private static readonly MethodInfo DaylightCoordinates = AccessTools.Method(typeof(GuImmortalDaylight), nameof(LongLatForDaylight));

        static GuImmortalDaylight()
        {
            var harmony = new Harmony("projectgu.livingcultivation.immortaldaylight");
            var transpiler = new HarmonyMethod(typeof(GuImmortalDaylight), nameof(UseDaylightCoordinates));
            foreach (var method in AccessTools.GetDeclaredMethods(typeof(GenLocalDate)))
            {
                var parameters = method.GetParameters();
                if (method.Name == "LocationForDate" || (parameters.Length == 1 && parameters[0].ParameterType == typeof(PlanetTile)))
                    harmony.Patch(method, transpiler: transpiler);
            }
            harmony.Patch(AccessTools.Method(typeof(GenCelestial), nameof(GenCelestial.CelestialSunGlow),
                new[] { typeof(PlanetTile), typeof(int) }), transpiler: transpiler);
            harmony.Patch(AccessTools.Method(typeof(DateReadout), nameof(DateReadout.DateOnGUI)), transpiler: transpiler);
        }

        private static IEnumerable<CodeInstruction> UseDaylightCoordinates(IEnumerable<CodeInstruction> instructions)
        {
            // Keep the tile as the map's address. Only date and solar calculations read the alternate coordinates.
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(WorldCoordinates))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = DaylightCoordinates;
                }
                yield return instruction;
            }
        }

        private static Vector2 LongLatForDaylight(WorldGrid grid, PlanetTile tile)
        {
            if (!tile.Valid || tile.LayerDef != AddressLayer) return grid.LongLatOf(tile);

            var land = GuImmortalEnvironments.Instance?.RecordAt(tile);
            var anchor = land?.PlacementAnchor?.Location.Tile ?? land?.Placement.Site;
            if (anchor is { Valid: true } surface && surface.Layer == grid.Surface)
                return grid.LongLatOf(surface);

            return new Vector2(grid.LongLatOf(tile).x, FallbackLatitude);
        }
    }
}
