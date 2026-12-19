using System.Collections.Generic;
using HarmonyLib;
using ProjectGu.Domain;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectGu.Immortal
{
    [StaticConstructorOnStartup]
    internal static class GuAscensionHooks
    {
        static GuAscensionHooks()
        {
            var harmony = new Harmony("projectgu.livingcultivation.ascension");
            harmony.Patch(AccessTools.DeclaredMethod(typeof(MentalBreaker), nameof(MentalBreaker.TryDoMentalBreak)),
                postfix: new HarmonyMethod(typeof(GuAscensionHooks), nameof(AfterMentalBreak)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Pawn), nameof(Pawn.GetGizmos)),
                postfix: new HarmonyMethod(typeof(GuAscensionHooks), nameof(AfterPawnGizmos)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Pawn), nameof(Pawn.GetInspectString)),
                postfix: new HarmonyMethod(typeof(GuAscensionHooks), nameof(AfterInspect)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Pawn), nameof(Pawn.DrawGUIOverlay)),
                postfix: new HarmonyMethod(typeof(GuAscensionHooks), nameof(DrawBalancingOverlay)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(GuIndividualRegistry), "ApplyApertureState"),
                prefix: new HarmonyMethod(typeof(GuAscensionHooks), nameof(BeforeApertureReconciliation)));
        }

        private static void AfterMentalBreak(Pawn ___pawn, bool __result)
        {
            if (__result && GuImmortalEnvironments.Instance?.AscensionFor(___pawn) is { Phase: AscensionPhase.Balancing } session)
                session.RecordMentalBreak(GuAscension.Balance);
        }

        private static void AfterPawnGizmos(Pawn __instance, ref IEnumerable<Gizmo> __result) =>
            __result = WithAscensionGizmos(__result, __instance);

        private static IEnumerable<Gizmo> WithAscensionGizmos(IEnumerable<Gizmo> values, Pawn pawn)
        {
            foreach (var value in values) yield return value;
            var owner = GuImmortalEnvironments.Instance;
            if (!pawn.IsColonistPlayerControlled || owner?.AscensionFor(pawn) is not { Phase: AscensionPhase.Shattering })
                yield break;
            yield return new Command_Action
            {
                defaultLabel = "Cancel ascension",
                defaultDesc = "Stop channeling while the mortal aperture is still intact.",
                icon = TexCommand.ClearPrioritizedWork,
                action = () => owner.CancelShattering(pawn, playerCanceled: true)
            };
        }

        private static void AfterInspect(Pawn __instance, ref string __result)
        {
            if (GuImmortalEnvironments.Instance?.AscensionFor(__instance) is { } session
                && __instance.CurJobDef != Jobs.JobDriver_GuAscension.Def)
                __result = (__result + "\n" + session.InspectLabel).TrimStart();
        }

        private static void DrawBalancingOverlay(Pawn __instance)
        {
            if (__instance.Faction != Faction.OfPlayer
                || GuImmortalEnvironments.Instance?.AscensionFor(__instance) is not { Phase: AscensionPhase.Balancing } session
                || !__instance.Spawned || __instance.Map != Find.CurrentMap || __instance.Position.Fogged(__instance.Map)) return;
            GenMapUI.DrawThingLabel(GenMapUI.LabelDrawPosFor(__instance, -1f), session.InstabilityLabel,
                new Color(1f, 0.86f, 0.52f));
        }

        // Hold the exact mortal claims through the shattered-aperture gap until outcome custody commits.
        private static bool BeforeApertureReconciliation(GuRecord record, Pawn host) =>
            record.ContainerKind != GuContainerKind.MortalAperture
            || GuImmortalEnvironments.Instance?.AscensionFor(host) is not { ApertureDestroyed: true, ApertureId: { } apertureId }
            || record.ContainerId != apertureId || record.AnchorHint != host.GetUniqueLoadID();
    }
}
