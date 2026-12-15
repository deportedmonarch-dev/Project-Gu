using System.Collections.Generic;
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
                if (land.Owner?.Faction != Faction.OfPlayer) continue;
                options.Add(new FloatMenuOption($"View {land.Owner.LabelShort}'s blessed land", () =>
                    GuImmortalRemoteView.Open(land, land.LiveMap)));
                if (land.Representation == GuImmortalRepresentation.Abstract)
                    options.Add(new FloatMenuOption($"Materialize {land.Owner.LabelShort}'s blessed land", () =>
                    {
                        if (!environments.TryMaterialize(land, out var reason))
                            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                        else GuImmortalRemoteView.Open(land, land.LiveMap);
                    }));
            }
            if (options.Count != 0) Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
