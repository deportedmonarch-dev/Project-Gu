using System;
using ProjectGu.Domain;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    internal enum AscensionPhase { Shattering, Balancing, Pending }
    internal enum AscensionOutcome { Unresolved, Success, Failure, Catastrophe, Death }

    internal sealed class GuAscensionSession : IExposable
    {
        internal const int ShatteringDuration = 2000;
        internal const int BalancingDuration = 3000;

        internal string AttemptId;
        internal Pawn Pawn;
        internal PlanetTile Tile = PlanetTile.Invalid;
        internal Map Map;
        internal IntVec3 Cell = IntVec3.Invalid;
        internal GuLocation Site;
        internal string ApertureLoadId;
        internal string ApertureId;
        internal AscensionPhase Phase;
        internal int ShatteringTicks;
        internal int BalancingTicks;
        internal bool ApertureDestroyed;
        internal int HumanAvailable, HeavenAvailable, EarthAvailable;
        internal float HumanAbsorbed, HeavenAbsorbed, EarthAbsorbed;
        internal float Imbalance, Damage, MentalBreak, Physique;
        internal float LastHealth;
        internal int Seed;
        internal AscensionOutcome Outcome;
        internal int ResolveAfterTick;

        internal string Label => Phase switch
        {
            AscensionPhase.Shattering => "Aperture Shattering",
            AscensionPhase.Balancing => "Three-Qi Balancing",
            _ => "Ascension resolution pending"
        };

        internal float Progress => Phase == AscensionPhase.Shattering ? (float)ShatteringTicks / ShatteringDuration
            : (float)BalancingTicks / BalancingDuration;

        internal string InspectLabel
        {
            get
            {
                if (Phase == AscensionPhase.Pending) return Label;
                string label = $"{Label} {Progress:0%}";
                return Phase == AscensionPhase.Balancing ? $"{label} · {InstabilityLabel}" : label;
            }
        }

        internal string InstabilityLabel
        {
            get
            {
                var balance = GuAscension.Balance;
                float instability = Instability(balance);
                var band = GuAscension.RiskBand(balance, instability);
                return $"Instability {instability:0.#} ({band})";
            }
        }

        internal float Instability(GuAscensionBalanceDef balance) =>
            Math.Clamp(Imbalance * balance.imbalanceWeight + Damage + MentalBreak + Physique, 0f, 100f);

        internal void AbsorbQi()
        {
            HumanAbsorbed = HumanAvailable * Progress;
            HeavenAbsorbed = HeavenAvailable * Progress;
            EarthAbsorbed = EarthAvailable * Progress;
            Imbalance = Math.Max(HumanAbsorbed, Math.Max(HeavenAbsorbed, EarthAbsorbed))
                - Math.Min(HumanAbsorbed, Math.Min(HeavenAbsorbed, EarthAbsorbed));
        }

        internal void SampleHealth(float health, GuAscensionBalanceDef balance)
        {
            float lost = Math.Max(0f, LastHealth - health);
            Damage = Math.Min(balance.damageCap, Damage + lost * 100f / balance.damageHealthPercentPerPoint);
            LastHealth = health;
        }

        internal void RecordMentalBreak(GuAscensionBalanceDef balance) =>
            MentalBreak = Math.Min(balance.mentalBreakCap, MentalBreak + balance.mentalBreakPoints);

        internal bool TryDestroyAperture(Func<bool> remove)
        {
            if (Phase != AscensionPhase.Balancing || ApertureDestroyed || !remove()) return false;
            ApertureDestroyed = true;
            return true;
        }

        internal void Resolve(GuAscensionBalanceDef balance)
        {
            if (Outcome != AscensionOutcome.Unresolved) return;
            Outcome = EvaluateOutcome(balance, Seed, Instability(balance), Quality);
        }

        internal float Quality => Math.Min(HumanAbsorbed, Math.Min(HeavenAbsorbed, EarthAbsorbed));

        internal static AscensionOutcome EvaluateOutcome(GuAscensionBalanceDef balance, int seed, float instability, float quality)
        {
            if (quality < 1f) return AscensionOutcome.Failure;
            if (instability < balance.moderateAt) return AscensionOutcome.Success;
            bool extreme = instability >= balance.extremeAt;
            float fraction = extreme ? (instability - balance.extremeAt) / (100f - balance.extremeAt)
                : (instability - balance.moderateAt) / (balance.extremeAt - balance.moderateAt);
            float failureChance = extreme ? balance.moderateMaxFailureChance
                + fraction * (balance.extremeMaxFailureChance - balance.moderateMaxFailureChance)
                : fraction * balance.moderateMaxFailureChance;
            if (Rand.ValueSeeded(seed) >= failureChance) return AscensionOutcome.Success;
            if (!extreme) return AscensionOutcome.Failure;
            return Rand.ValueSeeded(unchecked(seed + 1)) < fraction * balance.extremeMaxDeathChanceOnFailure
                ? AscensionOutcome.Death : AscensionOutcome.Catastrophe;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref AttemptId, "attemptId");
            Scribe_References.Look(ref Pawn, "pawn");
            Scribe_Values.Look(ref Tile, "tile", PlanetTile.Invalid);
            Scribe_References.Look(ref Map, "map");
            Scribe_Values.Look(ref Cell, "cell", IntVec3.Invalid);
            Scribe_Deep.Look(ref Site, "site");
            Scribe_Values.Look(ref ApertureLoadId, "apertureLoadId");
            Scribe_Values.Look(ref ApertureId, "apertureId");
            Scribe_Values.Look(ref Phase, "phase");
            Scribe_Values.Look(ref ShatteringTicks, "shatteringTicks");
            Scribe_Values.Look(ref BalancingTicks, "balancingTicks");
            Scribe_Values.Look(ref ApertureDestroyed, "apertureDestroyed");
            Scribe_Values.Look(ref HumanAvailable, "humanAvailable");
            Scribe_Values.Look(ref HeavenAvailable, "heavenAvailable");
            Scribe_Values.Look(ref EarthAvailable, "earthAvailable");
            Scribe_Values.Look(ref HumanAbsorbed, "humanAbsorbed");
            Scribe_Values.Look(ref HeavenAbsorbed, "heavenAbsorbed");
            Scribe_Values.Look(ref EarthAbsorbed, "earthAbsorbed");
            Scribe_Values.Look(ref Imbalance, "imbalance");
            Scribe_Values.Look(ref Damage, "damage");
            Scribe_Values.Look(ref MentalBreak, "mentalBreak");
            Scribe_Values.Look(ref Physique, "physique");
            Scribe_Values.Look(ref LastHealth, "lastHealth");
            Scribe_Values.Look(ref Seed, "seed");
            Scribe_Values.Look(ref Outcome, "outcome");
            Scribe_Values.Look(ref ResolveAfterTick, "resolveAfterTick");
        }
    }
}
