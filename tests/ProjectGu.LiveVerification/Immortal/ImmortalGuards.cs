using HarmonyLib;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Verification.Immortal;

[StaticConstructorOnStartup]
internal static class ImmortalGuards
{
    private static Map removableMap;
    private static ImmortalEnvironmentParent removableParent;
    internal static bool Installed { get; }

    static ImmortalGuards()
    {
        if (!ImmortalProbeComponent.Enabled) return;
        // Game.LoadGame's pause-on-load path deliberately advances one tick before pausing.
        Prefs.PauseOnLoad = false;
        var harmony = new Harmony("projectgu.verification.immortal");
        void Patch(Type type, string name, string prefix = null, string postfix = null) =>
            harmony.Patch(AccessTools.DeclaredMethod(type, name),
                prefix == null ? null : new HarmonyMethod(typeof(ImmortalGuards), prefix),
                postfix == null ? null : new HarmonyMethod(typeof(ImmortalGuards), postfix));

        Patch(typeof(Game), nameof(Game.DeinitAndRemoveMap), nameof(BeforeMap));
        Patch(typeof(MapParent), nameof(MapParent.Abandon), nameof(BeforeParent));
        Patch(typeof(MapParent), nameof(MapParent.CheckRemoveMapNow), nameof(BeforeParent));
        Patch(typeof(WorldObject), nameof(WorldObject.Destroy), nameof(BeforeDestroy));
        Patch(typeof(WorldObjectsHolder), nameof(WorldObjectsHolder.Remove), nameof(BeforeWorldRemoval));
        Patch(typeof(WorldGrid), nameof(WorldGrid.RemovePlanetLayer), nameof(BeforeLayerRemoval));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Pawn), nameof(Pawn.Kill)),
            prefix: new HarmonyMethod(typeof(ImmortalGuards), nameof(BeforeDeath)) { before = new[] { GuLifecyclePatches.HarmonyId } },
            postfix: new HarmonyMethod(typeof(ImmortalGuards), nameof(AfterDeath)));
        Patch(typeof(Pawn), nameof(Pawn.GetGizmos), postfix: nameof(PawnGizmos));
        Patch(typeof(Caravan), nameof(Caravan.GetGizmos), postfix: nameof(CaravanGizmos));
        Patch(typeof(IncidentWorker), nameof(IncidentWorker.TryExecute), postfix: nameof(AfterIncident));
        Patch(typeof(global::LiveLifecycleChecks), nameof(GameComponent.StartedNewGame), nameof(OtherHarness));
        Patch(typeof(global::LiveLifecycleChecks), nameof(GameComponent.LoadedGame), nameof(OtherHarness));
        Installed = true;
    }

    private static bool OtherHarness() => !ImmortalProbeComponent.Enabled;
    private static bool BeforeMap(Map __0) => !ImmortalProbeComponent.Enabled
        || __0?.Parent is not ImmortalEnvironmentParent || __0 == removableMap;
    private static bool BeforeParent(MapParent __instance) => BeforeDestroy(__instance);
    private static bool BeforeDestroy(WorldObject __instance) => BeforeWorldRemoval(__instance);
    private static bool BeforeWorldRemoval(WorldObject __0) => !ImmortalProbeComponent.Enabled
        || __0 is not ImmortalEnvironmentParent || __0 == removableParent;
    private static bool BeforeLayerRemoval(PlanetLayer __0) => !ImmortalProbeComponent.Enabled
        || __0 is not GuUndergroundAddressLayer || ImmortalProbeComponent.Instance?.Records.Count == 0;

    private static void BeforeDeath(Pawn __instance, out (ImmortalProbeRecord Record, PlanetTile Tile) __state)
    {
        __state = default;
        if (!ImmortalProbeComponent.Enabled || ImmortalProbeComponent.Instance is not { } component) return;
        var record = component.Records.SingleOrDefault(row => row.Mode != EnvironmentMode.Dropped && row.Owner == __instance);
        if (record != null)
            __state = (record, __instance.GetCaravan()?.Tile ?? __instance.MapHeld?.Tile ?? PlanetTile.Invalid);
    }

    private static void AfterDeath(Pawn __instance, (ImmortalProbeRecord Record, PlanetTile Tile) __state)
    {
        if (__state.Record != null)
            ImmortalProbeComponent.Instance.ObserveDeath(__state.Record, __instance, __state.Tile);
    }

    private static void PawnGizmos(Pawn __instance, ref IEnumerable<Gizmo> __result)
    {
        if (ImmortalProbeComponent.Enabled) __result = __result.Concat(ImmortalTransfer.PawnCommands(__instance));
    }

    private static void CaravanGizmos(Caravan __instance, ref IEnumerable<Gizmo> __result)
    {
        if (ImmortalProbeComponent.Enabled) __result = __result.Concat(ImmortalTransfer.CaravanCommands(__instance));
    }

    private static void AfterIncident(IncidentWorker __instance, IncidentParms __0, bool __result)
    {
        if (ImmortalProbeComponent.Enabled && __result && __0.target is Map { Parent: ImmortalEnvironmentParent parent })
            ImmortalProbeComponent.Instance?.Note($"Incident {__instance.def.defName} fired on {parent.EnvId}.");
    }

    internal static void RemoveMap(Map map, Action testOtherMap = null)
    {
        if (removableMap != null || map.Parent is not ImmortalEnvironmentParent)
            throw new InvalidOperationException("Invalid immortal map removal token.");
        removableMap = map;
        try
        {
            testOtherMap?.Invoke();
            Current.Game.DeinitAndRemoveMap(map, false);
        }
        finally { removableMap = null; }
    }

    internal static void RemoveFailedParent(ImmortalEnvironmentParent parent)
    {
        removableParent = parent;
        try { parent.Destroy(); }
        finally { removableParent = null; }
    }
}
