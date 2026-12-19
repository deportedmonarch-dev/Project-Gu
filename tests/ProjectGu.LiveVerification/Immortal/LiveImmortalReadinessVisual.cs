using System.Reflection;
using ProjectGu;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using ProjectGu.Interface;
using RimWorld;
using Verse;

public sealed partial class LiveLifecycleChecks
{
    /// <summary>
    /// A cultivator made the way ordinary play makes one: the real awakening path, so the cultivator record links the
    /// aperture and abilities, autonomous cultivation and custody see a registered aperture (abc corrections F4/F7).
    /// </summary>
    private static Hediff_Aperture AwakenFixtureCultivator(Pawn pawn, int aptitude)
    {
        var world = Current.Game.GetComponent<GuWorldComponent>();
        var record = world.GetOrCreate(pawn) ?? throw new InvalidOperationException($"{pawn} has no cultivator record.");
        if (record.State == AwakeningState.Unattempted)
        {
            record.LatentAptitude = aptitude;
            Check(GuAwakeningService.TryAwaken(world, pawn, out string result), $"{pawn.LabelShort} awakens through the ordinary awakening path ({result}).");
        }
        var aperture = Apertures(pawn).SingleOrDefault() ?? throw new InvalidOperationException($"{pawn} has no aperture after awakening.");
        Check(GuCultivatorRecord.IsId(aperture.ApertureId) && world.FindCultivator(pawn)?.ApertureIds.Contains(aperture.ApertureId) == true,
            $"{pawn.LabelShort}'s cultivator record links the aperture.");
        return aperture;
    }

    private static (Pawn Favorable, Pawn Risky) PrepareAscensionPawns()
    {
        Find.TickManager.Pause();
        Prefs.DevMode = true;
        DebugSettings.enableStoryteller = false;
        Map map = Find.CurrentMap;
        DismissEconomyNamingPrompts(map);
        map.weatherManager.TransitionTo(WeatherDefOf.Clear);
        SustainColonists();
        var colonists = map.mapPawns.FreeColonistsSpawned;
        // Clan generation can give the first colonist an injury or illness that needs medical rest.
        var favorable = colonists.FirstOrDefault(pawn => !pawn.Downed && !pawn.InBed()
            && !HealthAIUtility.ShouldSeekMedicalRest(pawn))
            ?? throw new InvalidOperationException("The clan fixture supplies no standing colonist who can channel without medical rest.");
        var risky = colonists.FirstOrDefault(pawn => pawn != favorable)
            ?? throw new InvalidOperationException("The clan fixture supplies no second colonist for the readiness comparison.");
        var pawns = new[] { favorable, risky };

        var springDef = DefDatabase<ThingDef>.GetNamed("GU_SpiritSpring");
        var springCell = GenRadial.RadialCellsAround(favorable.Position, 7f, false)
            .First(cell => cell.DistanceToSquared(favorable.Position) >= 9
                && GenAdj.OccupiedRect(cell, Rot4.North, springDef.size).Cells.All(spot =>
                    spot.InBounds(map) && spot.Standable(map) && !spot.Fogged(map)
                    && map.thingGrid.ThingsListAtFast(spot).All(thing => thing.def.category == ThingCategory.Plant)));
        var riskyCell = map.AllCells.First(cell => cell.DistanceToSquared(favorable.Position) > 625
            && cell.Standable(map) && !cell.Fogged(map) && cell.GetFirstPawn(map) == null);
        map.roofGrid.SetRoof(favorable.Position, null);
        map.terrainGrid.SetTerrain(favorable.Position, TerrainDefOf.SoilRich);
        GenSpawn.Spawn(ThingMaker.MakeThing(springDef), springCell, map);
        risky.DeSpawn();
        GenSpawn.Spawn(risky, riskyCell, map);
        map.roofGrid.SetRoof(riskyCell, RoofDefOf.RoofRockThick);
        map.terrainGrid.SetTerrain(riskyCell, TerrainDefOf.Soil);
        // Rain reduces Heaven Qi by another 12, keeping the roofed site Extreme with 15 physique volatility.
        map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Rain"));

        var balance = DefDatabase<GuAscensionBalanceDef>.GetNamed("GU_AscensionBalance");
        foreach (var pawn in pawns)
        {
            var aperture = AwakenFixtureCultivator(pawn, 95);
            aperture.Initialize(95);
            Check(aperture.TrySetDevelopmentState(new(5, GuMinorStage.Peak)), "Prepared a Rank 5 Peak aperture.");
            if (pawn == risky)
                typeof(Hediff_Aperture).GetProperty(nameof(Hediff_Aperture.ExtremePhysiqueId), BindingFlags.Instance | BindingFlags.Public)!
                    .SetValue(aperture, "readiness-fixture");

            foreach (var group in balance.lifestyles.Take(2))
            foreach (var weight in group.records)
            {
                pawn.records.AddTo(weight.record, weight.halfSaturation * 10f);
                Check(pawn.records.GetValue(weight.record) >= weight.halfSaturation * 10f,
                    $"The native tracker reads {weight.record.defName}.");
            }
        }
        Prefs.DevMode = false;

        var goodAssessment = GuAscension.Assess(new AscensionContext(favorable, map.Tile, map, favorable.Position));
        var riskyAssessment = GuAscension.Assess(new AscensionContext(risky, map.Tile, map, risky.Position));
        var tileAssessment = GuAscension.Assess(new AscensionContext(favorable, map.Tile));
        Check(goodAssessment.ProjectedGrade == GuImmortalGrade.High && goodAssessment.Risk == AscensionRiskBand.Low
            && goodAssessment.Earth.Contributors.Last().Points > 0, "The open, spring-side site projects a high grade and low risk.");
        Check(riskyAssessment.Heaven.Condition == AscensionQiCondition.Lacking && riskyAssessment.Risk == AscensionRiskBand.Extreme
            && riskyAssessment.ProjectedQuality > 0 && riskyAssessment.Earth.Contributors.Last().Points == 0,
            "The roofed, isolated site has lacking Heaven Qi and a fatal-risk projection.");
        Check(tileAssessment.Heaven.Contributors[1].Reason.StartsWith("Tile estimate")
            && tileAssessment.Earth.Contributors.Last().Points == 0,
            "An explicit tile-only context ignores the map and nearby spring, even for a spawned pawn.");
        return (favorable, risky);
    }

    private static IEnumerable<Func<bool>> ImmortalReadinessVisual()
    {
        var (favorable, risky) = PrepareAscensionPawns();
        foreach (var (pawn, shot) in new[] { (favorable, "ascension-ready"), (risky, "ascension-lacking") })
        {
            CameraJumper.TryJumpAndSelect(pawn, CameraJumper.MovementMode.Cut);
            InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Aperture));
            ApertureTab.Page = ApertureTabPage.Cultivation;
            yield return Frames(8);
            Check(ApertureTab.View.Pawn == pawn, "The cultivation tab shows the readiness fixture pawn.");
            var dialog = Dialog_GuAscensionReadiness.Open(pawn);
            foreach (var frame in CaptureSpringScreen(shot, requireOutput: true)) yield return frame;
            if (pawn == favorable)
            {
                dialog.ShowContributors = true;
                foreach (var frame in CaptureSpringScreen("ascension-contributors", requireOutput: true)) yield return frame;
            }
            if (pawn == risky)
            {
                dialog.ShowFatalWarning();
                Check(Find.WindowStack.IsOpen<Dialog_MessageBox>(), "The fatal-risk confirmation opened.");
                foreach (var frame in CaptureSpringScreen("ascension-fatal-warning", requireOutput: true)) yield return frame;
            }
            dialog.Close(doCloseSound: false);
        }
    }
}
