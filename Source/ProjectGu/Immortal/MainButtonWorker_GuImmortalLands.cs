using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ProjectGu.Immortal
{
    public sealed class MainButtonWorker_GuImmortalLands : MainButtonWorker
    {
        public override bool Visible => base.Visible && GuImmortalEnvironments.Instance?.Records.Count > 0;

        public override void Activate()
        {
            if (GuImmortalEnvironments.Instance is not { } environments) return;
            var options = new List<FloatMenuOption>();
            foreach (var land in environments.Records)
            {
                if (land.Owner is not { Faction: var faction } owner || faction != Faction.OfPlayer) continue;
                options.Add(new FloatMenuOption($"View {owner.LabelShort}'s blessed land", () =>
                    GuImmortalRemoteView.Open(land, land.LiveMap)));
                if (land.Representation == GuImmortalRepresentation.Abstract)
                {
                    options.Add(new FloatMenuOption($"Materialize {owner.LabelShort}'s blessed land", () =>
                    {
                        if (!environments.TryMaterialize(land, out var reason))
                            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                        else GuImmortalRemoteView.Open(land, land.LiveMap);
                    }));
                    continue;
                }
                if (land.EssenceProduction != null)
                    options.Add(new FloatMenuOption($"Inspect {owner.LabelShort}'s blessed land", () =>
                        GuImmortalRemoteView.Inspect(land)));
                if (!owner.Spawned || owner.Downed) continue;
                AddPlacementOptions(options, environments, land, owner);
            }
            if (options.Count != 0) Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void AddPlacementOptions(List<FloatMenuOption> options, GuImmortalEnvironments environments,
            GuImmortalEnvironmentRecord land, Pawn owner)
        {
            bool placed = land.Placement.Kind == GuImmortalPlacementKind.Placed;
            if (placed)
            {
                var companions = Find.Selector.SelectedObjects.OfType<Pawn>()
                    .Where(pawn => pawn != owner && pawn.Map == land.LiveMap).ToArray();
                options.Add(new FloatMenuOption($"Retract {owner.LabelShort}'s blessed land", () =>
                    Report(environments.Retract(GuImmortalEnvironments.NewOperation(), land.Id, owner, companions))));
            }
            else if (owner.Map.Tile.Layer.IsRootSurface)
            {
                options.Add(new FloatMenuOption($"Place {owner.LabelShort}'s blessed land", () =>
                {
                    var anchor = ClearCell(owner.Map, owner.Position, 1.5f);
                    if (anchor != null)
                        Report(environments.Place(GuImmortalEnvironments.NewOperation(), land.Id, owner, anchor.Location));
                    else Messages.Message("Clear a cell beside the owner.", MessageTypeDefOf.RejectInput, false);
                }));
            }

            if (land.Routes.Count == 0)
            {
                options.Add(new FloatMenuOption($"Open entrance to {owner.LabelShort}'s blessed land", () =>
                {
                    var outside = placed ? land.PlacementAnchor : ClearCell(owner.Map, owner.Position, 1.5f);
                    var inside = land.LiveMap is { } map ? ClearCell(map, map.Center, 8) : null;
                    if (outside == null || inside == null)
                    {
                        Messages.Message("Clear a cell for each end of the entrance.", MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    var entrance = new GuImmortalEntrance(GuImmortalEnvironments.NewOperation().Value, outside.Location, inside.Cell);
                    Report(environments.OpenEntrance(GuImmortalEnvironments.NewOperation(), land.Id, owner, entrance));
                }));
            }
            else
            {
                foreach (var route in land.Routes)
                    options.Add(new FloatMenuOption($"Close entrance to {owner.LabelShort}'s blessed land", () =>
                        Report(environments.CloseEntrance(GuImmortalEnvironments.NewOperation(), land.Id, owner, route.Id))));
            }
        }

        private static GuImmortalMapAnchor ClearCell(Map map, IntVec3 near, float radius)
        {
            foreach (var cell in GenRadial.RadialCellsAround(near, radius, true))
                if (GuImmortalEnvironments.CanBuildEndpoint(map, cell))
                    return new(map, cell);
            return null;
        }

        private static void Report(GuImmortalOperationResult result)
        {
            if (result.Status != GuImmortalOperationStatus.Committed)
                Messages.Message(result.Reason, MessageTypeDefOf.RejectInput, false);
        }
    }
}
