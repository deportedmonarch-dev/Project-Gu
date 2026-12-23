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
        internal static ThingDef Deployed => DefDatabase<ThingDef>.GetNamed("GU_DeployedLure");
        internal static ThingDef Marker => DefDatabase<ThingDef>.GetNamed("GU_LureDeploymentMarker");
        internal static bool Researched => DefDatabase<ResearchProjectDef>.GetNamed("GU_BasicGuHunting").IsFinished;

        internal static GuLureDeploymentMarker MarkerAt(Map map, IntVec3 cell) =>
            cell.GetFirstThing<GuLureDeploymentMarker>(map);

        internal static void EnsureMarker(Map map, IntVec3 cell)
        {
            if (MarkerAt(map, cell) == null) GenSpawn.Spawn(Marker, cell, map);
        }

        internal static bool IssueOrder(Map map, IntVec3 cell, ThingDef stock, int owner)
        {
            if (!CanSetOut(map, cell) || map.designationManager.DesignationAt(cell, Order) != null
                || MarkerAt(map, cell) != null) return false;
            var marker = (GuLureDeploymentMarker)ThingMaker.MakeThing(Marker);
            marker.Initialize(stock, owner);
            map.designationManager.AddDesignation(new Designation(cell, Order));
            try
            {
                GenSpawn.Spawn(marker, cell, map);
                return marker.Spawned;
            }
            finally
            {
                if (!marker.Spawned) WithdrawOrder(map, cell);
            }
        }

        internal static void WithdrawOrder(Map map, IntVec3 cell) => map.designationManager.TryRemoveDesignation(cell, Order);

        internal static void CompleteOrder(Map map, IntVec3 cell)
        {
            if (MarkerAt(map, cell) is { } marker)
            {
                marker.Completed = true;
                map.GetComponent<GuHuntingPlanner>().OrderCompleted(marker);
            }
            map.designationManager.TryRemoveDesignation(cell, Order);
        }

        internal static bool CanSetOut(Map map, IntVec3 cell) =>
            map != null && cell.InBounds(map) && !cell.Fogged(map) && cell.Standable(map)
            && !cell.GetThingList(map).Any(thing => thing is Building_GuDeployedLure
                || thing.def.entityDefToBuild == Deployed || GenSpawn.SpawningWipes(Deployed, thing.def));

        internal static bool ManagedStockAllowed(Pawn pawn, Thing item) =>
            !item.IsForbidden(Faction.OfPlayer) && !item.IsForbidden(pawn) && item.Position.InAllowedArea(pawn);

        internal static Job MakeJob(Pawn pawn, IntVec3 cell, ThingDef stock, bool managed)
        {
            if (!pawn.IsColonistPlayerControlled || stock?.GetModExtension<GuLureProperties>() == null
                || !CompGuSpiritSpring.PlayerCanAccessEncounterMap(pawn.Map)
                || pawn.Map.listerThings.ThingsOfDef(stock).Count == 0 || !CanSetOut(pawn.Map, cell)
                || !pawn.CanReserveAndReach(cell, PathEndMode.OnCell, pawn.NormalMaxDanger())) return null;
            var item = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(stock),
                PathEndMode.ClosestTouch, TraverseParms.For(pawn), validator: thing =>
                    (managed ? ManagedStockAllowed(pawn, thing) : !thing.IsForbidden(pawn))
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
            defaultDesc = "Mark a position for a hauler to set out one alcohol-soaked lure.\n\nTo attract a Liquor Worm, place it so the spirit spring of a moon orchid cavern is inside the ring. After half a day, the scent has one chance to draw a worm out.";
            icon = ContentFinder<Texture2D>.Get("ProjectGU/Items/AlcoholSoakedLure/LureA");
            useMouseIcon = true;
            isOrder = true;
            soundSucceeded = SoundDefOf.Designate_Claim;
        }

        public override bool Visible => GuLureDeployment.Researched;
        protected override DesignationDef Designation => GuLureDeployment.Order;

        public override AcceptanceReport CanDesignateCell(IntVec3 cell)
        {
            if (!CompGuSpiritSpring.PlayerCanAccessEncounterMap(Map) || !GuLureDeployment.CanSetOut(Map, cell))
                return "Choose an open cell on an accessible colony map.";
            if (Map.designationManager.DesignationAt(cell, Designation) != null) return "A lure is already ordered here.";
            return true;
        }

        public override void DesignateSingleCell(IntVec3 cell) =>
            GuLureDeployment.IssueOrder(Map, cell, GuLureDeployment.Stock, GuHuntingPlanner.Manual);

        public override void SelectedUpdate()
        {
            base.SelectedUpdate();
            DrawScentRange(UI.MouseCell());
        }

        /// <summary>The range the lure would have here, matching the ring of a deployed lure.</summary>
        internal void DrawScentRange(IntVec3 cell)
        {
            if (cell.InBounds(Map) && GuLureDeployment.Stock.GetModExtension<GuLureProperties>() is { } properties)
                GenDraw.DrawRadiusRing(cell, properties.scentRadius);
        }
    }

    public sealed class GuLureDeploymentMarker : Thing
    {
        private ThingDef stock;
        private int owner = GuHuntingPlanner.Manual;
        internal ThingDef Stock => stock ?? GuLureDeployment.Stock;
        internal int Owner => owner;
        internal bool Completed { get; set; }
        internal bool Recalled { get; set; }

        internal void Initialize(ThingDef lure, int request)
        {
            stock = lure;
            owner = request;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref stock, "huntingStock");
            Scribe_Values.Look(ref owner, "huntingOwner", GuHuntingPlanner.Manual);
        }

        public override string GetInspectString() => $"Waiting for a hauler to set out {Stock.label}.";

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var gizmo in base.GetGizmos()) yield return gizmo;
            if (Spawned && owner == GuHuntingPlanner.Manual)
                yield return GuHuntingCommands.Tend(Map, Position, Stock);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            map.GetComponent<GuHuntingPlanner>().MarkerChanged(this, true);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            var map = Map;
            var planner = map.GetComponent<GuHuntingPlanner>();
            planner.MarkerChanged(this, false);
            base.DeSpawn(mode);
            planner.OrderCanceled(this);
            GuLureDeployment.WithdrawOrder(map, Position);
        }
    }

    public sealed class WorkGiver_GuDeployLure : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.OnCell;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) =>
            !pawn.Map.designationManager.AnySpawnedDesignationOfDef(GuLureDeployment.Order)
            || pawn.Map.listerThings.ThingsOfDef(GuLureDeployment.Stock).Count == 0
                && !pawn.Map.GetComponent<GuHuntingPlanner>().HasManagedStock();

        public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn) =>
            pawn.Map.designationManager.SpawnedDesignationsOfDef(GuLureDeployment.Order).Select(order => order.target.Cell);

        public override Job JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false)
        {
            if (pawn.Map.designationManager.DesignationAt(cell, GuLureDeployment.Order) == null) return null;
            var marker = GuLureDeployment.MarkerAt(pawn.Map, cell);
            var planner = pawn.Map.GetComponent<GuHuntingPlanner>();
            if (marker != null && !planner.Authorizes(marker, pawn)) return null;
            var job = GuLureDeployment.MakeJob(pawn, cell, marker?.Stock ?? GuLureDeployment.Stock,
                managed: marker is { Owner: not GuHuntingPlanner.Manual });
            if (job != null && marker != null)
            {
                job.SetTarget(TargetIndex.C, marker);
                planner.JobIssued(marker);
            }
            else if (job != null)
                job.SetTarget(TargetIndex.C, cell);
            return job;
        }
    }

    public sealed class JobDriver_GuDeployLure : JobDriver
    {
        private GuLureDeploymentMarker Marker => job.targetC.Thing as GuLureDeploymentMarker;
        private GuHuntingPlanner Planner => pawn.Map.GetComponent<GuHuntingPlanner>();

        private bool OrderAvailable() => job.targetC switch
        {
            { Thing: GuLureDeploymentMarker marker } => marker.Spawned && marker.Map == pawn.Map
                && GuLureDeployment.MarkerAt(pawn.Map, job.targetA.Cell) == marker && Planner.Authorizes(marker, pawn),
            // Saves from before selectable markers can still carry a cell target.
            { IsValid: true } order => pawn.Map.designationManager.DesignationAt(order.Cell, GuLureDeployment.Order) != null,
            _ => false
        };

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!pawn.IsColonistPlayerControlled || !OrderAvailable() || !GuLureDeployment.CanSetOut(pawn.Map, job.targetA.Cell)
                || job.targetB.Thing is not { Spawned: true } stock || stock.IsForbidden(pawn)
                || Marker != null && (stock.def != Marker.Stock || !Planner.SiteUsable(Marker)
                    || !Planner.CanSpend(Marker, pawn, job, true))
                || Marker is { Owner: not GuHuntingPlanner.Manual } && !GuLureDeployment.ManagedStockAllowed(pawn, stock)
                || !pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed)) return false;
            if (pawn.Reserve(stock, job, 1, 1, null, errorOnFailed)) return true;
            pawn.Map.reservationManager.Release(job.targetA, pawn, job);
            return false;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => !OrderAvailable() || !GuLureDeployment.CanSetOut(pawn.Map, job.targetA.Cell));
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(TargetIndex.B);
            var pickup = Toils_Haul.StartCarryThing(TargetIndex.B);
            var startCarry = pickup.initAction;
            pickup.initAction = () =>
            {
                if (Marker is { Owner: not GuHuntingPlanner.Manual } marker
                    && (!OrderAvailable() || job.targetB.Thing is not { Spawned: true } stock
                        || stock.def != marker.Stock || !GuLureDeployment.ManagedStockAllowed(pawn, stock)
                        || !pawn.Map.reservationManager.ReservedBy(stock, pawn, job)
                        || !Planner.SiteUsable(marker) || !Planner.CanSpend(marker, pawn, job, true)))
                    EndJobWith(JobCondition.Incompletable);
                else startCarry();
            };
            yield return pickup;
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell)
                .FailOn(() => pawn.carryTracker.CarriedThing != job.targetB.Thing || job.targetB.Thing == null);

            var deploy = ToilMaker.MakeToil("DeployGuLure");
            deploy.initAction = () =>
            {
                if (!OrderAvailable() || Marker is { Owner: not GuHuntingPlanner.Manual } marker
                    && (!pawn.Map.reservationManager.ReservedBy(job.targetA, pawn, job)
                        || !Planner.SiteUsable(marker) || !Planner.CanSpend(marker, pawn, job, false))
                    || !GuLureDeployment.TrySetOut(pawn, job.targetA.Cell, job.targetB.Thing))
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
