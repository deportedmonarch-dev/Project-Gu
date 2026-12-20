using HarmonyLib;
using ProjectGu.Springs;
using RimWorld;
using UnityEngine;
using Verse;

/// <summary>
/// F1 (ABC-1, ABC-8): the Gu Yue ancestral manual as a native Royalty techprint, with and without Royalty, and the one-time
/// migration of pre-techprint saves. Three launches share the "autostart" save:
/// 1. abc-techprint (fresh, rendered): scenario start item, research tree, artwork; then a legacy save holding the old book.
/// 2. abc-techprint-book (reload): the old book became the techprint (Royalty) or stayed untouched (no Royalty);
///    then a legacy save of a colony that had studied the old manual.
/// 3. abc-techprint-studied (reload): that study counts as the applied techprint (Royalty) and completed research is kept.
/// </summary>
public sealed partial class LiveLifecycleChecks
{
    private static ResearchProjectDef GuYue => GuMoonlightStudy.Research;
    private static ThingDef LegacyManual => GuYueTechprint.LegacyManual;

    private static void CheckNoManualErrors(string when)
    {
        var errors = Log.Messages.Where(m => m.type == LogMessageType.Error && new[] { "GU_GuYue", "Techprint", "Moonlight", "SouthernBorderClan", "GuMoonlight" }
            .Any(key => m.text.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)).Select(m => m.text).ToList();
        Check(errors.Count == 0, $"No manual, techprint or scenario errors {when}: {string.Join(" | ", errors.Take(3))}");
    }

    private static IEnumerable<Func<bool>> AbcTechprint()
    {
        DisableFixtureAutosave();
        DebugSettings.enableStoryteller = false;
        var home = Find.Maps.First(map => map.IsPlayerHome);
        bool royalty = ModsConfig.RoyaltyActive;
        CheckNoManualErrors("at startup and scenario generation");
        Check(GuYue.TechprintCount == (royalty ? 1 : 0), $"Gu Yue cultivation needs {(royalty ? "one techprint" : "no techprint")} ({GuYue.TechprintCount})");
        Check(home.listerThings.ThingsOfDef(LegacyManual).Count == 0, "The scenario does not supply the old book form");
        Thing techprint = null;
        if (royalty)
        {
            var def = GuYueTechprint.Techprint;
            Check(def != null && def.HasComp(typeof(CompTechprint)) && def.GetCompProperties<CompProperties_Techprint>().project == GuYue,
                "The engine generated an ordinary techprint for Gu Yue cultivation");
            Check(def.label == "ancestral Moonlight manual" && def.graphicData.texPath == "ProjectGU/Items/MoonlightManual/MoonlightManual"
                && def.description.Contains("research bench"), $"It carries the manual's name, description and artwork ({def.label}, {def.graphicData.texPath})");
            Check(!def.tradeTags.NotNullAndContains("Techprint") && !def.thingSetMakerTags.NotNullAndContains("Techprint")
                && GuYue.techprintCommonality == 0f && GuYue.heldByFactionCategoryTags.SequenceEqual(new[] { "GU_GuYueAncestral" })
                && !Find.FactionManager.AllFactions.Any(f => f.def.categoryTag == "GU_GuYueAncestral")
                && !TechprintUtility.GetResearchProjectsNeedingTechprintsNow(null).Any(p => p == GuYue && TechprintUtility.GetSelectionWeight_NewTemp(p) > 0f),
                "Only the scenario distributes it: no faction holds it and no generic techprint generator can pick it");
            // ABC-14: data-driven cultivation manual presentation, scoped to Project GU projects only.
            var manualCategory = DefDatabase<ThingCategoryDef>.GetNamed("GU_CultivationManuals");
            Check(def.thingCategories.SequenceEqual(new[] { manualCategory }) && manualCategory.parent == ThingCategoryDefOf.Techprints
                && def.description.IndexOf("techprint", StringComparison.OrdinalIgnoreCase) < 0,
                "The manual sits in the cultivation manuals category under native Techprints and its description never says techprint");
            Check(ProjectGu.Knowledge.GuCultivationManual.Key("LetterTechprintAppliedLabel", GuYue) == "GU_Manual_LetterTechprintAppliedLabel"
                && ProjectGu.Knowledge.GuCultivationManual.Key("InsufficientTechprintsApplied", GuYue) == "GU_Manual_InsufficientTechprintsApplied",
                "Manual wording keys resolve for the Gu Yue project");
            var vanillaPrint = DefDatabase<ThingDef>.AllDefs.FirstOrDefault(d => d != def && d.GetCompProperties<CompProperties_Techprint>() is { } p
                && p.project?.GetModExtension<ProjectGu.Knowledge.GuCultivationManualExtension>() == null);
            Check(vanillaPrint != null && vanillaPrint.thingCategories.Contains(ThingCategoryDefOf.Techprints)
                && ProjectGu.Knowledge.GuCultivationManual.Key("LetterTechprintAppliedLabel", vanillaPrint.GetCompProperties<CompProperties_Techprint>().project) == "LetterTechprintAppliedLabel",
                $"Vanilla techprints keep their category and wording ({vanillaPrint?.label})");
            var supplied = home.listerThings.ThingsOfDef(def);
            Check(supplied.Count == 1 && supplied[0].stackCount == 1, $"The Gu Yue scenario supplied one manual techprint ({supplied.Count})");
            techprint = supplied[0];
            Check(!GuYue.TechprintRequirementMet && GuYue.TechprintsApplied == 0, "The techprint requirement is unmet until it is applied");
            var reader = home.mapPawns.FreeColonistsSpawned.First(p => !p.WorkTypeIsDisabled(WorkTypeDefOf.Research));
            Check(techprint.IsForbidden(Faction.OfPlayer), "Like every vanilla starting item, the manual techprint starts forbidden");
            AllowLikePlayer(techprint);
            var option = techprint.TryGetComp<CompTechprint>().CompFloatMenuOptions(reader).Single();
            Check(option.action != null && option.Label.Contains("ancestral Moonlight manual"), $"Once allowed, right-clicking offers the native apply order by name ({option.Label})");
        }
        else
        {
            Check(GuYueTechprint.Techprint == null && DefDatabase<ThingDef>.GetNamedSilentFail(GuYueTechprint.TechprintDefName) == null,
                "Without Royalty no techprint Def exists");
        }

        // Rendered: the manual techprint on the ground with its inspect pane, and the research tree entry.
        var focus = techprint?.Position ?? home.Center;
        Find.CameraDriver.SetRootPosAndSize(focus.ToVector3Shifted(), 9f);
        if (techprint != null)
        {
            Find.Selector.ClearSelection();
            Find.Selector.Select(techprint);
            Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Inspect);
        }
        yield return Capture(royalty ? "abc-f1-techprint-item" : "abc-f1-noroyalty-start");
        if (techprint != null)
        {
            // Close-up on a clear cell (the scenario drops it among colonists): the manual artwork alone, at the closest zoom.
            var map = techprint.Map;
            var clear = CellFinder.StandableCellNear(techprint.Position, map, 12f, c => !c.Roofed(map) && c.GetFirstItem(map) == null
                && GenRadial.RadialCellsAround(c, 2f, true).All(n => n.InBounds(map) && n.GetFirstPawn(map) == null && n.GetFirstItem(map) == null));
            bool forbidden = techprint.IsForbidden(Faction.OfPlayer);
            techprint.DeSpawn();
            GenSpawn.Spawn(techprint, clear, map);
            techprint.SetForbidden(forbidden, false);
            Find.Selector.ClearSelection();
            Find.Selector.Select(techprint);
            Find.CameraDriver.SetRootPosAndSize(clear.ToVector3Shifted(), 1f);
            yield return Frames(40);
            yield return Capture("abc14-manual-closeup");
            Find.CameraDriver.SetRootPosAndSize(focus.ToVector3Shifted(), 9f);
        }
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Research);
        ((MainTabWindow_Research)MainButtonDefOf.Research.TabWindow).Select(GuYue);
        yield return Capture(royalty ? "abc-f1-research-techprint" : "abc-f1-research-ordinary");
        Find.MainTabsRoot.EscapeCurrentTab(playSound: false);

        // Legacy save: a pre-techprint colony with the old book on the ground and no techprint.
        techprint?.Destroy();
        var cell = CellFinder.StandableCellNear(home.Center, home, 8f, c => c.GetFirstItem(home) == null);
        var book = GenSpawn.Spawn(ThingMaker.MakeThing(LegacyManual), cell, home);
        Check(book is Book && !LegacyBookUnlocksAnything(book, home), "The old book still exists as an item but reading it unlocks nothing");
        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "abc-techprint.json"),
            $"{{\"royalty\":{royalty.ToString().ToLowerInvariant()},\"bookCell\":\"{cell.x},{cell.z}\",\"map\":{home.uniqueID}}}");
        GameDataSaveLoader.SaveGame(SaveName);
        if (royalty)
        {
            // ABC-14, after the save: applying the manual natively sends the letter in manual wording. The save above is unaffected.
            var reader = home.mapPawns.FreeColonistsSpawned.First(p => !p.WorkTypeIsDisabled(WorkTypeDefOf.Research));
            int letters = Find.LetterStack.LettersListForReading.Count;
            Find.ResearchManager.ApplyTechprint(GuYue, reader);
            var letter = Find.LetterStack.LettersListForReading.Skip(letters).OfType<ChoiceLetter>().LastOrDefault();
            Check(letter != null && letter.Label.ToString().StartsWith("Manual studied")
                && letter.Text.ToString().IndexOf("techprint", StringComparison.OrdinalIgnoreCase) < 0,
                $"The native letter speaks of a studied manual ({letter?.Label})");
            Check(GuYue.TechprintRequirementMet && GuYue.TechprintsApplied == 1, "Native application still counts the manual");
            letter.OpenLetter();
            yield return Frames(20);
            yield return Capture("abc14-manual-letter");
            Find.WindowStack.TryRemove(typeof(Dialog_NodeTree), doCloseSound: false);
        }
    }

    private static bool LegacyBookUnlocksAnything(Thing book, Map map)
    {
        var reader = map.mapPawns.FreeColonistsSpawned.First();
        return ((Book)book).BookComp.Doers.Any(doer => doer.DoesProvidesOutcome(reader));
    }

    private static (bool royalty, IntVec3 cell) AbcTechprintState()
    {
        string json = File.ReadAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "abc-techprint.json"));
        bool royalty = json.Contains("\"royalty\":true");
        var parts = json.Split("\"bookCell\":\"")[1].Split('"')[0].Split(',');
        return (royalty, new IntVec3(int.Parse(parts[0]), 0, int.Parse(parts[1])));
    }

    private static void AbcTechprintBookReload()
    {
        DisableFixtureAutosave();
        var (royalty, cell) = AbcTechprintState();
        Check(royalty == ModsConfig.RoyaltyActive, "The reload uses the same DLC set");
        CheckNoManualErrors("loading a pre-techprint save");
        var home = Find.Maps.First(map => map.IsPlayerHome);
        if (royalty)
        {
            Check(home.listerThings.ThingsOfDef(LegacyManual).Count == 0, "The old book was converted on load");
            var converted = home.listerThings.ThingsOfDef(GuYueTechprint.Techprint);
            Check(converted.Count == 1 && converted[0].Position == cell, $"The manual techprint lies where the book was ({converted.FirstOrDefault()?.Position} vs {cell})");
            Check(!GuYue.TechprintRequirementMet, "Converting the book did not apply it: the player applies it natively");
            converted[0].Destroy();
        }
        else
        {
            var kept = home.listerThings.ThingsOfDef(LegacyManual);
            Check(kept.Count == 1 && kept[0].Position == cell, "Without Royalty the old book is kept where it was, not deleted");
            Check(GuYue.TechprintCount == 0, "Without Royalty the research needs no techprint");
        }

        // Legacy save 2: a colony that had studied the old manual (saved flag) and finished the foundation, no manual left.
        Find.ResearchManager.FinishProject(DefDatabase<ResearchProjectDef>.GetNamed("GU_SpringCultivation"));
        var study = Current.Game.GetComponent<GuMoonlightStudy>();
        AccessTools.Property(typeof(GuMoonlightStudy), "Learned").SetValue(study, true);
        foreach (var book in home.listerThings.ThingsOfDef(LegacyManual).ToList()) book.Destroy();
        GameDataSaveLoader.SaveGame(SaveName);
    }

    private static void AbcTechprintStudiedReload()
    {
        DisableFixtureAutosave();
        var (royalty, _) = AbcTechprintState();
        CheckNoManualErrors("loading a save that had studied the old manual");
        Check(Current.Game.GetComponent<GuMoonlightStudy>().Learned, "The old study flag survived the reload");
        if (royalty)
            Check(GuYue.TechprintRequirementMet && GuYue.TechprintsApplied == 1, "The earlier study counts as the applied techprint");
        Check(GuYue.CanStartNow, "Gu Yue cultivation can be researched");
        Check(Find.Maps.All(map => map.listerThings.ThingsOfDef(LegacyManual).Count == 0
            && (GuYueTechprint.Techprint == null || map.listerThings.ThingsOfDef(GuYueTechprint.Techprint).Count == 0)),
            "No manual was spawned for a colony that already has the knowledge");
    }
}

public sealed partial class LiveLifecycleChecks
{
    /// <summary>Clicks the item's native Allow toggle, as a player does for forbidden starting items.</summary>
    private static void AllowLikePlayer(Thing thing)
    {
        if (!thing.IsForbidden(Faction.OfPlayer)) return;
        var allow = thing.GetGizmos().OfType<Command_Toggle>().FirstOrDefault(g => g.defaultLabel == "CommandAllow".Translate());
        Check(allow != null, $"{thing.LabelCap} shows the native Allow toggle");
        allow.toggleAction();
        Check(!thing.IsForbidden(Faction.OfPlayer), $"{thing.LabelCap} is allowed");
    }
}
