using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Springs
{
    /// <summary>
    /// The Gu Yue ancestral manual as an ordinary native Royalty techprint (ABC-1, ABC-8). With Royalty, a conditional patch
    /// (Patches/GU_GuYueTechprint.xml) gives GU_GuYueCultivation one techprint; the engine generates
    /// Techprint_GU_GuYueCultivation and owns application, consumption, prerequisite counting and research-tree
    /// presentation. Its manual name, description and artwork come from the project's GuCultivationManualExtension (ABC-14,
    /// Knowledge/GuCultivationManual.cs). Without Royalty the engine
    /// generates nothing and the research is ordinary.
    /// </summary>
    internal static class GuYueTechprint
    {
        internal const string ProjectDefName = "GU_GuYueCultivation";
        internal const string TechprintDefName = "Techprint_" + ProjectDefName;
        internal const string LegacyManualDefName = "GU_AncestralMoonlightManual";

        internal static ThingDef Techprint => ModsConfig.RoyaltyActive ? DefDatabase<ThingDef>.GetNamedSilentFail(TechprintDefName) : null;
        internal static ThingDef LegacyManual => DefDatabase<ThingDef>.GetNamedSilentFail(LegacyManualDefName);
    }

    public sealed partial class GuMoonlightStudy
    {
        /// <summary>
        /// One-time migration for saves made before the techprint (Royalty only). A colony that had studied the old manual is
        /// credited with the applied techprint through the native ResearchManager. Otherwise one spawned old manual becomes the
        /// techprint where it lies, so the player applies it natively. Completed research is untouched; without Royalty, old
        /// manuals stay as they are.
        /// </summary>
        public override void LoadedGame()
        {
            base.LoadedGame();
            var project = Research;
            var techprint = GuYueTechprint.Techprint;
            if (project == null || techprint == null || project.IsFinished || project.TechprintRequirementMet) return;
            if (Learned)
            {
                Find.ResearchManager.AddTechprints(project, project.TechprintCount - project.TechprintsApplied);
                Messages.Message("Your clan's earlier study of the ancestral Moonlight manual already counts toward Gu Yue cultivation.",
                    MessageTypeDefOf.NeutralEvent, false);
                return;
            }
            var legacy = GuYueTechprint.LegacyManual;
            if (legacy == null) return;
            foreach (var map in Find.Maps)
            {
                var book = map.listerThings.ThingsOfDef(legacy).FirstOrDefault(thing => thing.Spawned && !thing.Destroyed);
                if (book == null) continue;
                var cell = book.Position;
                bool forbidden = book.IsForbidden(Faction.OfPlayer);
                var made = GenSpawn.Spawn(ThingMaker.MakeThing(techprint), cell, map, WipeMode.VanishOrMoveAside);
                made.SetForbidden(forbidden, false);
                book.Destroy();
                Messages.Message("Apply the ancestral Moonlight manual at a research bench to unlock Gu Yue cultivation research.",
                    made, MessageTypeDefOf.NeutralEvent, false);
                return;
            }
        }
    }
}
