using System.Collections.Generic;
using System.Linq;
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
            var reason = GuImmortalLandCommands.CrossingRefusal(this, pawn);
            if (reason != null)
            {
                yield return new FloatMenuOption(reason, null);
                yield break;
            }
            yield return new FloatMenuOption(GuImmortalLandCommands.CrossingLabel(this),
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
                            GuImmortalLandCommands.Reject("The colonist cannot haul that stack.");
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
            var crossing = new Command_Action
            {
                defaultLabel = GuImmortalLandCommands.CrossingLabel(this),
                defaultDesc = "Choose a colonist to walk through this entrance.",
                action = ChooseTraveler
            };
            if (route?.IsOpen(land) != true) crossing.Disable("This blessed land entrance is closed.");
            yield return crossing;

            var close = new Command_Action
            {
                defaultLabel = GuImmortalLandCommands.Label(GuImmortalLandCommands.ActionKind.CloseEntrance),
                defaultDesc = "Close both ends of this entrance.",
                action = () => GuImmortalLandCommands.Execute(GuImmortalLandCommands.ActionKind.CloseEntrance, land, entranceId)
            };
            if (GuImmortalLandCommands.Refusal(GuImmortalLandCommands.ActionKind.CloseEntrance, land, entranceId) is { } reason)
                close.Disable(reason);
            yield return close;

            var opposite = inbound ? route?.Inside : route?.Outside;
            var jump = new Command_Action
            {
                defaultLabel = "Jump to other end",
                defaultDesc = "Move the camera to the other end of this entrance.",
                action = () => GuImmortalLandCommands.JumpToEntrance(opposite)
            };
            if (opposite?.Spawned != true) jump.Disable("That end of the entrance is unavailable.");
            yield return jump;
        }

        private void ChooseTraveler()
        {
            var options = new List<FloatMenuOption>();
            foreach (var pawn in Map.mapPawns.FreeColonistsSpawned.OrderBy(pawn => pawn.LabelShort))
            {
                var reason = GuImmortalLandCommands.CrossingRefusal(this, pawn);
                options.Add(reason == null
                    ? new FloatMenuOption(pawn.LabelShortCap, () => GuImmortalLandCommands.OrderCrossing(this, pawn))
                    : new FloatMenuOption($"{pawn.LabelShortCap} — {reason}", null));
            }
            if (options.Count == 0) GuImmortalLandCommands.Reject("There are no colonists on this map.");
            else Find.WindowStack.Add(new FloatMenu(options));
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
