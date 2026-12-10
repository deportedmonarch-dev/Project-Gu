using HarmonyLib;
using ProjectGu.Springs;
using UnityEngine;
using Verse;

namespace ProjectGu.Presentation
{
    public sealed class Graphic_GuSpringWater : Graphic_Single
    {
        // The map component draws the water at its focal point, including when the anchor is offscreen.
        public override void Print(SectionLayer layer, Thing thing, float extraRotation) { }

        public override void DrawWorker(Vector3 loc, Rot4 rot, ThingDef thingDef, Thing thing, float extraRotation)
        {
            if (thing?.Spawned != true) base.DrawWorker(loc, rot, thingDef, thing, extraRotation);
        }
    }

    [StaticConstructorOnStartup]
    internal static class GuSpringWaterSelection
    {
        static GuSpringWaterSelection()
        {
            try
            {
                var getter = AccessTools.PropertyGetter(typeof(Thing), nameof(Thing.CustomRectForSelector));
                new Harmony("projectgu.livingcultivation.springselection").Patch(getter,
                    postfix: new HarmonyMethod(typeof(GuSpringWaterSelection), nameof(Postfix)));
            }
            catch (System.Exception exception)
            {
                Log.Error($"[Project GU] Spring water selection could not be installed. {exception}");
            }
        }

        private static void Postfix(Thing __instance, ref CellRect? __result)
        {
            if (__instance.def?.hasCustomRectForSelector == true
                && __instance.TryGetComp<CompGuSpiritSpring>() is { } spring)
                __result ??= spring.PoolSelectionRect;
        }
    }
}
