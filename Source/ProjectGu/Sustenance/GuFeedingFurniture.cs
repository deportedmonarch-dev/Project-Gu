using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using HarmonyLib;
using ProjectGu.Contracts;
using ProjectGu.Domain;
using RimWorld;
using Verse;

namespace ProjectGu.Sustenance
{
    public sealed partial class Building_GuStorageBowl : Building_Storage
    {
        public override string GetInspectString() => new StringBuilder(base.GetInspectString().Trim())
            .AppendLineIfNotEmpty().Append($"Gu slots: {GetSlotGroup().HeldThingsCount}/{def.building.maxItemsInCell * def.Size.Area}").ToString();
    }

    public sealed class CompGuBowlSustenance : ThingComp, IGuSustenanceRate
    {
        public double SustenanceRateMultiplier => 1d;

        internal bool TryFeed(GuRecord record, GuNourishment state, int now)
        {
            var registry = Current.Game.GetComponent<GuIndividualRegistry>();
            if (parent.Faction != Faction.OfPlayer || !registry.AllowsAccess(GuAccessOperation.Provision, null, record))
                return false;
            var facilities = parent.TryGetComp<CompAffectedByFacilities>();
            if (facilities == null) return false;
            foreach (var linked in facilities.LinkedFacilitiesListForReading)
                if (linked is Building_GuFeedingPillar { Spawned: true } pillar && pillar.Faction == parent.Faction
                    && pillar.TryFeed(record, state, now)) return true;
            return false;
        }
    }

    public sealed partial class Building_GuFeedingPillar : Building, IHaulDestination, IThingHolder, ISearchableContents
    {
        public sealed class FeedContainer : ThingOwner<Thing>
        {
            internal const int StackCapacity = 8;

            public FeedContainer() { }
            public FeedContainer(IThingHolder owner) : base(owner) { maxStacks = StackCapacity; }

            public override bool TryAdd(Thing item, bool canMergeWithExistingStacks = true)
            {
                // The owner fires NotifyAdded for new stacks. A merge can change quantity
                // without adding a new entry, including when it accepts only part of a stack.
                int before = item?.stackCount ?? 0;
                bool added = base.TryAdd(item, canMergeWithExistingStacks);
                if (item != null && (item.Destroyed || item.stackCount != before)) NotifyQuantityChanged();
                return added;
            }

            protected override void NotifyAdded(Thing item)
            {
                base.NotifyAdded(item);
                NotifyQuantityChanged();
            }

            protected override void NotifyRemoved(Thing item)
            {
                base.NotifyRemoved(item);
                NotifyQuantityChanged();
            }

            internal void NotifyQuantityChanged() => (Owner as Building_GuFeedingPillar)?.InvalidateFeedDisplay();
        }

        private FeedContainer feed;
        private StorageSettings settings;
        // Half-unit credit comes from a whole, consumed item. It is scoped to that material and backing pillar.
        private List<string> halfUnits = new();

        public bool HaulDestinationEnabled => Faction == Faction.OfPlayer;
        public bool StorageTabVisible => true;
        public ThingOwner SearchableContents => feed;
        public ThingOwner GetDirectlyHeldThings() => feed;
        public void GetChildHolders(List<IThingHolder> children) => ThingOwnerUtility.AppendThingHoldersFromThings(children, feed);
        public StorageSettings GetStoreSettings() => settings;
        public StorageSettings GetParentStoreSettings() => def.building.fixedStorageSettings;
        public void Notify_SettingsChanged() { }

        public bool Accepts(Thing thing) => GetParentStoreSettings().AllowedToAccept(thing)
            && settings.AllowedToAccept(thing) && feed.GetCountCanAccept(thing) > 0;

        public override void PostMake()
        {
            base.PostMake();
            feed = new FeedContainer(this);
            settings = new StorageSettings(this);
            settings.CopyFrom(def.building.defaultStorageSettings);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref feed, "guFeed", this);
            Scribe_Deep.Look(ref settings, "guFeedSettings", this);
            Scribe_Collections.Look(ref halfUnits, "guHalfFeedUnits", LookMode.Value);
            halfUnits ??= new();
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            if (mode != DestroyMode.WillReplace && mode != DestroyMode.Vanish)
                feed.TryDropAll(Position, Map, ThingPlaceMode.Near);
            base.DeSpawn(mode);
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            if (Spawned) feed.TryDropAll(Position, Map, ThingPlaceMode.Near);
            base.Destroy(mode);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var gizmo in base.GetGizmos()) yield return gizmo;
            foreach (var gizmo in StorageSettingsClipboard.CopyPasteGizmosFor(settings)) yield return gizmo;
            if (Faction == Faction.OfPlayer && feed.Count > 0)
                yield return new Command_Action
                {
                    defaultLabel = "Unload feed",
                    defaultDesc = "Drop the physical feed beside the altar.",
                    action = () => feed.TryDropAll(Position, Map, ThingPlaceMode.Near)
                };
        }

        public override string GetInspectString() => new StringBuilder(base.GetInspectString().Trim())
            .AppendLineIfNotEmpty().Append($"Feed stores: {feed.Count}/{FeedContainer.StackCapacity} stacks")
            .Append(feed.Count > 0 ? "\n" + string.Join(", ", feed.Select(thing => thing.Label)) : "").ToString();

        internal bool TryFeed(GuRecord record, GuNourishment state, int now)
        {
            var props = record.Species.SimulatedFeeding;
            if (props?.Worker is not GuFeedingWorker_Items) return false;
            foreach (var option in props.foods)
            {
                if (option.thingDef == null || option.stripCorpseFlesh || option.mealCount < 1
                    || GuNourishmentRules.MealsWanted(props, option, state.NourishmentTicks) < 1) continue;
                string material = option.thingDef.defName;
                int credit = halfUnits.Contains(material) ? 1 : 0;
                int required = (option.mealCount - credit + 1) / 2;
                var stacks = feed.Where(option.Accepts).OrderByDescending(t => t.TryGetComp<CompRottable>()?.RotProgress ?? 0).ToList();
                if (stacks.Sum(thing => thing.stackCount) < required) continue;
                int remaining = required;
                foreach (var stack in stacks)
                {
                    if (remaining == 0) break;
                    int take = Math.Min(remaining, stack.stackCount);
                    option.Consume(stack, take);
                    remaining -= take;
                }
                int after = credit + required * 2 - option.mealCount;
                if (after != credit)
                {
                    if (after == 0) halfUnits.Remove(material);
                    else halfUnits.Add(material);
                }
                GuNourishmentRules.Feed(state, props, option, 1, now);
                state.lastFeedSource = "feeding altar";
                return true;
            }
            return false;
        }
    }

    [StaticConstructorOnStartup]
    internal static class GuFeedingPreservation
    {
        static GuFeedingPreservation() => new Harmony("projectgu.livingcultivation.feeding-pillar").Patch(
            AccessTools.Method(typeof(CompRottable), "TickInterval"),
            transpiler: new HarmonyMethod(typeof(GuFeedingPreservation), nameof(AdjustRotRate)));

        private static IEnumerable<CodeInstruction> AdjustRotRate(IEnumerable<CodeInstruction> instructions)
        {
            var rate = AccessTools.Method(typeof(GenTemperature), nameof(GenTemperature.RotRateAtTemperature));
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (!instruction.Calls(rate)) continue;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return CodeInstruction.Call(typeof(GuFeedingPreservation), nameof(RateInHolder));
            }
        }

        private static float RateInHolder(float rate, CompRottable rot) =>
            rot.parent.ParentHolder is Building_GuFeedingPillar ? rate * 0.5f : rate;
    }
}
