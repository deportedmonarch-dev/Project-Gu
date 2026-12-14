using System.Collections.Generic;
using LudeonTK;
using ProjectGu.Interface;
using RimWorld;
using Verse;

namespace ProjectGu.Cultivation
{
    internal static class GuCultivationDebugActions
    {
        [DebugAction("Project GU", "Set mortal cultivation rank and stage…", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SetMortalCultivationStage()
        {
            if (!Prefs.DevMode || Find.Selector.SingleSelectedThing is not Pawn pawn
                || GuApertureActions.FindAperture(pawn) is not { } aperture) return;

            var options = new List<FloatMenuOption>();
            for (int slot = 0; slot < GuPrimevalStock.QualityCount; slot++)
            {
                var quality = GuPrimevalStock.QualityAt(slot);
                options.Add(new FloatMenuOption($"Rank {quality.Rank} {quality.Stage}", () =>
                {
                    if (GuApertureActions.FindAperture(pawn) == aperture)
                        aperture.TrySetDevelopmentState(new(quality.Rank, quality.Stage));
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
