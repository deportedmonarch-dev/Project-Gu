using System.Linq;
using HarmonyLib;
using ProjectGu.Springs;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Hunting
{
    [StaticConstructorOnStartup]
    internal static class GuLureNativeOrders
    {
        static GuLureNativeOrders()
        {
            var harmony = new Harmony("projectgu.livingcultivation.lureorders");
            harmony.Patch(AccessTools.DeclaredMethod(typeof(DesignationManager), nameof(DesignationManager.RemoveDesignation)),
                postfix: Patch(nameof(AfterDesignationRemoved)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Designator_Cancel), nameof(Designator_Cancel.CanDesignateThing)),
                postfix: Patch(nameof(CanCancelMarker)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Designator_Cancel), nameof(Designator_Cancel.DesignateThing)),
                prefix: Patch(nameof(CancelMarker)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Designator_Uninstall), nameof(Designator_Uninstall.CanDesignateThing)),
                postfix: Patch(nameof(CanUninstallLure)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(MinifyUtility), nameof(MinifyUtility.Uninstall)),
                prefix: Patch(nameof(CanFinishUninstall)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(MinifyUtility), nameof(MinifyUtility.MakeMinified)),
                prefix: Patch(nameof(BeforePack)), postfix: Patch(nameof(AfterPack)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Toils_Construct), nameof(Toils_Construct.UninstallIfMinifiable)),
                postfix: Patch(nameof(GuardReinstallPickup)));
        }

        private static HarmonyMethod Patch(string name) => new HarmonyMethod(typeof(GuLureNativeOrders), name);

        private static void AfterDesignationRemoved(DesignationManager __instance, Designation des)
        {
            if (des.def.defName != "GU_DeployLure") return;
            var map = __instance.map;
            var cell = des.target.Cell;
            if (!cell.InBounds(map)) return;
            var marker = GuLureDeployment.MarkerAt(map, cell);
            marker?.Destroy();
            if (marker?.Completed == true) return;

            // A shift-queued job can hold both reservations before any of its toils run.
            // Native job cleanup releases them and drops any carried item.
            var target = new LocalTargetInfo(cell);
            var jobs = map.reservationManager.ReservationsReadOnly
                .Where(reservation => reservation.Target == target && reservation.Job?.def.driverClass == typeof(JobDriver_GuDeployLure))
                .ToArray();
            foreach (var reservation in jobs)
                reservation.Claimant.jobs.EndCurrentOrQueuedJob(reservation.Job, JobCondition.InterruptForced, startNewJob: false);
        }

        private static void CanCancelMarker(Thing t, ref AcceptanceReport __result)
        {
            if (t is GuLureDeploymentMarker { Spawned: true }) __result = true;
        }

        private static bool CancelMarker(Thing t)
        {
            if (t is not GuLureDeploymentMarker marker) return true;
            if (marker.Spawned) GuLureDeployment.WithdrawOrder(marker.Map, marker.Position);
            return false;
        }

        private static void CanUninstallLure(Thing t, ref AcceptanceReport __result)
        {
            if (t is Building_GuDeployedLure { CanRecover: false }) __result = false;
        }

        private static bool CanFinishUninstall(Thing th) => th is not Building_GuDeployedLure { CanRecover: false };

        private static void BeforePack(Thing thing, out Map __state) =>
            __state = thing is Building_GuDeployedLure { Spawned: true } ? thing.Map : null;

        private static void AfterPack(Thing thing, MinifiedThing __result, Map __state)
        {
            if (__state != null && __result != null)
                __state.GetComponent<GuHuntingPlanner>().SetSpot(thing.Position, null, false);
        }

        private static void GuardReinstallPickup(TargetIndex thingInd, Toil __result) =>
            __result.FailOn(toil => toil.actor.CurJob.GetTarget(thingInd).Thing is Building_GuDeployedLure { CanRecover: false });
    }

    public sealed class PlaceWorker_GuReinstallLure : PlaceWorker
    {
        public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map,
            Thing thingToIgnore = null, Thing thing = null)
        {
            if (!CompGuSpiritSpring.PlayerCanAccessEncounterMap(map) || !GuLureDeployment.CanSetOut(map, loc)
                || GuLureDeployment.MarkerAt(map, loc) != null)
                return "Choose an open cell on an accessible colony map.";
            if (thing is Building_GuDeployedLure { Spawned: true, CanRecover: false })
                return "This lure cannot be recovered.";
            return true;
        }
    }
}
