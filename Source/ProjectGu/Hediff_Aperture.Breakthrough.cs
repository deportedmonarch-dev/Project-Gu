using System;
using ProjectGu.Cultivation;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu
{
    public partial class Hediff_Aperture : IGuCultivationSession, IGuApertureCondition
    {
        private const string OrdinaryMethod = "ordinary";
        private GuBreakthroughSave breakthrough;
        private event Action<GuApertureConditionChange> ConditionChanged;
        private event Action<GuCultivationSessionEvent> SessionChanged;

        internal GuCultivationSessionSnapshot? Breakthrough => breakthrough?.Attempt?.Session;
        internal double ApertureIntegrity => breakthrough?.Integrity ?? 1;
        internal bool HasUnresolvedBreakthrough => breakthrough?.Attempt?.Unresolved == true;

        internal bool ShowsAbandonedAssault(int now) =>
            stage == GuMinorStage.Peak
            && breakthrough?.Attempt is { Session.Status: GuCultivationSessionStatus.Resolved,
                Session.Outcome: GuCultivationSessionOutcome.Abandoned } attempt
            && attempt.SourceRank == Rank && attempt.SourceStage == stage
            && now - attempt.Session.SettledThroughTick is >= 0 and < GenDate.TicksPerHour;

        GuCultivationSessionSnapshot IGuCultivationSession.Snapshot => Breakthrough ?? default;
        event Action<GuCultivationSessionEvent> IGuCultivationSession.Changed
        {
            add => SessionChanged += value;
            remove => SessionChanged -= value;
        }

        event Action<GuApertureConditionChange> IGuApertureCondition.Changed
        {
            add => ConditionChanged += value;
            remove => ConditionChanged -= value;
        }

        public bool TryGetCondition(string pawnId, out GuApertureCondition condition)
        {
            condition = default;
            if (pawn == null || pawn.GetUniqueLoadID() != pawnId) return false;
            condition = new(Aptitude, ApertureIntegrity);
            return true;
        }

        public bool TryAdjustCondition(string pawnId, GuApertureAdjustment adjustment)
        {
            if (!TryGetCondition(pawnId, out var before) || string.IsNullOrWhiteSpace(adjustment.Reason)
                || !double.IsFinite(adjustment.IntegrityDelta)) return false;

            // Legacy apertures can already hold 100. Preserve their ordinary aptitude on integrity-only changes.
            int aptitude = adjustment.AptitudePoints == 0 ? Aptitude
                : (int)Math.Clamp((long)Aptitude + adjustment.AptitudePoints, 20, 100);
            double integrity = Math.Clamp(before.Integrity + adjustment.IntegrityDelta, 0, 1);
            var after = new GuApertureCondition(aptitude, integrity);
            if (before == after) return false;
            Aptitude = aptitude;
            if (before.Integrity != integrity) (breakthrough ??= new()).Integrity = integrity;
            PublishBreakthroughEvent(ConditionChanged, new GuApertureConditionChange(pawnId, before, after, adjustment));
            if (before.Integrity != integrity)
                PublishBreakthroughEvent(Changed, new GuCultivationEvent(GuCultivationEventKind.IntegrityChanged,
                    pawnId, CultivationState, CultivationState, adjustment.AttemptId, new(before.Integrity, integrity)));
            return true;
        }

        internal string BreakthroughRefusal()
        {
            if (!GuBreakthroughAttemptSave.CanStart(breakthrough?.Attempt)) return "A breakthrough is already underway.";
            if (!CultivationState.AtPeak || Rank >= GuPrimevalStock.RankCount) return "Only a mortal cultivator at Peak can cross to the next rank.";
            if (GuBreakthroughDef.Current is not { } rules || WallGoal == 0) return "Breakthrough rules are unavailable.";
            if (wallNourishment < WallGoal * rules.minimumNourishment) return $"Nourish the rank wall to at least {rules.minimumNourishment:P0}.";
            if (ApertureIntegrity <= 0) return "The aperture needs to recover before it can withstand an assault.";
            if (InterruptionReason(pawn) != null) return "The cultivator must be ready to concentrate.";
            if (Stock.Committing || AssaultSpendOrder() == null) return "No suitable unprotected essence is available.";
            return null;
        }

        internal string AutonomousBreakthroughRefusal()
        {
            if (BreakthroughRefusal() is { } refusal) return refusal;
            var rules = GuBreakthroughDef.Current;
            long allowance = AssaultAllowance(rules, NourishmentPulseTicks);
            if (allowance <= 0) return "The cultivator cannot apply enough essence per pulse.";

            var policy = AssaultSpendOrder().Value;
            int low = GuPrimevalStock.Index(policy.Minimum.Value);
            int high = policy.Maximum is { } maximum ? GuPrimevalStock.Index(maximum) : GuPrimevalStock.QualityCount - 1;
            int step = policy.Order == GuEssenceSpendOrder.LowestFirst ? 1 : -1;
            int slot = step > 0 ? low : high;
            long remaining = 0;
            double required = AssaultResistance(rules);
            double repair = rules.Repair(Rank, NourishmentPulseTicks);
            double concentration = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness);
            double integrity = ApertureIntegrity;
            double progress = 0;
            int sinceImprovement = 0;
            double bestProgress = 0;
            for (int elapsed = NourishmentPulseTicks; elapsed <= 4 * GenDate.TicksPerDay; elapsed += NourishmentPulseTicks)
            {
                long available = allowance;
                double impact = 0;
                while (available > 0 && slot >= low && slot <= high)
                {
                    var quality = GuPrimevalStock.QualityAt(slot);
                    if (remaining == 0) remaining = Stock.UnitsAt(quality, includeReserved: false);
                    long spent = Math.Min(remaining, available);
                    impact += AssaultImpact(quality, spent);
                    available -= spent;
                    remaining -= spent;
                    if (remaining == 0) slot += step;
                }
                progress = Math.Max(0, progress + AssaultPressure(impact, concentration, integrity) - repair);
                if (progress >= required) return null;
                if (slot < low || slot > high) break;
                if (progress > bestProgress)
                {
                    bestProgress = progress;
                    sinceImprovement = 0;
                }
                else if ((sinceImprovement += NourishmentPulseTicks) >= GenDate.TicksPerDay) break;
            }
            return "The available essence will run out or fail to overcome wall repair. Build up usable essence or nourish the wall further.";
        }

        private double AssaultResistance(GuBreakthroughDef rules) =>
            rules.Wall(Rank) * (1 + (1 - (double)wallNourishment / WallGoal) * 0.5);

        private long AssaultAllowance(GuBreakthroughDef rules, int elapsed) =>
            (long)(Capacity * (elapsed / (rules.fullSeaPourHours * GenDate.TicksPerHour)));

        private static double AssaultPressure(double impact, double concentration, double integrity) =>
            impact * concentration * (0.5 + 0.5 * integrity);

        private double AssaultImpact(GuEssenceQuality quality, long units) =>
            ToEssence(units) * Math.Pow(2, (quality.Rank - Rank) * 4 + (int)quality.Stage - 3);

        internal bool TryStartBreakthrough(bool allowStones, string methodId = OrdinaryMethod)
        {
            if (string.IsNullOrWhiteSpace(methodId) || BreakthroughRefusal() != null) return false;
            var rules = GuBreakthroughDef.Current;
            int now = Find.TickManager.TicksGame;
            var snapshot = new GuCultivationSessionSnapshot(pawn.GetUniqueLoadID(), Guid.NewGuid().ToString("N"),
                "mortal-breakthrough", "assault", GuCultivationSessionStatus.Active, 0, AssaultResistance(rules), now, now);
            (breakthrough ??= new()).Attempt = new GuBreakthroughAttemptSave
            {
                Session = snapshot, SourceRank = Rank, SourceStage = stage, MethodId = methodId,
                AllowStones = allowStones, LastImprovementTick = now
            };
            PublishBreakthroughEvent(SessionChanged, new GuCultivationSessionEvent(GuCultivationSessionEventKind.Started, null, snapshot));
            return true;
        }

        public bool TryPause(string reason)
        {
            if (breakthrough?.Attempt is not { } attempt || attempt.Session.Status != GuCultivationSessionStatus.Active
                || string.IsNullOrWhiteSpace(reason)) return false;
            var before = attempt.Session;
            int now = Find.TickManager.TicksGame;
            // A partial pulse spends nothing. The wall still repairs through those elapsed ticks.
            double repair = GuBreakthroughDef.Current?.Repair(attempt.SourceRank, Math.Max(0, now - before.SettledThroughTick)) ?? 0;
            attempt.Session = before with { Status = GuCultivationSessionStatus.Paused, Reason = reason, SettledThroughTick = now,
                Progress = Math.Max(0, before.Progress - repair) };
            PublishBreakthroughEvent(SessionChanged, new GuCultivationSessionEvent(GuCultivationSessionEventKind.Paused, before, attempt.Session));
            return true;
        }

        public bool TryResume()
        {
            if (breakthrough?.Attempt is not { } attempt || attempt.Session.Status != GuCultivationSessionStatus.Paused
                || InterruptionReason(pawn) != null || GuBreakthroughDef.Current is not { } rules) return false;
            int now = Find.TickManager.TicksGame;
            if (TimedOut(attempt, now)) return false;
            SettlePausedBreakthrough(attempt, rules, now);
            var before = attempt.Session;
            attempt.Session = before with { Status = GuCultivationSessionStatus.Active, Reason = null };
            PublishBreakthroughEvent(SessionChanged, new GuCultivationSessionEvent(GuCultivationSessionEventKind.Resumed, before, attempt.Session));
            return true;
        }

        public bool TryAbandon(string reason) => !string.IsNullOrWhiteSpace(reason)
            && ResolveBreakthrough(GuCultivationSessionOutcome.Abandoned, reason);

        internal static string InterruptionReason(Pawn host)
        {
            if (host is not { Spawned: true }) return "unavailable";
            if (host.InMentalState) return "mental break";
            if (!host.IsColonistPlayerControlled) return "unavailable";
            if (host.Drafted) return "drafted";
            if (host.Downed || host.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness) < 0.55f) return "injury";
            if (HealthAIUtility.ShouldSeekMedicalRest(host)) return "medical rest";
            if (host.needs.food?.CurLevelPercentage < 0.3f) return "hunger";
            if (host.needs.rest?.CurLevelPercentage < 0.25f) return "rest";
            return null;
        }

        internal bool TickAssault()
        {
            if (breakthrough?.Attempt is not { Unresolved: true } attempt
                || attempt.SourceRank != Rank || attempt.SourceStage != stage || GuBreakthroughDef.Current is not { } rules) return false;
            string interruption = InterruptionReason(pawn);
            if (interruption != null)
            {
                InterruptAssault(interruption);
                return false;
            }
            if (attempt.Session.Status == GuCultivationSessionStatus.Paused && !TryResume()) return false;
            int now = Find.TickManager.TicksGame;
            int elapsed = now - attempt.Session.SettledThroughTick;
            if (elapsed < NourishmentPulseTicks) return true;

            long allowance = AssaultAllowance(rules, elapsed);
            double impact = SpendForAssault(allowance, out long spent);
            attempt.EssenceSpentUnits += spent;
            if (attempt.AllowStones && GuStoneAbsorptionDef.Current is { } stones)
            {
                double proficiency = Math.Clamp(PracticeHours / 500, 0, 1);
                double rate = rules.stoneEssencePerHour * Aptitude / 70d * (0.6 + 0.8 * proficiency);
                attempt.StoneEssenceAllowance = Math.Min(ToEssence(stones.YieldUnits(this)),
                    attempt.StoneEssenceAllowance + rate * elapsed / GenDate.TicksPerHour);
            }
            double concentration = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness);
            double progress = Math.Max(0, attempt.Session.Progress + AssaultPressure(impact, concentration, ApertureIntegrity)
                - rules.Repair(Rank, elapsed));
            attempt.Session = attempt.Session with { Progress = progress, SettledThroughTick = now };
            if (spent > 0) RecordCultivationPractice(elapsed);
            if (progress > attempt.BestProgress)
            {
                attempt.BestProgress = progress;
                attempt.LastImprovementTick = now;
            }
            if (progress >= attempt.Session.RequiredProgress)
            {
                ResolveBreakthrough(GuCultivationSessionOutcome.Succeeded, "wall shattered");
                return false;
            }
            if (TimedOut(attempt, now))
            {
                ResolveBreakthrough(GuCultivationSessionOutcome.OrdinaryFailure, "wall held");
                return false;
            }
            // An authorized resupply must run as a normal hauling and absorption job.
            if (BreakthroughStoneReady && Jobs.JobGiver_GuBreakthrough.FindStone(pawn) != null)
            {
                TryPause("absorbing a stone");
                return false;
            }
            return true;
        }

        internal void InterruptAssault(string reason)
        {
            if (Breakthrough is not { Status: GuCultivationSessionStatus.Active } session) return;
            if (reason == "injury" && session.Progress >= session.RequiredProgress / 2)
                ResolveBreakthrough(GuCultivationSessionOutcome.DamagingFailure, "injury backlash");
            else TryPause(reason);
        }

        internal bool BreakthroughStoneReady => breakthrough?.Attempt is { Unresolved: true, AllowStones: true } attempt
            && GuStoneAbsorptionDef.Current is { } rules && attempt.StoneEssenceAllowance >= ToEssence(rules.YieldUnits(this))
            && GuStoneAbsorption.PawnRefusal(pawn, manual: true) == null;

        internal void RecordBreakthroughStone()
        {
            if (breakthrough?.Attempt is not { Unresolved: true } attempt) return;
            attempt.StonesSpent++;
            attempt.StoneEssenceAllowance = 0;
        }

        // Specialized methods may call this hook once their own backlash conditions are committed.
        internal bool TryResolveSpecializedBacklash(string attemptId, bool catastrophic) =>
            breakthrough?.Attempt is { Unresolved: true, MethodId: not OrdinaryMethod } attempt
            && attempt.Session.AttemptId == attemptId && ResolveBreakthrough(catastrophic
                ? GuCultivationSessionOutcome.CatastrophicFailure : GuCultivationSessionOutcome.DamagingFailure, "method backlash");

        private void TickBreakthrough()
        {
            if (breakthrough == null || GuBreakthroughDef.Current is not { } rules || pawn.Dead) return;
            int now = Find.TickManager.TicksGame;
            if (breakthrough.Attempt is { Unresolved: true } attempt)
            {
                if (attempt.Session.Status == GuCultivationSessionStatus.Active && pawn.CurJobDef != Jobs.JobGiver_GuBreakthrough.AssaultJob)
                    InterruptAssault(InterruptionReason(pawn) ?? "interrupted");
                if (attempt.Session.Status == GuCultivationSessionStatus.Paused) SettlePausedBreakthrough(attempt, rules, now);
            }
            if (ApertureIntegrity >= 1) return;
            long leak = (long)((1 - ApertureIntegrity) * rules.leakagePerHour * UnitsPerEssence / 10);
            if (leak > 0) SpendAvailable(leak, default, forAssault: false, out _);
            if (!HasUnresolvedBreakthrough && !pawn.Downed && !pawn.InMentalState)
                TryAdjustCondition(pawn.GetUniqueLoadID(), new("natural recovery", IntegrityDelta: rules.integrityRecoveryPerHour / 10));
        }

        private void SettlePausedBreakthrough(GuBreakthroughAttemptSave attempt, GuBreakthroughDef rules, int now)
        {
            int elapsed = Math.Max(0, now - attempt.Session.SettledThroughTick);
            attempt.Session = attempt.Session with
            {
                Progress = Math.Max(0, attempt.Session.Progress - rules.Repair(attempt.SourceRank, elapsed)), SettledThroughTick = now
            };
            if (TimedOut(attempt, now)) ResolveBreakthrough(GuCultivationSessionOutcome.OrdinaryFailure, "wall held");
        }

        private static bool TimedOut(GuBreakthroughAttemptSave attempt, int now) =>
            now - attempt.LastImprovementTick >= GenDate.TicksPerDay || now - attempt.Session.StartedTick >= 4 * GenDate.TicksPerDay;

        private GuEssenceSpendPolicy? AssaultSpendOrder()
        {
            var settings = SpendSettings;
            if (settings.ProtectsAll) return null;
            var policy = settings.SpendPolicy with { Minimum = new GuEssenceQuality(Rank, GuMinorStage.Initial) };
            return Stock.CanSpend(1, policy) ? policy : null;
        }

        private double SpendForAssault(long allowance, out long spent)
        {
            spent = 0;
            return AssaultSpendOrder() is { } policy ? SpendAvailable(allowance, policy, forAssault: true, out spent) : 0;
        }

        private double SpendAvailable(long allowance, GuEssenceSpendPolicy policy, bool forAssault, out long spent)
        {
            int low = policy.Minimum is { } minimum ? GuPrimevalStock.Index(minimum) : 0;
            int high = policy.Maximum is { } maximum ? GuPrimevalStock.Index(maximum) : GuPrimevalStock.QualityCount - 1;
            bool lowestFirst = policy.Order == GuEssenceSpendOrder.LowestFirst;
            spent = 0;
            double impact = 0;
            for (int offset = 0; offset <= high - low && spent < allowance; offset++)
            {
                var quality = GuPrimevalStock.QualityAt(lowestFirst ? low + offset : high - offset);
                long units = Math.Min(allowance - spent, Stock.UnitsAt(quality, includeReserved: false));
                if (units <= 0 || !Stock.TrySpend(units, new(Minimum: quality, Maximum: quality))) continue;
                spent += units;
                if (forAssault) impact += AssaultImpact(quality, units);
            }
            return impact;
        }

        private bool ResolveBreakthrough(GuCultivationSessionOutcome outcome, string reason)
        {
            if (breakthrough?.Attempt is not { Unresolved: true } attempt) return false;
            var before = attempt.Session;
            var beforeState = CultivationState;
            bool success = outcome == GuCultivationSessionOutcome.Succeeded;
            if (success)
            {
                Rank++;
                stage = GuMinorStage.Initial;
                wallNourishment = 0;
                wallWorkTicks = 0;
            }
            attempt.Session = before with { Status = GuCultivationSessionStatus.Resolved, Outcome = outcome, Reason = reason,
                SettledThroughTick = Find.TickManager.TicksGame };
            if (outcome is GuCultivationSessionOutcome.DamagingFailure or GuCultivationSessionOutcome.CatastrophicFailure)
            {
                double loss = outcome == GuCultivationSessionOutcome.CatastrophicFailure ? 1 : GuBreakthroughDef.Current.injuryIntegrityLoss;
                TryAdjustCondition(before.PawnId, new(reason, IntegrityDelta: -loss, AttemptId: before.AttemptId));
            }
            PublishBreakthroughEvent(SessionChanged, new GuCultivationSessionEvent(GuCultivationSessionEventKind.Resolved, before, attempt.Session));
            PublishBreakthroughEvent(Changed, new GuCultivationEvent(success ? GuCultivationEventKind.BreakthroughSucceeded
                : GuCultivationEventKind.BreakthroughFailed, before.PawnId, beforeState, CultivationState, before.AttemptId));
            if (pawn.Spawned && pawn.Map == Find.CurrentMap)
            {
                string result = success ? "Wall shattered" : outcome == GuCultivationSessionOutcome.Abandoned ? "Assault abandoned" : "Wall held";
                if (!pawn.Position.Fogged(pawn.Map)) MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, result, success ? Color.cyan : Color.yellow);
                Messages.Message($"{pawn.LabelShort}: {result}." + (reason.EndsWith("backlash", StringComparison.Ordinal) ? " Aperture damaged." : ""),
                    pawn, success ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent, false);
            }
            return true;
        }

        private static void PublishBreakthroughEvent<T>(Action<T> listeners, T change)
        {
            if (listeners == null) return;
            foreach (Action<T> listener in listeners.GetInvocationList())
            {
                try { listener(change); }
                catch (Exception error) { Log.Error($"[Project GU] Cultivation event observer failed: {error}"); }
            }
        }
    }
}
