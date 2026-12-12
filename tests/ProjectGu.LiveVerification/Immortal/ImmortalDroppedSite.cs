using RimWorld.Planet;
using Verse;

namespace ProjectGu.Verification.Immortal;

public sealed class ImmortalDroppedSite : WorldObject
{
    internal string EnvId;
    internal bool Discovered;

    internal bool TryEnter(Caravan caravan, out string reason)
    {
        if (!ImmortalProbeComponent.Enabled || !Discovered || !caravan.Spawned || caravan.Tile != Tile)
            return ImmortalTransfer.Refuse("The dropped land must be discovered at this tile.", out reason);
        var component = ImmortalProbeComponent.Instance;
        var record = component.Records.Single(row => row.EnvId == EnvId && row.DroppedSite == this);
        if (record.Parent.Map == null) ImmortalLedger.Restore(component, record);
        var map = record.Parent.Map;
        if (caravan.PawnsListForReading.Any(pawn => !ImmortalTransfer.Landing(map, map.Center, pawn).IsValid))
            return ImmortalTransfer.Refuse("The dropped land has no safe arrival cell.", out reason);
        CaravanEnterMapUtility.Enter(caravan, map, pawn => ImmortalTransfer.Landing(map, map.Center, pawn));
        reason = null;
        return true;
    }

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Caravan caravan)
    {
        if (ImmortalProbeComponent.Enabled && caravan.Tile == Tile)
        {
            if (!Discovered)
                yield return new FloatMenuOption("Discover blessed land (probe)", () => Discovered = true);
            else
                yield return new FloatMenuOption("Enter dropped blessed land", () =>
                {
                    if (!TryEnter(caravan, out var reason)) ImmortalTransfer.Message(reason);
                });
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref EnvId, "envId");
        Scribe_Values.Look(ref Discovered, "discovered");
    }
}
