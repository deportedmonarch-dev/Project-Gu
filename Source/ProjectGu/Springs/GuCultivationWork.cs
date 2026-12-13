using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectGu.Springs
{
    // Native DefMap priorities are positional and only padded at the end on load. GU_Cultivation
    // precedes later work types, so a save written before it existed loads every later priority one
    // slot early. Pawns whose saved list is exactly one entry short are shifted back during the
    // one-time migration. Kept apart from the Harmony patch class so every load can clear it.
    internal static class GuCultivationWorkLoad
    {
        internal static readonly HashSet<Pawn> MissingCultivationSlot = new HashSet<Pawn>();

        internal static void End() => MissingCultivationSlot.Clear();
    }

    [StaticConstructorOnStartup]
    internal static class GuCultivationWork
    {
        internal static WorkTypeDef Type => DefDatabase<WorkTypeDef>.GetNamed("GU_Cultivation");

        private static HashSet<Pawn> MissingCultivationSlot => GuCultivationWorkLoad.MissingCultivationSlot;
        private static readonly AccessTools.FieldRef<Pawn_WorkSettings, DefMap<WorkTypeDef, int>> Priorities =
            AccessTools.FieldRefAccess<Pawn_WorkSettings, DefMap<WorkTypeDef, int>>("priorities");

        static GuCultivationWork()
        {
            var harmony = new Harmony("projectgu.livingcultivation.cultivationwork");
            harmony.Patch(
                AccessTools.DeclaredMethod(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.EnableAndInitialize)),
                prefix: new HarmonyMethod(typeof(GuCultivationWork), nameof(RememberPriority)),
                postfix: new HarmonyMethod(typeof(GuCultivationWork), nameof(InitializeWorkSettings)));
            harmony.Patch(
                AccessTools.DeclaredMethod(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.ExposeData)),
                prefix: new HarmonyMethod(typeof(GuCultivationWork), nameof(DetectMissingSlot)));
        }

        private static void DetectMissingSlot(Pawn ___pawn)
        {
            if (Scribe.mode != LoadSaveMode.LoadingVars || ___pawn == null) return;
            var values = Scribe.loader?.curXmlParent?["priorities"]?["vals"];
            if (values?.SelectNodes("li")?.Count == DefDatabase<WorkTypeDef>.DefCount - 1)
                MissingCultivationSlot.Add(___pawn);
        }

        private static void RestoreShiftedPriorities(Pawn pawn)
        {
            if (!MissingCultivationSlot.Remove(pawn) || pawn.workSettings is not { Initialized: true } settings) return;
            var priorities = Priorities(settings);
            var byIndex = new WorkTypeDef[DefDatabase<WorkTypeDef>.DefCount];
            foreach (var def in DefDatabase<WorkTypeDef>.AllDefsListForReading) byIndex[def.index] = def;
            for (int i = byIndex.Length - 1; i > Type.index; i--)
                priorities[byIndex[i]] = priorities[byIndex[i - 1]];
            priorities[Type] = 0;
            foreach (var disabled in pawn.GetDisabledWorkTypes()) settings.Disable(disabled);
        }

        private static Pawn_WorkSettings EligibleSettings(Pawn pawn) =>
            pawn?.workSettings is { Initialized: true } settings &&
            Bill_GuSpringNourishment.IsCultivatorColonist(pawn) && !pawn.WorkTypeIsDisabled(Type) ? settings : null;

        internal static void Initialize(Pawn pawn) => AssignIfEligible(pawn, preserveActivePriority: false);

        internal static void Migrate(Pawn pawn)
        {
            RestoreShiftedPriorities(pawn);
            if (!AssignIfEligible(pawn, preserveActivePriority: true) &&
                pawn.workSettings is { Initialized: true } settings && settings.WorkIsActive(Type))
                settings.Disable(Type);
        }

        private static bool AssignIfEligible(Pawn pawn, bool preserveActivePriority)
        {
            var settings = EligibleSettings(pawn);
            if (settings == null || Current.Game?.GetComponent<GuIndividualRegistry>() is not { } registry ||
                !registry.TryGetRegisteredAperture(pawn, out var cultivator, out _)) return false;
            if (cultivator.CultivationWorkInitialized) return true;

            if (!preserveActivePriority || !settings.WorkIsActive(Type))
            {
                int growing = Find.PlaySettings.useWorkPriorities && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing)
                    ? settings.GetPriority(WorkTypeDefOf.Growing) : 0;
                settings.SetPriority(Type, growing > 0 ? growing : Pawn_WorkSettings.DefaultPriority);
            }
            cultivator.CultivationWorkInitialized = true;
            return true;
        }

        // Recruitment and resurrection can reset initialized native work settings. Preserve
        // a previous Cultivate choice across that reset, including zero and hidden manual priorities.
        private static void RememberPriority(Pawn ___pawn, DefMap<WorkTypeDef, int> ___priorities, out int? __state)
        {
            __state = ___priorities != null &&
                Current.Game?.GetComponent<GuWorldComponent>()?.FindCultivator(___pawn)?.CultivationWorkInitialized == true
                ? ___priorities[Type] : null;
        }

        private static void InitializeWorkSettings(Pawn ___pawn, int? __state)
        {
            if (__state is int priority)
                EligibleSettings(___pawn)?.SetPriority(Type, priority);
            else
                Initialize(___pawn);
        }
    }
}
