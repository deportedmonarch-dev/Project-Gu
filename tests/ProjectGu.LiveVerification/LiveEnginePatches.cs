using System.Reflection;
using HarmonyLib;
using ProjectGu;
using RimWorld;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static void VerifyEnginePatches()
    {
        const string prefix = "projectgu.livingcultivation.";
        int undergroundTargets = 11 + (ModsConfig.IdeologyActive ? 3 : 0) + (ModsConfig.OdysseyActive ? 3 : 0);
        var expected = new Dictionary<string, (int Targets, int Callbacks)>
        {
            [prefix + "underground"] = (undergroundTargets, undergroundTargets),
            [prefix + "lifecycle"] = (11, 19),
            [prefix + "wildanimals"] = (13, 13),
            [prefix + "gucustody"] = (2, 2),
            [prefix + "plants"] = (2, 2),
            [prefix + "sustained"] = (1, 1),
            [prefix + "aperturegizmos"] = (1, 1),
            [prefix + "springselection"] = (1, 1),
            ["projectgu.starting-animals"] = (1, 1)
        };
        var production = typeof(GuIndividualRegistry).Assembly;
        var installed = new List<(string Owner, MethodBase Target, MethodInfo Callback)>();
        foreach (MethodBase target in Harmony.GetAllPatchedMethods())
        {
            var info = Harmony.GetPatchInfo(target);
            foreach (var patch in info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers))
                if (patch.PatchMethod.DeclaringType.Assembly == production)
                    installed.Add((patch.owner, target, patch.PatchMethod));
        }

        Check(installed.All(patch => expected.ContainsKey(patch.Owner) && patch.Target.DeclaringType.Assembly == typeof(Game).Assembly),
            "Production callbacks are registered under the expected owners on native targets");
        foreach (var (owner, counts) in expected)
        {
            var patches = installed.Where(patch => patch.Owner == owner).ToArray();
            Check(patches.Length == counts.Callbacks && patches.Select(patch => patch.Target).Distinct().Count() == counts.Targets,
                $"{owner}: expected {counts.Targets} native targets and {counts.Callbacks} callbacks, saw " +
                $"{patches.Select(patch => patch.Target).Distinct().Count()} targets and {patches.Length} callbacks");
            foreach (var patch in patches.OrderBy(patch => patch.Target.DeclaringType.FullName)
                         .ThenBy(patch => patch.Target.Name).ThenBy(patch => patch.Callback.Name))
                Report($"HARMONY {owner} | {patch.Target.DeclaringType.FullName} | {patch.Target} | {patch.Callback.Name}");
        }
    }
}
