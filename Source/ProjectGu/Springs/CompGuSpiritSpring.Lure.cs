using System.Linq;
using ProjectGu.Domain;
using ProjectGu.Hunting;
using Verse;

namespace ProjectGu.Springs
{
    public sealed partial class CompGuSpiritSpring
    {
        internal string PhysicalLureRefusal(GuSpeciesDef species)
        {
            if (!EncounterableSpecies(species.defName, out _) || !PopulationAvailable || !UniqueHabitat
                || MatureCountFor(species.defName) <= (species.defName == HopeSpecies ? 1 : 0))
                return "No mature Gu is available from this spring.";
            return HasManifestedGu(species) ? "A wild Gu of this species is already present from this spring." : null;
        }

        internal IntVec3 PhysicalLureCell(Building_GuDeployedLure lure) =>
            GenRadial.RadialCellsAround(parent.Position, 6f, false).FirstOrDefault(cell => lure.CanAttractFrom(cell)
                && cell.Standable(parent.Map) && !parent.Map.reservationManager.IsReserved(cell)
                && cell.GetThingList(parent.Map).Count == 0, IntVec3.Invalid);

        // Saved GU_LureWildGu jobs and their original bait definitions still resolve through the historical path.
        internal GuSpeciesDef LureSpeciesFor(ThingDef lure) => !PopulationAvailable ? null
            : Cohorts.Select(cohort => DefDatabase<GuSpeciesDef>.GetNamedSilentFail(cohort?.SpeciesDefName))
                .FirstOrDefault(species => species?.UsesLureEncounter == true && EncounterableSpecies(species.defName, out _)
                    && species.encounterLures.Contains(lure) && MatureCountFor(species.defName) > 0);
    }
}
