using RimWorld.Planet;
using Verse;

namespace ProjectGu.Verification.Immortal;

public sealed class ImmortalEnvironmentParent : MapParent, IThingHolder
{
    internal string EnvId;
    internal ThingOwner<Thing> Lifted;
    internal List<IntVec3> LiftCells = new();
    internal List<Rot4> LiftRotations = new();

    public ImmortalEnvironmentParent() => Lifted = new ThingOwner<Thing>(this);

    public override MapGeneratorDef MapGeneratorDef => DefDatabase<MapGeneratorDef>.GetNamed("GU_ImmortalProbeLand");
    public override bool ShouldRemoveMapNow(out bool alsoRemoveWorldObject)
    {
        alsoRemoveWorldObject = false;
        return false;
    }

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Caravan caravan) => Enumerable.Empty<FloatMenuOption>();
    public new ThingOwner GetDirectlyHeldThings() => Lifted;
    public override void GetChildHolders(List<IThingHolder> outChildren)
    {
        base.GetChildHolders(outChildren);
        ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, Lifted);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref EnvId, "envId");
        Scribe_Deep.Look(ref Lifted, "lifted", this);
        Scribe_Collections.Look(ref LiftCells, "liftCells", LookMode.Value);
        Scribe_Collections.Look(ref LiftRotations, "liftRotations", LookMode.Value);
    }
}
