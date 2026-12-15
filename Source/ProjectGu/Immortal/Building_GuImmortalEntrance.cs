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
            var route = land?.Routes.Find(candidate => candidate.Id == entranceId);
            if (route?.IsOpen(land) != true) return "The passage is closed.";
            return inbound ? $"Leads to {land.Owner?.LabelShort ?? "its owner"}'s blessed land."
                : "Leads back to the surface.";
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
            var environments = GuImmortalEnvironments.Instance;
            var reason = environments?.CrossingRefusal(Land, EntranceId, Direction, pawn, out _);
            if (reason == null && !pawn.CanReach(this, PathEndMode.Touch, Danger.Some))
                reason = "There is no path to the entrance.";
            if (reason != null)
            {
                yield return new FloatMenuOption(reason, null);
                yield break;
            }
            yield return new FloatMenuOption(inbound ? "Enter blessed land" : "Leave blessed land", () => Order(pawn));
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
                        Order(pawn, thing);
                    }, pawn));
        }

        internal void Order(Pawn pawn, Thing goods = null)
        {
            var def = DefDatabase<JobDef>.GetNamed("GU_ImmortalCrossEntrance");
            var job = JobMaker.MakeJob(def, this, goods);
            if (goods != null) job.count = goods.stackCount;
            pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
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
