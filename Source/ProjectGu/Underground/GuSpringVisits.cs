using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Underground
{
    [StaticConstructorOnStartup]
    public sealed class GuSpringVisits : MapComponent
    {
        private Dictionary<Pawn, Building_GuPocketProbeEndpoint> origins;
        private List<Pawn> pawns;
        private List<Building_GuPocketProbeEndpoint> entrances;

        static GuSpringVisits()
        {
            var harmony = new Harmony("projectgu.livingcultivation.springvisits");
            harmony.Patch(AccessTools.Method(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryTakeOrderedJob)),
                postfix: new HarmonyMethod(typeof(GuSpringVisits), nameof(AfterOrderedJob)));
            harmony.Patch(AccessTools.Method(typeof(Pawn), nameof(Pawn.DeSpawn)),
                prefix: new HarmonyMethod(typeof(GuSpringVisits), nameof(BeforeDespawn)));
        }

        public GuSpringVisits(Map map) : base(map) { }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving && (origins?.Count ?? 0) == 0) return;
            Scribe_Collections.Look(ref origins, "guSpringVisitOrigins", LookMode.Reference, LookMode.Reference,
                ref pawns, ref entrances);
        }

        internal static GuSpringVisits On(Map map) => GuPocketSiteDef.IsSpringCavern(map)
            ? map.GetComponent<GuSpringVisits>() : null;

        internal void Begin(Pawn pawn, Building_GuPocketProbeEndpoint entrance)
        {
            origins ??= new Dictionary<Pawn, Building_GuPocketProbeEndpoint>();
            origins[pawn] = entrance;
        }

        internal Building_GuPocketProbeEndpoint Origin(Pawn pawn) =>
            origins != null && origins.TryGetValue(pawn, out var entrance) ? entrance : null;

        internal void End(Pawn pawn) => origins?.Remove(pawn);

        private static void AfterOrderedJob(Pawn ___pawn, bool __result)
        {
            if (__result) On(___pawn.Map)?.End(___pawn);
        }

        private static void BeforeDespawn(Pawn __instance)
        {
            var visits = On(__instance.Map);
            if (visits != null && Current.Game?.GetComponent<GuPocketProbeComponent>()?.OperationInProgress != true)
                visits.End(__instance);
        }
    }
}
