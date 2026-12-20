using System;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using Verse;

namespace ProjectGu.Combat
{
    /// <summary>
    /// ABC-14. The container whose refined Gu currently act for one Gu Master, and the essence that pays for them. A mortal
    /// host is the cultivator's live registered aperture and pays in primeval essence. An immortal host is the immortal's
    /// own aperture (<see cref="GuContainerKind.ImmortalAperture"/>) and pays nothing for ordinary mortal Gu (see
    /// <see cref="ExpenditureFor"/>); other primeval-denominated costs are priced fractionally from the Rank 6 bead reserve at
    /// <see cref="GuImmortalEconomyDef.primevalExpenditurePerBead"/>, reserved for Immortal Gu and immortal mechanics. Hosts are derived on
    /// demand from custody and are never saved; every ability path (cast, channel, sustained upkeep, eligibility and
    /// refusals) resolves through the same host, so no species needs immortal-specific code.
    /// </summary>
    public sealed class GuAbilityHost
    {
        internal const string ImmortalHostPrefix = "immortal-aperture/";

        public readonly Pawn Caster;
        internal readonly GuCultivatorRecord Cultivator;
        /// <summary>The live mortal aperture, or null for an immortal host.</summary>
        public readonly Hediff_Aperture Aperture;
        /// <summary>The immortal's blessed land, which owns the immortal aperture and its bead reserve; null for a mortal host.</summary>
        internal readonly GuImmortalEnvironmentRecord Land;

        private GuAbilityHost(Pawn caster, GuCultivatorRecord cultivator, Hediff_Aperture aperture, GuImmortalEnvironmentRecord land)
        {
            Caster = caster;
            Cultivator = cultivator;
            Aperture = aperture;
            Land = land;
        }

        internal static GuAbilityHost Mortal(Pawn caster, GuCultivatorRecord cultivator, Hediff_Aperture aperture) =>
            new(caster, cultivator, aperture, null);

        internal static GuAbilityHost Immortal(Pawn caster, GuCultivatorRecord cultivator, GuImmortalEnvironmentRecord land) =>
            new(caster, cultivator, null, land);

        public bool IsImmortal => Land != null;

        /// <summary>Stable identity of the container: sessions, sustained leases and cast records compare it.</summary>
        public string HostId => IsImmortal ? ImmortalHostPrefix + Land.Id.Value : Aperture.ApertureId;

        internal static string BeadLabel => "green grape";

        private GuImmortalEssenceProduction Beads => Land?.EssenceProduction;

        /// <summary>Unreserved beads available to spend (immortal hosts).</summary>
        internal decimal AvailableBeads => Beads is { } beads
            ? (decimal)beads.UnitsAt(GuImmortalEssenceProduction.GreenGrape, includeReserved: false) / IGuEssenceStock.UnitsPerEssence
            : 0m;

        /// <summary>
        /// Exact bead units owed for a primeval-denominated cost. Rounded up to the next billionth of a bead, so no expenditure
        /// is ever free and repeated small costs cannot be paid with less than their exact total.
        /// </summary>
        internal static bool TryBeadUnits(double primevalCost, out long units) =>
            TryBeadUnits(primevalCost, GuImmortalEconomyDef.Current?.primevalExpenditurePerBead ?? 0, out units);

        internal static bool TryBeadUnits(double primevalCost, double perBead, out long units)
        {
            units = 0;
            if (!double.IsFinite(primevalCost) || primevalCost < 0) return false;
            if (primevalCost == 0) return true;
            if (!double.IsFinite(perBead) || perBead < 1) return false;
            decimal exact = (decimal)(float)primevalCost * IGuEssenceStock.UnitsPerEssence / (decimal)perBead;
            decimal rounded = decimal.Ceiling(exact);
            if (rounded > long.MaxValue) return false;
            units = (long)rounded;
            return true;
        }

        internal static decimal BeadsFor(double primevalCost) =>
            TryBeadUnits(primevalCost, out long units) ? (decimal)units / IGuEssenceStock.UnitsPerEssence : 0m;

        /// <summary>Highest rank of an ordinary (mortal) Gu. Rank 6 and above are Immortal Gu.</summary>
        internal const int MortalGuMaxRank = 5;

        internal static bool IsMortalGu(GuSpeciesDef species) => species != null && species.maxRank <= MortalGuMaxRank;

        /// <summary>
        /// The single expenditure rule (ABC-14 owner direction): the primeval-denominated cost this host actually pays for this
        /// Gu. A mortal host pays it in primeval essence. An immortal pays nothing for an ordinary mortal Gu, whose demands are
        /// negligible at immortal cultivation; bead expenditure is reserved for Immortal Gu and other immortal mechanics. A Gu
        /// of unknown species is charged in full. Every other condition (custody, allegiance, nourishment, cooldowns, targets)
        /// is enforced elsewhere and unchanged.
        /// </summary>
        public double ExpenditureFor(GuSpeciesDef species, double primevalCost) => IsImmortal && IsMortalGu(species) ? 0d : primevalCost;

        public bool CanSpend(GuSpeciesDef species, double primevalCost) => CanSpendRaw(ExpenditureFor(species, primevalCost));

        public bool TrySpend(GuSpeciesDef species, double primevalCost) => TrySpendRaw(ExpenditureFor(species, primevalCost), () => true);

        /// <summary>
        /// One synchronous commitment: the cost is held, <paramref name="commit"/> runs, and the hold is debited only when it
        /// succeeds. A failed or throwing commitment leaves the stock exactly as it was.
        /// </summary>
        internal bool TrySpendForCast(GuSpeciesDef species, double primevalCost, Func<bool> commit) =>
            TrySpendRaw(ExpenditureFor(species, primevalCost), commit);

        private bool CanSpendRaw(double primevalCost)
        {
            if (!IsImmortal) return Aperture.CanSpendEssence(primevalCost);
            if (!TryBeadUnits(primevalCost, out long units)) return false;
            return units == 0 || Beads is { } beads && beads.UnitsAt(GuImmortalEssenceProduction.GreenGrape, includeReserved: false) >= units;
        }

        private bool TrySpendRaw(double primevalCost, Func<bool> commit)
        {
            if (!IsImmortal) return Aperture.TrySpendEssenceForCast(primevalCost, commit);
            if (!TryBeadUnits(primevalCost, out long units)) return false;
            if (units == 0) return commit();
            if (Beads is not { } beads || !GuImmortalEnvironments.SettleEconomy(Land, GenTicks.TicksGame, out _)) return false;
            string hold = "gu-ability/" + Guid.NewGuid().ToString("N");
            if (!beads.TryReserve(hold, units, default)) return false;
            bool committed = false;
            try { committed = commit(); }
            finally
            {
                if (committed) beads.TryCommitReservation(hold);
                else beads.TryReleaseReservation(hold);
            }
            return committed;
        }

        /// <summary>The cost this host pays for this Gu, in the units the player pays.</summary>
        public string CostText(GuSpeciesDef species, double primevalCost)
        {
            if (!IsImmortal) return $"{primevalCost:0.##} primeval essence";
            double paid = ExpenditureFor(species, primevalCost);
            return paid == 0d
                ? "none (a mortal Gu's demands are negligible to an immortal)"
                : $"{FormatBeads(BeadsFor(paid))} {BeadLabel} bead ({paid:0.##} primeval-essence equivalent)";
        }

        public string EssenceText => !IsImmortal
            ? $"Aperture essence: {Aperture.Essence:0.##}/{Aperture.MaxEssence:0.##}"
            : $"Immortal essence: {FormatBeads(AvailableBeads)} {BeadLabel} beads (Rank 6)";

        public string Shortfall(GuSpeciesDef species, double primevalCost, string what = null)
        {
            if (!IsImmortal) return $"Not enough primeval essence{what} ({Aperture.Essence:0.0} of {primevalCost:0.0}).";
            double paid = ExpenditureFor(species, primevalCost);
            return $"Not enough immortal essence{what} ({FormatBeads(AvailableBeads)} of {FormatBeads(BeadsFor(paid))} {BeadLabel} beads).";
        }

        /// <summary>How an immortal pays for Gu techniques (ABC-14).</summary>
        internal static string ExpenditureNote =>
            $"Immortal aperture: mortal Gu techniques cost no essence. {BeadLabel.CapitalizeFirst()} beads are reserved for Immortal Gu and immortal techniques.";

        /// <summary>The host's cultivation summary for channel tooltips.</summary>
        public string StatusText => IsImmortal ? EssenceText : Aperture.CultivationStatus;

        internal static string FormatBeads(decimal beads) => beads.ToString(beads >= 100m ? "#,0.##" : "0.######");
    }
}
