using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectGu.Springs
{
    // Native DefMap priorities are positional and only padded at the end on load. GU_Cultivation
    // precedes later work types, so a save written before it existed loads every later priority one
    // slot early. The raw list of each pawn whose saved list is exactly one entry short is kept and
    // rebuilt during the one-time migration: native PostLoadInit zeroes disabled work types at the
    // misaligned positions first, which would otherwise erase the neighbouring work type's value.
    // Kept apart from the Harmony patch class so every load can clear it.
    internal static class GuCultivationWorkLoad
    {
        internal static readonly Dictionary<Pawn, int[]> MissingCultivationSlot = new Dictionary<Pawn, int[]>();

        internal static void End() => MissingCultivationSlot.Clear();
    }

    [StaticConstructorOnStartup]
    internal static class GuCultivationWork
    {
        internal static WorkTypeDef Type => DefDatabase<WorkTypeDef>.GetNamed("GU_Cultivation");

        private static Dictionary<Pawn, int[]> MissingCultivationSlot => GuCultivationWorkLoad.MissingCultivationSlot;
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
            var items = Scribe.loader?.curXmlParent?["priorities"]?["vals"]?.SelectNodes("li");
            if (items == null || items.Count != DefDatabase<WorkTypeDef>.DefCount - 1) return;
            var saved = new int[items.Count];
            for (int i = 0; i < saved.Length; i++)
                if (!int.TryParse(items[i].InnerText, out saved[i])) return;
            MissingCultivationSlot[___pawn] = saved;
        }

        private static void RestoreShiftedPriorities(Pawn pawn)
        {
            if (!MissingCultivationSlot.TryGetValue(pawn, out var saved) || !MissingCultivationSlot.Remove(pawn) ||
                pawn.workSettings is not { Initialized: true } settings) return;
            var priorities = Priorities(settings);
            int cultivation = Type.index;
            foreach (var def in DefDatabase<WorkTypeDef>.AllDefsListForReading)
                priorities[def] = def.index == cultivation ? 0 : saved[def.index > cultivation ? def.index - 1 : def.index];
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
