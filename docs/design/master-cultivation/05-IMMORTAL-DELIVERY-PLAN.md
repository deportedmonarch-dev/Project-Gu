# 5. Immortal cultivation delivery plan

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED.** It builds on the accepted [feasibility gate](../../IMMORTAL-FEASIBILITY-GATE.md) (S14), [RFC-0005 §8](../../RFC-0005-CULTIVATORS-REFINEMENT-APERTURES.md#8-ascension) and [RFC-0006](../../RFC-0006-PERSISTENT-IMMORTAL-ENVIRONMENTS.md). No production immortal work is authorized: S14 requires owner gameplay and visual deliberation first, and this plan prepares that deliberation.

## 5.1 The December 31 objective, item by item

| # | S3 objective | State on 2026-12-14 | Delivered by |
|---|---|---|---|
| 1 | Managed Moonlight production | **Done** (S20, installed with the combined candidate) | — |
| 2 | Ranks 2–5 | Missing | Chunk 6 |
| 3 | Rank 6 ascension | Missing | I-1 |
| 4 | Immortal essence | Missing | I-1 |
| 5 | Individually associated immortal apertures | Probe only (L1 pass) | I-1 |
| 6 | Blessed-land generation | Probe only | I-1 |
| 7 | Entry, exit and persistence | Probe only (L1 pass, fresh-process) | I-1 |
| 8 | Initial blessed-land production | Pattern exists (`GuSpringResource`) | I-1 |

## 5.2 Schedule to December 31 [inference]

| Dates | Work | Gate |
|---|---|---|
| Dec 14–15 | Owner and ChatGPT review of this specification; answers to the P0 questions | Owner decision |
| Dec 15–20 | Chunk 6 implementation and T3 campaign. **I-1 detailed design in parallel** (design only, no code) | Owner acceptance of Chunk 6 |
| Dec 20–29 | I-1 implementation, T3 campaign, T4 measurement of one furnished land | Exact-payload package |
| Dec 29–31 | Owner playtest and acceptance | Owner acceptance |

**Honest assessment.** This is achievable, but with little slack. Three things decide it:
1. P0 answers arrive by about December 15.
2. I-1 reuses the probe's proven paths and does not redesign them.
3. Holidays and native verification throughput.

If the date slips, it slips by days, not weeks. The fallback below protects identity, custody and persistence (S3).

**Track A.** If Refinement workshop I (Chunk 8) is to run alongside I-1, it needs a second worker, which this assignment may not mobilize (Q2). Without one, Chunk 8 starts in early January. That is a **sequencing** consequence, not a scope reduction: R1–R3 stay fully in scope.

## 5.3 Phase I-1 (Chunk 7): ascension and the first blessed land

### Player experience
1. A Rank 5 Peak cultivator with a full sea sees **Prepare ascension** in the Aperture tab. A preview lists the qi available at the chosen site, the expected land grade and the risks, each with reasons.
2. The ascension is an **exceptional event** (PA register row 18). A channel of several hours runs at the chosen spot. A map condition shows the gathering of heaven and earth qi with restrained light, wind and motes. Allies can stand guard.
3. **Success:** the cultivator becomes a Rank 6 Gu Immortal. They gain immortal essence, and their aperture becomes a blessed land. **Failure** follows the owner's choice (Q12).
4. The immortal can **enter and leave** their blessed land through a channel (proven in L1), carrying held items, from anywhere, including a caravan.
5. The land is a **real native map**: generated from the ascension outcome and the cultivator's path history (for example, Moon-path Gu leaning toward Moon Orchids), small, mostly undeveloped, and buildable.
6. The land **produces** one resource over time (Q15), and the immortal can spend immortal essence on one land operation, for example nourishing growth. That gives immortal essence a consumer from day one.
7. The immortal's mortal Gu move with them (Q17), keeping identity, allegiance and nourishment.
8. Everything survives save and fresh-process reload, caravan travel and (Q16) the immortal's death.

### Systems

| System | Approach | Reuse | Tier |
|---|---|---|---|
| Qi profile | Derived at the chosen site from biome, terrain, spring presence and the cultivator's history. Computed on demand. Only the outcome is saved. | Spring and site profiles | T2 |
| Ascension process | Durable timed process with one commitment and exactly one outcome. Save and resume mid-channel. | Breakthrough process from Chunk 6; channel jobs | T3 |
| Records | `ApertureRecord` tier Immortal; `EnvironmentRecord` with owner cultivator ID, kind, seed, grade, path affinity, `lastLoadedTick`. Single authority per region (RFC-0006 §4.1). | Durable cultivator and aperture IDs exist; probe record design | T3 |
| Map | Strategy A, always loaded while owned. **Labelled experimental (S11).** A separate address pool from underground levels (RFC-0006 §3). | Independent-level parent, route graph, lifecycle guards | T3 |
| Entry and exit | Channel ability; carried items; refusal reasons; emergency return | Probe case 2 and 4 behaviour | T3 |
| Immortal essence | A second balance on the aperture; display through B31 | Essence stock pattern | T3 |
| Gu migration | One coordinated operation: every occupant from `Contained(MortalAperture)` to `Contained(ImmortalAperture)` (RFC-0005 §8) | Custody revisions and transactions | T3 |
| Production | One resource producer on the land map | `GuSpringResource` pattern | T2 |
| Death (Q16) | Owner dies: the land becomes a fixed sealed site; contents and Gu are retained. | Probe case 7 and 8 (L3 pass) | T3 |

### Explicitly not in I-1
Tribulations and calamities, internal time acceleration, land spirit (Q18), Dao marks, immortal Gu, immortal killer moves, Treasure Yellow Heaven, grotto-heavens, NPC immortals, unloading.

### Verification
- **T3 native campaign, all five DLCs:** ascension success and failure, interrupted ascension resumed in a fresh process, entry and exit drafted and undrafted, caravan entry, land building and production across reload, Gu migration conservation and, if in scope, both death branches.
- **T4 measurement:** a colony with one and with two furnished blessed lands. Tick time, memory, save size and generation time, using the S14 method, so the experimental cap (Q13) rests on numbers.
- **Rendered:** ascension, land arrival and land presentation for owner art review.

### Fallback if the date is at risk
Each step keeps the identity, custody and persistence guarantees intact. Reduce in this order, and only with the owner's agreement:
1. Death handling (Q16) moves to the first January patch. Until then, an immortal's death is **refused** for the experimental slice by keeping the land loaded as an ownerless site, never by deleting it.
2. The production resource becomes a fixed starter stock instead of ongoing production.
3. Ascension risk is preview-only (always succeeds when prepared).

Ascension, immortal essence, an enterable persistent land and Gu migration are the minimum. Below that, the slice is not "playable immortal cultivation".

## 5.4 Phases after I-1

| Phase | Chunk | Content | Depends on | Key risk |
|---|---|---|---|---|
| **I-2 Living blessed land** | 9 | Land spirit; time flow with catch-up on exit (RFC-0006 §8.1, option 2); announced earthly calamities as native incidents on the loaded land; first Dao marks; the first immortal Gu with the uniqueness index; land expansion inside a preallocated map (RFC-0006 §11.1) | I-1 | Catch-up spikes: settlement must be bounded per update |
| **I-3 Death and inheritance** | 12 | Dropped lands in production; Blessed Land Roots (RFC-0006 §9); a dying immortal's choices; inheritance trials; first annexation report | I-1, L3 | Exactly-once transfer of everything in the land |
| **I-4 Immortal economy** | 15 | Treasure Yellow Heaven with dynamic listings; immortal essence stones; immortal refinement; global circulation of immortal Gu | I-2, Chunk 8 | Must not grow into a global market simulator |
| **I-5 Scale** | 17 | Production unloading (L2) for lands the player has not built in (strategy B); abstract NPC immortal lands; grotto-heavens; multiple regions | Dedicated probe | Native plant ticks without a map; compression changing Thing IDs (S14 findings) |

## 5.5 Immortal decisions needed now
Q11–Q18 in the [questionnaire](08-OWNER-QUESTIONNAIRE.md). Q11 (preconditions and qi), Q12 (failure), Q13 (cap), Q15 (essence sources) and Q16 (death) shape I-1 directly.

## 5.6 Use of the feasibility probe
The probe is development-only and lives in the test mod on `research/immortal-feasibility`. It is preserved and must not be merged into `main` without authorization (S14). I recommend **reimplementing** I-1 in the production assembly. Use the probe's verified behaviour, census and runner profiles as the specification and regression oracle, and do not lift test-mod code wholesale. The runner's census and integrity checks should become the I-1 campaign's checks. Using the probe this way needs the owner's authorization when I-1 is assigned.
