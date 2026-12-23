using System.Collections.Generic;
using System.Linq;
using ProjectGu.Domain;
using ProjectGu.Springs;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Hunting
{
    public class Designator_GuHuntingZone : Designator_ZoneAdd
    {
        internal const string ZoneLabel = "Hunting zone";

        public Designator_GuHuntingZone()
        {
            zoneTypeToPlace = typeof(Zone_GuHunting);
            defaultLabel = ZoneLabel;
            defaultDesc = "Mark ground for haulers to deploy and replace Gu lures. To attract Liquor Worms, keep the zone within 10 cells of the spirit spring in a moon orchid cavern.";
            icon = GuHuntingCommands.Icon;
            hotKey = null;
        }

        protected override string NewZoneLabel => ZoneLabel;
        protected override Zone MakeNewZone() => new Zone_GuHunting(Map.zoneManager);
        public override bool Visible => GuLureDeployment.Researched;
        public override AcceptanceReport CanDesignateCell(IntVec3 cell) =>
            Visible && CompGuSpiritSpring.PlayerCanAccessEncounterMap(Map) ? base.CanDesignateCell(cell) : false;
    }

    public sealed class Designator_GuHuntingZone_Expand : Designator_GuHuntingZone
    {
        public Designator_GuHuntingZone_Expand()
        {
            defaultLabel = "DesignatorZoneExpand".Translate();
            hotKey = KeyBindingDefOf.Misc6;
        }
    }

    public sealed class Zone_GuHunting : Zone
    {
        private GuHuntingPolicy policy = new();
        internal GuHuntingPolicy Policy => policy;
        private GuHuntingPlanner Planner => Map.GetComponent<GuHuntingPlanner>();
        protected override Color NextZoneColor => new(0.64f, 0.40f, 0.18f, 0.28f);

        public Zone_GuHunting() { }
        internal Zone_GuHunting(ZoneManager manager) : base(Designator_GuHuntingZone.ZoneLabel, manager) { }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref policy, "huntingPolicy");
            policy ??= new();
        }

        public override void PostRegister()
        {
            base.PostRegister();
            Planner.Register(this);
        }

        public override void PostDeregister()
        {
            Planner.Unregister(policy);
            base.PostDeregister();
        }

        public override void AddCell(IntVec3 cell)
        {
            base.AddCell(cell);
            Planner.ZoneCellChanged(this, cell);
        }

        public override void RemoveCell(IntVec3 cell)
        {
            base.RemoveCell(cell);
            Planner.ZoneCellChanged(this, cell);
        }

        public override IEnumerable<Gizmo> GetZoneAddGizmos()
        {
            if (DesignatorUtility.FindAllowedDesignator<Designator_GuHuntingZone_Expand>() is { } expand)
                yield return expand;
        }

        public override string GetInspectString() =>
            $"{base.GetInspectString()}\n{policy.Stock.LabelCap} — {policy.Live.Count} deployed, {policy.Orders.Count} ordered / {policy.Target}\n"
            + $"Reserve: {policy.Reserve} • {policy.Status}";

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var gizmo in base.GetGizmos()) yield return gizmo;
            yield return GuHuntingCommands.Action("Lure", "Choose which lure to deploy here.", policy.Stock.uiIcon, () =>
                Find.WindowStack.Add(new FloatMenu(DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(def => def.GetModExtension<GuLureProperties>() != null)
                    .Select(def => new FloatMenuOption(def.LabelCap, () => Set(stock: def))).ToList())));
            yield return GuHuntingCommands.Action("Lure target", "Set the number of deployed or ordered lures to maintain.", TexButton.Plus, () =>
                Find.WindowStack.Add(new Dialog_Slider("Lure target ({0})", 0, GuHuntingPlanner.MaxTarget,
                    value => Set(target: value), policy.Target)));
            yield return GuHuntingCommands.Action("Lure reserve", "Keep this many accessible, uncommitted lures in stock.", TexCommand.SelectShelf, () =>
                Find.WindowStack.Add(new Dialog_Slider("Lure reserve ({0})", 0, GuHuntingPlanner.MaxReserve,
                    value => Set(reserve: value), policy.Reserve)));
            yield return GuHuntingCommands.Action("Deployment mode", "Choose automatic replacement or a one-time batch.", TexButton.Infinity, () =>
                Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
                {
                    new("Automatic replacement", () => Set(oneTime: false)),
                    new("One-time deployment", () => Set(oneTime: true))
                })));
            yield return new Command_Toggle
            {
                defaultLabel = "Pause deployment",
                defaultDesc = "Pause new orders. Haulers can finish orders already issued.",
                icon = TexCommand.PauseCaravan,
                isActive = () => policy.Paused,
                toggleAction = () => Set(paused: !policy.Paused)
            };
            var renew = GuHuntingCommands.Action("Renew deployment",
                "Allow canceled positions again and start a new batch in one-time mode.", TexCommand.RearmTrap, () => Set(renew: true));
            if (!policy.OneTime && policy.Canceled == 0) renew.Disable("No canceled or one-time orders to renew.");
            yield return renew;
        }

        private void Set(ThingDef stock = null, int? target = null, int? reserve = null,
            bool? oneTime = null, bool? paused = null, bool renew = false) =>
            Planner.TryConfigure(this, stock ?? policy.Stock, target ?? policy.Target, reserve ?? policy.Reserve,
                oneTime ?? policy.OneTime, paused ?? policy.Paused, renew);
    }

    internal static class GuHuntingCommands
    {
        internal static Texture2D Icon => ContentFinder<Texture2D>.Get("ProjectGU/Items/AlcoholSoakedLure/LureA");

        internal static Command_Action Action(string label, string description, Texture2D icon, System.Action action) =>
            new() { defaultLabel = label, defaultDesc = description, icon = icon, action = action };

        internal static Command_Toggle Tend(Map map, IntVec3 cell, ThingDef stock)
        {
            var planner = map.GetComponent<GuHuntingPlanner>();
            return new Command_Toggle
            {
                defaultLabel = "Replace lure",
                defaultDesc = "Keep a lure at this position after the current one is used up.",
                icon = Icon,
                isActive = () => planner.HasSpot(cell),
                toggleAction = () => planner.SetSpot(cell, stock, !planner.HasSpot(cell))
            };
        }
    }

    public sealed class Designator_GuStopTendingLure : Designator
    {
        public Designator_GuStopTendingLure()
        {
            defaultLabel = "Stop tending lure";
            defaultDesc = "Remove automatic replacement from individually tended lure positions.";
            icon = GuHuntingCommands.Icon;
            isOrder = true;
        }

        public override bool Visible => GuLureDeployment.Researched;
        public override AcceptanceReport CanDesignateCell(IntVec3 cell) =>
            Map.GetComponent<GuHuntingPlanner>().HasSpot(cell);
        public override void DesignateSingleCell(IntVec3 cell) =>
            Map.GetComponent<GuHuntingPlanner>().SetSpot(cell, null, false);
    }
}
