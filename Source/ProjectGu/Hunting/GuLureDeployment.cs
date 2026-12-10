using System.Collections.Generic;
using System.Linq;
using ProjectGu.Domain;
using ProjectGu.Springs;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectGu.Hunting
{
    internal static class GuLureDeployment
    {
        internal static DesignationDef Order => DefDatabase<DesignationDef>.GetNamed("GU_DeployLure");
        internal static ThingDef Stock => DefDatabase<ThingDef>.GetNamed("GU_AlcoholSoakedLure");
        private static ThingDef Deployed => DefDatabase<ThingDef>.GetNamed("GU_DeployedLure");
        private static ThingDef Marker => DefDatabase<ThingDef>.GetNamed("GU_LureDeploymentMarker");

        internal static GuLureDeploymentMarker MarkerAt(Map map, IntVec3 cell) =>
            cell.GetFirstThing<GuLureDeploymentMarker>(map);

        internal static void EnsureMarker(Map map, IntVec3 cell)
        {
            if (MarkerAt(map, cell) == null) GenSpawn.Spawn(Marker, cell, map);
        }

        internal static void WithdrawOrder(Map map, IntVec3 cell) => map.designationManager.TryRemoveDesignation(cell, Order);

        internal static void CompleteOrder(Map map, IntVec3 cell)
        {
            if (MarkerAt(map, cell) is { } marker) marker.Completed = true;
            map.designationManager.TryRemoveDesignation(cell, Order);
        }

        internal static bool CanSetOut(Map map, IntVec3 cell) =>
            map != null && cell.InBounds(map) && !cell.Fogged(map) && cell.Standable(map)
            && !cell.GetThingList(map).Any(thing => thing is Building_GuDeployedLure
                || thing.def.entityDefToBuild == Deployed || GenSpawn.SpawningWipes(Deployed, thing.def));

        // The caller supplies the destination and stock. A future zone can use the same job and placement validation.
        internal static Job MakeJob(Pawn pawn, IntVec3 cell, ThingDef stock)
        {
            if (!pawn.IsColonistPlayerControlled || stock?.GetModExtension<GuLureProperties>() == null
                || !CompGuSpiritSpring.PlayerCanAccessEncounterMap(pawn.Map) || !CanSetOut(pawn.Map, cell)
                || !pawn.CanReserveAndReach(cell, PathEndMode.OnCell, pawn.NormalMaxDanger())) return null;
            var item = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(stock),
                PathEndMode.ClosestTouch, TraverseParms.For(pawn), validator: thing => !thing.IsForbidden(pawn)
                    && pawn.CanReserve(thing, 1, 1));
            if (item == null) return null;
            var job = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("GU_DeployLure"), cell, item);
            job.count = 1;
            return job;
        }

        internal static bool TrySetOut(Pawn pawn, IntVec3 cell, Thing lure)
        {
            var map = pawn.Map;
            if (pawn.Position != cell || !CompGuSpiritSpring.PlayerCanAccessEncounterMap(map)
                || !CanSetOut(map, cell) || lure != pawn.carryTracker.CarriedThing
                || lure is not { stackCount: 1 } || lure.IsForbidden(pawn)
                || lure.def.GetModExtension<GuLureProperties>() is not { } properties) return false;

            var deployed = (Building_GuDeployedLure)ThingMaker.MakeThing(Deployed);
            deployed.Initialize(map, cell, lure, properties);
            deployed.SetFaction(Faction.OfPlayer);
            try
            {
                // The empty fixture is disposable. Transfer the original item only after native placement succeeds.
                GenSpawn.Spawn(deployed, cell, map);
                return deployed.Spawned && pawn.carryTracker.innerContainer.TryTransferToContainer(lure,
                    deployed.GetDirectlyHeldThings(), 1, false) == 1;
            }
            finally
            {
                if (!deployed.Destroyed && !deployed.GetDirectlyHeldThings().Contains(lure)) deployed.Destroy();
            }
        }
    }

    public sealed class Designator_GuDeployLure : Designator
    {
        public Designator_GuDeployLure()
        {
            defaultLabel = "Deploy Gu lure";
            defaultDesc = "Mark a position for a hauler to set out one alcohol-soaked lure.";
            icon = ContentFinder<Texture2D>.Get("ProjectGU/Items/AlcoholSoakedLure/LureA");
            useMouseIcon = true;
            isOrder = true;
            soundSucceeded = SoundDefOf.Designate_Claim;
        }

        public override bool Visible => DefDatabase<ResearchProjectDef>.GetNamed("GU_BasicGuHunting").IsFinished;
        protected override DesignationDef Designation => GuLureDeployment.Order;

        public override AcceptanceReport CanDesignateCell(IntVec3 cell)
        {
            if (!CompGuSpiritSpring.PlayerCanAccessEncounterMap(Map) || !GuLureDeployment.CanSetOut(Map, cell))
                return "Choose an open cell on an accessible colony map.";
            if (Map.designationManager.DesignationAt(cell, Designation) != null) return "A lure is already ordered here.";
            return true;
        }

        public override void DesignateSingleCell(IntVec3 cell)
        {
            Map.designationManager.AddDesignation(new Designation(cell, Designation));
            GuLureDeployment.EnsureMarker(Map, cell);
        }
    }

    public sealed class GuLureDeploymentMarker : Thing
    {
        internal bool Completed { get; set; }

        public override string GetInspectString() => "Waiting for a hauler to set out a lure.";

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            var map = Map;
            base.DeSpawn(mode);
            GuLureDeployment.WithdrawOrder(map, Position);
        }
    }

    public sealed class WorkGiver_GuDeployLure : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.OnCell;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) =>
            !pawn.Map.designationManager.AnySpawnedDesignationOfDef(GuLureDeployment.Order)
            || pawn.Map.listerThings.ThingsOfDef(GuLureDeployment.Stock).Count == 0;

        public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn) =>
            pawn.Map.designationManager.SpawnedDesignationsOfDef(GuLureDeployment.Order).Select(order => order.target.Cell);

        public override Job JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false)
        {
            if (pawn.Map.designationManager.DesignationAt(cell, GuLureDeployment.Order) == null) return null;
            var job = GuLureDeployment.MakeJob(pawn, cell, GuLureDeployment.Stock);
            if (job != null && GuLureDeployment.MarkerAt(pawn.Map, cell) is { } marker)
                job.SetTarget(TargetIndex.C, marker);
            else if (job != null)
                job.SetTarget(TargetIndex.C, cell);
            return job;
        }
    }

    public sealed class JobDriver_GuDeployLure : JobDriver
    {
        private bool OrderAvailable() => job.targetC switch
        {
            { Thing: GuLureDeploymentMarker marker } => marker.Spawned && marker.Map == pawn.Map,
            // Saves from before selectable markers can still carry a cell target.
            { IsValid: true } order => pawn.Map.designationManager.DesignationAt(order.Cell, GuLureDeployment.Order) != null,
            _ => false
        };

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            pawn.IsColonistPlayerControlled && OrderAvailable() && GuLureDeployment.CanSetOut(pawn.Map, job.targetA.Cell)
            && job.targetB.Thing is { Spawned: true } stock && !stock.IsForbidden(pawn)
            && pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed)
            && pawn.Reserve(stock, job, 1, 1, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => !OrderAvailable() || !GuLureDeployment.CanSetOut(pawn.Map, job.targetA.Cell));
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(TargetIndex.B);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B);
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell)
                .FailOn(() => pawn.carryTracker.CarriedThing != job.targetB.Thing || job.targetB.Thing == null);

            var deploy = ToilMaker.MakeToil("DeployGuLure");
            deploy.initAction = () =>
            {
                if (!GuLureDeployment.TrySetOut(pawn, job.targetA.Cell, job.targetB.Thing))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                GuLureDeployment.CompleteOrder(pawn.Map, job.targetA.Cell);
            };
            deploy.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return deploy;
        }
    }
}
