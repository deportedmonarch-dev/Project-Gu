using System.Collections.Generic;
using System.Linq;
using ProjectGu.Contracts;
using ProjectGu.Domain;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectGu.Springs
{
    public sealed class GuManagedBrood : IExposable
    {
        internal GuPopulationRecord Offspring;
        internal int Reserve = 2;
        internal bool Established;
        internal int Started = -1;
        internal int Due = -1;

        public void ExposeData()
        {
            Scribe_Deep.Look(ref Offspring, "offspring");
            Scribe_Values.Look(ref Reserve, "breedingReserve", 2);
            Scribe_Values.Look(ref Established, "established");
            Scribe_Values.Look(ref Started, "started", -1);
            Scribe_Values.Look(ref Due, "due", -1);
        }
    }

    public sealed partial class CompGuSpiritSpring
    {
        internal const string ManagedMoonlight = "GU_MoonlightGu";
        private const int MinimumBreeders = 2;
        private const int MoonlightCapacity = 8;
        private Plant managedHost;
        private static GuIndividualRegistry Registry => Current.Game?.GetComponent<GuIndividualRegistry>();

        internal GuManagedBrood ManagedBroodFor(string species) =>
            resource?.ManagedBroods.FirstOrDefault(row => row?.Offspring?.SpeciesDefName == species);

        internal int ManagedSpeciesCount => resource?.ManagedBroods.Count(row =>
            row?.Offspring is { } offspring && (offspring.TotalCount > 0 || Retained(offspring.SpeciesDefName).Any())) ?? 0;

        private IEnumerable<GuRecord> Retained(string species) => Registry.HabitatMembers(HabitatId)
            .Where(record => record.Condition == GuCondition.Dormant && record.SpeciesDefName == species);

        private bool ManagedMethodAvailable => HasLiveHabitatClaim && GuMoonlightStudy.Research?.IsFinished == true;

        internal bool CanRetainManaged(GuRecord record)
        {
            if (!ManagedMethodAvailable || record is not { Condition: GuCondition.Dormant, SpeciesDefName: ManagedMoonlight }
                || record.RefinementProcess != null) return false;
            var brood = ManagedBroodFor(record.SpeciesDefName);
            int retained = Retained(record.SpeciesDefName).Count();
            long offspring = brood?.Offspring.TotalCount ?? 0;
            return (retained + offspring > 0 || ManagedSpeciesCount < Props.managedSpeciesCapacity)
                && retained + offspring < MoonlightCapacity;
        }

        internal void NotifyManagedDeposit(GuRecord record)
        {
            if (ManagedBroodFor(record.SpeciesDefName) != null) return;
            resource.ManagedBroods.Add(new GuManagedBrood
            {
                Offspring = new GuPopulationRecord(record.SpeciesDefName, 0, 0, -1)
            });
        }

        private void TickManagedBrood(int now)
        {
            var brood = ManagedBroodFor(ManagedMoonlight);
            if (brood == null || !ManagedMethodAvailable) return;
            var cohort = brood.Offspring;
            int retained = Retained(ManagedMoonlight).Count();
            int mature = retained + cohort.MatureCount;
            int capacity = MoonlightCapacity - retained;
            if (cohort.JuvenileCount > 0)
            {
                if (managedHost?.Spawned != true || now >= brood.Due) managedHost = FindManagedHost();
                if (now < brood.Due || managedHost == null || GuYueNourishment < 1) return;
                cohort.AdvanceDaily(capacity, false, 0);
                brood.Established = true;
                brood.Started = brood.Due = -1;
                return;
            }
            if (mature < MinimumBreeders || cohort.TotalCount >= capacity || GuYueNourishment < 1) return;
            managedHost = FindManagedHost();
            if (managedHost == null) return;
            int days = brood.Established ? Rand.RangeInclusive(3, 9) : Rand.RangeInclusive(1, 2);
            cohort.AdvanceDaily(capacity, true, 1);
            brood.Started = now;
            brood.Due = now + days * GenDate.TicksPerDay;
            Nourishment.GuYue--;
        }

        private Plant FindManagedHost()
        {
            var map = parent.Map;
            var ecology = map.GetComponent<GuEcologyMapComponent>();
            var orchid = DefDatabase<ThingDef>.GetNamedSilentFail("GU_MoonOrchid");
            var flora = orchid?.GetCompProperties<CompProperties_GuSpiritFlora>();
            if (flora == null) return null;
            foreach (var cell in GenRadial.RadialCellsAround(parent.Position, HabitatRadius, true))
                if (cell.InBounds(map) && !cell.Fogged(map) && cell.GetPlant(map) is { Growth: >= 0.65f, Blighted: false } plant
                    && plant.def == orchid && ecology.HabitatOwnerAt(cell, orchid) == this
                    && GuFloraGrowth.SuitableGround(flora, cell, c => c.GetTerrain(map)))
                    return plant;
            return null;
        }

        internal bool CanHarvest(string species)
        {
            var brood = ManagedBroodFor(species);
            return HasLiveHabitatClaim && brood?.Offspring.MatureCount > 0
                && brood.Offspring.MatureCount + Retained(species).Count() > brood.Reserve;
        }

        internal bool CanHarvestFor(Pawn worker) => CanHarvest(ManagedMoonlight)
            && Registry.AllowsAccess(GuAccessOperation.Collect, worker, null);

        internal IntVec3 ManagedOutputCell() => GenRadial.RadialCellsAround(parent.Position, 6f, false)
            .FirstOrDefault(cell => GuIndividualRegistry.CanPlaceDormant(parent.Map, cell, null)
                && !parent.Map.reservationManager.IsReserved(cell),
                IntVec3.Invalid);

        internal bool TryHarvestManaged(Pawn worker)
        {
            var cell = ManagedOutputCell();
            var source = GuIndividualRegistry.ForManagedSpring(this);
            var brood = ManagedBroodFor(ManagedMoonlight);
            if (!cell.IsValid || !CanHarvestFor(worker) ||
                !GuIndividualRegistry.TryPrepareSourceRequest(source, ManagedMoonlight, GuSourceTriggers.ManagedHarvest, null,
                    $"harvest:{HabitatId}:{brood.Offspring.Revision}", out var request))
                return false;
            return Registry.TryMaterializeFromSource(source, request, parent.Map, cell, out _, out _) == GuSourceOutcome.Committed;
        }

        internal bool TryNourishRetained(GuRecord record, GuNourishment state, int now)
        {
            if (record.SpeciesDefName != ManagedMoonlight || !ManagedMethodAvailable || GuYueNourishment < 1
                || ManagedBroodFor(ManagedMoonlight) == null) return false;
            var properties = record.Species.SimulatedFeeding;
            var petals = properties.foods.FirstOrDefault(food => food.thingDef?.defName == "GU_MoonOrchidPetals");
            if (petals == null || GuNourishmentRules.MealsWanted(properties, petals, state.NourishmentTicks) < 1
                || FindManagedHost() == null) return false;
            Nourishment.GuYue--;
            GuNourishmentRules.Feed(state, properties, petals, 1, now);
            state.lastFeedSource = "nourished Moon Orchid habitat";
            return true;
        }

        internal IEnumerable<Gizmo> ManagedGizmos()
        {
            if (!ManagedMethodAvailable) yield break;
            yield return new Command_Action
            {
                defaultLabel = "Retain Moonlight Gu",
                defaultDesc = "Transfer a captured Moonlight Gu into this spring as breeding stock.",
                action = ChooseFounder
            };
            var brood = ManagedBroodFor(ManagedMoonlight);
            if (brood == null) yield break;
            yield return new Command_Action
            {
                defaultLabel = "Withdraw Moonlight Gu",
                defaultDesc = "Withdraw an individual retained in this spring.",
                action = ChooseWithdrawal
            };
            yield return new Command_Action
            {
                defaultLabel = $"Breeding reserve ({brood.Reserve})",
                defaultDesc = "Leave this many mature Gu in the habitat during automatic harvesting.",
                action = () => Find.WindowStack.Add(new FloatMenu(Enumerable.Range(2, MoonlightCapacity - 1)
                    .Select(count => new FloatMenuOption(count.ToString(), () => brood.Reserve = count)).ToList()))
            };
        }

        private void ChooseFounder()
        {
            var options = parent.Map.listerThings.ThingsOfDef(
                    DefDatabase<GuSpeciesDef>.GetNamed(ManagedMoonlight).dormantProjectionDef)
                .OfType<Thing_GuDormantProjection>()
                .Where(thing => !thing.IsForbidden(Faction.OfPlayer) && CanRetainManaged(Registry.Resolve(thing)))
                .Select(thing => new FloatMenuOption(thing.LabelCap + " at " + thing.Position, () =>
                {
                    var pawn = parent.Map.mapPawns.FreeColonistsSpawned.FirstOrDefault(candidate =>
                        candidate.CanReserveAndReach(thing, PathEndMode.ClosestTouch, Danger.Some)
                        && candidate.CanReach(parent, PathEndMode.Touch, Danger.Some)
                        && Registry.AllowsAccess(GuAccessOperation.Collect, candidate, Registry.Resolve(thing)));
                    if (pawn != null)
                    {
                        var job = JobMaker.MakeJob(GuManagedSpringDefOf.GU_RetainMoonlight, thing, parent);
                        job.count = 1;
                        pawn.jobs.TryTakeOrderedJob(job);
                    }
                    else Messages.Message("No colonist can reach the Gu and the spring.", parent, MessageTypeDefOf.RejectInput, false);
                })).ToList();
            if (options.Count == 0) options.Add(new FloatMenuOption("No eligible captured Moonlight Gu", null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ChooseWithdrawal()
        {
            var options = Retained(ManagedMoonlight).Select(record => new FloatMenuOption(
                $"{record.Species.LabelCap} ({record.Id[..8]})", () =>
                {
                    if (!Registry.TryWithdrawHabitat(this, record.Id, record.CustodyRevision,
                            ManagedOutputCell(), out _, out _, out string reason, development: false))
                        Messages.Message(reason, parent, MessageTypeDefOf.RejectInput, false);
                })).ToList();
            if (options.Count == 0) options.Add(new FloatMenuOption("No retained Moonlight Gu", null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        internal string ManagedInspect()
        {
            if (!ManagedMethodAvailable) return null;
            string text = $"Managed species: {ManagedSpeciesCount}/{Props.managedSpeciesCapacity}";
            var brood = ManagedBroodFor(ManagedMoonlight);
            return brood == null ? text : text + $"\nMoonlight Gu: {Retained(ManagedMoonlight).Count()} retained, " +
                $"{brood.Offspring.MatureCount} mature, {brood.Offspring.JuvenileCount} developing. Breeding reserve: {brood.Reserve}.";
        }

        internal void DrawManagedBrood()
        {
            if (managedHost?.Spawned != true || parent.Map != Find.CurrentMap || managedHost.Position.Fogged(parent.Map)
                || ProjectGuMod.Settings?.cosmeticEffects == false) return;
            var brood = ManagedBroodFor(ManagedMoonlight);
            if (brood?.Offspring.JuvenileCount < 1 || brood == null) return;
            float progress = Mathf.InverseLerp(brood.Started, brood.Due, Find.TickManager.TicksGame);
            float size = Mathf.Lerp(0.24f, 0.52f, progress);
            var position = managedHost.DrawPos + new Vector3(0.12f, 0f, 0.14f);
            position.y = AltitudeLayer.Item.AltitudeFor();
            var material = DefDatabase<GuSpeciesDef>.GetNamed(ManagedMoonlight).dormantProjectionDef.graphic.MatSingle;
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(position, Quaternion.identity, new Vector3(size, 1f, size)), material, 0);
        }
    }
}
