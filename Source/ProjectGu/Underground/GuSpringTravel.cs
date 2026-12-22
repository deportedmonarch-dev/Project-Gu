using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProjectGu.Springs;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ProjectGu.Underground
{
    [DefOf]
    public static class GuSpringTravelDefOf
    {
        public static JobDef GU_TravelForSpringWork;
        public static JobDef GU_TravelForSpringNourishment;
        public static JobDef GU_ReturnFromSpring;

        static GuSpringTravelDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GuSpringTravelDefOf));
    }

    internal static class GuSpringTravel
    {
        // Waylith's public area property only exposes the area on the pawn's current map.
        private static readonly AccessTools.FieldRef<Pawn_PlayerSettings, Dictionary<Map, Area>> AllowedAreas =
            AccessTools.FieldRefAccess<Pawn_PlayerSettings, Dictionary<Map, Area>>("allowedAreas");

        private static GuPocketProbeComponent Registry => Current.Game?.GetComponent<GuPocketProbeComponent>();

        internal static bool TryDestination(Building_GuPocketProbeEndpoint origin, bool fromSurface,
            out Building_GuPocketProbeEndpoint destination)
        {
            destination = null;
            if (!GuUndergroundLifecycleGuards.Installed || origin?.Spawned != true) return false;
            if (GuPocketProbeComponent.TryGetIndependentEndpoint(origin, out var site, out var from))
            {
                if (site.Kind != GuPocketSiteDef.SpiritSpring || !site.Kind.playerTravel || from.IsSurface != fromSurface
                    || site.DestinationFor(from.EndpointId) is not { } to || to.IsSurface == fromSurface
                    || !GuPocketProbeComponent.ValidateIndependentEndpoints(site, from, to)) return false;
                destination = to.Anchor;
                return true;
            }
            if (!GuPocketProbeComponent.TryGetSite(origin, out var legacy) || legacy.Kind != GuPocketSiteDef.SpiritSpring
                || origin != (fromSurface ? legacy.Entrance : legacy.Exit) || !GuPocketProbeComponent.HasValidRoute(legacy))
                return false;
            destination = fromSurface ? legacy.Exit : legacy.Entrance;
            return true;
        }

        internal static bool Eligible(Pawn pawn) => pawn.IsColonistPlayerControlled && !pawn.Drafted && !pawn.Downed
            && !pawn.InMentalState && pawn.GetLord() == null && pawn.mindState.duty == null;

        private static bool Ready(Pawn pawn, Building_GuPocketProbeEndpoint from, Building_GuPocketProbeEndpoint to) =>
            Registry is { OperationInProgress: false } && Eligible(pawn)
            && JobDriver_GuPocketProbeTravel.CanUsePassage(pawn, from, out _)
            && !from.IsForbidden(pawn) && AllowedOnArrival(pawn, to)
            && JobDriver_GuPocketProbeTravel.CanLand(from.Map, from.Position, pawn)
            && JobDriver_GuPocketProbeTravel.CanLand(to.Map, to.Position, pawn);

        private static bool AllowedOnArrival(Pawn pawn, Thing thing) => !thing.IsForbidden(pawn.Faction)
            && !thing.IsForbidden(pawn.HostFaction)
            && (pawn.playerSettings is not { RespectsAllowedArea: true } settings
                || !AllowedAreas(settings).TryGetValue(thing.Map, out var area)
                || area == null || area.TrueCount == 0 || area[thing.Position]);

        internal static Job PlanWork(Pawn pawn, bool nourish)
        {
            var map = pawn.Map;
            var entranceDef = GuPocketSiteDef.SpiritSpring?.endpoint;
            if (map == null || entranceDef == null || !map.listerThings.AnyThingWithDef(entranceDef)
                || !GuPocketProbeComponent.IsSurfaceSettlement(map) || !CanWork(pawn, nourish)) return null;
            var entrances = map.listerThings.ThingsOfDef(entranceDef);
            foreach (var thing in entrances)
            {
                if (thing is not Building_GuPocketProbeEndpoint from || !TryDestination(from, true, out var to))
                    continue;
                foreach (var spring in to.Map.listerThings.ThingsOfDef(GuManagedSpringDefOf.GU_SpiritSpring))
                    if (WorkAvailable(pawn, to, spring, nourish) && Ready(pawn, from, to)
                        && pawn.CanReserveAndReach(from, PathEndMode.Touch, pawn.NormalMaxDanger())
                        && CanReachWork(pawn, to, spring))
                        return JobMaker.MakeJob(nourish ? GuSpringTravelDefOf.GU_TravelForSpringNourishment
                            : GuSpringTravelDefOf.GU_TravelForSpringWork, from, spring);
            }
            return null;
        }

        /// <summary>A player's prioritized order ignores the schedule, as native prioritized work does; the work type still applies.</summary>
        private static bool CanWork(Pawn pawn, bool nourish, bool ordered = false) => Eligible(pawn)
            && pawn.workSettings?.WorkIsActive(nourish ? GuCultivationWork.Type : WorkTypeDefOf.PlantCutting) == true
            && (ordered || pawn.timetable == null || pawn.timetable.CurrentAssignment == TimeAssignmentDefOf.Work
                || pawn.timetable.CurrentAssignment == TimeAssignmentDefOf.Anything)
            && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

        // ---- CM1-10: native right-click prioritized nourishment from the surface entrance ------------------------------

        private static WorkGiverDef SpringBillsGiver => DefDatabase<WorkGiverDef>.GetNamedSilentFail("GU_DoSpringBills");

        /// <summary>
        /// The surface entrance's "Prioritize nourishing spirit spring" option. Shown only while a nourishment bill below needs
        /// doing (as native bills show nothing when no bill needs doing); disabled with the native "Cannot ..." wording when this
        /// pawn may not take it. The order travels with the existing job, then does the bill at once through the native bill work
        /// giver, then returns home as an autonomous visit would. Bill, work, reservation and area rules are the existing ones.
        /// </summary>
        internal static FloatMenuOption NourishOrderOption(Pawn pawn, Building_GuPocketProbeEndpoint from)
        {
            if (pawn == null || !TryDestination(from, true, out var to)) return null;
            var springs = to.Map.listerThings.ThingsOfDef(GuManagedSpringDefOf.GU_SpiritSpring).OfType<Building_GuSpiritSpring>()
                .Where(spring => !spring.Fogged() && spring.BillStack.Bills.Any(bill => bill is Bill_GuSpringNourishment && bill.ShouldDoNow()))
                .ToList();
            if (springs.Count == 0) return null;
            string reason = NourishOrderRefusal(pawn, from, to, springs, out var target);
            if (reason != null) return new FloatMenuOption($"Cannot nourish spirit spring: {reason}", null);
            return new FloatMenuOption("Prioritize nourishing spirit spring", () =>
            {
                if (NourishOrderRefusal(pawn, from, to, springs, out var chosen) is { } refusal)
                {
                    Messages.Message($"Cannot nourish spirit spring: {refusal}.", pawn, MessageTypeDefOf.RejectInput, false);
                    return;
                }
                var job = JobMaker.MakeJob(GuSpringTravelDefOf.GU_TravelForSpringNourishment, from, chosen);
                var giver = DefDatabase<WorkGiverDef>.GetNamed("GU_TravelForSpringNourishment").Worker;
                pawn.jobs.TryTakeOrderedJobPrioritizedWork(job, giver, from.Position);
            });
        }

        /// <summary>Why this pawn cannot take the order now, in the order native prioritized work explains it; null when it can.</summary>
        internal static string NourishOrderRefusal(Pawn pawn, Building_GuPocketProbeEndpoint from, Building_GuPocketProbeEndpoint to,
            IReadOnlyList<Building_GuSpiritSpring> springs, out Building_GuSpiritSpring target)
        {
            target = null;
            var work = GuCultivationWork.Type;
            if (!Eligible(pawn)) return "requires an undrafted colonist under your control";
            if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
                return "CannotMissingHealthActivities".Translate(PawnCapacityDefOf.Manipulation.label);
            if (pawn.WorkTypeIsDisabled(work)) return "CannotPrioritizeWorkTypeDisabled".Translate(work.gerundLabel);
            if (pawn.workSettings?.GetPriority(work) == 0) return "CannotPrioritizeNotAssignedToWorkType".Translate(work.gerundLabel);
            string billReason = null;
            foreach (var spring in springs)
            {
                if (!AllowedOnArrival(pawn, spring)) { billReason ??= "the spring is forbidden or outside the allowed area"; continue; }
                if (to.Map.reservationManager.IsReserved(spring)) { billReason ??= "another colonist is already working at the spring"; continue; }
                JobFailReason.Clear();
                if (!spring.BillStack.Bills.Any(bill => bill is Bill_GuSpringNourishment && bill.ShouldDoNow() && bill.PawnAllowedToStartAnew(pawn)))
                {
                    billReason ??= JobFailReason.HaveReason ? JobFailReason.Reason.TrimEnd('.') : "no nourishment bill allows this colonist";
                    continue;
                }
                if (!CanReachWork(pawn, to, spring)) { billReason ??= "NoPath".Translate(); continue; }
                target = spring;
                break;
            }
            JobFailReason.Clear();
            if (target == null) return billReason;
            if (!Ready(pawn, from, to))
            {
                if (!JobDriver_GuPocketProbeTravel.CanUsePassage(pawn, from, out string passage)) return passage.TrimEnd('.');
                if (from.IsForbidden(pawn)) return "the entrance is forbidden";
                if (!AllowedOnArrival(pawn, to)) return "the cavern exit is forbidden or outside the allowed area";
                if (!JobDriver_GuPocketProbeTravel.CanLand(from.Map, from.Position, pawn)) return "the entrance is blocked";
                if (!JobDriver_GuPocketProbeTravel.CanLand(to.Map, to.Position, pawn)) return "the passage exit in the cavern is blocked";
                return "the passage is in use";
            }
            if (!pawn.CanReserveAndReach(from, PathEndMode.Touch, Danger.Deadly)) return "NoPath".Translate();
            return null;
        }

        /// <summary>After an ordered crossing, the bill starts at once through the native bill work giver, as prioritized work.</summary>
        private static void StartOrderedNourishment(Pawn pawn, Thing spring)
        {
            if (SpringBillsGiver?.Worker is not WorkGiver_Scanner giver || spring is not { Spawned: true }) return;
            if (giver.HasJobOnThing(pawn, spring, forced: true) && giver.JobOnThing(pawn, spring, forced: true) is { } work)
                pawn.jobs.TryTakeOrderedJobPrioritizedWork(work, giver, spring.Position);
        }

        private static bool WorkAvailable(Pawn pawn, Building_GuPocketProbeEndpoint arrival, Thing target, bool nourish)
        {
            if (target is not Building_GuSpiritSpring spring || spring.Map != arrival.Map || spring.Fogged()
                || !AllowedOnArrival(pawn, spring) || arrival.Map.reservationManager.IsReserved(spring) || spring.IsBurning())
                return false;
            return nourish
                ? spring.BillStack.Bills.Any(bill => bill is Bill_GuSpringNourishment && bill.ShouldDoNow()
                    && bill.PawnAllowedToStartAnew(pawn))
                : spring.TryGetComp<CompGuSpiritSpring>() is { } habitat
                    && habitat.CanHarvestFor(pawn) && habitat.ManagedOutputCell().IsValid;
        }

        private static bool CanReachWork(Pawn pawn, Building_GuPocketProbeEndpoint arrival, Thing spring) =>
            arrival.Map.reachability.CanReach(arrival.Position, spring, PathEndMode.Touch,
                TraverseMode.PassDoors, pawn.NormalMaxDanger());

        internal static Building_GuPocketProbeEndpoint ReturnOrigin(Pawn pawn)
        {
            var visits = GuSpringVisits.On(pawn.Map);
            var origin = visits?.Origin(pawn);
            if (origin == null) return null;
            if (pawn.ownership?.OwnedBed?.Map == pawn.Map)
            {
                visits.End(pawn);
                return null;
            }
            return Eligible(pawn) ? origin : null;
        }

        internal static Job PlanReturn(Pawn pawn, bool forFood = false)
        {
            var to = ReturnOrigin(pawn);
            if (!TryDestination(to, true, out var from) || from.Map != pawn.Map
                || !Ready(pawn, from, to) || !pawn.CanReserveAndReach(from, PathEndMode.Touch, pawn.NormalMaxDanger())
                || forFood && !HasReachableFood(pawn, to)) return null;
            return JobMaker.MakeJob(GuSpringTravelDefOf.GU_ReturnFromSpring, from);
        }

        internal static bool HasReachableFood(Pawn pawn, Building_GuPocketProbeEndpoint arrival)
        {
            var map = arrival.Map;
            foreach (var thing in map.listerThings.ThingsInGroup(ThingRequestGroup.FoodSourceNotPlantOrTree))
                if (thing.def.category == ThingCategory.Item && thing is not Corpse && !thing.def.IsDrug
                    && thing.def.IsNutritionGivingIngestible && thing.IngestibleNow && AllowedOnArrival(pawn, thing)
                    && !map.reservationManager.IsReserved(thing) && pawn.WillEat(thing, pawn)
                    && map.reachability.CanReach(arrival.Position, thing, PathEndMode.ClosestTouch,
                        TraverseMode.PassDoors, pawn.NormalMaxDanger())) return true;
            return false;
        }

        internal static bool TryCross(Pawn pawn, Job job, Building_GuPocketProbeEndpoint from)
        {
            bool nourish = job.def == GuSpringTravelDefOf.GU_TravelForSpringNourishment;
            bool outbound = nourish || job.def == GuSpringTravelDefOf.GU_TravelForSpringWork;
            if (!TryDestination(from, outbound, out var to) || !Ready(pawn, from, to)) return false;
            bool ordered = nourish && job.playerForced;
            if (outbound
                ? !CanWork(pawn, nourish, ordered) || !WorkAvailable(pawn, to, job.targetB.Thing, nourish)
                    || !CanReachWork(pawn, to, job.targetB.Thing)
                : ReturnOrigin(pawn) != to) return false;
            // Despawning the pawn stops and pools the current job. A prioritized nourishment order is a visit too: the
            // cultivator returns home afterwards exactly as after autonomous work.
            bool beginVisit = outbound && (!job.playerForced || ordered);
            var spring = job.targetB.Thing;
            var registry = Registry;
            registry.OperationInProgress = true;
            try
            {
                if (!JobDriver_GuPocketProbeTravel.TryCross(pawn, from, to,
                    () => TryDestination(from, outbound, out var current) && current == to, out _)) return false;
                if (beginVisit && !ordered) GuSpringVisits.On(pawn.Map)?.Begin(pawn, from);
            }
            finally
            {
                registry.OperationInProgress = false;
            }
            if (ordered)
            {
                // Any player order ends a visit, so the visit begins after the ordered bill starts.
                StartOrderedNourishment(pawn, spring);
                GuSpringVisits.On(pawn.Map)?.Begin(pawn, from);
            }
            return true;
        }
    }

    public sealed class WorkGiver_TravelForManagedGu : WorkGiver
    {
        public override Job NonScanJob(Pawn pawn) => GuSpringTravel.PlanWork(pawn, nourish: false);
    }

    public sealed class WorkGiver_TravelForSpringNourishment : WorkGiver
    {
        public override Job NonScanJob(Pawn pawn) => GuSpringTravel.PlanWork(pawn, nourish: true);
    }

    public sealed class JobGiver_SpringFood : ThinkNode_JobGiver
    {
        private static readonly JobGiver_GetFood Native = new JobGiver_GetFood();

        // Native food selection runs first within the same priority sorter.
        public override float GetPriority(Pawn pawn) => GuSpringTravel.ReturnOrigin(pawn) != null
            ? System.Math.Max(0f, Native.GetPriority(pawn) - 0.01f) : 0f;

        protected override Job TryGiveJob(Pawn pawn) => GuSpringTravel.PlanReturn(pawn, forFood: true);
    }

    public sealed class JobGiver_SpringRest : ThinkNode_JobGiver
    {
        private static readonly JobGiver_GetRest Native = new JobGiver_GetRest();

        // Prefer a passage over native ground sleep, while leaving native bed jobs to vanilla.
        public override float GetPriority(Pawn pawn)
        {
            if (GuSpringTravel.ReturnOrigin(pawn) == null) return 0f;
            float priority = Native.GetPriority(pawn);
            return priority > 0f ? priority + 0.01f : 0f;
        }

        protected override Job TryGiveJob(Pawn pawn) => !RestUtility.DisturbancePreventsLyingDown(pawn)
            && RestUtility.FindBedFor(pawn) == null ? GuSpringTravel.PlanReturn(pawn) : null;
    }

    public sealed class JobGiver_SpringReturn : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn) => GuSpringTravel.PlanReturn(pawn);
    }

    public sealed class JobGiver_SpringRecreation : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn) => pawn.timetable?.CurrentAssignment == TimeAssignmentDefOf.Joy
            ? GuSpringTravel.PlanReturn(pawn) : null;
    }
}
