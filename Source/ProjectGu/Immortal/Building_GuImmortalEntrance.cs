using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectGu.Immortal
{
    public sealed class Building_GuImmortalEntrance : Building
    {
        private const string OpenHatchTexture = "Things/Building/AncientHatch/AncientHatch_Open";
        private Graphic openHatchGraphic;
        private string environmentId;
        private string entranceId;
        private bool inbound;

        internal GuImmortalEnvironmentId EnvironmentId => new(environmentId);
        internal string EntranceId => entranceId;
        internal GuImmortalCrossingDirection Direction => inbound
            ? GuImmortalCrossingDirection.Inbound : GuImmortalCrossingDirection.Outbound;
        internal GuImmortalEnvironmentRecord Land => GuImmortalEnvironments.Instance?.Record(EnvironmentId);
        public override string LabelNoCount => inbound ? base.LabelNoCount : "blessed land exit";

        public override Graphic Graphic => ModsConfig.OdysseyActive
            ? openHatchGraphic ??= GraphicDatabase.Get<Graphic_Single>(
                OpenHatchTexture, ShaderDatabase.Cutout, def.graphicData.drawSize, Color.white)
            : base.Graphic;

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            GenMapUI.DrawThingLabel(GenMapUI.LabelDrawPosFor(this, -1.1f), LabelCap, GenMapUI.DefaultThingLabelColor);
        }

        public override string GetInspectString()
        {
            var land = Land;
            var route = land?.Routes.Find(candidate => candidate.Id == entranceId);
            if (route?.IsOpen(land) != true) return "The passage is closed.";
            return $"{GuImmortalLandPanel.State(land)}\n{GuImmortalLandPanel.EndLocations(land, route)}";
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var gizmo in base.GetGizmos()) yield return gizmo;
            var land = Land;
            var route = land?.Routes.Find(candidate => candidate.Id == entranceId);
            if (route?.IsOpen(land) != true || Faction != Faction.OfPlayer) yield break;

            yield return new Command_Action
            {
                defaultLabel = GuImmortalLandCommands.CrossingLabel(this),
                defaultDesc = "Choose a colonist to walk through this entrance.",
                icon = TexCommand.GatherSpotActive,
                action = ChooseTraveler
            };
            var close = new Command_Action
            {
                defaultLabel = GuImmortalLandCommands.Label(GuImmortalLandAction.CloseEntrance),
                defaultDesc = "Close both ends of this entrance.",
                icon = TexCommand.HoldOpen,
                action = () => GuImmortalLandCommands.CloseEntrance(land, route)
            };
            var refusal = GuImmortalLandCommands.ReadAvailability(land).Refusal(GuImmortalLandAction.CloseEntrance);
            if (refusal != null) close.Disable(refusal);
            yield return close;
            yield return new Command_Action
            {
                defaultLabel = "Jump to other end",
                defaultDesc = "Move the camera to the other end of this entrance.",
                icon = TexCommand.SelectCarriedThing,
                action = () => GuImmortalLandPanel.JumpToEnd(inbound ? route.Inside : route.Outside)
            };
        }

        private void ChooseTraveler()
        {
            var options = new List<FloatMenuOption>();
            foreach (var pawn in Map.mapPawns.FreeColonistsSpawned)
            {
                var reason = GuImmortalLandCommands.CrossingRefusal(this, pawn);
                options.Add(reason == null ? new FloatMenuOption(pawn.LabelShortCap, () => GuImmortalLandCommands.OrderCrossing(this, pawn))
                    : new FloatMenuOption($"{pawn.LabelShortCap} ({reason})", null));
            }
            if (options.Count == 0) options.Add(new FloatMenuOption("No colonists on this map.", null));
            Find.WindowStack.Add(new FloatMenu(options));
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
            yield return new FloatMenuOption(GuImmortalLandCommands.CrossingLabel(this), () => GuImmortalLandCommands.OrderCrossing(this, pawn));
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
