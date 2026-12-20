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
        var land = CreateEconomyFixtureLands(new(2267, GuImmortalGrade.Medium, 1, 2))
            .Single(entry => entry.Representation == GuImmortalRepresentation.Loaded);
        var address = land.LiveMap.Tile;
        // F6 (ABC-10): an unplaced (carried) land follows its owner's last known surface longitude; only a land with no known
        // surface location falls back to its address longitude.
        var carried = GuImmortalEnvironments.Instance.RecordAt(address)?.LastKnownTile ?? RimWorld.Planet.PlanetTile.Invalid;
        bool followsOwner = carried.Valid && carried.Layer == Find.WorldGrid.Surface;
        float longitude = Find.WorldGrid.LongLatOf(followsOwner ? carried : address).x;
        int fallbackNoon = GenTicks.TicksAbs - GenDate.DayTick(GenTicks.TicksAbs, longitude) + GenDate.TicksPerDay / 2;
        Check(GenLocalDate.DayTick(land.LiveMap) == GenDate.DayTick(GenTicks.TicksAbs, longitude)
            && Enumerable.Range(0, 4).All(quarter =>
            {
                int noon = fallbackNoon + quarter * 15 * GenDate.TicksPerDay;
                // Following the owner, the land shares the owner's sky exactly; with no known location, the fallback latitude
                // guarantees a day-night cycle in every quadrum.
                return followsOwner
                    ? Enumerable.Range(0, 8).All(step => Math.Abs(GenCelestial.CelestialSunGlow(address, noon + step * GenDate.TicksPerHour * 3)
                        - GenCelestial.CelestialSunGlow(carried, noon + step * GenDate.TicksPerHour * 3)) < 0.01f)
                    : GenCelestial.CelestialSunGlow(address, noon) > 0.8f
                        && GenCelestial.CelestialSunGlow(address, noon + GenDate.TicksPerDay / 2) < 0.15f;
            }),
            followsOwner
                ? "An unplaced land carried by its owner shares the owner's last known daylight in every quadrum (F6)."
                : "An unplaced land with no known location keeps its address longitude and a day-night cycle in every quadrum.");
        var owner = land.Owner;
        var anchor = new GuImmortalMapAnchor(owner.Map, Near(owner.Map, owner.Position, 1.5f));
        RequireTransfer(GuImmortalEnvironments.Instance.Place(new("daylight-place"), land.Id, owner, anchor.Location));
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
        CameraJumper.TryJump(surface.Center, surface, CameraJumper.MovementMode.Cut);
        Check(Find.CurrentMap == surface, "The remote view starts on the surface.");
        var dialogs = Find.WindowStack.Windows.OfType<Dialog_MessageBox>().ToArray();
        GuImmortalRemoteView.Open(land, map);
        yield return Frames(30);
        Check(Find.CurrentMap == map && land.Owner.Map == surface,
            "Remote viewing switches to the interior while the owner remains outside.");
        Check(!Find.WindowStack.Windows.OfType<Dialog_MessageBox>().Except(dialogs).Any(),
            "Remote viewing a loaded interior opens no overview dialog.");
        var camera = Find.CameraDriver.MapPosition;
        Check((camera - map.Center).LengthHorizontal < 3, "Remote opening centers the camera on the interior.");
        ReportDaylightView("remote opening", map, surface);
        Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(), 32f);
        map.weatherManager.TransitionTo(WeatherDefOf.Clear);
        map.weatherManager.curWeatherAge = (int)WeatherManager.TransitionTicks;

        foreach (var (hour, label, lit) in new[] { (8, "colony-morning", true), (0, "colony-midnight", false) })
        {
            // Aim for the middle of the hour so a time-zone conversion at its boundary cannot shift it back.
            int localTick = hour * GenDate.TicksPerHour + GenDate.TicksPerHour / 2;
            int wait = (localTick - GenLocalDate.DayTick(surface) + GenDate.TicksPerDay) % GenDate.TicksPerDay;
            Find.TickManager.DebugSetTicksGame(GenTicks.TicksGame + wait);
            yield return Frames(30);
            Check(GenLocalDate.HourOfDay(surface) == hour && GenLocalDate.HourOfDay(map) == hour,
                $"The {label} capture uses the same local hour on both maps.");
            Check(lit ? map.skyManager.CurSkyGlow > 0.8f : map.skyManager.CurSkyGlow < 0.15f,
                $"The interior has the expected sky glow at {label}.");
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
        Check(land.PlacementAnchor?.Location.Tile == surface.Tile && map.Tile != surface.Tile,
            "The placed land retains its distinct address and surface anchor.");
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
            float peak = 0f;
            for (int hour = 0; hour < 24; hour++)
            {
                int tick = start + hour * GenDate.TicksPerHour;
                float sunGlow = GenCelestial.CelestialSunGlow(map, tick);
                Check(Mathf.Approximately(sunGlow, GenCelestial.CelestialSunGlow(surface, tick)),
                    "The interior follows the surface sun in every quadrum.");
                peak = Mathf.Max(peak, sunGlow);
            }
            return peak;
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
        Check(samples.All(sample => sample.Hour == sample.SurfaceHour && Mathf.Approximately(sample.SunGlow, sample.SurfaceSunGlow))
            && GenLocalDate.DayTick(map) == GenLocalDate.DayTick(surface)
            && GenLocalDate.DayOfYear(map) == GenLocalDate.DayOfYear(surface),
            "The placed land shares the surface clock and sun across the measured day.");
        Check(samples[^1].EssenceWatermark > samples[0].EssenceWatermark && samples[^1].EssenceUnits > samples[0].EssenceUnits,
            "The I-1d production clock settles and accrues essence during the measured day.");
    }
}

public sealed class ImmortalDaylightTickCounter(Map map) : MapComponent(map)
{
    internal int Ticks { get; private set; }
    public override void MapComponentTick() => Ticks++;
}
