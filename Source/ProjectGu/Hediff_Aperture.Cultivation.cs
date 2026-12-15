using System;
using System.Collections.Generic;
using System.Text;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Interface;
using ProjectGu.Progression;
using Verse;

namespace ProjectGu
{
    public partial class Hediff_Aperture : IGuCultivationState, IGuCultivationEvents
    {
        private const long UnitsPerEssence = IGuEssenceStock.UnitsPerEssence;
        internal const int NourishmentPulseTicks = 250;
        private GuPrimevalStock stock;
        private GuMinorStage stage;
        private long wallNourishment;
        private int wallWorkTicks;

        private GuPrimevalStock Stock => stock ??= new GuPrimevalStock(() => Capacity);
        private GuCultivationSave CultivationSave => Current.Game?.GetComponent<GuWorldComponent>()?.Cultivation;
        private GuPawnStoneSettings SpendSettings => pawn == null ? GuPawnStoneSettings.Default
            : CultivationSave?.Stones.ForPawn(pawn.GetUniqueLoadID()) ?? GuPawnStoneSettings.Default;
        private static GuProgressionDef ProficiencyDef =>
            DefDatabase<GuProgressionDef>.GetNamedSilentFail(GuProgressionDef.CultivationProficiencyDefName);

        /// <summary>The historical stage view used by Rank 1 refinement callers.</summary>
        public RankOneStage Stage => (RankOneStage)stage;
        public GuCultivationState CultivationState => new(Rank, stage);
        public IGuEssenceStock PrimevalEssence => Stock;
        public event Action<GuCultivationEvent> Changed;

        public bool TryGetState(string pawnId, out GuCultivationState state)
        {
            if (pawn != null && pawn.GetUniqueLoadID() == pawnId)
            {
                state = CultivationState;
                return true;
            }
            state = default;
            return false;
        }

        public float Essence => (float)ToEssence(Stock.TotalUnits);
        public double WallNourishment => ToEssence(wallNourishment);
        public double WallNourishmentRequired => ToEssence(WallGoal);
        public bool CanAdvanceRankOne => Rank == 1 && CanAdvanceMinorStage;
        public bool CanAdvanceMinorStage => ReadyForMinorAdvance(WallGoal);
        internal int WallWorkTicks => wallWorkTicks;
        internal double PracticeHours => pawn == null ? 0
            : (CultivationSave?.Progression.GetValue(pawn.GetUniqueLoadID(), ProficiencyDef) ?? 0) / 2500d;

        private long Capacity => (long)MaxEssence * UnitsPerEssence;

        private long WallGoal
        {
            get
            {
                if (CultivationState.AtPeak && Rank < GuPrimevalStock.RankCount)
                    return GuBreakthroughDef.Current?.Nourishment(Rank) ?? 0;
                var pacing = CultivationSave?.Pacing;
                if (pacing != null) return pacing.TryGetWallGoal(CultivationState, out long goal) ? goal : 0;
                return GuCultivationWallDef.Current?.TryGetWallGoal(CultivationState, 100, out long defaultGoal) == true ? defaultGoal : 0;
            }
        }

        private bool ReadyForMinorAdvance(long goal) => !CultivationState.AtPeak && goal > 0 && wallNourishment >= goal && !Stock.Committing;

        /// <summary>Raw volume of stored Rank 1 essence of the given quality.</summary>
        public double EssenceOfQuality(RankOneStage quality) => EssenceOfQuality(new GuEssenceQuality(1, (GuMinorStage)quality));

        public double EssenceOfQuality(GuEssenceQuality quality) => ToEssence(Stock.UnitsAt(quality));

        /// <summary>Checks a raw cost. Eligible, unreserved qualities contribute at face value.</summary>
        public bool CanSpendEssence(double amount) => TryToUnits(amount, out long units) && CanSpendUnits(units);

        /// <summary>Pays a raw cost atomically, using the cultivator's spend policy.</summary>
        public bool TrySpendEssence(double amount) => TryToUnits(amount, out long units) && TrySpendUnits(units);

        // Quantize cumulative values before subtracting so instalments sum to the exact quoted price.
        internal bool TrySpendAccruedEssence(double paid, double due) =>
            TryToUnits(paid, out long paidUnits) && TryToUnits(due, out long dueUnits) && TrySpendUnits(dueUnits - paidUnits);

        /// <summary>Runs one synchronous cast commitment. A failed launch restores the exact original mixture.</summary>
        internal bool TrySpendEssenceForCast(double amount, Func<bool> launch)
        {
            var settings = SpendSettings;
            return TryToUnits(amount, out long units) && (units == 0 || !settings.ProtectsAll)
                && Stock.TrySpendForCast(units, launch, settings.SpendPolicy);
        }

        /// <summary>Converts Rank 1 essence of the current stage into the same volume of the next quality.</summary>
        public bool TryUpgradeEssence(RankOneStage sourceQuality, double amount) => Rank == 1 && sourceQuality == Stage
            && !CultivationState.AtPeak && TryToUnits(amount, out long units)
            && Stock.TryConvert(new(1, stage), new(1, stage + 1), units);

        internal string CultivationStatus
        {
            get
            {
                var status = new StringBuilder($"Cultivation: Rank {Rank} {stage}\nPrimeval essence: {Essence:0.##}/{MaxEssence:0}");
                for (int slot = 0; slot < GuPrimevalStock.QualityCount; slot++)
                {
                    var quality = GuPrimevalStock.QualityAt(slot);
                    double amount = EssenceOfQuality(quality);
                    if (amount > 0) status.Append($"\nRank {quality.Rank} {quality.Stage} essence: {amount:0.##}");
                }
                long goal = WallGoal;
                if (goal > 0)
                {
                    string destination = CultivationState.AtPeak ? $"Rank {Rank + 1}" : (stage + 1).ToString();
                    status.Append($"\nWall nourishment: {WallNourishment:0.##}/{ToEssence(goal):0.##} for {destination}");
                    if (ReadyForMinorAdvance(goal)) status.Append(" (ready to advance)");
                }
                return status.ToString();
            }
        }

        internal bool CanNourishWalls => CanNourish(WallGoal);

        private bool CanNourish(long goal)
        {
            if (goal <= wallNourishment || Stock.Committing || breakthrough?.Attempt?.Unresolved == true
                || Rank is < 1 or > GuPrimevalStock.RankCount) return false;
            int highest = HighestNourishmentStage();
            for (int quality = 0; quality <= highest; quality++)
                if (Stock.UnitsAt(new(Rank, (GuMinorStage)quality), includeReserved: false) > 0) return true;
            return false;
        }

        private int HighestNourishmentStage()
        {
            int protectFrom = SpendSettings.ProtectFromSlot;
            return protectFrom < 0 ? (int)GuMinorStage.Peak
                : Math.Min((int)GuMinorStage.Peak, protectFrom - 1 - (Rank - 1) * GuPrimevalStock.StageCount);
        }

        /// <summary>Each completed seated pulse spends up to one raw essence of the wall's rank, highest quality first.</summary>
        internal bool TickWallNourishment()
        {
            long goal = WallGoal;
            if (!CanNourish(goal)) return false;
            if (++wallWorkTicks < NourishmentPulseTicks) return true;
            wallWorkTicks = 0;
            long availableWork = UnitsPerEssence;
            for (int slot = HighestNourishmentStage(); slot >= 0 && availableWork > 0 && wallNourishment < goal; slot--)
            {
                var stageQuality = (GuMinorStage)slot;
                var quality = new GuEssenceQuality(Rank, stageQuality);
                int potency = GuWallNourishmentPotency.ForStage(stageQuality);
                long remaining = goal - wallNourishment;
                long needed = 1 + (remaining - 1) / potency;
                long consumed = Math.Min(availableWork, Math.Min(Stock.UnitsAt(quality, includeReserved: false), needed));
                if (consumed == 0 || !Stock.TrySpend(consumed, new(Minimum: quality, Maximum: quality))) continue;
                wallNourishment += Math.Min(remaining, consumed * potency);
                availableWork -= consumed;
            }
            if (availableWork != UnitsPerEssence) RecordCultivationPractice(NourishmentPulseTicks);
            return true;
        }

        internal void RecordCultivationPractice(int ticks)
        {
            if (pawn == null || CultivationSave?.Progression is not { } progression || ProficiencyDef is not { } kind) return;
            string id = pawn.GetUniqueLoadID();
            progression.TrySetValue(id, kind, progression.GetValue(id, kind) + ticks);
        }

        internal bool TryAdvanceRankOne(RankOneStage expectedStage) => TryAdvanceMinorStage(new(1, (GuMinorStage)expectedStage));

        internal bool TrySetDevelopmentState(GuCultivationState state)
        {
            if (!Prefs.DevMode || GuPrimevalStock.Index(new(state.Rank, state.Stage)) < 0 || Stock.Committing) return false;
            if (CultivationState == state) return true;
            Rank = state.Rank;
            stage = state.Stage;
            wallNourishment = 0;
            wallWorkTicks = 0;
            return true;
        }

        internal bool TryAdvanceMinorStage(GuCultivationState expected)
        {
            if (CultivationState != expected || !CanAdvanceMinorStage) return false;
            stage++;
            wallNourishment = 0;
            wallWorkTicks = 0;
            if (pawn != null && Changed is { } listeners)
            {
                var notification = new GuCultivationEvent(GuCultivationEventKind.MinorAdvanced, pawn.GetUniqueLoadID(), expected, CultivationState);
                foreach (Action<GuCultivationEvent> listener in listeners.GetInvocationList())
                {
                    try { listener(notification); }
                    catch (Exception error) { Log.Error($"[Project GU] Cultivation event observer failed: {error}"); }
                }
            }
            return true;
        }

        internal void RecoverEssence()
        {
            long step = (long)RegenerationPerHour * (UnitsPerEssence / 10);
            Stock.TryDeposit(new(Rank, stage), Math.Min(step, Capacity - Stock.TotalUnits));
        }

        private void InitializeCultivation()
        {
            stage = GuMinorStage.Initial;
            wallNourishment = 0;
            wallWorkTicks = 0;
            stock = null;
            Stock.TryDeposit(new(1, GuMinorStage.Initial), Capacity / 2);
        }

        private bool CanSpendUnits(long units)
        {
            var settings = SpendSettings;
            return (units == 0 || !settings.ProtectsAll) && Stock.CanSpend(units, settings.SpendPolicy);
        }

        private bool TrySpendUnits(long units)
        {
            var settings = SpendSettings;
            return units == 0 ? Stock.CanSpend(0)
                : !settings.ProtectsAll && Stock.TrySpend(units, settings.SpendPolicy);
        }
        private static double ToEssence(long units) => (double)units / UnitsPerEssence;

        private static bool TryToUnits(double amount, out long units)
        {
            units = 0;
            if (!double.IsFinite(amount) || amount < 0 || amount > int.MaxValue) return false;
            units = (long)Math.Round(amount * UnitsPerEssence, MidpointRounding.AwayFromZero);
            return amount == 0 || units > 0;
        }

        private void ExposeCultivation()
        {
            if (Scribe.mode is not (LoadSaveMode.Saving or LoadSaveMode.LoadingVars)) return;
            bool saving = Scribe.mode == LoadSaveMode.Saving;
            int version = (int)GuEssenceSaveVersion.RankQualified;
            Scribe_Values.Look(ref version, "guEssenceSchema");
            Scribe_Values.Look(ref wallNourishment, "guWallNourishment");
            Scribe_Values.Look(ref wallWorkTicks, "guWallWorkTicks");
            List<long> amounts = saving ? Stock.CaptureStock() : null;
            switch ((GuEssenceSaveVersion)version)
            {
                case GuEssenceSaveVersion.RankQualified:
                    Scribe_Values.Look(ref stage, "guCultivationMinorStage");
                    Scribe_Collections.Look(ref amounts, "guEssenceByQuality", LookMode.Value);
                    break;
                case GuEssenceSaveVersion.RankOne:
                    amounts = ReadRankOneStock();
                    break;
                case GuEssenceSaveVersion.LegacyScalar:
                    amounts = ReadLegacyStock();
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported essence schema {version}.");
            }
            if (saving) return;
            if (!Enum.IsDefined(stage) || wallNourishment < 0 || wallWorkTicks is < 0 or >= NourishmentPulseTicks)
                throw new InvalidOperationException("Invalid saved cultivation stage or wall progress.");
            Stock.RestoreStock(amounts);
        }

        private List<long> ReadRankOneStock()
        {
            var legacyStage = RankOneStage.Initial;
            long initial = 0, middle = 0, upper = 0, peak = 0;
            Scribe_Values.Look(ref legacyStage, "guRankOneStage");
            Scribe_Values.Look(ref initial, "guEssenceInitial");
            Scribe_Values.Look(ref middle, "guEssenceMiddle");
            Scribe_Values.Look(ref upper, "guEssenceUpper");
            Scribe_Values.Look(ref peak, "guEssencePeak");
            stage = (GuMinorStage)legacyStage;
            var amounts = new long[GuPrimevalStock.QualityCount];
            amounts[0] = initial;
            amounts[1] = middle;
            amounts[2] = upper;
            amounts[3] = peak;
            return new(amounts);
        }

        private List<long> ReadLegacyStock()
        {
            float legacy = 0f;
            Scribe_Values.Look(ref legacy, "guEssence");
            if (!TryToUnits(legacy, out long units)) throw new InvalidOperationException("Invalid legacy essence amount.");
            stage = GuMinorStage.Initial;
            var amounts = new long[GuPrimevalStock.QualityCount];
            amounts[0] = units;
            return new(amounts);
        }
    }
}
