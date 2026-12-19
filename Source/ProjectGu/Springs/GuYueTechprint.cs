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
    /// presentation. This class changes only the generated Def's name, description and artwork. Without Royalty the engine
    /// generates nothing and the research is ordinary.
    /// </summary>
    internal static class GuYueTechprint
    {
        internal const string ProjectDefName = "GU_GuYueCultivation";
        internal const string TechprintDefName = "Techprint_" + ProjectDefName;
        internal const string LegacyManualDefName = "GU_AncestralMoonlightManual";
        private const string ManualTexture = "ProjectGU/Items/MoonlightManual/MoonlightManual";

        internal static ThingDef Techprint => ModsConfig.RoyaltyActive ? DefDatabase<ThingDef>.GetNamedSilentFail(TechprintDefName) : null;
        internal static ThingDef LegacyManual => DefDatabase<ThingDef>.GetNamedSilentFail(LegacyManualDefName);

        /// <summary>Patched from the mod constructor, before implied Defs are generated.</summary>
        internal static void Install(Harmony harmony) =>
            harmony.Patch(AccessTools.Method(typeof(ThingDefGenerator_Techprints), nameof(ThingDefGenerator_Techprints.ImpliedTechprintDefs)),
                postfix: new HarmonyMethod(typeof(GuYueTechprint), nameof(AfterImpliedTechprints)));

        private static void AfterImpliedTechprints(ref IEnumerable<ThingDef> __result) => __result = Dress(__result);

        private static IEnumerable<ThingDef> Dress(IEnumerable<ThingDef> defs)
        {
            foreach (var def in defs)
            {
                if (def?.defName == TechprintDefName)
                {
                    def.label = "ancestral Moonlight manual";
                    def.description = "An ancestral Gu Yue manual describing how to enrich a spirit spring and nurture the Moon Orchids that host Moonlight Gu."
                        + "\n\nLike any techprint, a researcher applies it at a research bench. It is consumed, and the knowledge permanently counts toward"
                        + " Gu Yue cultivation, which must still be researched.";
                    def.graphicData = new GraphicData
                    {
                        texPath = ManualTexture,
                        graphicClass = typeof(Graphic_Single),
                        drawSize = new Vector2(0.8f, 0.8f)
                    };
                    // ABC-8: distribution is Project GU-specific. Ancient shrines pick any def tagged "Techprint" with no
                    // faction filter, so this one carries no generic tags; the category tag and zero commonality cover the rest.
                    def.tradeTags?.Remove(ThingDefGenerator_Techprints.Tag);
                    def.thingSetMakerTags?.Remove(ThingDefGenerator_Techprints.Tag);
                }
                yield return def;
            }
        }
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
                Messages.Message("Your clan's earlier study of the ancestral Moonlight manual counts as its applied techprint for Gu Yue cultivation.",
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
                Messages.Message("The ancestral Moonlight manual is now a techprint. Apply it at a research bench to unlock Gu Yue cultivation research.",
                    made, MessageTypeDefOf.NeutralEvent, false);
                return;
            }
        }
    }
}
