using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using Verse;
using Verse.AI;
using ProjectGu.Domain;
using ProjectGu.Underground;

namespace ProjectGu.Springs
{
    /// <summary>
    /// 0.2.4: saved finite reserve + population ecology. Existing 0.2.3 save keys
    /// stay readable; an explicit migration migrates the old Hope Gu charges once.
    /// No off-map regeneration, and the observable population is currently aggregated.
    /// </summary>
    public sealed partial class CompGuSpiritSpring : ThingComp, IGuCohortHabitat
    {
        private int nextProductionTick = -1;
        private int lifetimeProduced;
        private int nextManifestationTick = -1;
        // Legacy 0.2.2/0.2.3 keys: do not rename or remove.
        private int hopeGuAvailable = 3;
        private int nextHopeRecoveryTick = -1;
        private int nextHabitatTick = -1;
        private int currentHabitatPatches;

        // Retained v0.2.4 save keys; after migration these are compatibility shadows.
        private int reserve = -1;
        private int matureHopeGu = -1;
        private int juvenileHopeGu;
        private int carryingCapacity = 3;
        private int floraSupport;
        private int nextEcologyTick = -1;

        // v0.2.5 authoritative species-keyed cohorts, owned by this specific spring.
        // The schema marker and collection together determine whether legacy migration is safe.
        private int populationSchema;
        private bool populationsReady;
        private string habitatId = "";
        private List<GuPopulationRecord> populations;
        private const string HopeSpecies = "GU_HopeGu";
        internal const string TestSpecies = "GU_DevTestSpringGu";
        private const int EcologyDay = 60000;
        private const int SafetyRecount = 10000;
        private const int ReservePerStone = 1;
        private CompProperties_GuSpiritSpring Props => (CompProperties_GuSpiritSpring)props;
        public int HopeGuAvailable => DefDatabase<GuSpeciesDef>.GetNamedSilentFail(HopeSpecies) != null
            ? MatureCountFor(HopeSpecies) : 0;
        public int HopeGuJuvenile => JuvenileCountFor(HopeSpecies);
        public int JuvenileCountFor(string speciesDefName) => PopulationAvailable
            ? GuPopulationLedger.Find(Cohorts, speciesDefName)?.JuvenileCount ?? 0 : 0;
        internal List<ProjectGu.Presentation.GuAmbientSpirits> AmbientProfiles => Props.ambientSpirits;
        public int HabitatSupport { get { EnsureHabitatFresh(); return floraSupport; } }
        public int Reserve => ManagedSpring && !BoundResource ? 0 : ActiveReserve;
        public string HabitatId => ManagedSpring ? resourceId : habitatId;
        public int MatureCountFor(string speciesDefName) => PopulationAvailable
            ? GuPopulationLedger.Mature(Cohorts, speciesDefName) : 0;

        Thing IGuCohortHabitat.Anchor => parent;
        bool IGuCohortHabitat.HasUniqueIdentity => UniqueHabitat;

        GuPopulationRecord IGuCohortHabitat.CohortFor(string speciesDefName) =>
            PopulationAvailable ? GuPopulationLedger.Find(Cohorts, speciesDefName) : null;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            bool freshSpring = !respawningAfterLoad && populations == null && populationSchema == 0;
            if (!BindSavedSpring(respawningAfterLoad))
            {
                if (freshSpring && !allowLegacyFounding)
                {
                    reserve = 0;
                    populations = new();
                    inertSpring = true;
                }
                EnsureInitialized();
                if (freshSpring && allowLegacyFounding) SeedInitialCohorts();
            }
            parent.Map?.GetComponent<GuEcologyMapComponent>()?.Register(this);
            RegisterPoolLight();
            habitatDirty = true;
        }
        public override void PostDeSpawn(Map previousMap, DestroyMode mode = DestroyMode.Vanish)
        {
            ProjectGu.Presentation.GuSpringAmbience.ForgetHabitat(this);
            ClearPoolLight(previousMap);
            ClearCavernLighting(previousMap);
            previousMap?.GetComponent<GuEcologyMapComponent>()?.Unregister(this);
            if (resource?.Anchor == parent) resource.Anchor = null;
            resource = null;
            base.PostDeSpawn(previousMap, mode);
        }

        public override void PostMapInit()
        {
            base.PostMapInit();
            if (ManagedSpring && resource == null) BindSavedSpring(respawningAfterLoad: true);
            RefreshPoolLight();
            if (UsesCavernComposition) EnsureHabitatFresh();
        }
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref resourceId, "guSpringResourceId");
            Scribe_Values.Look(ref inertSpring, "guSpringInert");
            if (ManagedSpring) return;
            if (Scribe.mode == LoadSaveMode.Saving) SyncLegacyShadows();
            Scribe_Values.Look(ref nextProductionTick, "guNextProductionTick", -1);
            Scribe_Values.Look(ref nextManifestationTick, "guNextSpringManifestation", -1);
            Scribe_Values.Look(ref lifetimeProduced, "guLifetimeProduced", 0);
            Scribe_Values.Look(ref hopeGuAvailable, "guHopeGuAvailable", 3);
            Scribe_Values.Look(ref nextHopeRecoveryTick, "guNextHopeRecoveryTick", -1);
            Scribe_Values.Look(ref nextHabitatTick, "guNextHabitatTick", -1);
            Scribe_Values.Look(ref currentHabitatPatches, "guHabitatPatches", 0);
            Scribe_Values.Look(ref reserve, "guReserve024", -1);
            Scribe_Values.Look(ref matureHopeGu, "guMatureHope024", -1);
            Scribe_Values.Look(ref juvenileHopeGu, "guJuvenileHope024", 0);
            Scribe_Values.Look(ref carryingCapacity, "guHopeCapacity024", 3);
            Scribe_Values.Look(ref floraSupport, "guFloraSupport024", 0);
            Scribe_Values.Look(ref nextEcologyTick, "guNextEcology024", -1);
            Scribe_Values.Look(ref nextFloraGrowthTick, "guNextFloraGrowthTick", -1);
            Scribe_Values.Look(ref usesBotanicalFlora, "guUsesBotanicalFlora");
            Scribe_Values.Look(ref cavernApproach, "guCavernApproach", IntVec3.Invalid);
            Scribe_Values.Look(ref populationSchema, "guPopulationSchema025", 0);
            Scribe_Values.Look(ref habitatId, "guHabitatId025", "");
            Scribe_Collections.Look(ref populations, "guPopulationRecords025", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) EnsureInitialized();
        }
        private void EnsureInitialized()
        {
            if (reserve < 0) reserve = Math.Max(1, Props.initialReserve);
            if (string.IsNullOrEmpty(habitatId)) habitatId = "gu-habitat-" + Guid.NewGuid().ToString("N");
            populationsReady = false;
            if (populationSchema < 0 || populationSchema > 1 ||
                (populationSchema == 1 && populations == null) ||
                GuPopulationLedger.HasDuplicateSpecies(populations) ||
                (populations != null && populations.Exists(record =>
                    record.MatureCount < 0 || record.JuvenileCount < 0 || record.Revision < 0)))
            {
                Log.ErrorOnce("[Project GU] Invalid spring population data; cohort changes disabled: " +
                    habitatId, habitatId.GetHashCode());
                return;
            }

            if (populations == null)
            {
                // A missing list in an unversioned save is the legacy format.
                // An existing list, including an empty one, already owns the counts.
                if (matureHopeGu < -1 || juvenileHopeGu < 0 ||
                    (matureHopeGu == -1 && hopeGuAvailable < 0) ||
                    DefDatabase<GuSpeciesDef>.GetNamedSilentFail(HopeSpecies) == null)
                {
                    Log.ErrorOnce("[Project GU] Cannot migrate legacy spring population: " +
                        habitatId, habitatId.GetHashCode());
                    return;
                }
                int adults = matureHopeGu >= 0 ? matureHopeGu : Math.Min(hopeGuAvailable, Props.maxHopeGu);
                int tick = nextEcologyTick;
                if (tick < 0 && Find.TickManager != null)
                {
                    int now = Find.TickManager.TicksGame;
                    tick = nextHopeRecoveryTick > now ? nextHopeRecoveryTick : now + EcologyDay;
                }
                populations = new List<GuPopulationRecord>
                {
                    new GuPopulationRecord(HopeSpecies, Math.Max(0, adults), juvenileHopeGu, tick)
                };
            }

            populationSchema = 1;
            populationsReady = true;
            foreach (GuPopulationRecord record in populations)
            {
                if (DefDatabase<GuSpeciesDef>.GetNamedSilentFail(record.SpeciesDefName) == null)
                    Log.Warning("[Project GU] Dormant spring cohort " + record.SpeciesDefName +
                        " has no species definition: " + habitatId);
            }
            SyncLegacyShadows();
        }

        // Only a spring created in this session reaches here; saved springs already own their cohort list.
        private void SeedInitialCohorts()
        {
            if (!populationsReady || Props.initialCohorts == null) return;
            foreach (var entry in Props.initialCohorts)
            {
                if (entry?.species == null || entry.mature < 0 || entry.juvenile < 0 || entry.mature + entry.juvenile == 0
                    || GuPopulationLedger.Find(populations, entry.species.defName) != null) continue;
                GuPopulationLedger.TryAddCohort(populations, new GuPopulationRecord(entry.species.defName, entry.mature, entry.juvenile, -1));
            }
            SyncLegacyShadows();
        }

        private void SyncLegacyShadows()
        {
            if (!populationsReady) return;
            GuPopulationRecord hope = GuPopulationLedger.Find(populations, HopeSpecies);
            // Shadows are compatibility diagnostics, not a second mutable authority.
            matureHopeGu = hope?.MatureCount ?? 0;
            juvenileHopeGu = hope?.JuvenileCount ?? 0;
            hopeGuAvailable = matureHopeGu;
            nextEcologyTick = hope?.NextEcologyTick ?? -1;
        }

        public bool TryConsumePopulation(string speciesDefName, int matureCount)
        {
            if (!PopulationAvailable || !parent.Spawned || ManagedSpring && !UniqueHabitat || matureCount <= 0 ||
                string.IsNullOrWhiteSpace(speciesDefName) ||
                DefDatabase<GuSpeciesDef>.GetNamedSilentFail(speciesDefName) == null) return false;
            if (!GuPopulationLedger.TryConsumeMature(Cohorts, speciesDefName, matureCount))
                return false;
            SyncLegacyShadows();
            return true;
        }

        // Compatibility with the 0.2.4 awakening service.
        public bool TryConsumeHopeGu() => TryConsumePopulation(HopeSpecies, 1);

        // Developer-only test: proves the same spring can persist two distinct species.
        // It never runs automatically and is not a real lore Gu species.
        public void DebugSeedSecondaryCohort()
        {
            if (!PopulationAvailable || ManagedSpring && !UniqueHabitat || !Prefs.DevMode || !parent.Spawned) return;
            if (DefDatabase<GuSpeciesDef>.GetNamedSilentFail(TestSpecies) == null) return;
            if (GuPopulationLedger.TryAddCohort(Cohorts,
                new GuPopulationRecord(TestSpecies, 2, 1, -1)))
                Messages.Message("GU: secondary test cohort added to spring.",
                    MessageTypeDefOf.NeutralEvent, false);
        }

        private IEnumerable<Gizmo> EncounterGizmos()
        {
            if (!PopulationAvailable || parent?.Spawned != true || !PlayerCanAccessEncounterMap(parent.Map)) yield break;
            foreach (GuPopulationRecord cohort in Cohorts)
            {
                if (cohort == null || !EncounterableSpecies(cohort.SpeciesDefName, out var species)
                    || !species.UsesLureEncounter) continue;
                string speciesName = species.label;
                string lures = string.Join(" or ", species.encounterLures.Select(lure => lure.label));
                var lureInfo = new Command_Action
                {
                    defaultLabel = $"Lure {speciesName}",
                    defaultDesc = $"Select a colonist and right-click the spring to lure {speciesName} with {lures}. "
                        + $"The bait is spent when a Gu from this spring appears.\n\nMature {speciesName} here: {cohort.MatureCount}.",
                    action = () => Messages.Message($"Select a colonist, then right-click the spring to lure a {speciesName} with {lures}.",
                        new LookTargets(parent), MessageTypeDefOf.NeutralEvent, false)
                };
                if (cohort.MatureCount <= 0) lureInfo.Disable($"No mature {speciesName} remain at this spring.");
                yield return lureInfo;
            }
        }

        /// <summary>A species whose wild individuals a player may encounter from a spring (never developer test species).</summary>
        private static bool EncounterableSpecies(string defName, out GuSpeciesDef species)
        {
            species = DefDatabase<GuSpeciesDef>.GetNamedSilentFail(defName);
            return species is { wildPopulationEnabled: true } && species.capabilityTags?.Contains("development_test") != true
                && species.wildProjectionKind != null && Thing_GuDormantProjection.IsConfigured(species.dormantProjectionDef);
        }

        /// <summary>Inspect lines explaining how each encounterable population here can be met, from the authoritative cohorts.</summary>
        private string InspectEncounters()
        {
            if (!PopulationAvailable || Cohorts.Count == 0) return "";
            var text = new StringBuilder();
            foreach (var cohort in Cohorts)
            {
                if (cohort == null || !EncounterableSpecies(cohort.SpeciesDefName, out var species)) continue;
                string how = species.UsesLureEncounter
                    ? $"lure with {string.Join(" or ", species.encounterLures.Select(lure => lure.label))} (right-click the spring with a colonist)"
                    : species.defName == HopeSpecies
                        ? "appears naturally near the spring when there is an adult beyond the one kept for awakening"
                        : "appears naturally near the spring";
                string state = cohort.MatureCount > 0 ? $"{cohort.MatureCount} mature" : cohort.JuvenileCount > 0 ? "none mature yet" : "none remain";
                text.Append($"\n  {species.LabelCap}: {how}; {state}");
            }
            return text.Length == 0 ? "" : "\nEncounters:" + text;
        }

        private void TickManifestations(int now)
        {
            if (!PopulationAvailable || now < ManifestationDeadline) return;
            if (ManifestationDeadline < 0)
            {
                ManifestationDeadline = now + EcologyDay;
                return;
            }

            if (parent.Map.mapPawns.FreeColonistsSpawnedCount == 0 || !PlayerCanAccessEncounterMap(parent.Map)
                || Current.Game?.GetComponent<GuIndividualRegistry>() is not { } registry)
            {
                ManifestationDeadline = now + 2500;
                return;
            }

            ManifestationDeadline = now + EcologyDay;
            foreach (var cohort in Cohorts)
                if (EncounterableSpecies(cohort.SpeciesDefName, out var species) && !species.UsesLureEncounter
                    && TryManifestWildGu(species, registry, out var individual, out _))
                    Messages.Message($"A wild {species.label} emerged near the spirit spring.",
                        new LookTargets(registry.ProjectionOf(individual)), MessageTypeDefOf.NeutralEvent, false);
        }

        internal string ManifestationRefusal(GuSpeciesDef species)
        {
            if (!EncounterableSpecies(species.defName, out _) || species.UsesLureEncounter)
                return $"A {species.label} cannot emerge through a natural spring encounter.";
            int retainedAdults = species.defName == HopeSpecies ? 1 : 0;
            if (MatureCountFor(species.defName) <= retainedAdults)
                return $"No mature {species.label} is available to emerge.";

            var registry = Current.Game.GetComponent<GuIndividualRegistry>();
            if (parent.Map.mapPawns.AllPawnsSpawned.Any(pawn => pawn is Pawn_GuWildProjection
                { Dead: false, Faction: null, ReleaseSuppressed: false } wild
                && registry.Resolve(wild) is { } record && record.OriginId == HabitatId && record.SpeciesDefName == species.defName))
                return $"A wild {species.label} from this spring is already present.";
            return null;
        }

        internal bool TryManifestWildGu(GuSpeciesDef species, GuIndividualRegistry registry, out GuRecord individual, out string reason)
        {
            individual = null;
            reason = "The spring has no accessible map.";
            if (parent?.Spawned != true || !PlayerCanAccessEncounterMap(parent.Map)) return false;
            reason = ManifestationRefusal(species);
            if (reason != null) return false;

            Map map = parent.Map;
            IntVec3 cell = EncounterCell(map);
            string eventKey = $"spring-ambient:{HabitatId}:{species.defName}:{GuPopulationLedger.Find(Cohorts, species.defName).Revision}";
            reason = "No safe nearby place is available for a wild Gu.";
            if (!cell.IsValid) return false;
            return GuIndividualRegistry.TryPrepareMaterializationRequest(this, species.defName, eventKey, out var request)
                && registry.TryEncounterWildCohort(this, request, GuSourceTriggers.SpringAmbient, null, map, cell, out individual, out reason);
        }

        /// <summary>
        /// A colonist's lure (Alpha 6 Slice 0). The event key is the durable lure intent: this spring, the species, the actor and
        /// the native lure job, so a repeated final toil replays the same creation and never draws or spends twice. The exact bait
        /// stack in the actor's hands is the transaction's asset: revalidated after native callbacks and spent once by the
        /// registry after the debit commits.
        /// </summary>
        internal bool TryLureWildGu(GuSpeciesDef species, GuIndividualRegistry registry, Pawn actor, Verse.AI.Job job, Thing bait,
            out GuRecord individual, out string reason)
        {
            individual = null;
            reason = "The lure needs a colonist with the bait in hand.";
            if (species == null || registry == null || actor == null || job == null || bait == null || !PopulationAvailable) return false;
            reason = $"No {species.label} population lives at this spring.";
            if (GuPopulationLedger.Find(Cohorts, species.defName) == null) return false;
            Map map = parent.Map;
            string eventKey = LureEventKey(species, actor, job);
            // A replay needs no cell; a new creation is refused by the registry's own placement check when none is free.
            return GuIndividualRegistry.TryPrepareMaterializationRequest(this, species.defName, eventKey, out var request)
                && registry.TryEncounterWildCohort(this, request, GuSourceTriggers.SpringLure, new GuHeldLureAsset(this, actor, job, bait),
                    map, EncounterCell(map), out individual, out reason);
        }

        internal string LureEventKey(GuSpeciesDef species, Pawn actor, Verse.AI.Job job) =>
            $"player-lure:{HabitatId}:{species.defName}:{actor.GetUniqueLoadID()}:{job.GetUniqueLoadID()}";

        private IntVec3 EncounterCell(Map map) => GenRadial.RadialCellsAround(parent.Position, 6f, true).FirstOrDefault(candidate =>
            candidate.InBounds(map) && !candidate.Fogged(map) && candidate.Standable(map)
            && !map.reservationManager.IsReserved(candidate)
            && candidate.GetThingList(map).Count == 0, IntVec3.Invalid);

        internal static bool PlayerCanAccessEncounterMap(Map map) => GuPocketProbeComponent.IsLive(map)
            && (map.IsPlayerHome || Current.Game?.GetComponent<GuPocketProbeComponent>()?.HasPlayerEncounterRoute(map) == true);
        private void EcologyDayStep()
        {
            if (!PopulationAvailable || ManagedSpring && !UniqueHabitat || DefDatabase<GuSpeciesDef>.GetNamedSilentFail(HopeSpecies) == null) return;
            GuPopulationRecord hope = GuPopulationLedger.Find(Cohorts, HopeSpecies);
            if (hope == null) return;
            // Same 0.2.4 rule: mature juveniles first, one birth only with flora + reserve.
            hope.AdvanceDaily(carryingCapacity, floraSupport > 0 && ActiveReserve > 0, 1);
            SyncLegacyShadows();
        }
        public void DebugSimulateEcologyDay()
        {
            if (!parent.Spawned) return;
            RefreshHabitat();
            EcologyDayStep();
        }
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra()) yield return g;
            foreach (Gizmo gizmo in EncounterGizmos()) yield return gizmo;
            if (Prefs.DevMode && parent.Spawned)
            {
                foreach (Gizmo gizmo in ProductionGizmos())
                    yield return gizmo;
                foreach (Gizmo gizmo in FloraGizmos())
                    yield return gizmo;
            }
            if (PopulationAvailable && Prefs.DevMode && parent.Spawned)
                yield return new Command_Action
                {
                    defaultLabel = "GU: simulate ecology day",
                    defaultDesc = "Advance Hope Gu maturation and reproduction by one daily step, without advancing global time or generating stones. TEST ONLY.",
                    action = DebugSimulateEcologyDay
                };
            if (PopulationAvailable && Prefs.DevMode && parent.Spawned)
                yield return new Command_Action
                {
                    defaultLabel = "GU: seed secondary test cohort",
                    defaultDesc = "Add 2 mature + 1 juvenile developer-only Gu to this spring, once. Tests multi-species persistence. Use a backup save.",
                    action = DebugSeedSecondaryCohort
                };
        }
        public override void CompTickRare()
        {
            base.CompTickRare();
            if (!parent.Spawned || parent.Map == null || Find.TickManager == null || ManagedSpring && !UniqueHabitat) return;
            RefreshPoolLight();
            int now = Find.TickManager.TicksGame;
            if (UsesCavernFlora && now >= FloraDeadline)
            {
                CavernFloraStep();
                FloraDeadline = now + Math.Max(250, Props.cavernGrowthIntervalTicks);
            }
            if (habitatDirty || nextHabitatTick < 0 || now >= nextHabitatTick) RefreshHabitat();
            GuPopulationRecord hope = GuPopulationLedger.Find(Cohorts, HopeSpecies);
            if (PopulationAvailable && hope != null &&
                DefDatabase<GuSpeciesDef>.GetNamedSilentFail(HopeSpecies) != null)
            {
                if (hope.NextEcologyTick < 0) hope.SetNextEcologyTick(now + EcologyDay);
                if (now >= hope.NextEcologyTick)
                {
                    // Bounded single update. Never generate thousands of catch-up events.
                    EcologyDayStep();
                    hope.SetNextEcologyTick(now + EcologyDay);
                    nextHopeRecoveryTick = hope.NextEcologyTick;
                    SyncLegacyShadows();
                }
            }
            TickManifestations(now);
            int interval = Math.Max(250, Props.productionIntervalTicks);
            if (ProductionDeadline < 0) { ProductionDeadline = now + interval; return; }
            if (now < ProductionDeadline) return;
            ProductionDeadline = now + interval;
            AttemptProduction();
        }
        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            foreach (var lure in LureFloatMenuOptions(selPawn)) yield return lure;
            if (selPawn == null || !selPawn.IsColonistPlayerControlled || !parent.Spawned) yield break;
            GuWorldComponent world = Current.Game?.GetComponent<GuWorldComponent>();
            var record = world?.GetOrCreate(selPawn);
            if (record == null || record.State != AwakeningState.Unattempted) yield break;
            if (HopeGuAvailable <= 0)
            {
                yield return new FloatMenuOption("Attempt awakening (no mature Hope Gu present)", null);
                yield break;
            }
            if (!selPawn.CanReach(parent, PathEndMode.Touch, Danger.Some))
            {
                yield return new FloatMenuOption("Attempt awakening (cannot reach spring)", null);
                yield break;
            }
            yield return new FloatMenuOption("Attempt awakening at spirit spring", () =>
            {
                JobDef def = DefDatabase<JobDef>.GetNamedSilentFail("GU_AwakenAtSpring");
                if (def != null && selPawn.Spawned && parent.Spawned)
                    selPawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(def, parent));
            });
        }
        public override string CompInspectStringExtra()
        {
            EnsureHabitatFresh();
            string profile = ManagedSpring ? Profile?.label ?? "no supported ecosystem" : Props.regionProfile + " (prototype preset)";
            return "Spring profile: " + profile +
                "\nPrimeval reserve: " + Math.Max(0, Reserve) + " / " + (ManagedSpring ? Profile?.initialReserve ?? 0 : Props.initialReserve) +
                "\nPurity: " + (ManagedSpring ? Profile?.purityPercent ?? 0 : Props.purityPercent) + "%" +
                "\nPrimeval stones produced: " + ProductionLifetime + "; next: " + (Reserve > 0 ? ProductionDue : "reserve exhausted") +
                "\nSpirit flora: " + currentHabitatPatches + " patches (support " + floraSupport + ")" +
                InspectPopulation() +
                (Reserve <= 0 ? "\nReserve exhausted: Hope Gu reproduction suspended"
                    : floraSupport > 0 ? "\nHabitat supports Hope Gu reproduction" : "\nNo habitat: reproduction suspended") +
                InspectEncounters();
        }

        private string InspectPopulation()
        {
            if (!PopulationAvailable) return "\nGu population unavailable.";
            if (Cohorts.Count == 0) return "\nNo Gu cohorts at this spring.";

            var text = new StringBuilder();
            foreach (var cohort in Cohorts)
            {
                var species = DefDatabase<GuSpeciesDef>.GetNamedSilentFail(cohort.SpeciesDefName);
                string name = species?.label ?? cohort.SpeciesDefName + " (species unavailable)";
                text.Append($"\n{name}: {cohort.MatureCount} mature + {cohort.JuvenileCount} juvenile");
                if (cohort.SpeciesDefName == HopeSpecies) text.Append($" / {carryingCapacity} capacity");
            }
            return text.ToString();
        }
    }
}
