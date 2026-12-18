using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Immortal
{
    public sealed class Building_GuImmortalEntrance : Building
    {
        private string environmentId;
        private string entranceId;
        private bool inbound;

        internal GuImmortalEnvironmentId EnvironmentId => new(environmentId);
        internal string EntranceId => entranceId;
        internal GuImmortalCrossingDirection Direction => inbound
            ? GuImmortalCrossingDirection.Inbound : GuImmortalCrossingDirection.Outbound;
        internal GuImmortalEnvironmentRecord Land => GuImmortalEnvironments.Instance?.Record(EnvironmentId);
        public override string LabelNoCount => inbound ? base.LabelNoCount : "blessed land exit";

        public override string GetInspectString()
        {
            var land = Land;
            return land == null ? "The passage is closed." : GuImmortalLandPanel.Describe(land);
        }

        internal void Bind(GuImmortalEnvironmentRecord land, string route, bool inbound)
        {
            environmentId = land.Id.Value;
            entranceId = route;
            this.inbound = inbound;
            SetFactionDirect(land.Owner.Faction);
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn)
        {
            foreach (var option in base.GetFloatMenuOptions(pawn)) yield return option;
            var reason = GuImmortalLandCommands.CrossingRefusal(this, pawn);
            if (reason != null)
            {
                yield return new FloatMenuOption(reason, null);
                yield break;
            }
            yield return new FloatMenuOption(GuImmortalLandCommands.CrossingLabel(Direction),
                () => GuImmortalLandCommands.OrderCrossing(this, pawn));
            if (pawn.workSettings?.WorkIsActive(WorkTypeDefOf.Hauling) == true)
                yield return new FloatMenuOption("Haul goods through entrance", () =>
                    Find.Targeter.BeginTargeting(new TargetingParameters
                    {
                        canTargetItems = true,
                        canTargetBuildings = false,
                        canTargetPawns = false
                    }, target =>
                    {
                        var thing = target.Thing;
                        if (thing is not { Spawned: true } || thing.def.category != ThingCategory.Item
                            || thing.IsForbidden(pawn) || !pawn.CanReserveAndReach(thing, PathEndMode.ClosestTouch, Danger.Some))
                        {
                            Messages.Message("The colonist cannot haul that stack.", MessageTypeDefOf.RejectInput, false);
                            return;
                        }
                        GuImmortalLandCommands.OrderCrossing(this, pawn, thing);
                    }, pawn));
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var gizmo in base.GetGizmos()) yield return gizmo;
            var land = Land;
            var route = land?.Routes.Find(candidate => candidate.Id == entranceId);
            bool open = route?.IsOpen(land) == true;

            var cross = new Command_Action
            {
                defaultLabel = GuImmortalLandCommands.CrossingLabel(Direction),
                defaultDesc = "Choose a colonist to cross this entrance.",
                icon = def.uiIcon,
                action = () => GuImmortalLandCommands.ChooseTraveler(this)
            };
            if (!open) cross.Disable("This blessed land entrance is closed.");
            yield return cross;

            var close = new Command_Action
            {
                defaultLabel = GuImmortalLandCommands.Close,
                defaultDesc = "Remove both ends of this entrance.",
                icon = def.uiIcon,
                action = () => GuImmortalLandCommands.CloseRoute(Land, entranceId)
            };
            var reason = GuImmortalLandCommands.CloseRefusal(land, entranceId);
            if (reason != null) close.Disable(reason);
            yield return close;

            var jump = new Command_Action
            {
                defaultLabel = "Jump to other end",
                defaultDesc = inbound ? "View the inside end." : "View the outside end.",
                icon = def.uiIcon,
                action = () =>
                {
                    if (route?.IsOpen(land) == true)
                        CameraJumper.TryJumpAndSelect(inbound ? route.Inside : route.Outside);
                }
            };
            if (!open) jump.Disable("This blessed land entrance is closed.");
            yield return jump;
        }

        internal bool Order(Pawn pawn, Thing goods = null)
        {
            var job = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("GU_ImmortalCrossEntrance"), this, goods);
            if (goods != null) job.count = goods.stackCount;
            return pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref environmentId, "guImmortalEndpointEnvironment");
            Scribe_Values.Look(ref entranceId, "guImmortalEndpointRoute");
            Scribe_Values.Look(ref inbound, "guImmortalEndpointInbound");
        }
    }
}
