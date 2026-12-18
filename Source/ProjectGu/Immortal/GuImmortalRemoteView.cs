using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ProjectGu.Immortal
{
    internal static class GuImmortalRemoteView
    {
        internal static void Open(IGuImmortalEnvironment land, Map map)
        {
            if (land.Representation == GuImmortalRepresentation.Loaded && map != null)
            {
                CameraJumper.TryJump(map.Center, map, CameraJumper.MovementMode.Cut);
                return;
            }

            var lines = new List<string>
            {
                $"Grade: {land.Grade}",
                $"Condition: {land.Condition:P0}",
                $"Internal time: {land.Clock.TimeRatio:0.##}×",
                land is GuImmortalEnvironmentRecord record ? GuImmortalLandPanel.State(record) : $"Placement: {land.Placement.Kind}"
            };
            if (land.Ledger.ResourceCredits.Count > 0)
                lines.Add($"Credited resource types: {land.Ledger.ResourceCredits.Count}");
            if (land.Ledger.StructureCredits.Count > 0)
                lines.Add($"Credited structures: {land.Ledger.StructureCredits.Count}");
            if (land.DaoMarks.Count > 0)
                lines.Add($"Dao mark paths: {land.DaoMarks.Count}");

            lines.Add(land.Representation == GuImmortalRepresentation.Abstract
                ? "This land has no physical map yet. Entry and hauling require a free loaded-land slot."
                : "The physical map is unavailable.");
            Find.WindowStack.Add(new Dialog_MessageBox(string.Join("\n", lines),
                title: land.Owner == null ? "Blessed land" : $"{land.Owner.LabelShort}'s blessed land"));
        }
    }
}
