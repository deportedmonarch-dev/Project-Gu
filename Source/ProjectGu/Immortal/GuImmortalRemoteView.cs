using System.Collections.Generic;
using ProjectGu.Cultivation;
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
                if (land is GuImmortalEnvironmentRecord record)
                    GuImmortalEnvironments.SettleEconomy(record, GenTicks.TicksGame, out _);
                CameraJumper.TryJump(map.Center, map, CameraJumper.MovementMode.Cut);
                return;
            }

            Inspect(land);
        }

        internal static void Inspect(IGuImmortalEnvironment land)
        {
            var lines = new List<string>
            {
                $"Grade: {land.Grade}",
                $"Condition: {land.Condition:P0}",
                $"Internal time: {land.Clock.TimeRatio:0.##}×",
                land is GuImmortalEnvironmentRecord stateRecord ? GuImmortalLandPanel.State(stateRecord) : $"Placement: {land.Placement.Kind}"
            };
            if (land.Ledger.ResourceCredits.Count > 0)
                lines.Add($"Credited resource types: {land.Ledger.ResourceCredits.Count}");
            if (land.Ledger.StructureCredits.Count > 0)
                lines.Add($"Credited structures: {land.Ledger.StructureCredits.Count}");
            if (land.DaoMarks.Count > 0)
                lines.Add($"Dao mark paths: {land.DaoMarks.Count}");

            if (land is GuImmortalEnvironmentRecord record && record.EssenceProduction is { } essence)
            {
                if (!GuImmortalEnvironments.SettleEconomy(record, GenTicks.TicksGame, out var reason))
                    lines.Add(reason);
                decimal unit = IGuEssenceStock.UnitsPerEssence;
                lines.Add($"Immortal essence: {essence.TotalUnits / unit:0.##} / {essence.CapacityUnits / unit:0.##}");
            }
            if (land is GuImmortalEnvironmentRecord { IsSealed: true })
                lines.Add("Access: Sealed against entry. Existing occupants may exit.");
            if (land.Representation == GuImmortalRepresentation.Abstract)
                lines.Add(land is GuImmortalEnvironmentRecord { IsSealed: true }
                    ? "This land has no physical map yet."
                    : "This land has no physical map yet. Entry and hauling require a free loaded-land slot.");
            else if (land is GuImmortalEnvironmentRecord { LiveMap: null })
                lines.Add("The physical map is unavailable.");
            Find.WindowStack.Add(new Dialog_MessageBox(string.Join("\n", lines),
                title: land.Owner == null ? "Ownerless blessed land" : $"{land.Owner.LabelShort}'s blessed land"));
        }
    }
}
