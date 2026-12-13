using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectGu.Springs
{
    [StaticConstructorOnStartup]
    internal static class GuCultivationWork
    {
        internal static WorkTypeDef Type => DefDatabase<WorkTypeDef>.GetNamed("GU_Cultivation");

        static GuCultivationWork()
        {
            new Harmony("projectgu.livingcultivation.cultivationwork").Patch(
                AccessTools.DeclaredMethod(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.EnableAndInitialize)),
                prefix: new HarmonyMethod(typeof(GuCultivationWork), nameof(RememberPriority)),
                postfix: new HarmonyMethod(typeof(GuCultivationWork), nameof(InitializeWorkSettings)));
        }

        private static Pawn_WorkSettings EligibleSettings(Pawn pawn) =>
            pawn?.workSettings is { Initialized: true } settings &&
            Bill_GuSpringNourishment.IsCultivatorColonist(pawn) && !pawn.WorkTypeIsDisabled(Type) ? settings : null;

        internal static void Initialize(Pawn pawn) => AssignIfEligible(pawn, preserveActivePriority: false);

        internal static void Migrate(Pawn pawn)
        {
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
