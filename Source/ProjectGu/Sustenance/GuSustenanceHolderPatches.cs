using HarmonyLib;
using Verse;

namespace ProjectGu.Sustenance
{
    [StaticConstructorOnStartup]
    internal static class GuSustenanceHolderPatches
    {
        static GuSustenanceHolderPatches()
        {
            var harmony = new Harmony("projectgu.livingcultivation.sustenance-holder");
            var owner = typeof(ThingOwner<Thing>);
            harmony.Patch(AccessTools.DeclaredMethod(owner, nameof(ThingOwner.TryAdd), [typeof(Thing), typeof(bool)]),
                prefix: new HarmonyMethod(typeof(GuSustenanceHolderPatches), nameof(BeforeAdd)),
                postfix: new HarmonyMethod(typeof(GuSustenanceHolderPatches), nameof(AfterAdd)));
            harmony.Patch(AccessTools.DeclaredMethod(owner, nameof(ThingOwner.Remove), [typeof(Thing)]),
                prefix: new HarmonyMethod(typeof(GuSustenanceHolderPatches), nameof(BeforeRemove)));
        }

        internal static double RateOf(IThingHolder holder) => RateOfThing(holder as ThingWithComps ?? (holder as ThingComp)?.parent);

        internal static double RateOfThing(ThingWithComps thing)
        {
            if (thing == null) return 1d;
            foreach (var comp in thing.AllComps)
                if (comp is IGuSustenanceRate source)
                {
                    double rate = source.SustenanceRateMultiplier;
                    return double.IsFinite(rate) && rate >= 0 ? rate : 1d;
                }
            return 1d;
        }

        private static void BeforeAdd(ThingOwner __instance, Thing __0, out bool __state)
        {
            __state = __0 is Thing_GuDormantProjection { holdingOwner: null } && RateOf(__instance.Owner) != 1d;
            if (__state) SettleHolderBoundary((Thing_GuDormantProjection)__0, 1d);
        }

        private static void AfterAdd(ThingOwner __instance, Thing __0, bool __result, bool __state)
        {
            if (__state && __result && __0.holdingOwner == __instance)
                SettleHolderBoundary((Thing_GuDormantProjection)__0, RateOf(__instance.Owner));
        }

        private static void BeforeRemove(ThingOwner __instance, Thing __0)
        {
            if (__0 is not Thing_GuDormantProjection dormant || dormant.holdingOwner != __instance) return;
            double rate = RateOf(__instance.Owner);
            if (rate != 1d) SettleHolderBoundary(dormant, rate);
        }

        private static void SettleHolderBoundary(Thing_GuDormantProjection thing, double rate)
        {
            if (Scribe.mode != LoadSaveMode.Inactive || Find.TickManager is not { } ticks) return;
            Current.Game?.GetComponent<GuIndividualRegistry>()?.SettleSustenanceHolderBoundary(thing, ticks.TicksGame, rate);
        }
    }
}
