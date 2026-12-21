# Project GU roadmap

Target RimWorld 1.7 Waylith / .NET 10. See [project vision](PROJECT-VISION.md) for design requirements and [architecture](../ARCHITECTURE.md) for current save ownership and open defects. Owner decisions are in the [decision register](DECISIONS.md).

## Current state (2026-12-20)

- **Accepted build:** abc-corr-db668f2, owner gameplay acceptance confirmed 2026-12-20 ([ABC-16](DECISIONS.md)). Branch `fix/abc-corrections` (local; contains `main` and `integration/abc-playable`), payload ProjectGu.dll `E1E75606…`, installed from the exact verified payload. Adds the A+B+C immortal foundation and ascension, the ABC corrections, the shared ability host (immortals keep mortal Gu techniques at no essence cost), uncapped rank-specific green grape bead reserves and cultivation-manual presentation.
- **Deferred limitations:** see ABC-16 (old fixture saves, mortal-cost description text, provisional manual art, immortal refinement, Immortal Gu bead pricing, ascension redesign ABC-9).
- **Next milestone:** branch consolidation (fix/abc-corrections onto `main`, owner-authorized merge only), then colony-wide cultivation management and automation (scoped design first, per the respect-the-player's-time principle).

### Earlier state (2026-12-12, historical)

- **Accepted head:** `26275c7` on `feature/alpha6-gu-hunting`, RimWorld 1.7.5028 rev893. It contains every accepted line through Alpha 6 Slice 5A-4a. `main` (`229df4e`, v0.2.5) is a fast-forwardable ancestor; see the [consolidation procedure](agent/CONSOLIDATION-AND-TRACKS.md).
- **Playable today:**
  - Southern Border clan start;
  - awakening and Rank 1 cultivation (Initial through Peak);
  - capture, will-enforcement refinement and aperture storage;
  - Moonblade, Liquor Worm and Stone Skin abilities;
  - Black and White Boar bodily cultivation;
  - Gu feeding and starvation;
  - Moon Orchid and Spirit Grass cultivation;
  - underground spirit springs with automatic hauling;
  - wild and regional ecology;
  - Gu hunting with lures, hunting zones and autonomous scouting.
- **In flight:** FR-01a is complete and consolidated (`main` = `7db1d3a`). Next: FR-01b reinforcement (Track A) with the immortal feasibility gate (Track B) as the orchestrator trial, then Slice 5B at its approved scope.

## Strategic direction (December 2026)

Owner decisions [S1–S9](DECISIONS.md#strategy-and-process).

- **Gameplay first.** New infrastructure needs a gameplay consumer. Extend verified systems, reuse native and DLC functionality, and bundle low-risk content into **content chunks**. Reserve **slices** for persistence, custody and high-risk simulation; use **patches** for fixes. Verify by [risk tier](VERIFICATION-TIERS.md).
- **Two cooperating tracks:**
  - **Track A, foundational gameplay:** FR-01b, Slice 5B artificial production, broader ecology content, refinement, cultivation progression.
  - **Track B, immortal feasibility:** the [feasibility gate](IMMORTAL-FEASIBILITY-GATE.md) is **executed and accepted** (S14: L1 and L3 pass; L2 and L4 partial; always-loaded is experimental only). Next, after owner gameplay and visual design deliberation: immortal aperture and dropped-land continuity, then initial immortal gameplay.

  Hunting, research and crafting stations, spring development and managed propagation are foundational gameplay that immortal cultivation will reuse. The deadline must not hollow them out.
- **December 31, 2026 target:** an initial playable immortal vertical slice. Its objectives, in order:
  1. managed Moonlight production;
  2. Ranks 2–5;
  3. Rank 6 ascension;
  4. immortal essence;
  5. individually associated immortal apertures;
  6. blessed-land generation;
  7. entry, exit and persistence;
  8. initial blessed-land production.

  The [feasibility gate](IMMORTAL-FEASIBILITY-GATE.md#effort-estimate-and-the-december-31-target-inference) gives the assessment and the proposed smallest scope reduction. Advanced attainment, full Society Core integration, the complete Gu Yue scenario, advanced combat, elaborate tribulations, Treasure Yellow Heaven and comprehensive off-map immortal simulation need not come first.

### Alpha 6 post-5A sequence (original plan, preserved)

From the [Alpha 6 delivery order](ALPHA-6-IMPLEMENTATION-AND-VERIFICATION.md#delivery-order):
- **Slice 5, artificial propagation and introduction.** Now Slice 5B: Moonlight founding, managed habitats, visible development, harvest collection, spring nourishment, knowledge manuals, feeding pillars ([decisions B1–B20](DECISIONS.md#alpha-6-slice-5b--artificial-production-gameplay-implementation-belongs-to-5b)).
- **Slice 6, broader presentation and content.** The first non-animal discovery or presentation role. A Thing adapter only when needed. Spring profiles extended with underground flora and Earth, Water, stone or hibernating content as it is defined. Resource-point relocation stays future scope.

Standing follow-ups that are not superseded by the December target:
- exhausted-spring decay;
- physical Liquor Worm hunting equipment;
- wild Hope Gu artwork;
- Gu identity diagnostics;
- advanced lures and traps;
- beast phantoms and the Strength Path;
- species-specific refinement recipes;
- the Bone Scholar milk spring and Blood Path methods.

## Delivered milestones

| Milestone | Implementation | Verification |
|---|---|---|
| Prototype 0.1–0.2.4 | Aptitude, mortal status, apertures, awakening, spirit springs, haulable primeval stones, and finite-reserve Hope Gu ecology. | The owner reported 10/10 in-game checks for the 0.2.4 compile-hotfix. |
| 0.2.5 Slice 1 | XML species catalog and validation. | The owner reported 12/12 in-game checks after the fully qualified Def XML fix. |
| 0.2.5 Slice 2 | Species-keyed spring cohorts, legacy migration, habitat IDs, and a second developer test cohort. | The owner reported 10/10 in-game checks. The test plan lists additional cases. Explicit build output for the slice remains pending. |
| Slice 2 save-integrity follow-up | Handles ambiguous cohorts, preserves unresolved species data, and prevents population overflow. | Structural and managed migration checks passed. Phase F covers native Hope Gu persistence in the historical cavern saves. |
| Underground spring ecology and visual overhaul | Expanded generation, rope passages, physical flora with bounded regrowth, and native primeval-stone stacking. | Windows RimWorld 1.7.5014 rev1195 build and managed tests passed, including 5,760 layout and flora seeds. Separate live ecology and visual acceptance remains open. See [spring verification](UNDERGROUND-SPIRIT-SPRING.md#verification-and-release-limits). |
| Priority 0 underground ownership | An independent engine parent for each new spring level, a saved route graph, native pocket compatibility, and occupant recovery. | Alpha technical acceptance passed on RimWorld 1.7.5014 rev1195. See the [live evidence and remaining compatibility checks](UNDERGROUND-INDEPENDENT-LEVELS.md). |
| 0.2.5 Phase A | Ideology colony reset retains and seals an independent cavern with physical resources when its surface colony is removed. | The rendered native reset and fresh-process reload retained the original cavern and a single 137-stone stack. See [underground lifecycle evidence](UNDERGROUND-INDEPENDENT-LEVELS.md). |
| 0.2.5 Phase B | Completed natural awakening consumes one mature Hope Gu. The service rolls back provisional aperture creation on abort and guards against reentry. | A focused Core native game fixture verified both outcomes, callback failure, depletion, repeat attempts, and fresh-process reload. See the [awakening verification](IMPLEMENTATION-0.2.5.md#phase-b-awakening-conservation). |
| 0.2.5 Phase C | Select native Plant Defs for new flora, retain saved Building Defs, and use terrain tags for Qi-rich ground sowing. | The [botanical decision](BOTANICAL-FOUNDATION.md) records the installed 1.7 assembly and Anima Grass Def evidence. Live growth, sowing, and appearance belong to Phase D. |
| 0.2.5 Phase D | New caverns grow native Spirit Grass fields and Moon Orchids on primeval qi-rich soil. The spring credits the botanical field at seven support and capacity 17. | Core native sowing, damage recovery, generation retry and reload passed. Both profiles passed 5,760 seeded layouts. See [botanical verification and owner checks](UNDERGROUND-SPIRIT-SPRING.md#verification-and-release-limits). |
| 0.2.5 Phase E | Player-controlled automatic hauling uses real stacks, native Pawn inventory and surface storage on the independent spring route. | The disposable Core fixture delivered 66 stones across successive shipments and partial storage, including a reload with packed cargo. [Player controls and verification](UNDERGROUND-SPIRIT-SPRING.md#automatic-hauling). |
| 0.2.5 spring visual revision | Mossy Qi-rich floor, basin-centered grass, open cultivation pad, layered ecosystem lighting, a natural seep sprite, and real southern water outputs. | Seeded and native Core checks passed. The owner reviewed the updated cavern. [Spring visual verification](UNDERGROUND-SPIRIT-SPRING.md#verification-and-release-limits). |
| 0.2.5 Phase F | Focused regression of underground travel and lifecycle, cargo, plants, spring production, cohorts and awakening. | 14 native stages passed on 1.7.5014, including the historical 31×31 and 39×39 saves. [Technical results and remaining owner checks](IMPLEMENTATION-0.2.5.md#phase-f-focused-regression). |
| 0.2.5 Slice 3B-1 | Versioned individual registry, exact wild Pawn binding, quarantine and Development Mode controls. | Native creation, fresh-process reload, ten quarantine cases and both historical saves passed. [Slice 3B-1 verification](IMPLEMENTATION-0.2.5.md#slice-3b-1--individual-identity-and-wild-pawn-binding). |
| 0.2.5 Slice 3B-2 | Development wild-to-dormant custody transition with reversible staging and guarded native retirement. | Actual Gu Pawn retirement, blocked and interrupted placement, cleanup quarantine, fresh-process reload and existing passage travel passed. [Slice 3B-2 verification](IMPLEMENTATION-0.2.5.md#slice-3b-2--wild-gu-dormancy). |
| 0.2.5 Slice 3B-3A | Development pickup and drop bind the same dormant Thing to the ground or the exact native colonist inventory. | Native rollback, save reentry, stale requests, fresh-process reload and passage travel passed. [Slice 3B-3A verification](IMPLEMENTATION-0.2.5.md#slice-3b-3a--physical-gu-inventory-custody). |
| 0.2.5 Slice 3B-3B | One-slot record-only aperture custody and native inventory withdrawal at the exact Pawn and Hediff. | Native interruption, endpoint loss, replacement, passage travel and fresh-process reload passed. [Slice 3B-3B verification](IMPLEMENTATION-0.2.5.md#slice-3b-3b--exact-aperture-custody). |
| 0.2.5 Slice 3B-4 | Active release from exact aperture custody completes the development Gu lifecycle. | The same identity survived release, both fresh-process reloads, interrupted placement and last-access protection. [Slice 3B-4 verification](IMPLEMENTATION-0.2.5.md#slice-3b-4--active-gu-release). |
| 0.2.5 Slice 3B-5A | A checked habitat debit materializes one adult into a species-defined wild Pawn with stable event provenance. | Exact habitat and revision checks, quarantine, conservation, fresh-process replay and passage travel passed in the native fixture. [Slice 3B-5A verification](IMPLEMENTATION-0.2.5.md#slice-3b-5a--cohort-materialization). |
| 0.2.5 Slice 3B-5B | Technical acceptance for cohort materialization through released wild custody and a matched 120-record benchmark. | 40 native stages passed. The benchmark kept one Gu per aperture and measured persistence and registry cost with zero physical Gu. [Technical acceptance](GU-FRAMEWORK-0.2.5-ACCEPTANCE.md). |
| Phase 3B first playable increment | Mortal aperture capacity raised to two Gu; player-controlled hosts can inspect, store and withdraw individual identities through existing custody. | `Slice3B3B` passed in a fresh game and a fresh-process reload: two aperture identities and one packed Gu conserved; withdrawal/re-storage preserved both identities. Evidence: `tests/obj/Priority0-4a332ec975d64b9cab5edb6af6c27c46`. |
| Phase 3B increment 2 | Ordinary spring encounter, wild Gu capture and dormant inventory pickup; physical possession remains separate from refinement allegiance. | `Slice3B3B` passed on RimWorld 1.7.5014 rev1195 in a new game and an independent fresh-process reload. One mature Hope Gu was debited once; the captured identity stayed unrefined, was denied aperture storage, and remained in inventory unchanged after reload. Two aperture occupants and the bonded packed test Gu were conserved through withdrawal/re-storage. Evidence: `tests/obj/Priority0-fac0a52aa8314a418ad07f8063946f47`. |
| Phase 3B increment 3 | Timed, essence-consuming will-enforcement for ordinary mortal Gu. Allegiance changes only when the durable process completes. | Focused managed checks and RimWorld 1.7.5014 rev1195 `Slice3B3C` passed. Forced interruption retained progress and sunk essence; an active job saved, resumed in a fresh process, completed, and authorized the same Gu into its owner's aperture. Evidence: `tests/obj/Priority0-7fe02bf658f54ba38e75c4c78bc24726`. |
| Playable Alpha 1 | Southern Border Clan founding, awakening, natural Hope Gu acquisition, interrupted refinement and aperture storage in one fresh colony. | RimWorld 1.7.5014 rev1195 passed the three-stage native Alpha 1 lifecycle and eight accepted-feature regression stages. Graphical player acceptance remains open. [Player flow and evidence](ALPHA-1-SOUTHERN-BORDER.md). |
| Rank 1 cultivation foundation | Paid aperture-wall nourishment, Initial through Peak advancement, and mixed-quality essence in the existing aperture. | A fresh Southern Border Clan reached Peak through player commands on RimWorld 1.7.5014 rev1195. Active cultivation and the final four-quality stock survived fresh-process reloads. [Rules, integration contract and verification](RANK-1-CULTIVATION.md). |
| Alpha 4A Aperture interface | Native Aperture inspection tab (Cultivation, Gu, Techniques, Foundation) with a layered living primeval sea, shared revalidating aperture actions, individual Gu cards, a Gu technique reference and a will-enforcement effect. Merged into the Alpha 6 line. | Managed checks, native `Alpha4A` and rendered `Alpha4AVisual` campaigns, and accepted-feature regressions. Included in the owner-accepted Alpha 5B integration (`c86bf6b`); no separate 4A acceptance record. [Interface, art pipeline and evidence](ALPHA-4A-APERTURE-INTERFACE.md). |
| Alpha 5A Gu feeding | Species-defined feeding and persistent individual nourishment; Liquor Worm drinks beer, Moonlight Gu eats moon orchid petals harvested from living orchids; physical feeding jobs, routine feeding by Gu Masters, hunger, withering and starvation death; Aperture Gu page integration. Merged into the Alpha 6 line. | Managed checks, native `Alpha5A` and rendered `Alpha5AVisual` campaigns, and accepted-feature regressions. Included in the owner-accepted Alpha 5B integration (`c86bf6b`); no separate 5A acceptance record. [Rules, balance and evidence](ALPHA-5A-GU-FEEDING.md). |
| Alpha 5B gameplay integration | Moon orchids as ordinary crops (double-click selection, right-click harvest and seed gathering with reasons); the Project GU plant framework with seed-gated sowing; autonomous surface dispatch with a dedicated Underground hauling priority and fair cargo rotation; background Gu provisioning with a Storage Gu extension point; luminous Hope Gu ambience, spring encounter guidance, capture in spirit grass, registry-safe developer spawning and verified cultivation/Rest separation. | Owner accepted `c86bf6bdc898ce0b06ea0d9cb8db5e5342c8d740` on 2026-11-26 after the final gameplay retest. The verified development baseline is `integration/alpha5b`, with managed, native, historical-save and installer upgrade evidence. Intermittent regression records remain open. [Owner acceptance](ALPHA-5B-PLAYTEST-CORRECTIONS.md#final-owner-acceptance) · [Integration verification](ALPHA-5B-PLAYTEST-CORRECTIONS.md#integration-verification) · [Open regressions](ALPHA-5B-PLAYTEST-CORRECTIONS.md#open-regression-records) |
| Alpha 6 Slice 0 registry transaction foundation | Owner-authorized materialization, durable replay receipts and debit evidence, exact rollback or one counted unresolved claim, and guarded lure settlement. | Engineering accepted at `b9612e5` on `feature/alpha6-wild-gu-ecology`. All eight findings reviewed against 19 native failure reproductions and the 31/31 regression campaign. Owner acceptance is pending. [Engineering acceptance](ALPHA-6-SLICE-0-CORRECTIONS.md#engineering-acceptance) · [Slice 1A preparation](ALPHA-6-IMPLEMENTATION-AND-VERIFICATION.md#slice-1a-implementation-preparation) |
| Alpha 6 Slice 1A surface ecology | Natural Black Boar Gu populations, proximity and deliberate discovery, capture, refinement and five-day feeding. Shared wild physiology and native animal exclusions. | The owner accepted `67c1a30` on RimWorld 1.7.5021 rev1365 with deferred manual checks and no blocking defects. [Owner acceptance](ALPHA-6-SLICE-1A.md#owner-acceptance) · [Automated verification](ALPHA-6-SLICE-1A.md#verification) |
| Alpha 6 Black Boar integration | The registered surface Gu grants essence-paid permanent bodily cultivation after refinement and aperture storage. | The owner accepted the integrated loop at `cf79ee1` within the completed gameplay session, with refinement presentation deferred. [Owner acceptance](GU-BODILY-CULTIVATION.md#owner-acceptance-of-integrated-black-boar) · [Automated verification](GU-BODILY-CULTIVATION.md#integrated-verification) |
| Alpha 6 Slice 1B-1 White Boar Gu | Shared Rank 1 ecology and cultivation with independent White Boar stock, identities and permanent strength. Both Boar species manifest autonomously in eligible loaded settlements. | Owner accepted White Boar gameplay at `e11b7d6` and the ambient manifestation and search correction at `236cb67` within the scope tested. [Implementation and verification](ALPHA-6-SLICE-1B-1.md) |
| Alpha 6 Slice 1B-2 Stone Skin Gu | Independent rocky surface ecology, natural stone-chunk feeding and a job-free defensive toggle with native armor and paid upkeep. | The owner accepted `9499fb3` on RimWorld 1.7.5021 rev1365 within the scope tested. [Implementation, evidence and playtest](ALPHA-6-SLICE-1B-2.md) |
| Alpha 6 Slice 2 regional ecology | Sparse native-surface donors, shared loaded and unloaded recovery, source receipts and exact-ID ecological admission. | Owner accepted core gameplay. Unloaded recovery, migration and fresh-process persistence have automated evidence on RimWorld 1.7.5021 rev1365. Rendered artwork acceptance is pending. [Design, verification and owner acceptance](ALPHA-6-SLICE-2.md) |
| Alpha 6 Slice 3 encounter return and site continuity | Decaying significance, exactly one adult credited per ecological return, exact native site recovery and expanded fog-safe manifestation. | Managed and native checks cover conservation, protected custody, teardown, hidden placement and current-format reload. Rendered owner acceptance is pending. [Checkpoint evidence and playtest](ALPHA-6-SLICE-3.md) |
| Alpha 6 Slice 4 spring diversity | Separate authored, ordinary and cultivated spring profiles with durable site-level claims, exclusive support and preserved Alpha 5B ownership. Cultivated founding is a Development Mode prototype. | Owner accepted `4faad1f`. Managed checks, native generation and reload, and archived Alpha 5B load passed on public RimWorld 1.7. [Owner acceptance](ALPHA-6-SLICE-4.md#final-owner-acceptance) · [Automated verification](ALPHA-6-SLICE-4.md#automated-verification) |
| 0.2.5 owner acceptance | Rendered controlled lifecycle, including aperture save and reload. | Owner reported an active Rank 1 developer Gu at revision 5 with cohort provenance and adult debit retained, and no red errors during the successful run. [Owner evidence and inventory follow-up](IMPLEMENTATION-0.2.5.md#owner-acceptance-and-inventory-follow-up). |
| 0.2.5 ordinary inventory acceptance | Ordinary pickup and Gear drop outside Development Mode. | The owner reported 10/10. The relayed screenshot showed a Rank 1 developer Gu at revision 7 in `DormantInventory` custody with no reported quarantine. `VanillaGuInventory` passed separately. [Release readiness](RELEASE-0.2.5.md#ordinary-inventory-acceptance). |
| V2 engine investigation | `V2EngineProbe` characterization of native death, downing, imprisonment, stripping, destruction, map removal and world-pawn GC against Schema V1. | Native run on 1.7.5014 rev1195 with fresh-process reload: all 11 scenario records quarantined. A comp read V1 keys on 7 of 7 projections. [Engine investigation](ENGINE-1.7-GU-V2-INVESTIGATION.md). |
| Gu Framework V2 Phase 1 | Schema V2 records, pure queries, component manifestation, reconciliation, transitional aperture identity, V1 migration, Gear guard removed. Merged into the Alpha 6 line. | All Gu fixtures, V1 migration of 41 records from 7 real V1 saves, the regression suite and the benchmark passed natively. [Phase 1 journal](IMPLEMENTATION-V2.md). |
| Gu Framework V2 Phase 1 rendered acceptance | Spawn, dormancy, pickup and aperture storage of one Gu shown in owner screenshots. Reload and release reported by the owner. | Revisions matched the V2 rules with no unresolved or quarantine state. [Journal](IMPLEMENTATION-V2.md#owner-rendered-acceptance). |
| Gu Framework V2 Phase 2 | Terminal outcomes, deceased-host custody, escape on body destruction, world-location custody and preservation policy, selective GC retention, operator recovery, compaction, dormant Gu hauling, Anomaly gate replaced. Merged into the Alpha 6 line. | All Gu fixtures, Anomaly and Royalty/Biotech/Odyssey passes, V1 migration, regression and benchmark passed natively. [Phase 2 journal](IMPLEMENTATION-V2.md#phase-2--lifecycle-outcomes-recovery-and-hauling). |
| M1 clan start | `GU_SouthernBorderClan` scenario: awakened elder, prospective disciples, mortal workers, a spring pit at the start, ordinary spring travel and a starting economy. Merged into the Alpha 6 line. | Game-linked build, managed checks and automated native acceptance (start, ordinary travel, awakening, reload, second game, hauling, trading, obstructed start) passed. Owner rendered playthrough pending. [M1 status](M1-CLAN-START.md) |

Evidence and test plans are recorded in the [0.2.4 release](RELEASE-0.2.4.md), [0.2.5 journal](IMPLEMENTATION-0.2.5.md), and [Slice 2 test plan](TEST-SLICE-0.2.5-2.md).

## Priorities and dependencies

Discretionary visual work is frozen following the owner's cavern review. Current development priorities are functional systems and persistence.

After Alpha 6, the owner prioritizes the Southern Border gameplay loop. Slice 4 follow-ups cover physical Liquor Worm hunting equipment, wild Hope Gu artwork, developer diagnostics for Gu identity and custody, and a review of the last mature Hope Gu reservation during hunting design. [Deferred follow-ups](ALPHA-6-SLICE-4.md#deferred-follow-ups)

**Alpha 6 Gu Hunting.** The owner accepted Slice 5A-1, all Slice 5A-2 corrections and Slice 5A-3 hunting zones and tending. Slice 5A-4 adds opt-in scouting and autonomous capture through native work, with physical recovery through ordinary hauling. [Hunting design and owner acceptance](ALPHA-6-GU-HUNTING.md)

1. **Complete the live save baseline.** The current spring branch builds and passes isolated fixtures against actual RimWorld 1.7 assemblies. Verify intentionally empty lists, unresolved species, old-save migration and repeated reloads in a full colony. Native awakening verification covers a depleted Hope Gu cohort after reload.
2. **Retain the Priority 0 lifecycle baseline.** Use the [lifecycle matrix](UNDERGROUND-INDEPENDENT-LEVELS.md) when extending the independent map and route model to future site kinds. Generated independent levels stay loaded, with an eight-level cap. Map dormancy is deferred.
3. **0.2.5 is merged and tagged `v0.2.5`.** The owner deferred the outstanding manual checks as open post-merge development checks. [Release readiness](RELEASE-0.2.5.md)
4. **Reconstruct the individual framework as Schema V2.** Schema V1 is a provisional development foundation. The [reconstruction plan](V2-RECONSTRUCTION-PLAN.md) sequences the V2 record and migration, lifecycle outcomes, cultivator and aperture identity, processes, refinement, capabilities and environments behind owner approval gates. [RFC-0004](RFC-0004-GU-FRAMEWORK-V2.md) · [RFC-0005](RFC-0005-CULTIVATORS-REFINEMENT-APERTURES.md) · [RFC-0006](RFC-0006-PERSISTENT-IMMORTAL-ENVIRONMENTS.md) Phase 2 (lifecycle outcomes, deceased-host custody, hauling, world-location placement, recovery tools and compaction) is authorized. [Phase 2 decisions](V2-PHASE2-OWNER-DECISIONS.md)
5. **Sequence further gameplay on V2.** Species-specific feeding, refinement, a player cultivation interface, abilities, regional ecology, and genesis policies need scoped designs. Autonomous cultivation, clan economies and politics, and large emergent-society playtests are longer-term directions with no committed release numbering.

**Future Gu capability requirement: sleep.** Cultivation never replaces sleep (verified in Alpha 5B). Gu that reduce or replace the need for sleep must act on the real vanilla Rest need and pawn state, according to the species' genuine ability: restore Rest, lower its fall rate, or replace sleep outright. General cultivation must never grant any of these. **Future plant uses:** Hope Gu and moon orchid petals are reserved as ingredients for later Gu-refinement recipes; no recipes exist yet.

**Future Society Core provisioning.** Resource access and permission to consume are separate checks. Integrations must support private property, institutional allotments and lawful acquisition or transfer. The source must revalidate permission before consumption. See [the Alpha 5B provisioning contract](ALPHA-5B-PLAYTEST-CORRECTIONS.md#provisioning-transaction-one-tick).

Future refinement work must model allegiance independently of biological dormancy and physical custody. Ordinary pickup and drop apply to unrefined dormant Gu. Mortal-aperture storage requires appropriately refined Gu, and introducing an unrefined Gu for refinement is a distinct process. The Development Mode aperture transfer remains a custody fixture. Treat immortal apertures and blessed lands as persistent physical environments that can hold refined and unrefined Gu in active or dormant form. [Approved design](PROJECT-VISION.md) · [Custody and refinement rules](RFC-0002-GU-INDIVIDUALS-AND-CUSTODY.md#physical-custody-refinement-and-aperture-rules)

**Deferred ascension redesign (ABC-9).** The I-1b ascension remains the interim system. The comprehensive redesign waits for its supporting systems: Vital Gu relationships, external ascension hazards and tribulations, mortal Gu destruction with accountable outcomes, natural inspiration, Immortal Gu advancement, dedicated Ten Extreme Physique mechanics, a tribulation framework in internal aperture time, and ascension as a visible world event. [Requirements](design/master-cultivation/27-ASCENSION-LONG-TERM-REQUIREMENTS.md)

### Beast Strength and Phantom Framework

The Black Boar integration delivers permanent bodily attainment. Beast phantom combat and the wider Strength Path framework remain future work.

- A dedicated strength cultivation activity consumes primeval essence. About 15 in-game days of regular cultivation impart full boar strength.
- Development gradually and permanently enhances the body. Benefits persist after transfer or loss of the Gu. Repeated use of the same species cannot grant unlimited strength. Different beast strengths develop independently.
- The cultivation interface has a dedicated **Bodily Attributes** section. A native Health-tab condition describes development, progress and estimated time remaining.
- Preliminary full-boar-strength bonuses are melee damage +40%, carrying capacity +50%, mining speed +20% and construction speed +15%.
- Beast phantoms manifest and amplify combat. The framework must accommodate future Strength Path Gu, including All-Out Effort Gu.
- Future cultivation accounts for bodily limitations and complementary bone, tendon, muscle and defensive enhancements. Phantom eligibility after losing the original Gu and exact phantom combat mechanics await design.

Gu-host relationships, beast tiers and deliberate beast engineering have their own design record. [Future beast ecology](FUTURE-BEAST-ECOLOGY.md)

## Verification gates

For code or Def changes, run relevant structural checks and full compilation against actual 1.7 game assemblies when available. For save or gameplay changes, use focused in-game tests and backed-up regression saves. Record the build, environment, cases and outcome. Separate owner-reported evidence from automated and independently observed results. Cloud checks and harnesses with Verse stubs leave the game-linked gate open. The owner controls gameplay acceptance and any merge into main. Claude review is optional for high-risk architectural choices.
