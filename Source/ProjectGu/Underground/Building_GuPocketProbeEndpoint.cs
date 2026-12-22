using System.Collections.Generic;
using LudeonTK;
using ProjectGu.Springs;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectGu.Underground
{
    public sealed class Building_GuPocketProbeEndpoint : Building
    {
        private static readonly Vector3 CaveRopeDrawOffset = new(0f, 1f, 1f);
        private Graphic caveRopeGraphic;

        internal bool RejectNextGeneration { get; private set; }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (def.defName != "GU_SpringRopeExit")
            {
                base.DrawAt(drawLoc, flip);
                return;
            }

            caveRopeGraphic ??= GraphicDatabase.Get<Graphic_Single_AgeSecs>(
                def.graphicData.texPath, ShaderDatabase.CaveExitRope, def.graphicData.drawSize, Color.white);
            caveRopeGraphic.Draw(DrawPos + CaveRopeDrawOffset, Rot4.North, this);
        }

        public override string LabelNoCount => Spawned
            ? Map.IsPocketMap ? "return passage to surface"
                : Map.Parent is GuUndergroundLevelParent ? "underground passage" : "underground entrance"
            : base.LabelNoCount;

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            base.DeSpawn(mode);
            Current.Game?.GetComponent<GuPocketProbeComponent>()?.NotifyEndpointRemoved(this);
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selPawn))
                yield return option;
            bool independent = GuPocketProbeComponent.TryGetIndependentEndpoint(this, out var haulSite, out var endpoint);
            if (independent && GuPassageHauling.Supports(haulSite) && selPawn.IsColonistPlayerControlled)
            {
                yield return new FloatMenuOption("Prioritize underground hauling", () => GuPassageHauling.Prioritize(haulSite, selPawn));
                if (GuPassageHauling.CanAssign(haulSite, selPawn))
                    yield return new FloatMenuOption("Assign to underground hauling", () => GuPassageHauling.Assign(haulSite, selPawn));
            }
            if (!Prefs.DevMode && !(independent && haulSite.Kind?.playerTravel == true))
                yield break;
            if (!GuPocketProbeComponent.TryGetSite(this, out GuPocketSiteRecord site) && !independent)
                yield break;

            if (JobDriver_GuPocketProbeTravel.CanTravel(selPawn, this, out string reason))
            {
                JobDef travel = DefDatabase<JobDef>.GetNamed("GU_PocketProbeTravel");
                string label = independent ? IndependentTravelLabel(haulSite, endpoint)
                    : site.Entrance == this ? site.Kind == GuPocketSiteDef.SpiritSpring
                        ? "Enter spirit spring" : "Enter probe cavern" : "Return to surface";
                yield return new FloatMenuOption(label,
                    () => selPawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(travel, this), JobTag.Misc));
            }
            else
            {
                yield return new FloatMenuOption(reason, null);
            }
            // CM1-10: a valid nourishment bill below can be ordered from the surface, as native prioritized work.
            if (selPawn.IsColonistPlayerControlled && GuSpringTravel.NourishOrderOption(selPawn, this) is { } nourish)
                yield return nourish;
        }

        private static string IndependentTravelLabel(GuIndependentSite site, GuIndependentEndpoint endpoint)
        {
            if (!endpoint.IsSurface) return "Use underground passage";
            return site.Kind == GuPocketSiteDef.SpiritSpring && site.DestinationFor(endpoint.EndpointId) is { IsSurface: false }
                ? "Enter spirit spring" : "Enter underground level";
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
                yield return gizmo;
            if (GuSpringTravel.TryDestination(this, true, out _))
                yield return new Command_Action
                {
                    defaultLabel = "View spirit spring",
                    defaultDesc = "View this entrance's underground spring.",
                    icon = def.uiIcon,
                    action = () =>
                    {
                        if (GuSpringTravel.TryDestination(this, true, out var below)) CameraJumper.TryJump(below);
                    }
                };
            if (GuPocketProbeComponent.TryGetIndependentEndpoint(this, out var haulSite, out _) && GuPassageHauling.Supports(haulSite))
            {
                var hauling = GuPassageHauling.HaulingFor(haulSite);
                string worker = hauling.Worker?.LabelShort ?? "the assigned colonist";
                yield return new Command_Toggle
                {
                    defaultLabel = "Underground hauling",
                    defaultDesc = (hauling.Automatic
                        ? "Allow any eligible colonist to collect cargo using their Underground hauling work priority. "
                        : $"Allow {worker} to collect cargo using their Underground hauling work priority. ")
                        + "Pausing keeps any packed cargo in the colonist's inventory.",
                    isActive = () => hauling.Enabled,
                    toggleAction = () => GuPassageHauling.SetEnabled(hauling, !hauling.Enabled)
                };
                if (!hauling.Automatic)
                    yield return new Command_Action
                    {
                        defaultLabel = "Allow any hauler",
                        defaultDesc = "Allow any eligible colonist to take the next underground hauling trip.",
                        action = () => GuPassageHauling.UseAnyWorker(haulSite)
                    };
            }
            if (Prefs.DevMode && (GuPocketProbeComponent.TryGetSite(this, out GuPocketSiteRecord site)
                && site.Entrance == this && !site.GenerationStarted
                || GuPocketProbeComponent.TryGetIndependentEndpoint(this, out var independent, out var end)
                && end.IsSurface && independent.Levels.Exists(level => !level.GenerationStarted)))
            {
                yield return new Command_Toggle
                {
                    defaultLabel = "Reject next generation",
                    defaultDesc = "Reject the next newly generated cavern to test failure cleanup.",
                    isActive = () => RejectNextGeneration,
                    toggleAction = () => RejectNextGeneration = !RejectNextGeneration
                };
            }
        }

        public override string GetInspectString()
        {
            if (GuPocketProbeComponent.TryGetIndependentEndpoint(this, out var independent, out var end))
                return $"{independent.Kind.label}\nSite {independent.SiteId}\nEndpoint {end.EndpointId}"
                    + (end.LevelId == null ? "" : $"\nLevel {end.LevelId}");

            if (!GuPocketProbeComponent.TryGetSite(this, out GuPocketSiteRecord site))
                return base.GetInspectString();

            string destination = site.Entrance == this ? site.Kind?.label ?? "Underground cavern" : "Surface settlement";
            return Prefs.DevMode
                ? $"{destination} · {site.Status}\nSite {site.SiteId}\nLevel {site.LevelId}"
                : $"{destination} · {site.Status}";
        }

        internal bool ConsumeGenerationRejection()
        {
            bool reject = RejectNextGeneration;
            RejectNextGeneration = false;
            return reject;
        }

        [DebugAction("Project GU", "Place pocket probe entrance", actionType = DebugActionType.ToolMap,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void PlaceProbeEntrance() => PlaceEntrance(GuPocketSiteDef.Probe);

        [DebugAction("Project GU", "Place spirit spring cavern entrance", actionType = DebugActionType.ToolMap,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void PlaceSpringEntrance() => PlaceEntrance(GuPocketSiteDef.SpiritSpring);

        [DebugAction("Project GU", "Place authored moon orchid cavern entrance", actionType = DebugActionType.ToolMap,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void PlaceAuthoredSpringEntrance() => PlaceEntrance(GuPocketSiteDef.SpiritSpring, GuSpringOrigin.Authored);

        private static void PlaceEntrance(GuPocketSiteDef kind, GuSpringOrigin origin = GuSpringOrigin.Natural)
        {
            if (!Prefs.DevMode || TrySpawnEntrance(kind, Find.CurrentMap, UI.MouseCell(), origin) == null)
                Messages.Message("Place the entrance on clear, unfogged ground in your surface settlement.",
                    MessageTypeDefOf.RejectInput, false);
        }

        /// <summary>True when a new entrance of this kind may occupy the cell on a surface settlement map.</summary>
        internal static bool CanPlaceEntrance(GuPocketSiteDef kind, Map map, IntVec3 cell) =>
            kind?.IsConfigured == true && (!kind.independentOwner || GuUndergroundLifecycleGuards.Installed)
            && GuPocketProbeComponent.IsSurfaceSettlement(map)
            && cell.InBounds(map) && !cell.Fogged(map) && cell.Standable(map) && cell.GetThingList(map).Count == 0
            && HasEntranceClearance(map, cell, kind.entranceClearance);

        /// <summary>Spawns and registers one entrance. Shared by the developer tool and scenario starts.</summary>
        internal static Building_GuPocketProbeEndpoint TrySpawnEntrance(GuPocketSiteDef kind, Map map, IntVec3 cell,
            GuSpringOrigin origin = GuSpringOrigin.Natural)
        {
            if (!CanPlaceEntrance(kind, map, cell)) return null;
            var registry = Current.Game.GetComponent<GuPocketProbeComponent>();
            GuIndependentEndpoint replacement = null;
            if (kind == GuPocketSiteDef.SpiritSpring && kind.independentOwner
                && !registry.TryGetSpringEntranceSlot(map, cell, out replacement)) return null;
            var entrance = GenSpawn.Spawn(kind.endpoint, cell, map) as Building_GuPocketProbeEndpoint;
            if (entrance?.Spawned != true || entrance.Map != map) return null;
            if (replacement != null) registry.RebindSpringEntrance(replacement, entrance);
            else if (kind.independentOwner) registry.AddIndependentSite(kind, entrance, origin);
            else registry.AddSite(kind, entrance);
            return entrance;
        }

        private static bool HasEntranceClearance(Map map, IntVec3 center, int clearance)
        {
            if (clearance == 0) return true;
            foreach (IntVec3 cell in CellRect.CenteredOn(center, clearance).Cells)
            {
                if (!cell.InBounds(map) || cell.Fogged(map) || !cell.Standable(map)
                    || cell.GetTerrain(map).IsWater || cell.GetEdifice(map) != null)
                    return false;
                foreach (Thing thing in cell.GetThingList(map))
                    if (thing is Blueprint or Frame || thing.def.category == ThingCategory.Building)
                        return false;
            }
            return true;
        }
    }
}
