using System.Collections.Generic;
using ProjectGu.Domain;
using Verse;

namespace ProjectGu.Springs
{
    /// <summary>The site level owns this ledger even while its spring has no native anchor.</summary>
    public sealed class GuSpringResource : IExposable
    {
        internal string Id;
        internal string ProfileName;
        internal string FoundingEvidence;
        internal IntVec3 Cell = IntVec3.Invalid;
        internal IntVec3 Approach = IntVec3.Invalid;
        internal Thing Anchor;
        internal int Reserve;
        internal int LifetimeProduced;
        internal int NextProductionTick = -1;
        internal int NextManifestationTick = -1;
        internal int NextFloraTick = -1;
        internal GuSpringNourishment Nourishment;
        internal List<GuManagedBrood> ManagedBroods = new();
        internal List<GuPopulationRecord> Cohorts = new();

        internal GuSpringProfileDef Profile => string.IsNullOrEmpty(ProfileName)
            ? null : DefDatabase<GuSpringProfileDef>.GetNamedSilentFail(ProfileName);

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving && (Anchor?.Destroyed == true || Anchor?.Map?.Disposed == true)) Anchor = null;
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref ProfileName, "profile");
            Scribe_Values.Look(ref FoundingEvidence, "foundingEvidence");
            Scribe_Values.Look(ref Cell, "cell", IntVec3.Invalid);
            Scribe_Values.Look(ref Approach, "approach", IntVec3.Invalid);
            Scribe_References.Look(ref Anchor, "anchor");
            Scribe_Values.Look(ref Reserve, "reserve");
            Scribe_Values.Look(ref LifetimeProduced, "lifetimeProduced");
            Scribe_Values.Look(ref NextProductionTick, "nextProduction", -1);
            Scribe_Values.Look(ref NextManifestationTick, "nextManifestation", -1);
            Scribe_Values.Look(ref NextFloraTick, "nextFlora", -1);
            Scribe_Deep.Look(ref Nourishment, "nourishment");
            Scribe_Collections.Look(ref ManagedBroods, "managedBroods", LookMode.Deep);
            ManagedBroods ??= new();
            Scribe_Collections.Look(ref Cohorts, "cohorts", LookMode.Deep);
        }
    }
}
