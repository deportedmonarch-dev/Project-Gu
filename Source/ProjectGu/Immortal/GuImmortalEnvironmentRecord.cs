using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ProjectGu.Cultivation;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    internal sealed partial class GuImmortalEnvironmentRecord : IGuImmortalEnvironment, IExposable
    {
        private string id;
        private int seed;
        private GuImmortalGrade grade;
        private double condition;
        private double baseTimeFlow;
        private int mapSize = LegacyMapSize;
        private int ascensionEssencePerDay;
        private int startingGreenGrapeEssence;
        private double internalTicks;
        private int outsideTick;
        private GuImmortalRepresentation representation = GuImmortalRepresentation.Abstract;
        private GuImmortalLedger ledger = new();
        private Dictionary<string, long> daoMarks = new();
        private ReadOnlyDictionary<string, long> daoView;

        internal string OwnerId;
        internal Pawn OwnerPawn;
        internal GuUndergroundLevelParent Parent;
        internal bool Materializing;
        internal bool AscensionCustodyCommitted;
        internal const int LegacyMapSize = 75;

        internal bool TryCommitAscensionCustody(string attemptId, Func<bool> transfer)
        {
            if (attemptId != id) return false;
            if (AscensionCustodyCommitted) return true;
            AscensionCustodyCommitted = transfer();
            return AscensionCustodyCommitted;
        }

        public GuImmortalEnvironmentRecord() { }

        internal GuImmortalEnvironmentRecord(GuImmortalEnvironmentId id, Pawn owner, GuImmortalFormation formation, int now,
            AscensionGradeBand ascensionGrade = null)
        {
            this.id = id.Value;
            OwnerPawn = owner;
            OwnerId = owner.GetUniqueLoadID();
            seed = formation.Seed;
            grade = formation.Grade;
            condition = formation.Condition;
            baseTimeFlow = formation.TimeRatio;
            if (ascensionGrade != null)
            {
                mapSize = ascensionGrade.mapSize;
                ascensionEssencePerDay = ascensionGrade.essencePerInternalDay;
                startingGreenGrapeEssence = ascensionGrade.startingGreenGrapeEssence;
            }
            outsideTick = now;
        }

        public GuImmortalEnvironmentId Id => new(id);
        public Pawn Owner => OwnerPawn;
        public int Seed => seed;
        public GuImmortalGrade Grade => grade;
        public double Condition => condition;
        public double BaseTimeFlow => baseTimeFlow;
        public double EffectiveTimeFlow => MultiplyTimeFlow(baseTimeFlow, TimeFlowModifiers());
        internal int MapSize => mapSize;
        internal int StartingGreenGrapeEssence => startingGreenGrapeEssence;
        private IEnumerable<double> TimeFlowModifiers() => Array.Empty<double>();

        internal static double MultiplyTimeFlow(double baseFlow, IEnumerable<double> modifiers)
        {
            foreach (double modifier in modifiers) baseFlow *= modifier;
            return baseFlow;
        }
        public GuImmortalClock Clock => ReadClock(GenTicks.TicksGame);
        public IGuImmortalLedger Ledger => ledger;
        public IReadOnlyDictionary<string, long> DaoMarks => daoView ??= new(daoMarks);
        public GuImmortalRepresentation Representation => representation;
        public PlanetTile? Address => Parent?.Tile;
        public GuImmortalPlacement Placement => ReadPlacement();
        public IReadOnlyList<GuImmortalEntrance> OpenEntrances => ReadEntrances();
        internal Map LiveMap => !Materializing && representation == GuImmortalRepresentation.Loaded && Parent is { Spawned: true }
            ? Parent.Map : null;

        internal GuImmortalEssenceProduction EssenceProduction => ledger.EssenceProduction;
        internal GuBlessedLandSpring Spring => ledger.Spring;

        internal void InitializeEssenceProduction(int now)
        {
            if (ledger.EssenceProduction != null) return;
            var economy = DefDatabase<GuImmortalEconomyDef>.GetNamed("GU_ImmortalEconomy");
            // Legacy land condition is its original production multiplier, not an ecological health assessment.
            double rate = ascensionEssencePerDay > 0
                ? EssenceRate(ascensionEssencePerDay, EcologicalEfficiency(), QiBalanceEfficiency())
                : EssenceRate(economy.EssencePerInternalDay(grade), condition, 1d);
            ledger.EssenceProduction = new GuImmortalEssenceProduction(
                now, EffectiveTimeFlow, rate, (long)economy.essenceCapacity * IGuEssenceStock.UnitsPerEssence);
        }

        private double EcologicalEfficiency() => 1d;
        private double QiBalanceEfficiency() => 1d;

        internal static double EssenceRate(double perInternalDay, double ecologicalEfficiency, double qiBalanceEfficiency) =>
            perInternalDay * ecologicalEfficiency * qiBalanceEfficiency / GenDate.TicksPerDay;

        internal void InitializeSpring(int reserve, GuImmortalEconomyDef economy, int now)
        {
            ledger.Spring ??= new GuBlessedLandSpring(Id, reserve, economy.springOutputCapacity);
            InitializeSpringProduction(now, economy);
        }

        private void InitializeSpringProduction(int now, GuImmortalEconomyDef economy)
        {
            ledger.Spring?.InitializeProduction(now, EffectiveTimeFlow, condition / economy.springTicksPerStone,
                representation == GuImmortalRepresentation.Loaded ? GuProductionPath.Native : GuProductionPath.Settlement);
        }

        internal void CompleteMaterialization(int now)
        {
            var clock = ReadClock(now);
            internalTicks = clock.InternalElapsedTicks;
            outsideTick = clock.LastOutsideTick;
            representation = GuImmortalRepresentation.Loaded;
            Materializing = false;
        }

        private GuImmortalClock ReadClock(int now)
        {
            int through = Math.Max(now, outsideTick);
            double flow = EffectiveTimeFlow;
            return new(flow, internalTicks + ((long)through - outsideTick) * flow, through);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "guImmortalId");
            Scribe_Values.Look(ref OwnerId, "guImmortalOwnerId");
            Scribe_References.Look(ref OwnerPawn, "guImmortalOwner", saveDestroyedThings: true);
            Scribe_Values.Look(ref seed, "guImmortalSeed");
            Scribe_Values.Look(ref grade, "guImmortalGrade");
            Scribe_Values.Look(ref condition, "guImmortalCondition", 1);
            Scribe_Values.Look(ref baseTimeFlow, "guImmortalTimeRatio", 1);
            Scribe_Values.Look(ref mapSize, "guImmortalMapSize", LegacyMapSize);
            Scribe_Values.Look(ref ascensionEssencePerDay, "guImmortalAscensionEssencePerDay");
            Scribe_Values.Look(ref startingGreenGrapeEssence, "guImmortalStartingGreenGrapeEssence");
            Scribe_Values.Look(ref AscensionCustodyCommitted, "guImmortalAscensionCustodyCommitted");
            Scribe_Values.Look(ref internalTicks, "guImmortalInternalTicks");
            Scribe_Values.Look(ref outsideTick, "guImmortalOutsideTick");
            Scribe_Values.Look(ref representation, "guImmortalRepresentation", GuImmortalRepresentation.Abstract);
            Scribe_Deep.Look(ref ledger, "guImmortalLedger");
            Scribe_Collections.Look(ref daoMarks, "guImmortalDaoMarks", LookMode.Value, LookMode.Value);
            Scribe_References.Look(ref Parent, "guImmortalParent");
            Scribe_Values.Look(ref Materializing, "guImmortalMaterializing");
            ExposePlacement();
            ExposeDeathContinuity();
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                ledger ??= new();
                InitializeEssenceProduction(GenTicks.TicksGame);
                if (ledger.Spring != null)
                    InitializeSpringProduction(GenTicks.TicksGame, DefDatabase<GuImmortalEconomyDef>.GetNamed("GU_ImmortalEconomy"));
                daoMarks ??= new();
                daoView = null;
            }
        }

        partial void ExposePlacement();
    }

    internal sealed class GuImmortalLedger : IGuImmortalLedger, IExposable
    {
        private Dictionary<string, long> resources = new();
        private List<Structure> structures = new();
        private ReadOnlyDictionary<string, long> resourceView;
        internal GuImmortalEssenceProduction EssenceProduction;
        internal GuBlessedLandSpring Spring;

        public GuImmortalLedger() { }

        public IReadOnlyDictionary<string, long> ResourceCredits => resourceView ??= new(resources);
        public IReadOnlyList<GuImmortalStructureCredit> StructureCredits => structures.ConvertAll(row => row.Credit).AsReadOnly();

        public void ExposeData()
        {
            Scribe_Collections.Look(ref resources, "guImmortalResourceCredits", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref structures, "guImmortalStructureCredits", LookMode.Deep);
            Scribe_Deep.Look(ref EssenceProduction, "guImmortalEssenceProduction");
            Scribe_Deep.Look(ref Spring, "guImmortalSpring");
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            resources ??= new();
            structures ??= new();
            resourceView = null;
        }

        private sealed class Structure : IExposable
        {
            private string defName;
            private string stuffDefName;
            private IntVec3 cell;
            private Rot4 rotation;

            public Structure() { }
            internal GuImmortalStructureCredit Credit => new(defName, cell, rotation, stuffDefName);

            public void ExposeData()
            {
                Scribe_Values.Look(ref defName, "guImmortalStructureDef");
                Scribe_Values.Look(ref stuffDefName, "guImmortalStructureStuff");
                Scribe_Values.Look(ref cell, "guImmortalStructureCell");
                Scribe_Values.Look(ref rotation, "guImmortalStructureRotation");
            }
        }
    }
}
