using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    public sealed partial class GuImmortalEnvironments : GameComponent, IGuImmortalEnvironments
    {
        private const int DefaultAllowance = 2;
        private readonly Dictionary<GuImmortalEnvironmentId, GuImmortalEnvironmentRecord> byId = new();
        private readonly Dictionary<PlanetTile, GuImmortalEnvironmentRecord> byAddress = new();
        private readonly Dictionary<string, GuImmortalEnvironmentRecord> byOwner = new(StringComparer.Ordinal);
        private readonly GuImmortalAddressAllocator addresses = new();
        private List<GuImmortalEnvironmentRecord> records = new();
        private int loadedAllowance = DefaultAllowance;
        private bool generating;
        private int nextEconomyRecord;

        public GuImmortalEnvironments(Game game) { }

        internal static GuImmortalEnvironments Instance => Current.Game?.GetComponent<GuImmortalEnvironments>();
        internal IReadOnlyList<GuImmortalEnvironmentRecord> Records => records;
        internal int LoadedAllowance
        {
            get => loadedAllowance;
            set => loadedAllowance = Math.Clamp(value, 1, sbyte.MaxValue - 1);
        }

        public event Action<GuImmortalEnvironmentChange> Changed;

        public IGuImmortalEnvironment Find(GuImmortalEnvironmentId environment) => byId.GetValueOrDefault(environment);
        public IGuImmortalEnvironment FindOwnedBy(Pawn owner) => owner == null ? null : byOwner.GetValueOrDefault(owner.GetUniqueLoadID());
        internal GuImmortalEnvironmentRecord Record(GuImmortalEnvironmentId id) => byId.GetValueOrDefault(id);
        internal GuImmortalEnvironmentRecord RecordAt(PlanetTile address) => byAddress.GetValueOrDefault(address);
        internal static bool CanUseLandCommands(Pawn owner) => CanAct(owner);

        public bool TryCreate(Pawn owner, GuImmortalFormation formation, out IGuImmortalEnvironment environment, out string reason) =>
            TryCreate(owner, formation, null, out environment, out reason);

        // Formation owns provisioning. Until I-1b supplies this provider, only development and fixtures seed qi.
        internal bool TryCreate(Pawn owner, GuImmortalFormation formation, Func<GuImmortalGrade, int> springReserveProvider,
            out IGuImmortalEnvironment environment, out string reason, string attemptId = null, AscensionGradeBand ascensionGrade = null)
        {
            environment = null;
            if (!UnityData.IsInMainThread || generating || LongEventHandler.AnyEventNowOrWaiting)
            {
                reason = "Wait until RimWorld finishes the current operation.";
                return false;
            }
            if (!GuImmortalOwnerRetention.Installed || !GuImmortalDeathHooks.Installed || !GuUndergroundLifecycleGuards.Installed)
            {
                reason = "Blessed land lifecycle protections are unavailable.";
                return false;
            }
            if (owner == null || owner.Dead || owner.Discarded || !owner.RaceProps.Humanlike || FindOwnedBy(owner) != null)
            {
                reason = "Choose a living humanlike pawn without a blessed land.";
                return false;
            }
            if (!Enum.IsDefined(formation.Grade) || !double.IsFinite(formation.Condition) || formation.Condition is < 0 or > 1
                || !double.IsFinite(formation.TimeRatio) || formation.TimeRatio <= 0)
            {
                reason = "Blessed land formation requires a valid grade, condition and positive time ratio.";
                return false;
            }

            int now = GenTicks.TicksGame;
            var id = new GuImmortalEnvironmentId(attemptId ?? Guid.NewGuid().ToString("N"));
            if (byId.ContainsKey(id))
            {
                reason = "A blessed land already has this formation identity.";
                return false;
            }
            var record = new GuImmortalEnvironmentRecord(id, owner, formation, now, ascensionGrade);
            record.InitializeEssenceProduction(now);
            if (ascensionGrade != null && !record.EssenceProduction.TryDeposit(GuImmortalEssenceProduction.GreenGrape,
                    (long)record.StartingGreenGrapeEssence * Cultivation.IGuEssenceStock.UnitsPerEssence))
            {
                reason = "The blessed land ledger could not hold the starting green grape essence.";
                return false;
            }
            if (springReserveProvider != null)
            {
                int reserve = springReserveProvider(formation.Grade);
                var economy = DefDatabase<GuImmortalEconomyDef>.GetNamed("GU_ImmortalEconomy");
                if (reserve < 0 || economy.springOutputCapacity < 0 || economy.springTicksPerStone <= 0)
                {
                    reason = "Blessed land spring provisioning requires a nonnegative reserve and capacity and a positive production interval.";
                    return false;
                }
                record.InitializeSpring(reserve, economy, now);
            }
            records.Add(record);
            byId.Add(id, record);
            byOwner.Add(record.OwnerId, record);
            RememberOwnerLocation(owner);
            KeepExistingWorldPawn(owner);
            Materialize(record, out _);
            environment = record;
            reason = null;
            Publish(new GuImmortalEnvironmentChange(id, GuImmortalEnvironmentChangeKind.Created));
            return true;
        }

        internal bool TryMaterialize(GuImmortalEnvironmentRecord record, out string reason)
        {
            if (!Materialize(record, out reason)) return false;
            Publish(new GuImmortalEnvironmentChange(record.Id, GuImmortalEnvironmentChangeKind.RepresentationChanged));
            return true;
        }

        private bool Materialize(GuImmortalEnvironmentRecord record, out string reason)
        {
            if (!UnityData.IsInMainThread || generating || LongEventHandler.AnyEventNowOrWaiting
                || record.Materializing || record.Representation != GuImmortalRepresentation.Abstract || record.Parent?.HasMap == true)
            {
                reason = "This land is unavailable for materialization.";
                return false;
            }
            if (Verse.Find.Maps.Count(map => map.Parent?.def.defName == "GU_ImmortalLandParent") >= loadedAllowance
                || Verse.Find.Maps.Count >= sbyte.MaxValue)
            {
                reason = "Every loaded blessed land slot is occupied. Physical access requires a free slot.";
                return false;
            }
            if (!SettleEconomy(record, GenTicks.TicksGame, out reason)) return false;

            generating = true;
            record.Materializing = true;
            GuBlessedLandSpring attachedSpring = null;
            try
            {
                if (!addresses.TryClaim(record.Id, out _, out reason)) return false;
                if (!addresses.TryGetParent(record.Id, out var parent, out _) || parent.HasMap)
                {
                    reason = "The land's address is already bound to a physical map.";
                    return false;
                }
                record.Parent = parent;
                byAddress[parent.Tile] = record;
                parent.SetFaction(record.Owner?.Faction);
                var map = GenStep_GuImmortalLand.GenerateLand(parent, record.Seed, record.MapSize);
                GuImmortalMaterialization.ApplyCredits(map, record.Ledger);
                int now = GenTicks.TicksGame;
                if (record.Spring is { } spring)
                {
                    spring.Attach(map);
                    attachedSpring = spring;
                    if (!spring.TryActivateNative(now))
                        throw new InvalidOperationException("The blessed land spring could not settle before switching to native production.");
                }
                record.CompleteMaterialization(now);
                reason = null;
                return true;
            }
            catch (Exception error)
            {
                reason = "Blessed land generation failed. The abstract record and its credits were retained.";
                Log.Error($"[Project GU] {reason} {error}");
                attachedSpring?.DetachRejectedAnchor();
                if (record.Parent?.Map is { } map && !map.mapPawns.AllPawns.Any())
                    GuUndergroundLifecycleGuards.CleanupRejectedLevel(record.Parent);
                if (record.Parent?.Destroyed == true)
                {
                    byAddress.Remove(record.Parent.Tile);
                    record.Parent = null;
                }
                return false;
            }
            finally
            {
                record.Materializing = false;
                generating = false;
            }
        }

        internal static bool SettleEconomy(GuImmortalEnvironmentRecord record, int now, out string reason)
        {
            var result = record.EssenceProduction?.Settle(now);
            if ((result == null || result.Value.Status == GuProductionSettlementStatus.Current)
                && record.Spring is { Path: GuProductionPath.Settlement } spring)
                result = spring.SettleAbstract(now);
            bool current = result == null || result.Value.Status == GuProductionSettlementStatus.Current;
            reason = current ? null : result.Value.Reason ?? "Blessed land production is still settling.";
            return current;
        }

        public override void GameComponentTick()
        {
            TickAscensions();
            const int interval = 250;
            const int recordsPerPass = 8;
            int now = GenTicks.TicksGame;
            if (now % interval != 0) return;
            int count = Math.Min(recordsPerPass, records.Count);
            for (int i = 0; i < count; i++)
            {
                if (nextEconomyRecord >= records.Count) nextEconomyRecord = 0;
                var record = records[nextEconomyRecord++];
                if (record != null && !record.Materializing) SettleEconomy(record, now, out _);
            }
        }

        private void Publish(GuImmortalEnvironmentChange change)
        {
            if (Changed is not { } handlers) return;
            foreach (Action<GuImmortalEnvironmentChange> handler in handlers.GetInvocationList())
            {
                try { handler(change); }
                catch (Exception error) { Log.Error($"[Project GU] Blessed land event subscriber failed. {error}"); }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref records, "guImmortalRecords", LookMode.Deep);
            Scribe_Values.Look(ref loadedAllowance, "guImmortalLoadedAllowance", DefaultAllowance);
            ExposeTransfers();
            ExposeAscensions();
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                records ??= new();
                LoadedAllowance = loadedAllowance;
                RebuildIndex();
            }
        }

        private void RebuildIndex()
        {
            byId.Clear();
            byAddress.Clear();
            byOwner.Clear();
            foreach (var record in records)
            {
                if (record == null || string.IsNullOrEmpty(record.Id.Value) || !byId.TryAdd(record.Id, record))
                    continue;
                if (record.Parent is { } parent) byAddress.TryAdd(parent.Tile, record);
                if (!string.IsNullOrEmpty(record.OwnerId)) byOwner.TryAdd(record.OwnerId, record);
            }
        }

        public override void FinalizeInit()
        {
            if (records.Count == 0) return;
            var missing = new HashSet<string>(byOwner.Where(pair => pair.Value.Owner?.GetUniqueLoadID() != pair.Key)
                .Select(pair => pair.Key), StringComparer.Ordinal);
            if (missing.Count != 0)
            {
                foreach (var pawn in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
                {
                    string id = pawn.GetUniqueLoadID();
                    if (missing.Remove(id)) byOwner[id].OwnerPawn = pawn;
                    if (missing.Count == 0) break;
                }
            }
            foreach (var record in byId.Values)
            {
                if (record.Owner?.GetUniqueLoadID() == record.OwnerId) KeepExistingWorldPawn(record.Owner);
                else record.OwnerPawn = null;
                if (record.Materializing && record.Parent?.HasMap != true) record.Materializing = false;
                if (record.Parent != null && (!addresses.TryGetParent(record.Id, out var parent, out _) || parent != record.Parent
                    || (record.Representation == GuImmortalRepresentation.Loaded && record.LiveMap == null)))
                    Log.Warning($"[Project GU] Blessed land {record.Id.Value} has an unresolved native map binding.");
            }
        }

        private static void KeepExistingWorldPawn(Pawn pawn)
        {
            if (pawn != null && Verse.Find.WorldPawns.Contains(pawn)) Verse.Find.WorldPawns.ForcefullyKeptPawns.Add(pawn);
        }
    }

    [StaticConstructorOnStartup]
    internal static class GuImmortalOwnerRetention
    {
        internal static bool Installed { get; }

        static GuImmortalOwnerRetention()
        {
            var target = AccessTools.DeclaredMethod(typeof(WorldPawns), nameof(WorldPawns.PassToWorld));
            new Harmony("projectgu.livingcultivation.immortalowners").Patch(target,
                prefix: new HarmonyMethod(typeof(GuImmortalOwnerRetention), nameof(KeepOwner)));
            Installed = true;
        }

        private static void KeepOwner(Pawn pawn, ref PawnDiscardDecideMode discardMode)
        {
            GuImmortalEnvironments.Instance?.RememberOwnerLocation(pawn);
            if (discardMode == PawnDiscardDecideMode.Decide && pawn is { Discarded: false }
                && GuImmortalEnvironments.Instance?.FindOwnedBy(pawn) != null)
                discardMode = PawnDiscardDecideMode.KeepForever;
        }
    }
}
