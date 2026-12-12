> **Status (2026-12-12):** Ratified by the owner with modifications recorded in [DECISIONS.md](../DECISIONS.md) (D1–D4, B4, S1–S9). Where this review and the register disagree, the register wins. Preserved as architectural rationale.

# FR-01 — Foundation Reinforcement and Architectural Review (Project GU)

Reviewer: Claude Opus 5.5, 2026-12-11. Read-only. No code, branch, dependency or install changes.
Labels: **[F]** verified fact (with source) · **[I]** engineering inference · **[R]** recommendation.

## Context
The owner asked for an independent check on whether Project GU's foundation can carry a playable cultivation society. The review covers native DLCs, third-party frameworks (especially Progression: Education), attainment, Society Core and sequencing, ahead of the approved Slice 5B design. The deliverable is this review plus one next executable assignment for the owner to approve.

---

## A. Executive assessment

**Health: good engineering, slow gameplay, drifting documentation.**
- **[F] Baseline.** HEAD is `26275c7` on `feature/alpha6-gu-hunting` with a clean tree. The engine reference `C:\RimWorldRef\1.7.5028-rev893` matches the installed SHA. All five DLCs are installed. The production assembly is about 24.7k lines of C#, with about 24k lines of tests. The only declared dependency is Harmony.
- **Strengths:**
  - Gu identity and custody are correct. Schema V2 is the only key written, with V1 kept as a migration input only (`GuIndividualRegistry.cs:53-71`).
  - Lifecycle outcomes are explicit: `GuExistence { Living, Terminal, Transformed, Aggregated, Retired }`.
  - Settlement is lazy and bounded, scheduling uses due queues, and native work and jobs are reused (hunting, hauling, minify).
  - Native verification is unusually rigorous: fresh-process reloads and SHA-pinned payloads.
  - The ability architecture is already decomposed. The 2026-11-27 review still holds.
- **Most serious risks, by actual cost:**
  1. **Throughput.** About 12 months of slices have produced a deep Rank 1 / mortal-era Gu loop, but no rank 2+, no academy, and no society. The cost per slice (docs, native campaigns, payload receipts) is high relative to the gameplay each slice adds. This is the main threat to the vision, not the architecture.
  2. **Knowledge drift.** Root docs contradict the code (section I). Slice 5B decisions and the 19-mod portfolio exist only in chat.
  3. **Three missing seams that 5B and Society will hit:**
     - no sustenance rate hook;
     - no managed-habitat container for individual Gu;
     - no access/permission seam at the existing revalidation points.
  4. **Branch sprawl.** About 25 feature branches. `main` is not the integration head. Alpha 4A and 5A show "awaiting acceptance" while later work builds on them.
  5. **Unmeasured growth risks.** Cultivator records are created for every spawned humanlike candidate. A few O(maps × pawns) scans remain.
- **[R] Is foundation reinforcement necessary?** Yes, but only a **small, bounded slice** (FR-01b, about one Codex slice): the three seams plus doc consolidation. A rewrite is not warranted. No demonstrated defect calls for one.
- **Is the vision achievable on this platform?** **[I]** Yes, for the full mortal era (clan, academy, mortals, ecology, regional politics), using native jobs, maps and world objects plus the existing registry. Immortal apertures and blessed lands remain conditional on unproven map dormancy (RFC-0006 §F9). That does not block the mortal era and should stay a deferred research item.

---

## B. Subsystem assessment

| Subsystem | Current state (evidence) | Readiness | Weakness | Disposition |
|---|---|---|---|---|
| **Gu identity / custody** | V2 records, placement × container (`MortalAperture`, `WorldSite`), allegiance separate (`GuRecord.cs:8-61`), indexes rebuilt at load | A | No index by map or placement; map lookups use `Find.Maps.FirstOrDefault`. No ownership concept (correct for now). No habitat container. | **Retain + reinforce:** add the `Habitat` container kind |
| **Manifestation** | Pawn (wild) / Thing (dormant), creation permit, reconciliation | A− | Materialization always stages a wild Pawn. Harvest-style collection needs a direct cohort-to-dormant-Thing path. | **Reinforce in 5B** |
| **Apertures / awakening / essence** | `Hediff_Aperture`, Rank 1 Initial→Peak, quality-mixed essence | B+ | Only Rank 1 implemented. Rank 2+ untested against the aperture model. | **Retain**; extend when cultivation resumes |
| **Refinement / allegiance** | Timed will-enforcement, durable process | B+ | Only one refinement mode (will-enforcement). No recipe refinement (needed for Moonlight founding via refinement). | **Retain**; recipe refinement belongs in the Gu Yue milestone |
| **Feeding / starvation** | **[F] Verified:** Sated→Hungry→Starving→Withering (impair 2 d) → death (terminal 10 d) via the terminal transaction (`GuFeeding.cs:20,90-148`, `GuSustenanceComponent.cs:168-183`). Lazy settle; 250-tick sweep ≤400 records. | A− | **No rate multiplier** (`EffectiveElapsed` is raw ticks). Mode is all-or-nothing. Any on-map non-pawn holder counts as "advancing" (`…Sustenance.cs:41`). | **Reinforce before 5B** (rate-source hook) |
| **Gu integrity / combat destruction** | None. "Integrity" in code means *evidential* integrity. Dormant Things have native HP. V2 Phase 2 covers terminal outcomes on destruction. | n/a | — | **Defer** (see 4.x). No migration risk: state components are extensible. |
| **Wild ecology / regional** | Surface cohorts, 3–9 d recovery latch, capacity 4 / threshold 1, ≤16 rows per turn, overdue cap 30 d, receipts, `TryReturnSurfaceResident` (Aggregated tombstone) | A− | Constants are hardcoded in `GuSurfaceEcology.cs:24-25` instead of per species. Springs refuse returns (`Reconcile.cs:276`). | **Retain.** Move constants to species Defs when the next species needs different values. |
| **Springs** | Two parallel models: unmanaged legacy cohorts (`guPopulationRecords025`) and managed `GuSpringResource` profiles. Cultivated founding is a **DebugAction** only. Per-spring `AllPawnsSpawned` / `Find.Maps` scans. | B | The dual model and five generations of legacy keys (`CompGuSpiritSpring.cs:23-129`). 5B production must not deepen the legacy branch. | **Refactor narrowly in 5B:** new production lives only on `GuSpringResource`. Legacy stays a migration input. |
| **Underground maps / passages** | Independent MapParent per level, route graph, 8-level cap, lifecycle guards, Odyssey and Ideology guards | A | Map dormancy is unproven (immortal-era risk only) | **Retain** |
| **Jobs / hunting / hauling** | Native WorkGivers, bounded planner (≤12 candidates, ≤3 reach queries, 180/1200-tick cadence), due queues | A | — | **Retain.** This is the pattern for collection and feeding work. |
| **Spirit flora / botany** | Native Plants, terrain tags, `GuPlantFramework`, seed-gated sowing | B+ | Moon Orchid is sowable + harvestable, so **natively blightable** unless `neverBlightable` (`PlantProperties.cs:225-233`) — needs an owner decision. Habitat refresh scans a CellRect (dirty flag + 10k-tick safety). | **Retain** |
| **Combat abilities** | Projectile / channel / sustained; ledger; prior review | A− | `GuCombatLedger.IsDriven` scans all maps × pawns per active channel (`GuCombatLedger.cs:172`) | **Retain.** Index by pawn when NPC cultivation arrives. |
| **Research / scenario / faction** | One project (`GU_BasicGuHunting`), custom `GU_Cultivation` tab, Southern Border scenario, `ScenPart_GuClanStart` | C (thin) | No knowledge or manual concept. No GU factions. | **Extend in 5B** (manual gate) |
| **Serialization / migration** | Versioned keys, V1→V2 migration, save guard on `SaveGame`/`SafeSaver` | A− | 56 "Legacy" signatures. Migration code carried forever. | **Retain.** After owner acceptance of a release, schedule a **legacy-retirement window** (owner decision H5). |
| **Def extensibility** | Species, abilities, spring profiles, lure properties, provision sources all in XML | A− | Some ecology constants hardcoded | Retain |
| **UI** | Aperture ITab, presentation-only, action revalidation | B (owner finds it AI-styled) | Visual direction open | Retain the architecture; restyle per the owner |
| **Performance** | Mostly bounded slices and due queues. Measured: 3 hunters at 0.74 ms median whole-engine tick. | B+ | **[F]** `GuWorldComponent.GameComponentTick` scans every map × `AllPawnsSpawned` every 600 ticks and calls `GetOrCreate` → **[I]** a persistent record per humanlike candidate (raiders, visitors), so the save grows over a 20-year campaign. `IsCandidate` and compaction of these records were not inspected. | **Investigate in FR-01b** |
| **Compatibility** | 38 Core + 6 DLC Harmony targets, verified per profile | A− | Two duplicate `Pawn.GetGizmos` postfixes. Two abandon/remove patch sets (lifecycle and underground). | Consolidate opportunistically |
| **Dev code in release DLL** | `GuDebugActions` (347 lines), dev gizmos, fixture hooks, fault-injection probe | B | Fault injection and fixture fields ship to players | **Low priority:** gate behind `Prefs.DevMode` (most already are) |
| **Build / install / verify** | `verify.ps1`, `verify-install.ps1 -PreparedPayload`, SHA manifests | A for safety, C for cost | Full receipts for every slice | **Tier verification by risk** (section G) |

### Canonical registry vs. future needs (the owner's question)
**[I] The registry can support managed populations, trade, preservation, ownership, transformations and immortal environments without duplication, provided three rules hold:**
1. **Two representations only:**
   - *individual records* for identifiable Gu: founders, refined, captured, traded, named;
   - *anonymous cohort counts* for undistinguished stock.
   - The existing materialization debit and `Aggregated` return already convert between them with receipts. Do not add a third representation, such as per-Gu "light records".
2. **Containment is a container kind, not a new system.** `GuContainerKind` already holds `MortalAperture` and `WorldSite` as record-only custody with no projection.
   - Add `Habitat` (container ID = spring resource claim ID) for managed founders and retained individuals.
   - Immortal apertures and blessed lands later become further container kinds, as RFC-0006 anticipates.
3. **Ownership is not stored on `GuRecord`.**
   - A Society-owned property ledger keys on the stable Gu ID (and on Thing IDs for other goods).
   - The registry publishes custody-change events and calls a permission seam.
   - This keeps the registry free of social bookkeeping and works for every good, not just Gu.

---

## C. DLC decision matrix

**[F]** The installed DLCs are Royalty, Ideology, Biotech, Anomaly and Odyssey. There is no separate 1.7 DLC; "Waylith" is the engine. Current GU usage is guards only: Anomaly (dormancy exclusions), Biotech (wastepack infestation guard), Odyssey (gravship launch guard), Ideology (colony-reset guard). **[F]** The native ability framework (`AbilityDef`, 78 `CompAbilityEffect_*`), books (`CompBook`) and `requiredAnalyzed` research are in the base assembly.

| DLC | Useful native systems | Overlap with GU | Setting conflict | Value | Policy |
|---|---|---|---|---|---|
| **Biotech** | Genes/xenotypes (variant humans, extreme physiques), children/growth/`Need_Learning` (child-only filter), non-consumed analyzable chips (`destroyedOnAnalyzed=false`) | Variant humans, academy children | Mechanitor content needs disabling/recontextualizing | **High** (variant humans, education of clan children) | **Mandatory at the variant-human / academy milestone** |
| **Ideology** | Roles (leader, specialists), precepts, rituals (awakening ceremony), **relics** (`relicChance`, reliquary `CompRelicContainer`, relic-hunt quests: venerated ancestral manuals), styles | Clan hierarchy, social norms, veneration | Many memes and precepts are off-theme; needs a curated ideoligion for the Gu Yue scenario | **High** for society | **Mandatory at the Society milestone** |
| **Royalty** | Titles/permits/honor (pattern for clan rank), quests | Clan hierarchy | Empire faction and psycasts conflict | Medium as a pattern, low as content | **Optional.** Disable or hide conflicting content when present. Do not depend on it. |
| **Odyssey** | Fishing, planet layers, biomes, tile mutators | Ecology; GU already uses its own planet layer | Gravship is anachronistic (already guarded) | Low–medium | **Optional** |
| **Anomaly** | Holding platforms, studiable, knowledge categories | Gu capture/study (pawn-centric, not a fit for dormant Things) | Horror theme | Low | **Optional, gated** (as now) |

**Dependency strategy — [R] D, staged:**
- **Now:**
  - Declare the **canonical development and test baseline = all five DLCs installed**.
  - Make the Core-only profile a smoke-only check.
  - Add no runtime dependency yet. **[I]** Nothing implemented today needs a DLC, and adding one now would buy nothing.
- **At the milestone that first needs them:**
  - Make **Biotech + Ideology mandatory runtime dependencies**, with a migration note (About.xml `modDependencies`).
  - Stop guaranteeing Core-only from then on.
  - Keep Royalty, Anomaly and Odyssey as optional, with `MayRequire` content and curation/disable patches.
- **Was effort wasted avoiding DLCs?** **[I]** Not materially. GU's custom systems (custody, cohorts, underground, ecology) have no DLC equivalent. The real risk is **future duplication**: building clan roles, rituals or veneration from scratch when Ideology already provides them. This policy prevents that.
- **Distinctions applied:**
  - "Reuse a native mechanic without its content": Ideology roles with a GU-authored ideoligion.
  - "Reference native assets": only through Defs and paths, never redistributed.
  - "Reimplement": only where DLC content conflicts with the setting.

---

## D. Education and attainment decision

**Verified facts about Progression: Education** (GitHub `fernyrepos/Progression-Education`, read 2026-12-11):
- **No licence** (all rights reserved), so approach 5 (adaptation or reuse) is **legally unavailable**.
- **Hard dependencies:** Harmony, **VEF** and **Biotech**.
- About.xml lists 1.7, but the only content folder is `1.6/`. 1.7 load is unverified.
- **Model:** `ProficiencyDef` → ordered `ProficiencyTierDef`, and **each tier is a vanilla trait**. Persistence is the trait itself. Classes live in a `WorldComponent` (`StudyGroup`, `Classroom`, generated `TimeAssignmentDef`s, lord jobs, bells, desks).
- **XML extension points:** add tracks and tiers; `ItemProficiencyRequirement` (equip gating only); `ResearchGrantsTrait`; `PawnKindProficiencyRequirement`.
- **What it lacks:** practice-driven gain, recipe/bill/work-type gating, multiple simultaneous levels per path beyond one trait, off-map progression. About 40 Harmony patch classes.

**Fit with RI attainment [I]:** poor as a *data model*, decent as a *classroom UI*.
- RI attainment is graduated (ordinary → quasi-master → master → … → great grandmaster), path-specific, practice- and insight-driven, and independent of rank and aptitude.
- One mutually exclusive trait per tier mixes into the trait list and ties attainment to trait limits, generation and removal effects.

| Approach | Effort | Data authority | Duplication risk | Perf | Compat / deps | Save migration | RI fit |
|---|---|---|---|---|---|---|---|
| 1. Independent GU | Medium (a minimal contract is small) | GU | Low | Bounded, sparse | None | Own keys | Best |
| 2. Optional integration | Medium + adapter | Split | **High** if both store levels | + Education cost | Optional | Two systems | Medium |
| **3. GU-owned state, translated when installed** | Medium + small optional adapter | **GU** | Low (Education only displays/teaches) | Low | Optional | GU keys only | Good |
| 4. Direct dependency | Low initially, high later | Education traits | Low, but wrong model | + VEF + Biotech | **Pulls in VEF (CC BY-NC-ND) and an unlicensed mod** | Traits | Poor |
| 5. Licensed adaptation | — | — | — | — | **Not permitted (no licence)** | — | — |

**[R] Decision:**
- **Data authority: Project GU.** Proficiency, attainment, rank, aptitude and research stay **separate dimensions**:
  - Gu Care / handling = practical proficiency, available to mortals;
  - Refinement / Flying / Fighting Path = cultivation attainment;
  - aptitude and rank = aperture;
  - methods = colony research.
- **Do not adopt Education as a dependency. Do not integrate now.** Reconsider approach 3 (an optional adapter that teaches GU attainment through Education classrooms) only after the academy milestone, if Education's classroom UX proves valuable and its 1.7 status and licence are clarified.
- **Timing:** **no attainment work before 5B.**
  - 5B gates methods with research + manuals + native skills (Animals/Plants).
  - Implement the minimal internal attainment contract when its **first consumer** is designed (recipe refinement success, or Gu Care efficiency), expected in the Gu Yue milestone:
    - a `GuAttainmentDef` (path, level thresholds);
    - a sparse world-level tracker keyed by pawn (works for world pawns and off-map);
    - `GetLevel` / `AddExperience(source)` and change events.
- **Reserve now, at no cost:** the existing unused `Contracts/IGuEducationProvider` remains the adapter seam. Do not expand it until it has a consumer.

---

## E. Mod research portfolio (revised)

**[F] The prior graded portfolio is not on disk.** Only one mention exists, in `Living-Society-Research/Evidence/STAGE-04`. The grades below are re-dispositions.

**Identities:**
- **Verified:** Custom Base Framework (3813689040), Location Matters (3840582600), RimMarket (3817820660), More Shader Visuals (3835938747), RimWar (2222935097, 1.7 unverified, HugsLib).
- **Unverified:** Seamless Pockets, World Map in Motion, Vehicles at Work, Work for Hire, Research Commission, Combat Motion and Parry. **The owner should supply the original links.**

| Disposition | Candidates | Reason / trigger |
|---|---|---|
| **Keep as owned framework** | Society Core | Owner's own; separate cooperating mod (section F) |
| **Architectural reference only (done)** | Vanilla Ranching Expanded (1.7, no licence, VEF dependency; trough = storage + refill job, pen lookup on TickRare); Living Society; Kindred (parked) | Lessons absorbed. Use native facility links rather than VRE's lookup. |
| **Reject as foundational dependency** | **VEF** (CC BY-NC-ND, about 1,572 files, its own ability system duplicates GU's); Progression: Education (section D) | Revisit VEF only if an adopted mod forces it |
| **Research at the world/faction milestone** | Location Matters (matches the "geographical relevance" owner direction; permissive licence statement, no source link), Custom Base Framework (NPC clan bases), RimWar (off-map war lessons) | Trigger: regional diplomacy and warfare design |
| **Research at the economy milestone** | RimMarket (stalls / caravans → auctions), Work for Hire, Research Commission, Vehicles at Work (after identity is verified) | Trigger: auction / trade design |
| **Compatibility targets, not dependencies** | Combat Motion and Parry, Ink Combat, More Shader Visuals, Stylish Dialogs, Expressive Appendages | Trigger: combat presentation pass |
| **Verify identity, then decide** | Seamless Pockets (possible immortal-aperture relevance; underground already solved) | Low priority |
| **Archive** | World Map in Motion, Endless Horizon, No More Waterwalking, Waves, Weathering, Quiet Wonders, Pawn Chronicles, Progression: Worlds (starting-planet pack), Rimesis (unverified) | No near-term architectural effect |

---

## F. Revised architecture

```
                 Official DLC (canonical baseline: all; mandatory later: Biotech, Ideology)
                 roles · rituals · relics · genes · children/learning · abilities(Core)
                                   ▲ native reuse
┌──────────────────────── Project GU (owns cultivation domain) ─────────────────────────┐
│ Cultivator/aperture (rank, aptitude, essence)   Attainment tracker (later, sparse)    │
│ Gu Registry: individual records ⇄ cohort counts (debit / Aggregated return receipts)  │
│   containers: MortalAperture · WorldSite · Habitat(new) · [ImmortalAperture later]    │
│ Ecology: surface cohorts, spring resources, managed habitats (5B)                     │
│ Sustenance (lazy) + RateSource hook(new) ← storage bowls / feeding pillar             │
│ Knowledge: ResearchProjectDefs + manual items (native book/analyzable)               │
│ Jobs/WorkGivers (native)          Abilities (existing services)                       │
│ Seams: IGuAccessPolicy (new, default allow) · custody-change events · offer queries   │
└───────────────▲─────────────────────────────────────────────────▲─────────────────────┘
                │ contracts (IDs, events, permission checks)       │ optional adapters
        Society Core (separate mod)                          Third-party (optional only)
        property ledger keyed by Gu/Thing IDs,               e.g. Education adapter (later)
        offices, academy scheduling, quotas, theft/punishment
                │
        World layer (later): sparse regional state, persistent hero individuals,
        immortal environments as containers + scheduled development (RFC-0006)
```

**Society Core relationship — [R]: a separate cooperating mod with domain contracts.** This keeps the existing boundary (Living Society encyclopedia §11): Society owns property, offices, schools, quotas and punishment; GU owns attainment, Gu and resources.

The only contracts needed now, so later work is not blocked:
1. **Stable IDs** (Gu ID, cultivator ID): these already exist.
2. **Custody-change events** published by the registry.
3. **`IGuAccessPolicy.CanUse(pawn, subject, purpose)`**, called at the existing revalidation points: pickup, feed, provision, collect, aperture store, capture. It defaults to allow.
4. **Offer queries** (`CanCast`, `CanHunt`, provisioning): these already exist.

Where Ideology is present, Society may read native roles for authority rather than reimplement them (decision deferred to the Society milestone).

---

## G. Actionable roadmap

### Immediate — FR-01a (documentation only, Claude or Codex, about 1 session)
1. Create a `docs/DECISIONS.md` register: one line per owner decision with date, status label and link. Seed it with:
   - the Slice 5B decisions in section 4 of the assignment;
   - the DLC policy;
   - the Education decision.
2. Record the mod portfolio (section E) and the unverified identities in `docs/agent/MOD-PORTFOLIO.md`.
3. Fix the drift listed in section I: About.xml description, ARCHITECTURE V1/V2 text, COMPATIBILITY Harmony clauses, agent README snapshot, ROADMAP current-state ordering.
4. Move superseded release, test-plan and lesson docs to `docs/archive/` with redirects. Nothing is deleted.

### Before-5B prerequisites — FR-01b (one code slice, **Codex** implements, **Claude** reviews the habitat design)
1. **Sustenance rate source.**
   - Resolve an optional `IGuSustenanceRate` from the dormant Thing's holder (building comp).
   - Re-settle at holder change: entering or leaving a bowl settles at the old rate first.
   - Default multiplier 1.0, giving identical behaviour.
2. **`GuContainerKind.Habitat` + transfer transaction.**
   - Move an existing dormant individual into a spring resource as record-only custody, and withdraw it again.
   - Revision-checked, with receipts.
   - No gameplay exposure yet beyond a dev action.
3. **`IGuAccessPolicy` seam** with a default-allow implementation, wired at the existing revalidation points. No behaviour change.
4. **Measure the cultivator-record growth risk.**
   - Inspect `GuCultivatorPlan.IsCandidate` and the compaction of non-colonist records.
   - Fix only if records accumulate for transient raiders and visitors.
5. **Native experiment (no gameplay):** confirm in Core-only that `ResearchProjectDef.requiredAnalyzed` with `destroyedOnAnalyzed=false`, and a `CompBook` custom outcome, both work without Biotech or Mechanitor.

**Acceptance:**
- Managed checks pass.
- Existing native profiles pass: Hunting, Hunters, SurfaceManifestation, Alpha5A feeding, SpringDiversity, Phase2Lifecycle.
- A new focused fixture covers:
  - bowl rate settlement across save/load;
  - habitat transfer in and out, interrupted transfer, fresh-process reload, conservation.
- No change in existing behaviour at default settings.
- No owner-art changes.

### Revised Slice 5B (after FR-01b; each sub-slice is owner-accepted)
- **5B-1 Knowledge gate.**
  - Foundational Gu Refinement research.
  - Moonlight cultivation method research gated by prerequisite research + the **Moonlight manual** (a persistent item; native analyzable or book pattern per the FR-01b experiment).
  - The Gu Yue start includes the ancestral manual in a chest.
  - Generic methods need no manual.
- **5B-2 Spring nourishment + vegetation.**
  - A WorkGiver/job ("Nourish spring") spends aperture essence into a spring nourishment buffer (a native-style designation or toggle; springs are not bill givers).
  - The buffer accelerates growth of existing qi flora and seeds new flora only on cells passing the existing terrain-tag and sowability checks.
  - Moon Orchid seeds can be introduced.
  - Bounded: N cell checks per spring per long tick.
  - Ordinary nourishment stays separate from permanent upgrades (deferred).
- **5B-3 Moonlight founding, production, visible growth, collection.**
  - Two eligible Moonlight individuals transfer into the `Habitat` container (founders retained as records).
  - First establishment takes 1–2 days. Replacement takes 3–9 days below threshold until capacity, reusing the `GuSurfaceEcology` latch pattern.
  - An initialized-empty marker prevents founding replay.
  - Developing units are cohort juveniles allocated to host orchids; a plant comp draws a stage overlay with no ticking per Gu.
  - Mature units are collected by a harvest-like WorkGiver from a per-map ready index. A direct cohort-to-dormant-Thing materialization path is added here.
  - Mortals may collect, feed and haul. Aperture storage keeps its existing refinement rules.
- **5B-4 Feeding pillar + storage bowls.**
  - Linking uses the native facility system (`CompFacility` / `CompAffectedByFacilities`, max 1 pillar per bowl), giving no proximity search and no double coverage.
  - The pillar accepts real feed into a per-feed-category buffer with its own slow decay (avoids patching `CompRottable`, which has no rate multiplier).
  - Feeding is scheduled through the existing provisioning extension point. Bowls supply the rate source from FR-01b.
  - Gated by research. Cost: primeval stones, blocks and a little jade (numbers are owner decisions).

### Subsequent milestones
1. **M2 Playable Gu Yue clan (mortal era):**
   - Gu Yue scenario polish;
   - recipe refinement (Moonlight via refinement);
   - minimal attainment contract (Refinement Path, Gu Care);
   - Rank 2;
   - autonomous cultivation entry (prior review's AI order entry);
   - academy-lite distribution of clan Gu.
2. **M3 Society integration:** Society Core Stage H against the section F contracts (property ledger, quotas, academy schedule). DLC switch: **Biotech + Ideology mandatory** (curated Gu Yue ideoligion, roles, relic manuals).
3. **M4 Combat depth:** phantoms, killer moves, defense resolver, NPC cultivator raids. Index combat sessions by pawn.
4. **M5 Regional world:** five regions, geographic raids and diplomacy (research Location Matters / CBF / RimWar then), auctions (RimMarket lessons), hero individuals.
5. **Later:** immortal environments (after a map dormancy experiment), Treasure Yellow Heaven, Heaven's Will.

### Workflow changes [R]
- **Risk-tiered verification:**
  - **T1** (XML/UI/art): structural + managed + one native smoke profile.
  - **T2** (gameplay, no save shape change): + the focused native profile + one fresh-process reload.
  - **T3** (save shape, custody, migration): the full campaign + historical saves.
  - The `verify-install` prepared-payload receipt is required **only for owner-acceptance candidates**, not for every iteration.
- Keep a **reusable seeded mid-game fixture save** (clan + spring + Gu), regenerated per save-shape change, so native tests start from state rather than replaying setup.
- **Long native sims are needed only for:** multi-day ecology recovery, starvation timing, production cycles and scaling benchmarks. Everything else uses short bounded fixtures with time advancement.
- **Agents:** Codex implements and runs native verification. Claude handles architecture review (habitat transaction, attainment contract) and doc consolidation. Avoid duplicate investigation; this review plus `DECISIONS.md` become the starting context.
- **Branches (owner authorization required):** consolidate the accepted Alpha 6 line into `main`, and close or archive superseded feature branches.

### Performance boundaries [R]
- Every recurring task runs in a bounded slice: ≤400–512 records per 250 ticks (current practice). No unbounded `Find.Maps × AllPawnsSpawned` loops in new code; use native lister/spawn events or a GU per-map index.
- **Budget target** for the canonical fixture (30 pawns, 500 Gu records, 3 spring maps): GU-attributable tick cost ≤0.3 ms median, ≤1 ms p95. Save growth ≤ linear in identifiable Gu + cultivators. No per-raider permanent records.
- Developing Gu are counts, never pawns. Off-map growth is settled lazily on load or visit, never ticked.
- Third-party frameworks are adopted only after measuring their tick and patch footprint against this budget.

---

## H. Decisions requiring owner approval

**Needed now:**
1. **H1.** Approve FR-01a (docs) and FR-01b (seams) before 5B, or go straight into 5B and absorb the seams there.
2. **H2.** DLC policy: canonical all-DLC baseline now, with Biotech + Ideology mandatory at M3 (strategy D, staged).
3. **H3.** Education: GU owns attainment; no dependency; integration deferred (approach 3 later, optional).
4. **H4.** Founders are retained as individual records in the `Habitat` container (not consumed). Open sub-rules:
   - Can founders be withdrawn?
   - Does founder death below 2 with zero stock mean extinction?
   - Re-establishment needs two new founders and does not re-grant the 1–2-day fast founding.

**Can stay open until the relevant sub-slice:**
1. **H5.** Legacy-code retirement window after the next accepted release.
2. **H6.** Blight policy: Moon Orchid natively blightable vs `neverBlightable`, or a cultivation counter-measure (5B-2).
3. **H7.** Pillar efficiency, preservation multipliers and costs (5B-4).
4. **H8.** Whether a manual must stay possessed for continued production, or only to complete the research (5B-1).
5. **H9.** Royalty / Anomaly / Odyssey content curation when present (M3).
6. **H10.** Branch consolidation into `main` (owner authorization).

---

## I. Evidence and limitations

**Documentation drift [F]:**
- `About/About.xml` still describes a "0.2.5 development build … provisional developer-only framework".
- `ARCHITECTURE.md` describes V1 / `guIndividualRecordsV1` as the implementation, while code writes only V2.
- ROADMAP lists V2 phases as "not merged".
- `docs/COMPATIBILITY-1.7.md` §3/§9 say "avoid Harmony", while production patches more than 40 targets.
- The `docs/agent/README.md` snapshot names `4faad1f`.
- `Contracts/GuContracts.cs` is unused.
- The local VEF zip is stale (1.0–1.6); live VEF supports 1.7.

**Not verified:**
- No game execution.
- Progression: Education's actual load on 1.7.
- Whether `requiredAnalyzed` and book outcomes work Core-only (FR-01b experiment).
- `GuCultivatorPlan.IsCandidate` scope and record compaction.
- Six mod identities.
- Interface, underground and combat code were assessed from prior reviews and docs, not re-read.
- Throughput claims are inference from the roadmap history, not measured hours.

**Sources:**
- Repo source (cited file:line);
- `C:\RimWorldRef\1.7.5028-rev893` and installed DLC Defs;
- GitHub repos (Education, VRE, VEF) via read-only API;
- local `Living-Society-Research`, `RimWorld-Mod-Research`, `Society-Core-1.7-stable`.

## Independent recommendation
Don't rewrite, and don't add frameworks. The registry, custody and ecology foundation is right for the intended scale. The project's real risk is pace and lost knowledge. Run one small reinforcement slice (sustenance rate hook, habitat container, access seam, record-growth check) plus a decision register. Then deliver 5B as four thin, separately accepted sub-slices, and push toward a playable Gu Yue clan (M2) before any society, DLC or third-party integration. Commit now to an all-DLC test baseline, with Biotech and Ideology becoming mandatory when society work begins. Keep attainment GU-owned, and decline Progression: Education and VEF as dependencies.
