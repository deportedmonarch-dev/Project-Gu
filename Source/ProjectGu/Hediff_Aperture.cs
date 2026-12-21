using System;
using Verse;
using ProjectGu.Domain;

namespace ProjectGu
{
    /// <summary>
    /// The mortal aperture owns aptitude, cultivation progress and primeval essence.
    /// Extreme physiques retain a separate identity and use the existing recovery fallback.
    /// </summary>
    public partial class Hediff_Aperture : Hediff
    {
        public int Aptitude { get; private set; } = 40;
        public int Rank { get; private set; } = 1;
        public string ExtremePhysiqueId { get; private set; } = "";

        // Transitional durable aperture identity (RFC-0004 §15.5). Assigned once and never changed.
        private string apertureId;

        /// <summary>The durable aperture ID, or null until a coordinator operation assigns it. Reads never assign it.</summary>
        public string ApertureId => apertureId;

        private bool autonomousCultivationAllowed = true;
        private bool autonomousBreakthroughAllowed;
        private bool autonomousRareAidsAllowed;

        // CM-1: the colony cultivation policies are the authority. The three fields above are only the legacy per-aperture
        // values, read from pre-CM-1 saves for migration and used when no policy store exists (managed tests, no game).
        // Reading these returns the pawn's effective player policy; writing one records an individual override.
        internal bool AutonomousCultivationAllowed
        {
            get => CultivationSettings.Cultivate;
            set => SetCultivationSettings(CultivationSettings with { Cultivate = value }, ref autonomousCultivationAllowed, value);
        }

        internal bool AutonomousBreakthroughAllowed
        {
            get => CultivationSettings.Breakthrough;
            set => SetCultivationSettings(CultivationSettings with { Breakthrough = value }, ref autonomousBreakthroughAllowed, value);
        }

        internal bool AutonomousRareAidsAllowed
        {
            get => CultivationSettings.RareAids;
            set => SetCultivationSettings(CultivationSettings with { RareAids = value }, ref autonomousRareAidsAllowed, value);
        }

        private static Cultivation.GuCultivationPolicies ColonyPolicies =>
            Current.Game?.GetComponent<GuWorldComponent>()?.Cultivation?.Policies;

        /// <summary>The pawn's effective player cultivation settings (policy plus overrides), before eligibility and external authority.</summary>
        internal Cultivation.GuMortalCultivationSettings CultivationSettings =>
            pawn != null && ColonyPolicies is { MigrationPending: false } policies
                ? policies.EffectiveMortal(pawn.GetUniqueLoadID())
                : Cultivation.GuMortalCultivationSettings.Default with
                {
                    Cultivate = autonomousCultivationAllowed, Breakthrough = autonomousBreakthroughAllowed,
                    RareAids = autonomousRareAidsAllowed,
                    Stones = pawn != null && ColonyPolicies is { } pending ? pending.EffectiveMortal(pawn.GetUniqueLoadID()).Stones
                        : Cultivation.GuPawnStoneSettings.Default
                };

        private void SetCultivationSettings(Cultivation.GuMortalCultivationSettings settings, ref bool legacyField, bool value)
        {
            if (pawn != null && ColonyPolicies is { MigrationPending: false } policies)
                policies.SetIndividualMortal(pawn.GetUniqueLoadID(), settings);
            else legacyField = value;
        }

        internal Cultivation.GuLegacyCultivationFlags LegacyCultivationFlags =>
            new(pawn?.GetUniqueLoadID(), autonomousCultivationAllowed, autonomousBreakthroughAllowed, autonomousRareAidsAllowed);

        /// <summary>Assigns the ID once. Called only by registry operations and migration.</summary>
        internal string EnsureApertureId() => apertureId ??= Guid.NewGuid().ToString("N");

        internal void ReplaceCultivatorApertureId(string expected, string replacement)
        {
            if (apertureId != expected) throw new InvalidOperationException("Aperture ID changed outside the prepared write.");
            apertureId = replacement;
        }

        public bool HasExtremePhysique => !string.IsNullOrEmpty(ExtremePhysiqueId);

        public string AptitudeGrade
        {
            get
            {
                if (HasExtremePhysique) return "Extreme Physique";
                return AptitudeRules.Grade(Aptitude);
            }
        }

        // An aptitude percentage represents the sea's share of the aperture.
        // For this first prototype, 1 percentage point = 1 essence unit.
        public float MaxEssence => HasExtremePhysique ? 100f : Aptitude;

        // Percentage points of a hypothetical full sea restored per 2,500 ticks.
        // A=8 and C=4 reflect the novel's early examples. B/D are tuning assumptions.
        // Extreme physique recovery is deferred to its dedicated mechanic; fallback
        // uses the A-grade rate until physique-specific behavior is implemented.
        public float RegenerationPerHour
        {
            get
            {
                if (HasExtremePhysique) return 8f;
                return AptitudeRules.RegenerationPerHour(Aptitude);
            }
        }

        public void Initialize(int aptitude)
        {
            Aptitude = AptitudeRules.ClampOrdinary(aptitude);
            Rank = 1;
            ExtremePhysiqueId = "";
            InitializeCultivation();
        }

        public override void Tick()
        {
            base.Tick();
            if (pawn != null && pawn.IsHashIntervalTick(250))
            {
                // 10 updates per 2,500-tick in-game hour.
                if (Breakthrough?.Status != Cultivation.GuCultivationSessionStatus.Active) RecoverEssence();
                TickBreakthrough();
            }
        }

        public override void PostRemoved()
        {
            base.PostRemoved();
            Combat.Hediff_GuSustainedEffect.Invalidate(this);
            if (!IsCommittedAscensionRemoval)
                Current.Game?.GetComponent<GuIndividualRegistry>()?.EnqueueApertureEvent(this, GuUnresolvedCause.ApertureMissing, "The aperture Hediff was removed.");
        }

        public override void Notify_PawnDied(DamageInfo? dinfo, Hediff culprit)
        {
            base.Notify_PawnDied(dinfo, culprit);
            Current.Game?.GetComponent<GuIndividualRegistry>()?.EnqueueApertureEvent(this, GuUnresolvedCause.HostDead, "The aperture host died.");
        }

        // Called when the corpse is destroyed and also when a living or dead host Pawn is discarded.
        public override void Notify_PawnCorpseDestroyed()
        {
            base.Notify_PawnCorpseDestroyed();
            Current.Game?.GetComponent<GuIndividualRegistry>()?.EnqueueApertureEvent(this, GuUnresolvedCause.HostCorpseDestroyed,
                pawn?.Dead == true ? "The aperture host's corpse was destroyed." : "The aperture host was discarded.");
        }

        public override string TipStringExtra =>
            "Aptitude: " + AptitudeGrade + (HasExtremePhysique
                ? " (" + ExtremePhysiqueId + ")"
                : "-grade (" + Aptitude + "/100)") + "\n" +
            CultivationStatus + "\n" +
            "Natural regeneration: " + RegenerationPerHour.ToString("0.0") + " essence/hour";

        public override void ExposeData()
        {
            base.ExposeData();
            int aptitude = Aptitude;
            int rank = Rank;
            string physique = ExtremePhysiqueId;
            Scribe_Values.Look(ref aptitude, "guAptitude", 40);
            Scribe_Values.Look(ref rank, "guRank", 1);
            Scribe_Values.Look(ref physique, "guExtremePhysiqueId", "");
            Scribe_Values.Look(ref apertureId, "guApertureId");
            // Legacy keys stay readable for migration. With a colony policy store they are no longer written (single authority).
            if (Scribe.mode != LoadSaveMode.Saving || ColonyPolicies == null)
            {
                Scribe_Values.Look(ref autonomousCultivationAllowed, "guAutonomousCultivationAllowed", true);
                Scribe_Values.Look(ref autonomousBreakthroughAllowed, "guAutonomousBreakthroughAllowed");
                Scribe_Values.Look(ref autonomousRareAidsAllowed, "guAutonomousRareAidsAllowed");
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                // Preserve previously saved aptitude and essence. Old 0.1 grades
                // are reclassified using the corrected canonical thresholds.
                Aptitude = Math.Max(20, Math.Min(100, aptitude));
                Rank = Math.Max(1, rank);
                ExtremePhysiqueId = physique ?? "";
                GuWorldComponent.NoteLoadedAperture(Current.Game, this);
            }
            ExposeCultivation();
            Scribe_Deep.Look(ref breakthrough, Cultivation.GuBreakthroughSave.ScribeKey);
        }
    }
}
