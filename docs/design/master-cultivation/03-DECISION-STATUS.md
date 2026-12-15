# 3. Ratified, provisional and unresolved decisions

Part of the [Master Cultivation Design Specification](README.md). This file **adds no decisions**. It sorts existing ones by how settled they are, for this design. The authoritative source remains the [decision register](../../DECISIONS.md). If this summary and the register ever disagree, the register wins.

**Amendment 1 (2026-12-14).** Section 3.2a records the independent review's directions. They are **review directions, not ratified decisions**: none is entered in `docs/DECISIONS.md` until the owner confirms it.

**Owner decisions of 2026-12-14.** Q8 (cultivation pacing) is decided as [P3](../../DECISIONS.md#progression), and "respect the player's time" is ratified as standing principle [S25](../../DECISIONS.md#strategy-and-process). Both are in section 3.1.

**Chunk 6 ratification (2026-12-14).** Q1, Q3, Q4, Q5, Q6, Q7 and Q10 are decided as [MC1–MC8](../../DECISIONS.md#mortal-cultivation-chunk-6-ratification), and Q8 was ratified again. They supersede conflicting questionnaire recommendations. **Immortal ratification (2026-12-14):** Q11–Q17, Q36 and Q37 are decided as [IM1–IM9](../../DECISIONS.md#immortal-cultivation-initial-slice-ratification). **Priority 0 still open: Q2 only** (delivery path, parallel or serial), which the [revised forecast](18-IMMORTAL-SLICE-PLAN.md#188-revised-delivery-forecast) now frames. The recalculated model for Q8 is in [09 §9.7](09-BALANCE-MODEL.md#97-q8-recalibration-accelerated-default-pacing).

**Consolidated ratification (2026-12-14, S30). The master design phase is closed.** Every question in 3.3 is now decided: the remaining rows (Q9, Q18–Q35, Q38, Q39) and G1–G10 are recorded in [Master cultivation: consolidated ratification](../../DECISIONS.md#master-cultivation-consolidated-ratification), together with the standing doctrines S31 (observer-oriented simulation, which revises Q28) and S32 (visual completion), and the Q40 catalog acceptance (S33). Provisional numbers in 3.2 stay provisional until modelling and playtesting. Future decisions address concrete gameplay, content, engineering evidence and acceptance.

## 3.1 Ratified: binding on this design

| Area | Decision | Consequence for the design |
|---|---|---|
| Process | S2 gameplay-first; S6 slices, chunks and patches; S7 risk tiers | Every proposed system names a consumer and a tier. Chunks bundle content. |
| Target | S3 December 31 immortal vertical slice; S4 two tracks; S5 foundational gameplay keeps its depth | Critical path in [plan](05-IMMORTAL-DELIVERY-PLAN.md). Track A work is not hollowed out. |
| Immortal platform | S11 always-loaded is experimental only; S14 L1 and L3 pass, L2 and L4 partial | First blessed land uses strategy A, labelled experimental. |
| Dependencies | D1 five DLCs canonical; D2 mandatory DLCs only with a requirement; D4 Education and VEF optional only | Variant humans may justify Biotech (Q31). Education is integration, never foundation. |
| Progression | P1 Project GU owns attainment and proficiency; rank, aptitude, proficiency, attainment and research are separate | No universal experience bar. |
| Progression | P2 attainment only with a concrete consumer | Attainment arrives with Chunk 8 at the earliest. |
| Progression | **P3 cultivation pacing (Q8), 2026-12-14:** accelerated default, custom settings, optional slower canon-inspired preset; targets A-grade about 1–2 years and wealthy B-grade about 2–4 years to Rank 5 Peak; growing C/D limits without ceilings; aptitude primary; wealth, preparation, proficiency, aids and opportunities meaningful; passive replenishment insufficient; one rule set for player and NPC | Chunk 6 balance follows the [Q8 recalibration](09-BALANCE-MODEL.md#97-q8-recalibration-accelerated-default-pacing). Numbers remain provisional until playtesting. |
| Cultivation | **MC1–MC8 Chunk 6 ratification, 2026-12-14:** cultivation ladder scope; circumstance-driven breakthroughs and continuous aptitude barriers; mixed-quality essence; physical stone absorption with permissions and reserves; no Gu slot limit; Cultivate schedule and permissions; Gu rank requirements per species and method | [Implementation plan](16-CHUNK-6-IMPLEMENTATION-PLAN.md), [content catalog](15-CHUNK-6-CONTENT-CATALOG.md), [Codex handoff](17-CODEX-HANDOFF-CHUNK-6.md) (draft). Implementation is still unauthorized. |
| Chunk 6 | **C6-D1–C6-D8 implementation decisions, 2026-12-14:** Liquor Worm conversion, alcohol, progression store, pacing migration, breakthrough duration, Gu capacity, Relic Gu, dangers; C6-H1 husbandry (future); S27 functional significance | [Chunk 6 plan 16.3](16-CHUNK-6-IMPLEMENTATION-PLAN.md#163-implementation-decisions-resolved), [critical-path review](23-CRITICAL-PATH-REVIEW.md). All eight Chunk 6 decisions are resolved. Implementation is still subject to Q2. |
| Immortal | **IM1–IM9 immortal ratification, 2026-12-14:** ascension process and three qi; failure consequences; scalability states and allowance; hybrid internal time; immortal essence and industry; dropped-land continuity; Gu migration; calamities and tribulations; placement, entry and retraction | [Immortal slice plan](18-IMMORTAL-SLICE-PLAN.md), [content catalog](19-IMMORTAL-CONTENT-CATALOG.md), [shared interfaces](20-SHARED-INTERFACES.md). Implementation is still unauthorized. |
| Principle | **S25 respect the player's time, 2026-12-14:** difficulty from decisions, resources, preparation, risk and competition, not waiting or micromanagement; routine activities autonomous where appropriate | Applies to every chunk: cultivation, refinement, resource production, education, Gu management, immortal environments. See [register](01-DESIGN-REGISTER.md#standing-design-principles). |
| Society | C1 Society Core owns permission; Project GU owns custody; theft stays possible | Default-allow seams; no institutional system in Project GU. |
| Activity | PA-1 three work types kept for now; new types need demonstrated need and approval | Refinement and husbandry stay candidates (Q24). |
| Activity | PA-2 six activity classes; PA-3 six qualification dimensions; PA-5 authority split; PA-6 return policies | Gating via read-only predicates with reasons. |
| Activity | PA-7 Cultivate schedule, introduced with meaningful cultivation gameplay | Chunk 6 is that moment (Q7). |
| Activity | PA-8 personal and bill-based refinement; allegiance distinct from recipe refinement | Built into IV.3 and IV.8. |
| Activity | PA-9 one bounded native proof of qualification gating, when a consumer appears | Chunk 8 recipe gating is the natural proof. |
| Refinement | R1 hybrid refinement; industrial scale is required | Personal method needs no furniture; stations give advantages. |
| Refinement | R2 multiple independent recipes and methods per species | `GuRecipeDef` with several methods. |
| Refinement | R3 personal knowledge, physical carriers, transcription, independent progression framework, optional education | Knowledge store and manuals (Chunk 8). |
| Knowledge | B21 specialized methods: foundational research + personal manual study + colony research + conditions; research survives manual loss | Reusable pattern for all specialized methods. |
| Ecology | B1, B4, B5, B11, B14, B22–B25 | Managed production rules carry forward to new species. |
| Presentation | B32 observable gameplay; B31 essence display with future rank work | Breakthroughs, ascension and tribulations must be visible. Chunk 6 delivers B31. |
| Death | Vision: death has consequences, not erasure; RFC-0005 §6 approved rows | Immortal death needs dropped-land handling **within I-1, at minimum** (amended per review; see 3.2a). |
| Environments | Vision and RFC-0006 §8: hybrid environments; native rate while visited, acceleration while outside | Time flow option 2 in I-2. |

## 3.2 Provisional: approved direction, open numbers or details

| Item | What is settled | What is provisional |
|---|---|---|
| Rank 1 balance | The model | 24/80/224 wall requirements, 10 units per hour, 1/2/4/8 quality weights |
| Aptitude | Grades and that grade never hard-caps rank | 2/4/6/8 recovery per hour; population distribution |
| R3 progression | Knowledge, proficiency and attainment are distinct | **How each advances** (explicitly unresolved in the assignment) |
| PA-4 | Name-keyed layout restoration (direction) | Implementation needs a proposal and estimate |
| PA-7 | Cultivate schedule (direction) | When and how, and missing-Def behaviour |
| B27 | Altar mechanics | Quantities, range, service capacity |
| S15 | Nourishment balance | Until gameplay testing |
| Host death | RFC-0005 §6 approved rows | Dying-cultivator destruction curve (15/35/80 %) is preliminary |
| Blessed Land Roots | RFC-0006 §9 direction | Initial 50 % chance |
| Twenty-year campaign | Owner direction; pacing presets and targets decided (P3) | Calibrated numbers: Rank 1 walls ×7.25, *k* = 2.8, canon preset ×17, and every [A] mechanic in [§9.7](09-BALANCE-MODEL.md#97-q8-recalibration-accelerated-default-pacing) |

## 3.2a Independent review directions (Amendment 1): provisionally accepted, not yet ratified

| Direction | Consequence for the design |
|---|---|
| The master specification is provisionally accepted as a planning foundation; implementation remains unauthorized | Documents and sequence preserved; amended in place with markers |
| The cultivation ladder remains the preferred Chunk 6 | Q1 recommendation unchanged |
| Refinement workshop I alongside immortal development is the preferred provisional direction, pending resources and integration planning | Q2 amended; integration plan in [05 §5.2](05-IMMORTAL-DELIVERY-PLAN.md#52-schedule-to-december-31-inference) |
| Minimum dropped-land continuity stays in immortal development; death must not erase the land or be prevented arbitrarily | Q16 amended; I-1 fallback no longer defers death handling |
| The ascension calamity and tribulation belong to I-1 and are distinct from recurring tribulations | Q36 added; I-1 scope grows |
| The per-rank multiplier is not ratified; a mathematical balance model is required | [Balance model](09-BALANCE-MODEL.md); Q8 amended, then **decided by the owner (P3)**: the 37-fold Rank 1 increase is not adopted |
| Comprehensive future designs for Luck, Wisdom, soul, attainment, education and resource industries are preserved | "Eventual scope" notes in the [register](01-DESIGN-REGISTER.md) |
| A concrete Gu and resource content catalog precedes Refinement workshop I | Gate C in the [sequence](04-CHUNKS-AND-CHUNK-6.md#42-proposed-sequence) |
| Canon corrections 1–10 | Applied per the [amendment report](11-AMENDMENT-1.md) |

## 3.3 Unresolved: needs owner deliberation

Each row links to the [questionnaire](08-OWNER-QUESTIONNAIRE.md). Rows marked **(amended)** have a revised version in [Questionnaire Amendment 1](12-QUESTIONNAIRE-AMENDMENT-1.md); rows Q36–Q40 exist only there. Priority 0 blocks Chunk 6 or the December slice. Priority 1 blocks the next chunk. Priority 2 can wait.

| ID | Question | Priority | Blocks |
|---|---|---|---|
| Q1 | Chunk 6 scope **(DECIDED 2026-12-14, MC1)** | P0 | — |
| Q2 | Delivery path to December 31 (parallel or serial) **(amended)** **(DECIDED 2026-12-14, S28)** | P0 | Schedule |
| Q3 | Major breakthrough risk and Relic Gu **(amended; DECIDED 2026-12-14, MC2)** | P0 | — |
| Q4 | Mixed-rank essence after a major breakthrough **(amended; DECIDED 2026-12-14, MC3; CR2 check pending)** | P0 | — |
| Q5 | Primeval stone absorption rate and limits **(DECIDED 2026-12-14, MC4; rates by calibration)** | P0 | — |
| Q6 | Mortal aperture Gu capacity policy **(DECIDED 2026-12-14, MC5)** | P0 | — |
| Q7 | Cultivate schedule and autonomy in Chunk 6 **(DECIDED 2026-12-14, MC6)** | P0 | — |
| Q8 | Cultivation pace and calibration, including the Rank 1 re-base **(amended; DECIDED 2026-12-14 as P3)** | P0 | Chunk 6 balance: final numbers by modelling and playtesting |
| Q9 | Vital Gu timing and refinement-failure protection **(amended)** **(DECIDED 2026-12-14, S30)** | P1 | Chunk 8 |
| Q10 | Gu above one's rank: per-species and per-method requirements, no universal ban **(amended; DECIDED 2026-12-14, MC8)** | P0 | — |
| Q11 | Ascension preconditions and the qi model **(DECIDED 2026-12-14, IM1)** | P0 | — |
| Q12 | Ascension failure **(DECIDED 2026-12-14, IM2)** | P0 | — |
| Q13 | Cap on loaded blessed lands **(DECIDED 2026-12-14, IM3)** | P0 | — |
| Q14 | Time flow in the first slice **(DECIDED 2026-12-14, IM4)** | P0 | — |
| Q15 | Immortal essence sources, including periodic generation **(amended)** **(DECIDED 2026-12-14, IM5)** | P0 | — |
| Q16 | Minimum dropped-land continuity in I-1 **(amended)** **(DECIDED 2026-12-14, IM6)** | P0 | — |
| Q17 | Mortal Gu after ascension **(DECIDED 2026-12-14, IM7)** | P0 | — |
| Q18 | Land spirit: none for a living immortal pending CR30 **(amended)** **(DECIDED 2026-12-14, S30)** | P1 | I-3 |
| Q19–Q27 | Recipe knowledge, failure, proficiency, attainment, facilities, industrial labour, work type, transcription, education-mod timing **(DECIDED 2026-12-14, S30)** | P1 | Chunk 8 |
| Q28–Q35 | NPC cultivators, alignment, lifespan **(Q30 amended)**, variant humans and Biotech, formations, luck visibility, Heaven's Will, reserved spoiler topics **(DECIDED 2026-12-14, S30)** (Q28 revised, S31; Q35 as bounded foresight research) | P2 | Later chunks |
| Q36 | Ascension calamity and tribulation in I-1 **(new)** **(DECIDED 2026-12-14, IM8)** | P0 | — |
| Q37 | Immortal aperture placement, ownership, entry and retraction **(new)** **(DECIDED 2026-12-14, IM9)** | P0 | — |
| Q38 | Attainment model: paths and disciplines such as flying **(new)** **(DECIDED 2026-12-14, S30)** | P1 | Chunk 8, 10 |
| Q39 | Where Dao marks are stored, so mortals are not excluded **(new)** **(DECIDED 2026-12-14, S30)** | P1 | I-2 design |
| Q40 | Scope of the Gu and resource content catalog **(new)** **(DECIDED 2026-12-14, S29: Expanded A)** | P1 | — |

Also open from earlier records and still relevant: RFC-0005 §9 items 2–7 (refinement contest, bonds after death, capacity, species customization, NPC generation, ascension) and RFC-0006 §7 items 1–6. Q3–Q6, Q11–Q17 and Q28 together resolve most of them.
