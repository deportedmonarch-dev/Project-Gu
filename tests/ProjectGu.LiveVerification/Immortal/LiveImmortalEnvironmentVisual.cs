using ProjectGu.Immortal;
using RimWorld;
using UnityEngine;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private static IEnumerator<Func<bool>> immortalEnvironmentVisual;

    private static void UpdateImmortalEnvironmentVisual()
    {
        if (immortalEnvironmentVisual == null) return;
        try
        {
            if (immortalEnvironmentVisual.Current is { } wait && !wait()) return;
            if (immortalEnvironmentVisual.MoveNext()) return;
            Report($"PASS {ImmortalFoundationStage}");
        }
        catch (Exception error)
        {
            Report($"FAIL {ImmortalFoundationStage} {error}");
        }
        immortalEnvironmentVisual.Dispose();
        immortalEnvironmentVisual = null;
        Application.Quit();
    }

    private static IEnumerable<Func<bool>> ImmortalEnvironmentVisual()
    {
        const string surface = "immortal-entrance.png";
        const string landView = "immortal-land.png";
        const string abstractView = "immortal-remote-view.png";
        Find.TickManager.Pause();
        Prefs.DevMode = false;
        var census = ReadEnvironmentCensus();
        var directory = GuImmortalEnvironments.Instance;
        var land = directory.Record(new(census.Land));
        var outside = land.Routes.Single().Outside;

        CameraJumper.TryJumpAndSelect(outside);
        Find.CameraDriver.SetRootPosAndSize(outside.DrawPos, 16f);
        yield return Frames(24);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, surface));
        yield return Frames(8);

        GuImmortalRemoteView.Open(land, land.LiveMap);
        Find.CameraDriver.SetRootPosAndSize(land.LiveMap.Center.ToVector3Shifted(), 32f);
        yield return Frames(24);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, landView));
        yield return Frames(8);

        var abstractLand = directory.Records.Single(entry => entry.Representation == GuImmortalRepresentation.Abstract);
        GuImmortalRemoteView.Open(abstractLand, null);
        yield return Frames(24);
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, abstractView));
        yield return Frames(8);
        // ScreenCapture writes asynchronously after the frame ends; wait (bounded) until each file is complete.
        foreach (string name in new[] { surface, landView, abstractView })
        {
            string file = Path.Combine(GenFilePaths.SaveDataFolderPath, name);
            int deadline = Time.frameCount + 600;
            yield return () => Time.frameCount >= deadline || (File.Exists(file) && new FileInfo(file).Length > 0);
            Check(File.Exists(file) && new FileInfo(file).Length > 0, $"Captured {name}.");
        }
    }
}
