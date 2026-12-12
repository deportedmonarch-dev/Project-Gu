using RimWorld.Planet;
using Verse;

namespace ProjectGu.Verification.Immortal;

internal enum EnvironmentMode { Loaded, Unloaded, Lifted, Dropped }

internal sealed class ImmortalProbeRecord : IExposable
{
    public string EnvId;
    public string OwnerCultivatorId;
    public ImmortalEnvironmentParent Parent;
    public EnvironmentMode Mode;
    public PlanetTile AnchorTile = PlanetTile.Invalid;
    public int AnchorMapId = -1;
    public IntVec3 AnchorCell = IntVec3.Invalid;
    public Caravan AnchorCaravan;
    public ImmortalDroppedSite DroppedSite;
    public string TerrainHash;
    public int LastLoadedTick;
    public int Revision;
    public ImmortalLedger Ledger;

    public Pawn Owner => ImmortalProbeComponent.Cultivators.FindCultivator(OwnerCultivatorId)?.Pawn;

    public void ExposeData()
    {
        Scribe_Values.Look(ref EnvId, "envId");
        Scribe_Values.Look(ref OwnerCultivatorId, "ownerCultivatorId");
        Scribe_References.Look(ref Parent, "parent");
        Scribe_Values.Look(ref Mode, "mode");
        Scribe_Values.Look(ref AnchorTile, "anchorTile", PlanetTile.Invalid);
        Scribe_Values.Look(ref AnchorMapId, "anchorMapId", -1);
        Scribe_Values.Look(ref AnchorCell, "anchorCell", IntVec3.Invalid);
        Scribe_References.Look(ref AnchorCaravan, "anchorCaravan");
        Scribe_References.Look(ref DroppedSite, "droppedSite");
        Scribe_Values.Look(ref TerrainHash, "terrainHash");
        Scribe_Values.Look(ref LastLoadedTick, "lastLoadedTick");
        Scribe_Values.Look(ref Revision, "revision");
        Scribe_Deep.Look(ref Ledger, "ledger");
    }
}
