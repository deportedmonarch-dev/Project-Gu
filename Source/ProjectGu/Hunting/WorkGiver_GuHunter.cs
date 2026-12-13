using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using ProjectGu.Jobs;
using ProjectGu.Springs;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Hunting
{
    [DefOf]
    internal static class GuHunterDefOf
    {
        public static WorkTypeDef GU_GuHunting;
        public static WorkGiverDef GU_ScoutAndCapture;
        public static JobDef GU_SearchSurface;
        public static JobDef GU_CaptureWildGu;

        static GuHunterDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GuHunterDefOf));
    }

    [StaticConstructorOnStartup]
    internal static class GuHunterWorkDefaults
    {
        static GuHunterWorkDefaults()
        {
            var harmony = new Harmony("projectgu.livingcultivation.hunterdefaults");
            var filter = new HarmonyMethod(typeof(GuHunterWorkDefaults), nameof(ExcludeFromInitialWork));
            harmony.Patch(
                AccessTools.DeclaredMethod(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.EnableAndInitialize)),
                transpiler: filter);
            harmony.Patch(AccessTools.DeclaredMethod(typeof(GameInitData), nameof(GameInitData.PrepForMapGen)),
                transpiler: filter);
        }

        private static IEnumerable<CodeInstruction> ExcludeFromInitialWork(IEnumerable<CodeInstruction> instructions)
        {
            // These work types have Project GU assignment rules at colony creation and when a pawn joins.
            var allDefs = AccessTools.PropertyGetter(typeof(DefDatabase<WorkTypeDef>), nameof(DefDatabase<WorkTypeDef>.AllDefs));
            var filter = AccessTools.DeclaredMethod(typeof(GuHunterWorkDefaults), nameof(InitialWorkTypes));
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (instruction.Calls(allDefs)) yield return new CodeInstruction(OpCodes.Call, filter);
            }
        }

        private static IEnumerable<WorkTypeDef> InitialWorkTypes(IEnumerable<WorkTypeDef> types) =>
            types.Where(type => type != GuHunterDefOf.GU_GuHunting && type != GuCultivationWork.Type);
    }

    public sealed class WorkGiver_GuHunter : WorkGiver
    {
        public static bool CanHunt(Pawn pawn) =>
            pawn is { Spawned: true, Downed: false, IsColonistPlayerControlled: true }
            && pawn.workSettings is { Initialized: true } settings
            && settings.WorkIsActive(GuHunterDefOf.GU_GuHunting)
            && !pawn.WorkTypeIsDisabled(GuHunterDefOf.GU_GuHunting)
            && GuHunterDefOf.GU_ScoutAndCapture.Worker.MissingRequiredCapacity(pawn) == null
            && OnHuntingShift(pawn)
            && GuLureDeployment.Researched && CompGuSpiritSpring.PlayerCanAccessEncounterMap(pawn.Map);

        private static bool OnHuntingShift(Pawn pawn)
        {
            var assignment = pawn.timetable?.CurrentAssignment ?? TimeAssignmentDefOf.Anything;
            return assignment == TimeAssignmentDefOf.Work || assignment == TimeAssignmentDefOf.Anything;
        }

        internal static bool IsHunting(Job job) => job.workGiverDef == GuHunterDefOf.GU_ScoutAndCapture && !job.playerForced;

        internal static bool CanApproach(Pawn pawn, Pawn_GuWildProjection wild) =>
            wild is { Spawned: true, Dead: false, Downed: false, InMentalState: false, Faction: null }
            && wild.Map == pawn.Map && !wild.Position.Fogged(wild.Map) && !wild.IsForbidden(pawn)
            && wild.Position.InAllowedArea(pawn);

        internal static bool IsSupportedTarget(Pawn_GuWildProjection wild) =>
            Current.Game?.GetComponent<GuIndividualRegistry>()?.Resolve(wild) is
                { Rank: 1, IsActionable: true, IsLiving: true, Species.basicHunterTarget: true };

        public override bool ShouldSkip(Pawn pawn, bool forced = false) => forced || !CanHunt(pawn);

        public override Job NonScanJob(Pawn pawn)
        {
            if (!CanHunt(pawn)) return null;
            var planner = pawn.Map.GetComponent<GuHuntingPlanner>();
            return pawn.jobs.curDriver is JobDriver_GuSearchSurface { CheckingWork: true } scout
                ? scout.WorkDuringScout(planner) : planner.TryOfferHunt(pawn);
        }
    }
}
