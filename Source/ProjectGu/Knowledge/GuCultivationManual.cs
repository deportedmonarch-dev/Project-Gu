using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Knowledge
{
    /// <summary>
    /// ABC-14. Data-driven presentation of a Project GU research project's native techprint as a cultivation manual. Put
    /// this extension on a ResearchProjectDef that has techprints (with Royalty). The engine still generates, distributes,
    /// applies, consumes and counts the techprint; only its name, description, artwork, stockpile category and the
    /// research-window and letter wording change, and only for projects that carry this extension. Vanilla and other mods'
    /// techprints are untouched. Without Royalty nothing is generated and the research is ordinary.
    /// </summary>
    public sealed class GuCultivationManualExtension : DefModExtension
    {
        public string manualLabel;
        [MustTranslate] public string manualDescription;
        public string texPath;
        public float drawSize = 0.8f;
        /// <summary>Shown in the research window where vanilla lists the factions that hold techprints.</summary>
        [MustTranslate] public string sourceDescription;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (manualLabel.NullOrEmpty()) yield return "manualLabel is required.";
            if (texPath.NullOrEmpty()) yield return "texPath is required.";
        }
    }

    internal static class GuCultivationManual
    {
        internal const string CategoryDefName = "GU_CultivationManuals";
        private const string KeyPrefix = "GU_Manual_";
        private static readonly Dictionary<string, Texture2D> Icons = new();

        internal static GuCultivationManualExtension Of(ResearchProjectDef project) => project?.GetModExtension<GuCultivationManualExtension>();

        /// <summary>The research project a generated techprint belongs to, when it is a Project GU manual.</summary>
        internal static GuCultivationManualExtension Of(ThingDef def)
        {
            if (def?.comps == null) return null;
            foreach (var comp in def.comps)
                if (comp is CompProperties_Techprint techprint) return Of(techprint.project);
            return null;
        }

        /// <summary>Patched from the mod constructor, before implied Defs are generated.</summary>
        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(ThingDefGenerator_Techprints), nameof(ThingDefGenerator_Techprints.ImpliedTechprintDefs)),
                postfix: new HarmonyMethod(typeof(GuCultivationManual), nameof(AfterImpliedTechprints)));
            // Presentation only. Each patch is independent; a missing target leaves the vanilla wording, never breaks research.
            TryPatch(() => harmony.Patch(AccessTools.Method(typeof(ResearchManager), nameof(ResearchManager.ApplyTechprint)),
                transpiler: new HarmonyMethod(typeof(GuCultivationManual), nameof(LetterKeys))), "applied-manual letter");
            TryPatch(() => harmony.Patch(AccessTools.Method(typeof(MainTabWindow_Research), "DrawStartButton"),
                transpiler: new HarmonyMethod(typeof(GuCultivationManual), nameof(LockedReasonKey))), "research locked reason");
            TryPatch(() => harmony.Patch(AccessTools.Method(typeof(MainTabWindow_Research), "DrawTechprintInfo"),
                prefix: new HarmonyMethod(typeof(GuCultivationManual), nameof(BeforeTechprintInfo))), "research source line");
            TryPatch(() => harmony.Patch(AccessTools.Method(typeof(MainTabWindow_Research), "DrawBottomRow"),
                transpiler: new HarmonyMethod(typeof(GuCultivationManual), nameof(NodeIcon))), "research node icon");
        }

        private static void TryPatch(Action patch, string what)
        {
            try { patch(); }
            catch (Exception exception) { Log.Warning($"[Project GU] Cultivation manual {what} keeps the native wording. {exception.Message}"); }
        }

        private static void AfterImpliedTechprints(ref IEnumerable<ThingDef> __result) => __result = Dress(__result);

        private static IEnumerable<ThingDef> Dress(IEnumerable<ThingDef> defs)
        {
            foreach (var def in defs)
            {
                if (Of(def) is { } manual)
                {
                    def.label = manual.manualLabel;
                    if (!manual.manualDescription.NullOrEmpty()) def.description = manual.manualDescription;
                    def.graphicData = new GraphicData
                    {
                        texPath = manual.texPath,
                        graphicClass = typeof(Graphic_Single),
                        drawSize = new Vector2(manual.drawSize, manual.drawSize)
                    };
                    // A child of the native Techprints category, so native category checks and stockpile filters still apply.
                    if (DefDatabase<ThingCategoryDef>.GetNamedSilentFail(CategoryDefName) is { } category)
                        def.thingCategories = new List<ThingCategoryDef> { category };
                    // ABC-8: distribution is Project GU-specific. Ancient shrines pick any def tagged "Techprint" with no
                    // faction filter, so a manual carries no generic tags; the category tag and zero commonality cover the rest.
                    def.tradeTags?.Remove(ThingDefGenerator_Techprints.Tag);
                    def.thingSetMakerTags?.Remove(ThingDefGenerator_Techprints.Tag);
                }
                yield return def;
            }
        }

        /// <summary>The Project GU wording of a native techprint key for a manual project, or the native key.</summary>
        internal static string Key(string key, ResearchProjectDef project)
        {
            if (Of(project) == null) return key;
            string manual = KeyPrefix + key;
            return manual.CanTranslate() ? manual : key;
        }

        internal static Texture2D Icon(Texture2D native, ResearchProjectDef project)
        {
            if (Of(project)?.texPath is not { } path) return native;
            if (!Icons.TryGetValue(path, out var icon)) Icons[path] = icon = ContentFinder<Texture2D>.Get(path, false);
            return icon ?? native;
        }

        private static readonly MethodInfo KeyMethod = AccessTools.Method(typeof(GuCultivationManual), nameof(Key));
        private static readonly FieldInfo SelectedProject = AccessTools.Field(typeof(MainTabWindow_Research), "selectedProject");

        private static IEnumerable<CodeInstruction> LetterKeys(IEnumerable<CodeInstruction> instructions)
        {
            int replaced = 0;
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (instruction.opcode == OpCodes.Ldstr && instruction.operand is string key && key.StartsWith("LetterTechprintApplied", StringComparison.Ordinal))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_1); // proj
                    yield return new CodeInstruction(OpCodes.Call, KeyMethod);
                    replaced++;
                }
            }
            if (replaced == 0) Log.Warning("[Project GU] The applied-manual letter keeps the native techprint wording (no keys found).");
        }

        private static IEnumerable<CodeInstruction> LockedReasonKey(IEnumerable<CodeInstruction> instructions)
        {
            int replaced = 0;
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (instruction.opcode == OpCodes.Ldstr && instruction.operand as string == "InsufficientTechprintsApplied" && SelectedProject != null)
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Ldfld, SelectedProject);
                    yield return new CodeInstruction(OpCodes.Call, KeyMethod);
                    replaced++;
                }
            }
            if (replaced == 0) Log.Warning("[Project GU] The research locked reason keeps the native techprint wording.");
        }

        private static IEnumerable<CodeInstruction> NodeIcon(IEnumerable<CodeInstruction> instructions)
        {
            var native = AccessTools.Field(typeof(MainTabWindow_Research), "TechprintRequirementTex");
            var icon = AccessTools.Method(typeof(GuCultivationManual), nameof(Icon));
            var list = new List<CodeInstruction>(instructions);
            int replaced = 0;
            for (int i = 0; i < list.Count; i++)
            {
                yield return list[i];
                if (native != null && list[i].LoadsField(native) && i + 1 < list.Count
                    && list[i + 1].operand is MethodInfo { Name: "get_Texture" })
                {
                    yield return list[++i];
                    yield return new CodeInstruction(OpCodes.Ldarg_2); // project
                    yield return new CodeInstruction(OpCodes.Call, icon);
                    replaced++;
                }
            }
            if (replaced == 0) Log.Warning("[Project GU] The research node keeps the native techprint icon.");
        }

        /// <summary>Replaces vanilla's faction list (empty for a manual) with where the manual comes from.</summary>
        private static bool BeforeTechprintInfo(MainTabWindow_Research __instance, Rect rect, ref float y)
        {
            if (SelectedProject?.GetValue(__instance) is not ResearchProjectDef project || project.TechprintCount == 0
                || Of(project) is not { } manual) return true;
            string text = "GU_Manual_ResearchSource".Translate(manual.manualLabel.Named("MANUAL"));
            if (!manual.sourceDescription.NullOrEmpty()) text += " " + manual.sourceDescription;
            float height = Text.CalcHeight(text, rect.width);
            Widgets.Label(new Rect(rect.x, rect.yMin, rect.width, height), text);
            y += height;
            return false;
        }
    }
}
