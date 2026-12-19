# Project GU — Master Cultivation Design Specification

**Current status (2026-12-14): RATIFIED; the master design phase is closed ([S30](../../DECISIONS.md#strategy-and-process)).** All 40 questions, C6-D1–C6-D8 and G1–G10 are decided ([consolidated ratification](../../DECISIONS.md#master-cultivation-consolidated-ratification)); standing doctrines S31 (observer-oriented simulation) and S32 (visual completion) apply to every deliverable; the Q40 [content catalog](content-catalog/00-README.md) is accepted with [amendments](content-catalog/08-AMENDMENTS.md) (S33). Production follows [file 25](25-PRODUCTION-HANDOFFS.md). The status line below is the historical record of how this specification began.

**Status:** PROPOSED, 2026-12-14; **provisionally accepted as a planning foundation by the independent review, and amended (Amendment 1, same day)**. Prepared for owner and ChatGPT review. **This specification authorizes no implementation.** Ratified decisions stay in the [decision register](../../DECISIONS.md). Nothing here becomes a decision until the owner confirms it there.

**Scope of this work:** design, research, architecture and dependency planning only. No production code or Defs were changed. No native game was run, nothing was installed, pushed or merged, and no other agent was mobilized. The work lives on the local branch `research/master-cultivation-design`, created from the combined candidate's harness head `f945666`. The installed combined candidate is untouched.

**Evidence base:** the decision register (through S24 and PA-1 to PA-9), owner direction, project vision, architecture, roadmap, RFC-0005, RFC-0006, the immortal feasibility gate and its results (S14), the pawn activity architecture, the Rank 1 and aptitude specifications, the mod portfolio, and the current `Defs/` and `Source/` (for example `GuRefinementRules`, `Hediff_Aperture`, `GuCultivatorRecord` and the species Defs). Canon claims come from my knowledge of *Reverend Insanity*. They are labelled by confidence, and uncertain ones are listed for [research](07-CANON-RESEARCH.md).

## Contents

| # | Output (assignment §6) | File |
|---|---|---|
| 1 | Master cultivation design register | [01-DESIGN-REGISTER.md](01-DESIGN-REGISTER.md) |
| 2 | System relationship and dependency map | [02-DEPENDENCIES-AND-COVERAGE.md §2.1](02-DEPENDENCIES-AND-COVERAGE.md#21-dependency-map) |
| 3 | Existing implementation coverage | [02-DEPENDENCIES-AND-COVERAGE.md §2.3](02-DEPENDENCIES-AND-COVERAGE.md#23-implementation-coverage) |
| 4 | Ratified, provisional and unresolved decisions | [03-DECISION-STATUS.md](03-DECISION-STATUS.md) |
| 5 | Sequence of playable chunks | [04-CHUNKS-AND-CHUNK-6.md §4.2](04-CHUNKS-AND-CHUNK-6.md#42-proposed-sequence) |
| 6 | Chunk 6 recommendation | [04-CHUNKS-AND-CHUNK-6.md §4.3](04-CHUNKS-AND-CHUNK-6.md#43-chunk-6-recommendation-the-cultivation-ladder) |
| 7 | Immortal cultivation delivery plan | [05-IMMORTAL-DELIVERY-PLAN.md](05-IMMORTAL-DELIVERY-PLAN.md) |
| 8 | Owner deliberation questionnaire | [08-OWNER-QUESTIONNAIRE.md](08-OWNER-QUESTIONNAIRE.md) · **editable Word: [OWNER-QUESTIONNAIRE.docx](OWNER-QUESTIONNAIRE.docx)** (originals, preserved) · encoding-corrected copies: [08-OWNER-QUESTIONNAIRE-CORRECTED.md](08-OWNER-QUESTIONNAIRE-CORRECTED.md) · [OWNER-QUESTIONNAIRE-CORRECTED.docx](OWNER-QUESTIONNAIRE-CORRECTED.docx) |
| 9 | Architectural and performance risks | [06-RISKS.md](06-RISKS.md) |
| 10 | Canon research questions | [07-CANON-RESEARCH.md](07-CANON-RESEARCH.md) |
| A1 | **Amendment 1 report** (independent review) | [11-AMENDMENT-1.md](11-AMENDMENT-1.md) |
| A1 | Cultivation balance model and generated results | [09-BALANCE-MODEL.md](09-BALANCE-MODEL.md) · [10-BALANCE-MODEL-RESULTS.md](10-BALANCE-MODEL-RESULTS.md) · script [`tools/balance-model.js`](tools/balance-model.js) |
| Q8 | **Q8 recalibration** after the owner's pacing decision (P3): method and findings, generated results | [09 §9.7](09-BALANCE-MODEL.md#97-q8-recalibration-accelerated-default-pacing) · [13-Q8-RECALIBRATION-RESULTS.md](13-Q8-RECALIBRATION-RESULTS.md) (`node balance-model.js q8`) |
| Q3 | **Q3 breakthrough model** after the Chunk 6 ratification (MC2): method and findings, generated results | [09 §9.8](09-BALANCE-MODEL.md#98-q3-circumstance-driven-breakthroughs) · [14-Q3-BREAKTHROUGH-RESULTS.md](14-Q3-BREAKTHROUGH-RESULTS.md) (`node balance-model.js q3`) |
| C6 | **Chunk 6 content catalog** (aids, acquisition, dependencies, artwork) | [15-CHUNK-6-CONTENT-CATALOG.md](15-CHUNK-6-CONTENT-CATALOG.md) |
| C6 | **Chunk 6 implementation plan** (deliverables, resolved decisions C6-D1–C6-D8, migrations, verification, interfaces) | [16-CHUNK-6-IMPLEMENTATION-PLAN.md](16-CHUNK-6-IMPLEMENTATION-PLAN.md) |
| C6 | **Codex implementation handoff** (draft; not to be sent before authorization) | [17-CODEX-HANDOFF-CHUNK-6.md](17-CODEX-HANDOFF-CHUNK-6.md) |
| IM | **Initial immortal slice plan** (scope, feasibility reconciliation, engineering problems, open gameplay decisions, sequence, verification, research, forecast) | [18-IMMORTAL-SLICE-PLAN.md](18-IMMORTAL-SLICE-PLAN.md) |
| IM | **Immortal content catalog** (ascension, calamities, essence, industry, entrances, artwork) | [19-IMMORTAL-CONTENT-CATALOG.md](19-IMMORTAL-CONTENT-CATALOG.md) |
| IM | **Shared interfaces** (Chunk 6, immortal slice, refinement) | [20-SHARED-INTERFACES.md](20-SHARED-INTERFACES.md) |
| S26 | **"Prove the Floor"** engineering methodology for hard scalability problems (future capability; no campaign authorized) | [21-PROVE-THE-FLOOR.md](21-PROVE-THE-FLOOR.md) |
| C6 | **Chunk 6 balance results after the final decisions** (generated; Liquor Worm recalibration; criteria not yet met are listed) | [22-C6-BALANCE-RESULTS.md](22-C6-BALANCE-RESULTS.md) |
| V2 | **Cultivation model v2 results** (generated; corrected methodology and accounting before M1, review R1) | [24-MODEL-V2-RESULTS.md](24-MODEL-V2-RESULTS.md) |
| AR | **Ascension long-term requirements** (deferred redesign, ABC-9; not for implementation in the correction batch) | [27-ASCENSION-LONG-TERM-REQUIREMENTS.md](27-ASCENSION-LONG-TERM-REQUIREMENTS.md) |
| PH | **Production handoffs after Q2** (production base gate, contract freeze by consumer, Track A and Track B assignments, launch, native allocation, checkpoints) | [25-PRODUCTION-HANDOFFS.md](25-PRODUCTION-HANDOFFS.md) |
| CP | **Critical-path review** (dependencies, parallel work, file conflicts, reuse, effort breakdown, extra workers, December 31 foundation checkpoint, blocking questions, the ten immortal questions) | [23-CRITICAL-PATH-REVIEW.md](23-CRITICAL-PATH-REVIEW.md) |
| A1 | Questionnaire Amendment 1 (revised and new questions; the original is preserved) | [12-QUESTIONNAIRE-AMENDMENT-1.md](12-QUESTIONNAIRE-AMENDMENT-1.md) · **editable Word: [OWNER-QUESTIONNAIRE-AMENDMENT-1.docx](OWNER-QUESTIONNAIRE-AMENDMENT-1.docx)** |

The questionnaire's Markdown and Word versions are generated from one source in [`tools/`](tools/). Answer in the Word file. Regenerating would overwrite written answers. **Known defect (found in Amendment 1):** the original questionnaire files show "â€”" where a dash belongs in headings and the title, because `tools/build.js` was saved with a double encoding. The text is otherwise intact. They are left unchanged because they may hold answers. **Encoding-corrected copies** with identical content, proper punctuation and working links are [08-OWNER-QUESTIONNAIRE-CORRECTED.md](08-OWNER-QUESTIONNAIRE-CORRECTED.md) and [OWNER-QUESTIONNAIRE-CORRECTED.docx](OWNER-QUESTIONNAIRE-CORRECTED.docx). The amendment files are clean.

## Executive summary

**Owner decisions of 2026-12-14.** Q8 is decided ([P3](../../DECISIONS.md#progression)): an accelerated default pacing preset, custom settings and an optional slower canon-inspired preset, targeting about 1–2 years for an exceptional A-grade and 2–4 years for a wealthy B-grade to reach Rank 5 Peak. The recalibrated model meets every requirement with Rank 1 walls ×7.25 and *k* = 2.8 ([§9.7](09-BALANCE-MODEL.md#97-q8-recalibration-accelerated-default-pacing)). "Respect the player's time" is now a project-wide [standing principle](01-DESIGN-REGISTER.md#standing-design-principles) (S25).

**Chunk 6 ratification (2026-12-14).** The owner ratified Q1, Q3–Q8 and Q10 ([MC1–MC8](../../DECISIONS.md#mortal-cultivation-chunk-6-ratification)). Breakthroughs are circumstance-driven assaults with continuous aptitude barriers. The recalculated model meets every target and tendency with Rank 1 walls ×4 and *k* = 3.5 ([§9.8](09-BALANCE-MODEL.md#98-q3-circumstance-driven-breakthroughs)). The [content catalog](15-CHUNK-6-CONTENT-CATALOG.md), [implementation plan](16-CHUNK-6-IMPLEMENTATION-PLAN.md) and draft [Codex handoff](17-CODEX-HANDOFF-CHUNK-6.md) follow. **Completing Chunk 6 and then I-1 by December 31 is unlikely** with one implementation agent ([16.2](16-CHUNK-6-IMPLEMENTATION-PLAN.md#162-effect-on-the-december-31-target-s3)). 

**Immortal ratification (2026-12-14).** The owner ratified Q11–Q17, Q36 and Q37 ([IM1–IM9](../../DECISIONS.md#immortal-cultivation-initial-slice-ratification)). The [initial immortal slice plan](18-IMMORTAL-SLICE-PLAN.md) reconciles them with the feasibility evidence: the proven loaded path carries ownership, entry, travel and death continuity, while unloading developed lands, exact identity after restoration and populated-land performance remain open research. **The ratified slice cannot be completed by December 31.** The forecast is late January to late February 2027 with two implementation agents, or late February to mid-April with one ([18.8](18-IMMORTAL-SLICE-PLAN.md#188-revised-delivery-forecast)). Nothing ratified has been removed. Priority 0 still open: **Q2 only.**

**Chunk 6 implementation decisions (2026-12-14).** All eight are resolved ([C6-D1–C6-D8](../../DECISIONS.md#mortal-cultivation-chunk-6-implementation-decisions)).
- **Liquor Worm (balance model, c6 mode).** Modelled by its canon conversion (4:1, Rank 1 only), it makes Rank 1 1.33× faster for a stone-supplied C-grade. Removing the old assistance bonus leaves the wealthy B-grade at 6.0 years against the 2–4 year target, with the cause and the next modelling step in [09 §9.9](09-BALANCE-MODEL.md#99-chunk-6-final-decisions-the-liquor-worm-recalibration).
- **Critical path.** The [critical-path review](23-CRITICAL-PATH-REVIEW.md) replaces the earlier forecast: about January 19 to February 15, 2027 with two or three tracks on the human working-day basis. December 31 becomes a foundation checkpoint with no ratified scope removed.

**Where the project stands.** The accepted base is strong where the engineering was hardest:
- Gu identity and custody;
- feeding;
- wild and regional ecology;
- spring production and managed Moonlight propagation;
- underground levels;
- a feasibility probe that proved loaded immortal lands and dropped-land continuity (S14).

It is thin in **progression** and **conflict**:
- only Rank 1 exists;
- there is no recipe refinement, knowledge, proficiency or attainment;
- no NPC cultivator can fight with Gu.

The next chunks should turn the existing foundations into visible progression, not add new foundations.

**Recommendations.**
1. **Chunk 6: the cultivation ladder.** It covers Ranks 1–5 with observable major breakthroughs, primeval stone absorption, the ratified essence display (B31) and the ratified Cultivate schedule (PA-7). It is the only missing mortal dependency of ascension, and every later consumer of rank (refinement, NPCs, Gu capacity) benefits from settling rank first. [Details and alternatives](04-CHUNKS-AND-CHUNK-6.md#43-chunk-6-recommendation-the-cultivation-ladder).
2. **Chunk 7 (I-1): ascension and the first blessed land.** This meets the remaining December 31 objectives: ascension, immortal essence, associated immortal apertures, land generation, entry, exit, persistence and one production. It is built on the probe's proven loaded path, labelled experimental (S11), and the probe is reimplemented, not merged. [Plan](05-IMMORTAL-DELIVERY-PLAN.md#53-phase-i-1-chunk-7-ascension-and-the-first-blessed-land).
3. **Chunk 8: Refinement workshop I.** This realizes R1–R3: recipes with several methods, personal and station refinement, manuals and personal knowledge, proficiency, and the PA-9 gating proof. It runs **in parallel with I-1 if you approve a second worker**, otherwise in early January. Either way it stays fully in scope. That is a sequencing choice, not a reduction (Q2).
4. **Keep progression dimensions separate:**
   - rank (aperture);
   - knowledge (what a pawn may attempt);
   - proficiency (how well);
   - attainment (ceilings, raised by insight events);
   - colony research (institutional).

   One sparse store is introduced with its first consumer, recipe refinement, in Chunk 8. There is no generic experience bar and no framework ahead of its consumers (P1, P2, PA-3).
5. **Add dropped-land handling right after I-1, or inside it if time allows (Q16).** An immortal's death must not erase their land. *Amended:* minimum dropped-land continuity is now **required inside I-1**, and I-1 also gains the ascension calamity and tribulation, renewable immortal essence, and deliberate placement and entry rules ([amendment](11-AMENDMENT-1.md)).

**The December 31 target is achievable with little slack.** *(Amended: with the larger I-1, a slip of two to four days is now likely; the scope does not shrink to protect the date. See [05 §5.2](05-IMMORTAL-DELIVERY-PLAN.md#52-schedule-to-december-31-inference).)* It depends on P0 answers arriving by about December 15, I-1 reusing proven probe behaviour, and verification throughput over the holidays. The [fallback](05-IMMORTAL-DELIVERY-PLAN.md#fallback-if-the-date-is-at-risk) reduces only within the immortal slice and never weakens identity, custody or persistence. No previously approved Track A scope is reduced. Refinement R1–R3 is sequenced, not cut.

**Important omissions from the assignment's register** ([list](01-DESIGN-REGISTER.md#x-omissions-in-the-assignments-register)): NPC cultivators who use Gu, the primeval stone economy, clan merit systems, righteous and demonic alignment, Gu integrity in combat, aperture damage, awakening age, concealment and inspection, a Gu codex, difficulty settings, storyteller integration, save compaction and localization.

**What the owner needs to decide first:** the 16 Priority 0 questions (Q1–Q8, Q10–Q17; an earlier count of 17 was wrong) in the [questionnaire](OWNER-QUESTIONNAIRE.docx). *Amendment 1* revises seven of them and intentionally adds two (Q36, Q37), so the Priority 0 set is now 18 ([amendment questionnaire](OWNER-QUESTIONNAIRE-AMENDMENT-1.docx)). They settle Chunk 6 and the shape of the immortal slice. Each has a recommendation, so a quick pass of "accept the recommendation" answers is possible.

## Conventions
- Canon labels: **[C]** confident canon, **[C·R n]** canon cited by the independent review to Chapter *n* and not yet checked against the text, **[C?]** to verify, **[I]** interpretation, **[A]** gameplay adaptation.
- Decision labels follow the register: APPROVED, PROVISIONAL, PROPOSED, OPEN, DEFERRED, RESERVED.
- **Spoiler policy:** limited to concepts well before roughly Chapter 838. Dream realms and Fate are acknowledged and reserved, never described.
- Estimates are inferences from recent throughput, not commitments.

## Limitations of this pass
- Canon claims are from memory. No chapter citations were checked; the [research list](07-CANON-RESEARCH.md) covers every claim that matters for Chunks 6 and I-1.
- The feasibility probe code on `research/immortal-feasibility` was not reread; its documented results were used.
- Society Core was not re-inspected; the PA-architecture findings of 2026-12-13 were relied on.
- No native verification was run (none was authorized).
- Amendment 1: an attempt to read the review's cited chapters online returned no chapter text, so those citations are labelled [C·R n], not confirmed by reading.
