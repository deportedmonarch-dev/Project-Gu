using System;
using System.Collections.Generic;
using ProjectGu.Domain;
using ProjectGu.Springs;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Hunting
{
    public sealed class Building_GuDeployedLure : Building, IThingHolder
    {
        private enum Outcome { Awaiting, Spent, Attracted, SourceClaimed, Expired }

        private ThingOwner<Thing> contents;
        private ThingDef stockDef;
        private string stockId;
        private int deploymentMap = -1;
        private IntVec3 deploymentCell = IntVec3.Invalid;
        private int deployedAt;
        private int attractionAt;
        private int expiresAt;
        private int packedLifetime = -1;
        private Outcome outcome;
        private bool settled;
        private string individualId;
        internal int ScheduledTick;

        public Building_GuDeployedLure() => contents = new ThingOwner<Thing>(this, true);
        internal string EventKey => $"physical-lure:{GetUniqueLoadID()}";
        internal GuLureProperties Properties => stockDef?.GetModExtension<GuLureProperties>();
        private bool OnDeploymentCell => Spawned && Position == deploymentCell && Map.uniqueID == deploymentMap;
        private Thing Bait => contents.Count == 1 ? contents[0] : null;
        internal bool CanRecover => Spawned && !settled && BaitIsPresent
            && outcome is Outcome.Awaiting or Outcome.Spent && Find.TickManager.TicksGame < expiresAt;

        internal void Initialize(Map map, IntVec3 cell, Thing stock, GuLureProperties properties)
        {
            stockDef = stock.def;
            stockId = stock.GetUniqueLoadID();
            deploymentMap = map.uniqueID;
            deploymentCell = cell;
            deployedAt = Find.TickManager.TicksGame;
            attractionAt = deployedAt + properties.activeDurationTicks / 2;
            expiresAt = deployedAt + properties.activeDurationTicks;
        }

        public ThingOwner GetDirectlyHeldThings() => contents;
        public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, contents);

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (packedLifetime >= 0)
            {
                int now = Find.TickManager.TicksGame;
                expiresAt = now + packedLifetime;
                packedLifetime = -1;
                deploymentCell = Position;
                deploymentMap = map.uniqueID;
                if (outcome == Outcome.Awaiting && now >= attractionAt) outcome = Outcome.Spent;
            }
            map.GetComponent<GuLureSchedule>().Schedule(this, outcome switch
            {
                Outcome.Awaiting => attractionAt,
                Outcome.Spent => expiresAt,
                _ => Find.TickManager.TicksGame
            });
            map.GetComponent<GuHuntingPlanner>().LureChanged(this, true);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            Map.GetComponent<GuLureSchedule>().Unschedule(this);
            Map.GetComponent<GuHuntingPlanner>().LureChanged(this, false);
            if (outcome is Outcome.Awaiting or Outcome.Spent)
                packedLifetime = Math.Max(0, expiresAt - Find.TickManager.TicksGame);
            base.DeSpawn(mode);
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            base.Destroy(mode);
            contents.ClearAndDestroyContents();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref contents, "lureContents", this);
            Scribe_Defs.Look(ref stockDef, "lureStockDef");
            Scribe_Values.Look(ref stockId, "lureStockId");
            Scribe_Values.Look(ref deploymentMap, "lureDeploymentMap", -1);
            Scribe_Values.Look(ref deploymentCell, "lureDeploymentCell", IntVec3.Invalid);
            Scribe_Values.Look(ref deployedAt, "lureDeployedAt");
            Scribe_Values.Look(ref attractionAt, "lureAttractionAt");
            Scribe_Values.Look(ref expiresAt, "lureExpiresAt");
            Scribe_Values.Look(ref packedLifetime, "lurePackedLifetime", -1);
            Scribe_Values.Look(ref outcome, "lureOutcome");
            Scribe_Values.Look(ref settled, "lureSettled");
            Scribe_Values.Look(ref individualId, "lureIndividual");
        }

        internal bool InRange(IntVec3 cell) => cell.DistanceToSquared(deploymentCell) <= Properties.scentRadius * Properties.scentRadius;

        internal bool CanAttractFrom(IntVec3 cell) => OnDeploymentCell && cell.InBounds(Map) && !cell.Fogged(Map)
            && InRange(cell) && Map.reachability.CanReach(deploymentCell, cell, PathEndMode.OnCell, TraverseMode.NoPassClosedDoors, Danger.Some);

        internal void ResolveDue(int now)
        {
            if (now >= expiresAt && outcome is Outcome.Awaiting or Outcome.Spent) outcome = Outcome.Expired;
            if (outcome == Outcome.Awaiting)
            {
                outcome = Outcome.Spent;
                if (BaitIsPresent && OnDeploymentCell && CompGuSpiritSpring.PlayerCanAccessEncounterMap(Map)
                    && Properties is { } properties
                    && Rand.ChanceSeeded(properties.attractionChance, Gen.HashCombineInt(thingIDNumber, deployedAt)))
                    Attract(now);
            }

            if (outcome == Outcome.Spent)
            {
                Map.GetComponent<GuLureSchedule>().Schedule(this, expiresAt);
                return;
            }

            if (!settled && individualId != null && Registry?.FindRecord(individualId) is { CreationEventKey: var key } record
                && key == EventKey)
                Registry.RetryDeployedLureSettlement(record, new GuDeployedLureAsset(this, IntVec3.Invalid));
            else if (!settled)
                TryConsume();

            if (settled || Bait == null) Destroy();
            else Map.GetComponent<GuLureSchedule>().Schedule(this, now + 250);
        }

        private static GuIndividualRegistry Registry => Current.Game?.GetComponent<GuIndividualRegistry>();

        private void Attract(int now)
        {
            if (Registry is not { } registry || registry.CustodyTransitionInProgress || registry.MapTeardownInProgress) return;
            foreach (var cell in GenRadial.RadialCellsAround(Position, Properties.scentRadius, true))
            {
                if (!cell.InBounds(Map) || cell.Fogged(Map)) continue;
                foreach (var thing in cell.GetThingList(Map))
                {
                    if (thing is Pawn_GuWildProjection { Dead: false, Downed: false, Faction: null, ReleaseSuppressed: false } wild
                        && !wild.HasLureLinger(Map, now) && registry.Resolve(wild) is { Condition: GuCondition.Active } record
                        && record.Refinement?.CultivatorId == null && Properties.Attracts(record.Species)
                        && CanAttractFrom(cell) && wild.CanReach(Position, PathEndMode.OnCell, Danger.Some))
                    {
                        BindAttraction(record, wild, now);
                        return;
                    }
                }
            }

            var ecology = Map.GetComponent<GuEcologyMapComponent>();
            var springs = ecology.SpringsInRange(deploymentCell, Properties.scentRadius);
            foreach (var species in Properties.compatibleSpecies)
            {
                if (!Properties.Attracts(species)) continue;
                foreach (var spring in springs)
                {
                    if (!CanReachSpring(spring) || spring.PhysicalLureRefusal(species) != null) continue;
                    var cell = spring.PhysicalLureCell(this);
                    if (cell.IsValid && TryDraw(GuIndividualRegistry.ForSpring(spring), species, cell, now, spring)) return;
                }
                if (GuSurfaceEcology.Instance?.TryAttractLocal(this, species, now) == true) return;
            }
        }

        internal bool CanReachSpring(CompGuSpiritSpring spring) => OnDeploymentCell && spring.parent.Spawned
            && spring.parent.Map == Map && InRange(spring.parent.Position)
            && Map.reachability.CanReach(deploymentCell, spring.parent, PathEndMode.Touch, TraverseMode.NoPassClosedDoors, Danger.Some);

        internal bool TryDraw(IGuPopulationSource source, GuSpeciesDef species, IntVec3 cell, int now, CompGuSpiritSpring spring = null)
        {
            var asset = new GuDeployedLureAsset(this, cell, spring);
            if (!GuIndividualRegistry.TryPrepareSourceRequest(source, species.defName, GuSourceTriggers.PhysicalLure,
                asset.Scope, EventKey, out var request)) return false;

            var result = Registry.TryMaterializeFromSource(source, request, Map, cell, out var record, out _, asset);
            if (result is GuSourceOutcome.Committed or GuSourceOutcome.Replayed or GuSourceOutcome.Unresolved)
            {
                outcome = Outcome.SourceClaimed;
                individualId = record?.Id;
                if (result != GuSourceOutcome.Unresolved && Registry.ProjectionOf(record) is Pawn_GuWildProjection { Spawned: true } wild)
                    BindAttraction(record, wild, now);
                return true;
            }
            return result == GuSourceOutcome.Conflict;
        }

        internal void BindAttraction(GuRecord record, Pawn_GuWildProjection wild, int now)
        {
            individualId = record.Id;
            outcome = Outcome.Attracted;
            wild.BeginLureLinger(deploymentMap, deploymentCell, now + Properties.successfulLingerTicks, EventKey);
        }

        internal string StockScope => stockDef?.defName;
        internal string StockId => stockId;
        internal bool CanIssue => outcome == Outcome.Spent && OnDeploymentCell;
        internal bool BaitIsPresent => Bait is { Destroyed: false, stackCount: 1 } item && item.def == stockDef
            && item.GetUniqueLoadID() == stockId;

        internal bool TryConsume()
        {
            if (settled) return true;
            if (!BaitIsPresent) return false;
            var item = Bait;
            try { item.Destroy(); }
            catch (Exception error) { Log.Warning($"[Project GU] Lure consumption was interrupted for {EventKey}. {error.Message}"); }
            settled = item.Destroyed;
            return settled;
        }

        public override void TickRare()
        {
            base.TickRare();
            if (outcome == Outcome.Awaiting && OnDeploymentCell && Find.CurrentMap == Map && !Position.Fogged(Map))
                FleckMaker.ThrowSmoke(DrawPos, Map, 0.28f);
        }

        public override void DrawExtraSelectionOverlays()
        {
            base.DrawExtraSelectionOverlays();
            if (OnDeploymentCell && outcome == Outcome.Awaiting && Properties is { } properties)
                GenDraw.DrawRadiusRing(Position, properties.scentRadius);
        }

        public override string GetInspectString()
        {
            int now = Find.TickManager.TicksGame;
            string status = outcome switch
            {
                Outcome.Awaiting when OnDeploymentCell && attractionAt - now < 60 => "Active scent. Attraction check imminent.",
                Outcome.Awaiting when OnDeploymentCell => $"Active scent. Attraction in {Math.Max(0, attractionAt - now).ToStringTicksToPeriod()}.",
                Outcome.Attracted => "A wild Gu answered the lure.",
                Outcome.SourceClaimed => "The attraction opportunity has ended.",
                Outcome.Expired => "Expired.",
                _ => "Spent. No wild Gu answered the lure."
            };
            if (packedLifetime >= 0)
            {
                status = outcome == Outcome.Awaiting && now < attractionAt
                    ? $"Scent inactive. Attraction deadline in {(attractionAt - now).ToStringTicksToPeriod()}."
                    : "Scent inactive. No attraction opportunities remain.";
                status += $"\nActive lifetime remaining: {packedLifetime.ToStringTicksToPeriod()}.";
            }
            else if (outcome is Outcome.Awaiting or Outcome.Spent)
                status += $"\nExpires in {Math.Max(0, expiresAt - now).ToStringTicksToPeriod()}.";
            if (Prefs.DevMode)
                status += $"\n{EventKey}, stock {stockId}, {outcome}, settled {settled}, Gu {individualId ?? "none"}.";
            return status;
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var gizmo in base.GetGizmos())
                if (gizmo is not Designator_Install || CanRecover)
                    yield return gizmo;
            if (Spawned && stockDef != null)
                yield return GuHuntingCommands.Tend(Map, Position, stockDef);
        }
    }

    internal sealed class GuDeployedLureAsset(Building_GuDeployedLure lure, IntVec3 cell, CompGuSpiritSpring spring = null) : IGuSourceAsset
    {
        internal CompGuSpiritSpring Spring => spring;
        internal bool Matches(Building_GuDeployedLure source, IntVec3 destination) => lure == source && cell == destination;
        internal bool CanIssueFor(GuSpeciesDef species) => lure.Properties.Attracts(species) && lure.CanAttractFrom(cell)
            && (spring == null || lure.CanReachSpring(spring));
        public string Scope => lure.StockScope;
        public string AssetId => lure.StockId;
        public string SettlementRefusal() => lure.BaitIsPresent ? null : "The exact deployed lure is missing.";
        public string Refusal() => lure.CanIssue ? SettlementRefusal() : "The lure has no active attraction opportunity.";
        public bool TrySettle() => lure.TryConsume();
    }
}
