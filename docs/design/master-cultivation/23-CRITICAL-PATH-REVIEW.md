# 23. Critical-path review: Chunk 6 and the initial immortal slice

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED for owner and ChatGPT review, 2026-12-14. Planning only.** Production implementation is subject to Q2. No native campaign, worker mobilization, installation, push or merge is authorized.

Scope reviewed: Chunk 6 ([16](16-CHUNK-6-IMPLEMENTATION-PLAN.md), C6-D1–C6-D8), the initial immortal slice I-1 ([18](18-IMMORTAL-SLICE-PLAN.md), IM1–IM9), and the start of Refinement workshop I (Chunk 8) where it shares contracts ([20](20-SHARED-INTERFACES.md)). No ratified decision is reopened. One canon fact that conflicts with earlier plan text is flagged for confirmation (Q-A below).

## Summary

- **The longest chain of dependent work** is: base consolidation, then the contract step, then Chunk 6 A (the ladder), C (breakthroughs), I-1b (ascension), I-1c (calamities), and finally the acceptance campaign. Everything else can run beside it.
- **Contract-first work** lets the immortal foundation (I-1a, I-1e) and the content data start on day one after consolidation, instead of after Chunk 6.
- **Forecast:**
  - On the human working-day basis: about 25–42 working days with two implementation tracks, or 23–38 with a third bounded track. That puts completion between mid-January and mid-February 2027.
  - An agent-adjusted scenario, under the assumptions stated below, gives about 20–35 days. The bottlenecks then become native verification and owner review, not code.
- **December 31:** a foundation checkpoint is achievable without removing ratified scope. The playable slice is not.
- **Questions that block implementation now:** Q2 and the choice of base branch. Every other owner question blocks a specific later step.

## Dependencies

"Hard" means the later task cannot be accepted without the earlier one. "Contract" means it can start against a frozen contract and a test double, and needs the real system only before acceptance.

| Task | Needs | Kind | Why |
|---|---|---|---|
| **B0** Base consolidation | Owner names the base (main, or the combined candidate once accepted) | Hard | Every production change lands on it |
| **K** Contract step (1–2 days) | B0 | Hard | Freezes I1, I2, I3, I4, I5, I10, I11 and I17 with test doubles ([20](20-SHARED-INTERFACES.md#minimum-contracts-to-begin-parallel-work)) |
| Chunk 6 **A** ladder | K | Hard | — |
| Chunk 6 **P** progression store | K | Hard | Independent of A |
| Chunk 6 **B** stones and gizmo | A | Hard | Spends the generalized stock |
| Chunk 6 **C** breakthroughs, integrity, dangers | A, P; **M1** for final values | Hard (A, P); values only (M1) | The assault uses the stock and proficiency. The code can be built before M1; the tuned values cannot. |
| Chunk 6 **D** autonomy | B, C | Hard | It schedules absorption and breakthroughs |
| Chunk 6 **E** collections and activation | A | Hard | Independent of B–D |
| Chunk 6 **F** content | Wine, brewing and Relic **Defs**: K only. Converter: A. Relic use: A and the rare-aid permission (D). | Mixed | — |
| **M1** model refit | Nothing (planning, authorized now) | — | [09 §9.9](09-BALANCE-MODEL.md#next-modelling-step-planning-only-needed-before-deliverable-c-fixes-its-values) |
| **I-1a** environment foundation | K | Hard | Touches no aperture code |
| **I-1e** entrances, placement, logistics | I-1a | Hard | — |
| **I-1b** ascension | I-1a; I1, I2, I4, I5, I14 contracts. Acceptance needs real A, C and E. | Contract | It can be developed against a debug Rank 5 Peak pawn |
| **I-1c** calamity and tribulation | I-1b | Hard | Calamities happen during ascension |
| **I-1d** time and economy | I-1a; I12, I15; the immortal essence kind in I1 | Contract | Not on I-1b, except the ascension grant in the end-to-end test |
| **I-1f** death continuity | I-1a, I-1e | Hard | — |
| **I-1g** presentation | Each step | Alongside | — |
| **Campaign** and acceptance package | Everything | Hard | — |
| Chunk 8 (refinement) start | I1, I3, I4, I15, I16 and I17 frozen; Gate C catalog | Contract | Outside the I-1 forecast |

## What can begin immediately after base consolidation

Starts on day one, after the contract step:
- **Chunk 6 A and P** on track 1. P is in separate files, so it could also go to track 3.
- **I-1a**, then I-1e, on track 2.
- **Content data with no aperture code:** the green bamboo wine item, its brewing recipe, Relic Gu species Defs in their own file (track 3, or track 1 between tasks).
- **Art** (a separately authorized worker): Rank 2–5 aperture textures (16), crack overlays, immortal assets ([19.6](19-IMMORTAL-CONTENT-CATALOG.md#196-artwork-summary)).
- **Research that needs no production code:** R4, R8 and R9 domain benchmarks; R5 engine reading; R7 canon.

Can start **today, before consolidation**, because it is planning: M1, the Chunk 8 content catalog (Gate C), and the owner's answers to G1–G10.

## Concurrent work without shared-file conflicts

The source tree uses SDK-style globbing (no file lists in `ProjectGu.csproj`), so new files never conflict there. Conflicts come from a few shared files:

| Zone | Files | Tasks that touch it | Rule |
|---|---|---|---|
| **Aperture core** | `Hediff_Aperture.cs`, `Hediff_Aperture.Cultivation.cs`, `GuApertureGizmos.cs`, `Interface/ITab_Pawn_Aperture.*`, `Interface/ApertureView.cs`, `Interface/GuApertureActions.cs` | Chunk 6 A, B, C, E; I-1b (aperture destruction); the F converter | **One track owns it** (track 1). I-1b reaches it only through I1, I2 and I4, plus one agreed entry point for "destroy the mortal aperture". |
| **Custody registry** | `GuIndividualRegistry.*` (Aperture, Inventory, Return, Recovery, Lifecycle) | E (capacity), I-1b (Gu migration), I-1f (death) | Changes go through the I5 owner. E lands first; I-1b and I-1f add new partial files where possible. |
| **World save root** | `GuWorldComponent.Load.cs` (`ExposeData`) | Pacing setting (A), environment records (I-1a), progression store (P) if world-scoped | Each feature saves through its own partial file and adds **one** call in `ExposeData`. These are small, serialized merge points. |
| **Underground layer** | `Underground/GuUndergroundAddressLayer.cs`, lifecycle guards | I-1a (separate environment address pool), I-1e | Track 2 only. Agree the address pool split before I-1a. |
| **Species Defs** | `Defs/GuSpeciesDefs/GU_GuSpecies.xml` | Liquor Worm data (F), activation requirements (E) | New species go in **new files** (as `GU_StoneSkinGu.xml` already does); edits to shared entries are serialized. |
| **New areas** | New folders: progression, immortal environments, calamities, brewing Defs | P, I-1a–I-1g, F | Conflict-free |

**Safe to run concurrently:**
- track 1 (A → B/C → D/E/F) beside track 2 (I-1a → I-1e → I-1f, then I-1d);
- the content-data and test-fixture work of a third track;
- the art worker;
- research.

**Not safe:** two agents inside the aperture core at once, or two native verification runs on one machine at once (see the assumptions).

## Reusable systems

**Production (in `Source/ProjectGu`):**

| System | Reused for |
|---|---|
| `Hediff_Aperture` stock, walls, pulse nourishment (10 per hour), `TryUpgradeEssence` | Chunk 6 A, the converter (I16) |
| `AptitudeRules`, `GuCultivatorRecord`, `RankOneStage` | A, P (the per-pawn record that can hold the progression store) |
| `GuSpringCultivation`, `GuCultivationWork`, `JobDriver_GuNourishAperture` | Cultivation jobs (A–D) without a new work type |
| `GuSpringResource`, `CompGuSpiritSpring.Production` | The blessed-land spirit spring industry (I-1d) and the primeval stone economy |
| `GuFeeding` (`daysPerMeal`), `GuSustenance`, feeding furniture, `GuProvisioning` | Wine feeding (F); feeding capacity as the collection limit (E, C6-D6); husbandry research |
| `GuLureProperties`, `JobDriver_GuLureWildGu`, spring lures | Alcohol luring (F) |
| `GuRefinementProcess`, `GuRefinementRules`, `JobDriver_GuRefineMortalGu` | Chunk 8; a pattern for durable processes (I4) |
| `GuPopulationRecord`, `GuPopulationLedger`, `GuEcologyMapComponent` | Ecological populations (C6-H1, I18), blessed-land ecology |
| `GuIndividualRegistry` custody, dormancy, return and recovery | Gu identity across capacity changes, ascension and death (E, I-1b, I-1f) |
| `GuUndergroundAddressLayer`, `GuUndergroundLevelParent`, lifecycle guards, `GuPassageHauling`, `JobDriver_GuPassageHaul`, `GuIndependentSite` | Environment maps, entrances, hauling through entrances, fixed sites (I-1a, I-1e, I-1f) |
| `GuChannel`, `Command_GuAbility` | Activation with refined essence (E, F) |

Native RimWorld systems reused: brewing, time assignments, rooms and needs, mental breaks, lightning and weather, manhunter animals and incidents, hauling and stockpiles.

**Feasibility evidence** (`research/immortal-feasibility`; reimplemented, never merged):
- the environment record and ledger;
- channel entry and exit with failure injection;
- the fixed-site death branches;
- caravan tracking with the owner inside;
- the seeded generation hash;
- the S14 benchmark method and runner.

These are oracles and test designs for I-1a, I-1e and I-1f, which is why those estimates are lower than new work.

## What the estimates contain

The ranges in 16.1 and 18.8 are working days for one agent, including verification. Split by kind (indicative, in days):

| Work | Implementation | Testing | Engineering uncertainty | Integration |
|---|---:|---:|---:|---:|
| Contract step K | 1–1.5 | 0 | 0 | 0–0.5 |
| A ladder and migration | 1.5–2 | 1–2 | 0–0.5 | 0.5 |
| P progression store | 0.5–1 | 0.5–1 | 0 | 0 |
| B stones and gizmo | 1–2 | 1–1.5 | 0–0.5 | 0 |
| C breakthroughs, integrity, dangers | 2–3 | 2–3 | 1–1.5 (M1 values, persistent sessions with native needs) | 0–0.5 |
| D autonomy | 1–1.5 | 1–2 | 0–0.5 | 0 |
| E collections and activation | 1–1.5 | 1–2 (includes the T4 collection measurement) | 0–0.5 | 0 |
| F content | 2–3.5 | 1–2 | 0.5–1 (brewing chain across DLCs) | 0.5 (art) |
| I-1a environment | 2–3 | 1.5–2 | 0.5–1 (reimplementing probe semantics) | 0 |
| I-1b ascension | 2.5–4 | 1.5–2.5 | 0.5–1 | 0.5 (aperture entry point) |
| I-1c calamity and tribulation | 2–3.5 | 1.5–2.5 | 0.5–1 | 0 |
| I-1d time and economy | 2–3 | 2–3 (idempotent settlement) | 1–2 (settlement rules) | 0 |
| I-1e entrances and placement | 2–3 | 1.5–2 | 0.5–1 (new combinations of proven parts) | 0 |
| I-1f death continuity | 1–2 | 1–2 | 0 | 0 |
| I-1g presentation | 1.5–2 | 0.5–1 | 0 | 0 |
| Campaign and acceptance package | 0 | 3–4 | 0 | 1–2 |
| **Total (50–84)** | **23–36.5** | **20–32.5** | **4.5–10.5** | **2.5–4.5** |

Roughly 45 % is implementation, 40 % testing, 10 % uncertainty and 5 % integration.

## Additional bounded workers

With two principal tracks, adding workers helps where the work is independent of the chain of dependent tasks:

| Worker | Gain | Cost or limit | Recommendation |
|---|---|---|---|
| **Art worker** (vanilla-art skill V2) | Removes art from the end of F and I-1g; fully parallel, no code conflicts | Owner art review | **Yes** |
| **Content and test-fixture track** (Defs, brewing chain, Relic Gu, calamity Defs, verification fixtures) | Takes D, E, F content, I-1f and fixtures off the two main tracks. The chain shrinks from 25–42 to about 23–38 days. | Shares the native lock; adds integration work | **Yes, if Q2 allows a third track** |
| **Research worker** (R1–R10, M1) | Answers performance and husbandry questions before they block; M1 before C | R1 and R2 need native runs and compete for the lock | Yes, for domain research (M1, R4, R5, R7, R8, R9). Native probes only off-peak. |
| A second agent in the aperture core | None | File conflicts | No |
| More implementation tracks beyond three | Little: the chain A → C → I-1b → I-1c → campaign does not shrink | Integration overhead of roughly 10–15 % per extra track | No |

## Assumptions behind the forecast

**Human working days are not agent throughput.** The estimates were written as one focused working day of an experienced developer. For agent-assisted work:
1. **Implementation compresses.** Code authoring and stub tests may run about twice as fast. This is assumed from this project's general experience, **not measured**. A bounded calibration against the git history of past slices would replace the assumption with data.
2. **Native verification does not compress much.** RimWorld runs one instance per machine at a time; acceptance runs take lock priority; fresh-process save and load cycles take real minutes. Testing is about 40 % of the work, assumed here at 0.8× of the human estimate.
3. **Uncertainty and integration do not compress.** Engineering unknowns resolve at the speed of evidence.
4. **Owner review is on the path.** Four checkpoints (foundation, ladder, ascension, slice) at 1–2 days of turnaround each add 4–8 days.
5. **Calendar:**
   - authorization around December 16;
   - working days exclude weekends and December 25 and January 1;
   - owner availability over the holidays is unknown.
6. **No major rework** is assumed at the low end; the high end includes one failed acceptance cycle.

**Scenarios** (each states its assumptions):

| Scenario | Basis | Path length | Completion of Chunk 6 and I-1 |
|---|---|---|---|
| One agent, serial | Human days | 50–84 | about February 25 to April 14, 2027 |
| Two tracks | Human days; load and chain about equal | 25–42 | about January 21 to February 15 |
| Two tracks plus content, art and research workers | Human days; the chain of dependent tasks | 23–38 | about January 19 to February 9 |
| The same, agent-adjusted | Implementation ×0.5, testing ×0.8, rest ×1, plus 4–8 days of review | 20–35 | about January 14 to February 4 |

Dates count working days from December 16 (10 working days reach December 30, 11 reach December 31).

The agent-adjusted row is a planning assumption, not a commitment.

> **Update after Q2 (review R7).** These forecasts are not yet calibrated to measured agent throughput or native verification time. From the first production week, every native run is logged ([25.6](25-PRODUCTION-HANDOFFS.md#256-native-verification-allocation)) and the forecast is revised from those measurements. The checkpoint below now also aims for a blessed-land placement and retraction demonstration where achievable ([25.8](25-PRODUCTION-HANDOFFS.md#258-checkpoints)). G1–G10 stay stage-specific decisions; none blocks the environment foundation (R8).

## December 31 foundation checkpoint (no ratified scope removed)

About 10–11 working days from authorization:

| Item | Evidence at the checkpoint |
|---|---|
| Base consolidated; contracts I1–I5, I10, I11 and I17 frozen, with test doubles | Contract document and compiled interfaces; stub tests |
| Chunk 6 **A**: Ranks 1–5 ladder, pacing presets, schema 2 migration with nothing trimmed | T3: fresh-process load of disposable copies of genuine older saves, with conservation |
| Chunk 6 **P**: progression store with cultivation proficiency | T3 persistence; profiler sample showing no per-tick scan |
| **I-1a**: environment record, three representation states, allowance of two, address pool, remote viewing of a loaded land | T3 on the loaded path |
| **M1** model refit and the **Chunk 8 content catalog** draft | Planning documents |
| Art: Rank 2–5 aperture textures submitted for review | Rendered sheets |
| Stretch: Chunk 6 B (stones and gizmo) and the wine and Relic Gu Defs | T2/T3 if reached |

This is a development checkpoint, not a release or acceptance candidate. It needs Q2, the base branch, authorization for native verification, and permission to use disposable copies of the owner's saves.

## Owner questions and when they block

| # | Question | Blocks | When |
|---|---|---|---|
| **Q2** | Delivery path: serial or parallel, and how many implementation workers | All production work | **Now** |
| **Base** | Which base branch: `main`, or the combined candidate once accepted | B0 | **Now** |
| **Native and saves** | Authorization for native verification runs, and permission to use disposable copies of genuine saves for migration tests | A's T3 verification and the foundation checkpoint | Week 1 |
| **Q-A** | **Liquor Worm beyond Rank 1.** Canon says it is "useless to a Rank two or Rank three Gu Master" [C·V 43, 44]. The earlier plan proposed every rank, so the plan now applies C6-D1 as a Rank 1 converter, with higher ranks for later converters. Confirm. | F converter data | Week 2–3; default is canon |
| **Q-B** | **Balance trade-off**, only if M1 cannot meet both: the P3 wealthy B-grade 2–4 year target or the P4 Rank 2→3 barrier strength ([09 §9.9](09-BALANCE-MODEL.md#99-chunk-6-final-decisions-the-liquor-worm-recalibration)) | C's tuned values | Before C is tuned (week 2) |
| G2, G1, G10 | Human qi contributors now; grade levers; what cultivation loss leaves | I-1b | Before I-1b |
| G4, G8 | Calamity content; first Dao mark consumer | I-1c | Before I-1c |
| G3, G5, G6 | Time ratios; immortal essence consumer; industry | I-1d | Before I-1d |
| G7, G9 | Ownership after death; discovery of remote deaths | I-1f | Before I-1f |
| Art | Acceptance of Rank 2–5 and immortal art | F and I-1g integration | Late |

**Nothing blocks I-1a, I-1e, A, P, B or E** beyond Q2, the base branch and native authorization.

## The ten outstanding immortal implementation questions

From [18.4](18-IMMORTAL-SLICE-PLAN.md#184-gameplay-decisions-still-open). The plan proceeds with each recommendation unless the owner decides otherwise.

| # | Question | Needed by | Recommendation |
|---|---|---|---|
| G1 | What separates low-, medium- and high-grade lands: size, time ratio, essence rate, resource richness? | I-1b | All four scale with grade. Time ratio and essence rate are the strongest levers; size stays within the map budget. |
| G2 | Which human qi contributors count **now**, when attainment, soul, luck and Wisdom do not exist yet? | I-1b | Aptitude %, cultivation proficiency (now in the progression store), essence quality, bodily cultivation (S0/S1), age and experience. The others as provider hooks contributing zero until their systems exist. |
| G3 | Time ratios per grade (canon unverified, CR56) | I-1d | Provisional ratios with a setting; calibrate in the model |
| G4 | Calamity content: which beast calamity and which environmental tribulation | I-1c | A beast tide drawn by the qi (native animals, manhunter-style, scaled by qi drawn) and a lightning tribulation (native lightning precedent), pending CR54 |
| G5 | The first immortal essence consumer: canon-grounded, not a universal improvement ability | I-1d | Powering mortal Gu and abilities with immortal essence at high efficiency (MC8) [C?, CR53]; a second consumer only if canon supports one |
| G6 | Industry: which production | I-1d | A blessed-land spirit spring producing primeval stones (reuses `GuSpringResource`; feeds the Chunk 6 stone economy). Moon Orchids and Moonlight Gu are not granted with it; they follow the ratified ecology rules (review R4). |
| G7 | Ownership after death: ownerless sealed land, heir, or faction claim | I-1f | Ownerless and sealed; a colony heir may claim it when present (claiming rules in I-3) |
| G8 | The first Dao mark consumer | I-1c | The productive potential of the land's resource on the matching path [C?, CR55] |
| G9 | Discovery rules for remote deaths | I-1f | A colony immortal or witnessed death reveals the site; otherwise no location is revealed (a rumour or quest hook later) |
| G10 | Permanent cultivation loss: what the survivor becomes | I-1b | The aperture is destroyed, the pawn lives as a mortal without an aperture, and its Gu are lost or escape by event |
