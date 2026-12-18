using System.Text.Json;
using ProjectGu.Immortal;
using RimWorld;
using UnityEngine;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    private sealed record DaylightSample(int OutsideTick, int DayOfYear, int Hour, float DayPercent,
        float SunGlow, float SkyGlow, int SurfaceHour, float SurfaceSunGlow, float SurfaceSkyGlow,
        int MapTicks, int EssenceWatermark, long EssenceUnits);

    private static void PrepareImmortalDaylight()
    {
        var land = CreateEconomyFixtureLands(new(2267, GuImmortalGrade.Low, 1, 2))
            .Single(entry => entry.Representation == GuImmortalRepresentation.Loaded);
        MeasureImmortalDaylight(land, "fresh");
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void VerifyImmortalDaylightReload()
    {
        var land = GuImmortalEnvironments.Instance.Records
            .Single(entry => entry.Representation == GuImmortalRepresentation.Loaded);
        MeasureImmortalDaylight(land, "reload");
    }

    private static IEnumerable<Func<bool>> ImmortalDaylightVisual()
    {
        Find.TickManager.Pause();
        Prefs.DevMode = false;
        var land = GuImmortalEnvironments.Instance.Records
            .Single(entry => entry.Representation == GuImmortalRepresentation.Loaded);
        var map = land.LiveMap;
        var surface = land.Owner.Map;
        int windows = Find.WindowStack.Count;
        GuImmortalRemoteView.Open(land, map);
        yield return Frames(30);
        Check(Find.CurrentMap == map && Find.WindowStack.Count == windows, "Remote opening selects the interior without an overlay window.");
        var camera = Find.CameraDriver.MapPosition;
        Check((camera - map.Center).LengthHorizontal < 3, "Remote opening centers the camera on the interior.");
        ReportDaylightView("remote opening", map, surface);
        Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(), 32f);
        map.weatherManager.TransitionTo(WeatherDefOf.Clear);
        map.weatherManager.curWeatherAge = (int)WeatherManager.TransitionTicks;

        foreach (var (clock, hour, label) in new[] { (surface, 8, "colony-morning"), (surface, 12, "colony-noon"),
                     (map, 12, "noon"), (map, 0, "midnight") })
        {
            // Aim for the middle of the hour so a time-zone conversion at its boundary cannot shift it back.
            int localTick = hour * GenDate.TicksPerHour + GenDate.TicksPerHour / 2;
            int wait = (localTick - GenLocalDate.DayTick(clock) + GenDate.TicksPerDay) % GenDate.TicksPerDay;
            Find.TickManager.DebugSetTicksGame(GenTicks.TicksGame + wait);
            yield return Frames(30);
            Check(GenLocalDate.HourOfDay(clock) == hour, $"The {label} capture uses the intended local hour.");
            ReportDaylightView(label, map, surface);
            string path = Path.Combine(GenFilePaths.SaveDataFolderPath, $"immortal-daylight-{label}.png");
            ScreenCapture.CaptureScreenshot(path);
            int deadline = Time.frameCount + 600;
            yield return () => Time.frameCount >= deadline || (File.Exists(path) && new FileInfo(path).Length > 0);
            Check(File.Exists(path) && new FileInfo(path).Length > 0, $"Captured {label}.");
        }
    }

    private static void ReportDaylightView(string label, Map map, Map surface)
    {
        int fogged = map.AllCells.Count(cell => cell.Fogged(map));
        int roofed = map.AllCells.Count(cell => cell.Roofed(map));
        surface.skyManager.SkyManagerUpdate();
        Report(FormattableString.Invariant($"Daylight {label}: hours land/surface {GenLocalDate.HourOfDay(map)}/{GenLocalDate.HourOfDay(surface)}, sun {GenCelestial.CurCelestialSunGlow(map):P1}, sky land/surface {map.skyManager.CurSkyGlow:P1}/{surface.skyManager.CurSkyGlow:P1}, center ground glow {map.glowGrid.GroundGlowAt(map.Center):P1}, fogged {fogged}/{map.Area}, roofed {roofed}/{map.Area}."));
    }

    private static void MeasureImmortalDaylight(GuImmortalEnvironmentRecord land, string phase)
    {
        Find.TickManager.Pause();
        DebugSettings.enableStoryteller = false;
        var map = land.LiveMap;
        var surface = land.Owner.Map;
        Check(map != null && surface != null && map != surface, "Measure an interior with its owner outside.");
        var address = Find.WorldGrid.LongLatOf(map.Tile);
        var reference = Find.WorldGrid.LongLatOf(surface.Tile);
        var counter = map.GetComponent<ImmortalDaylightTickCounter>();
        int startTick = GenTicks.TicksGame;
        int dayStartAbs = GenTicks.TicksAbs;
        int initialMapTicks = counter.Ticks;
        Check(GuImmortalEnvironments.SettleEconomy(land, startTick, out var initialReason), initialReason);
        var initialClock = land.Clock;
        var samples = new List<DaylightSample>();
        for (int hour = 0; hour <= 24; hour++)
        {
            if (hour != 0)
                for (int tick = 0; tick < GenDate.TicksPerHour; tick++) Find.TickManager.DoSingleTick();
            map.skyManager.SkyManagerUpdate();
            surface.skyManager.SkyManagerUpdate();
            samples.Add(new(GenTicks.TicksGame, GenLocalDate.DayOfYear(map), GenLocalDate.HourOfDay(map),
                GenLocalDate.DayPercent(map), GenCelestial.CurCelestialSunGlow(map), map.skyManager.CurSkyGlow,
                GenLocalDate.HourOfDay(surface), GenCelestial.CurCelestialSunGlow(surface), surface.skyManager.CurSkyGlow,
                counter.Ticks - initialMapTicks, land.EssenceProduction.ReadState().SettledThroughOutsideTick,
                land.EssenceProduction.TotalUnits));
        }

        var seasonalPeaks = Enumerable.Range(0, 4).Select(quarter =>
        {
            int start = dayStartAbs + quarter * 15 * GenDate.TicksPerDay;
            return Enumerable.Range(0, 24)
                .Max(hour => GenCelestial.CelestialSunGlow(map.Tile, start + hour * GenDate.TicksPerHour));
        }).ToArray();
        string report = JsonSerializer.Serialize(new
        {
            addressTile = map.Tile.ToString(), addressLongitude = address.x, addressLatitude = address.y,
            surfaceTile = surface.Tile.ToString(), surfaceLongitude = reference.x, surfaceLatitude = reference.y,
            startingLandClock = initialClock, endingLandClock = land.Clock, seasonalPeaks, samples
        }, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, $"immortal-daylight-{phase}.json"), report);
        Report(FormattableString.Invariant($"Daylight {phase}: address ({address.x:F2}, {address.y:F2}), surface ({reference.x:F2}, {reference.y:F2}), sun {samples.Min(s => s.SunGlow):F3}–{samples.Max(s => s.SunGlow):F3}, sky {samples.Min(s => s.SkyGlow):F3}–{samples.Max(s => s.SkyGlow):F3}, native ticks {samples[^1].MapTicks}, essence watermark {samples[0].EssenceWatermark}–{samples[^1].EssenceWatermark}, essence units {samples[0].EssenceUnits}–{samples[^1].EssenceUnits}."));
        Check(samples[^1].MapTicks == GenDate.TicksPerDay && samples.Select(sample => sample.Hour).Distinct().Count() == 24,
            "The loaded map ticks once per outside tick and its native local clock advances all day.");
        Check(samples[^1].EssenceWatermark > samples[0].EssenceWatermark && samples[^1].EssenceUnits > samples[0].EssenceUnits,
            "The I-1d production clock settles and accrues essence during the measured day.");
    }
}

public sealed class ImmortalDaylightTickCounter(Map map) : MapComponent(map)
{
    internal int Ticks { get; private set; }
    public override void MapComponentTick() => Ticks++;
}
