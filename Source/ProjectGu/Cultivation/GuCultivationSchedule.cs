using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Cultivation
{
    [DefOf]
    public static class GuCultivationScheduleDefOf
    {
        public static TimeAssignmentDef GU_Cultivate;

        static GuCultivationScheduleDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GuCultivationScheduleDefOf));
    }

    [StaticConstructorOnStartup]
    internal static class GuCultivationSchedule
    {
        private static readonly Action<Rect, TimeAssignmentDef> DrawAssignment =
            AccessTools.Method(typeof(TimeAssignmentSelector), "DrawTimeAssignmentSelectorFor")
                .CreateDelegate<Action<Rect, TimeAssignmentDef>>();

        static GuCultivationSchedule()
        {
            var harmony = new Harmony("projectgu.livingcultivation.cultivationschedule");
            harmony.Patch(AccessTools.Method(typeof(JobGiver_Work), nameof(JobGiver_Work.GetPriority)),
                transpiler: new HarmonyMethod(typeof(GuCultivationSchedule), nameof(WorkPriority)));
            harmony.Patch(AccessTools.Method(typeof(JobGiver_GetRest), nameof(JobGiver_GetRest.GetPriority)),
                transpiler: new HarmonyMethod(typeof(GuCultivationSchedule), nameof(NeedsPriority)));
            harmony.Patch(AccessTools.Method(typeof(ThinkNode_Priority_GetJoy), nameof(ThinkNode_Priority_GetJoy.GetPriority)),
                transpiler: new HarmonyMethod(typeof(GuCultivationSchedule), nameof(NeedsPriority)));
            harmony.Patch(AccessTools.Method(typeof(TimeAssignmentSelector), nameof(TimeAssignmentSelector.DrawTimeAssignmentSelectorGrid)),
                postfix: new HarmonyMethod(typeof(GuCultivationSchedule), nameof(DrawCultivateSelector)));
            harmony.Patch(AccessTools.Method(typeof(BackCompatibility), nameof(BackCompatibility.BackCompatibleDefName)),
                postfix: new HarmonyMethod(typeof(GuCultivationSchedule), nameof(RestoreMissingCultivateAssignment)));
        }

        private static void DrawCultivateSelector(Rect rect)
        {
            if (GuCultivationScheduleDefOf.GU_Cultivate is not { } assignment) return;
            float width = rect.width / 2f;
            float height = (rect.height - 2f) / 2f;
            int vanillaAssignments = ModsConfig.RoyaltyActive ? 5 : 4;
            DrawAssignment(new Rect(rect.x + width * vanillaAssignments, rect.y, width, height), assignment);
        }

        private static void RestoreMissingCultivateAssignment(Type defType, ref string __result)
        {
            if (defType == typeof(TimeAssignmentDef) && __result == "GU_Cultivate" && GuCultivationScheduleDefOf.GU_Cultivate == null)
                __result = TimeAssignmentDefOf.Anything.defName;
        }

        internal static bool IsCultivate(TimeAssignmentDef assignment) =>
            assignment != null && assignment == GuCultivationScheduleDefOf.GU_Cultivate;

        internal static bool AllowsCultivation(Pawn pawn)
        {
            var assignment = pawn.timetable?.CurrentAssignment;
            return assignment == TimeAssignmentDefOf.Anything || IsCultivate(assignment);
        }

        private static IEnumerable<CodeInstruction> WorkPriority(IEnumerable<CodeInstruction> instructions) =>
            ReplaceAssignmentRead(instructions, nameof(WorkAssignment));

        private static IEnumerable<CodeInstruction> NeedsPriority(IEnumerable<CodeInstruction> instructions) =>
            ReplaceAssignmentRead(instructions, nameof(NeedsAssignment));

        private static IEnumerable<CodeInstruction> ReplaceAssignmentRead(IEnumerable<CodeInstruction> instructions, string replacement)
        {
            var getter = AccessTools.PropertyGetter(typeof(Pawn_TimetableTracker), nameof(Pawn_TimetableTracker.CurrentAssignment));
            return instructions.MethodReplacer(getter, AccessTools.Method(typeof(GuCultivationSchedule), replacement));
        }

        private static TimeAssignmentDef WorkAssignment(Pawn_TimetableTracker timetable)
        {
            var assignment = timetable.CurrentAssignment;
            return IsCultivate(assignment) ? TimeAssignmentDefOf.Meditate : assignment;
        }

        private static TimeAssignmentDef NeedsAssignment(Pawn_TimetableTracker timetable)
        {
            var assignment = timetable.CurrentAssignment;
            return IsCultivate(assignment) ? TimeAssignmentDefOf.Anything : assignment;
        }
    }
}
