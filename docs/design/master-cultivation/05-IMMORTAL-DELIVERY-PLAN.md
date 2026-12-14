# 5. Immortal cultivation delivery plan

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED.** It builds on the accepted [feasibility gate](../../IMMORTAL-FEASIBILITY-GATE.md) (S14), [RFC-0005 §8](../../RFC-0005-CULTIVATORS-REFINEMENT-APERTURES.md#8-ascension) and [RFC-0006](../../RFC-0006-PERSISTENT-IMMORTAL-ENVIRONMENTS.md). No production immortal work is authorized: S14 requires owner gameplay and visual deliberation first, and this plan prepares that deliberation.

**Amendment 1 (2026-12-14).** Following the independent review, I-1 now includes the ascension calamity and tribulation, renewable immortal essence, deliberate placement and entry rules, and minimum dropped-land continuity. Land spirits are no longer proposed for a living immortal's land. The fallback ladder no longer allows death to be refused or the tribulation to be dropped. The extra scope puts the December 31 date at greater risk (§5.2).

> **Immortal ratification (2026-12-14).** The owner ratified Q11–Q17, Q36 and Q37 as [IM1–IM9](../../DECISIONS.md#immortal-cultivation-initial-slice-ratification). The [initial immortal slice plan](18-IMMORTAL-SLICE-PLAN.md) now governs I-1: its scope, feasibility reconciliation, sequence (I-1a–I-1g), verification, research and forecast. Where this file differs, 18 wins. In particular:
> - placement now distinguishes carried, entrance and placed states, with physical placement in the world and retraction both required (IM9);
> - internal time and one accelerated production process are in the slice (IM4);
> - ascension failure has real consequences, including death (IM2);
> - the loaded-land allowance defaults to two and never caps the immortal population (IM3);
> - the schedule in 5.2 and the fallback ladder below are **withdrawn**.
>
> The ratified slice cannot be completed by December 31; see the [revised forecast](18-IMMORTAL-SLICE-PLAN.md#188-revised-delivery-forecast).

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

> **Withdrawn (2026-12-14).** Superseded by the [revised forecast](18-IMMORTAL-SLICE-PLAN.md#188-revised-delivery-forecast). Kept for the record.

| Dates | Work | Gate |
|---|---|---|
| Dec 14–15 | Owner and ChatGPT review of this specification; answers to the P0 questions | Owner decision |
| Dec 15–20 | Chunk 6 implementation and T3 campaign. **I-1 detailed design in parallel** (design only, no code) | Owner acceptance of Chunk 6 |
| Dec 20–30 | I-1 implementation (now 8–10 days), T3 campaign, T4 measurement of one furnished land | Exact-payload package |
| Dec 30–31 | Owner playtest and acceptance | Owner acceptance |

**Honest assessment (amended).** The added I-1 scope (ascension tribulation, renewable essence, placement and entry rules, dropped land) adds about two days. **December 31 is now at real risk: a slip of two to four days is likely** unless the I-1 detailed design is finished before Chunk 6 is accepted and a second worker carries Chunk 8. None of the added items is cut to protect the date; the fallback below trims only inside them. Four things decide it:
1. P0 answers arrive by about December 15.
2. I-1 reuses the probe's proven paths and does not redesign them.
3. Holidays and native verification throughput.
4. Answers to the new P0 questions Q36 (ascension tribulation) and Q37 (placement and entry) by about December 17.

If the date slips, it slips by days, not weeks. The fallback below protects identity, custody and persistence (S3).

**Track A (amended).** Running Refinement workshop I (Chunk 8) alongside I-1 is now the **preferred provisional direction** (review). It still needs a second worker, which no assignment has yet authorized, and an integration plan: the rank and essence interfaces from Chunk 6 frozen before both tracks start, one integration owner, and the content catalog (Gate C) approved first (Q2, amended). Without a second worker, Chunk 8 starts in early January. That is a **sequencing** consequence, not a scope reduction: R1–R3 stay fully in scope.

## 5.3 Phase I-1 (Chunk 7): ascension and the first blessed land

### Player experience
1. A Rank 5 Peak cultivator with a full sea sees **Prepare ascension** in the Aperture tab. A preview lists the qi available at the chosen site, the expected land grade and the risks, each with reasons.
2. The ascension is an **exceptional event** (PA register row 18) in phases. A channel of several hours runs at the chosen spot. A map condition shows the gathering of heaven and earth qi with restrained light, wind and motes.
3. **The ascension calamity and tribulation (Amendment 1, Q36).** While the cultivator channels, the ascension brings its own calamity and tribulation: announced waves of native threats at the site, such as lightning strikes, a surge of beasts drawn by the qi, or backlash that wounds the ascender [form to verify, CR40]. Allies defend; the ascender must keep channelling. Intensity grows with the qi drawn, so a richer site is a greater prize and a greater danger. How well the waves are weathered shapes the land's grade and health. This is distinct from the recurring calamities of I-2.
4. **Success:** the cultivator becomes a Rank 6 Gu Immortal. Ascension generates their **initial immortal essence** [C·R 609], and their aperture becomes a blessed land. **Failure** follows the owner's choice (Q12).
5. **Placement and entry (Amendment 1, Q37).** While the immortal lives, the land has no world-map site: its gate opens where the immortal stands. The immortal enters **physically** and leaves the outer map; they return to where they entered or, if that is impossible, to a safe cell nearby. Others enter only when the immortal admits them. This works from a caravan too. Retraction (drawing nearby items and pawns in, and releasing them) is in I-1 if it costs no more than a day, otherwise in I-2. The probe's "channel from anywhere into a separate map" is the technical basis, not the gameplay rule.
6. The land is a **real native map**: generated from the ascension outcome and the cultivator's path history (for example, Moon-path Gu leaning toward Moon Orchids), small, mostly undeveloped, and buildable.
7. The land **produces** one physical resource over time, and **a healthy land periodically generates immortal essence** [C·R 750] at a rate set by its grade and health (Q15, amended). The immortal can spend immortal essence on one land operation, for example nourishing growth. That gives immortal essence a source and a consumer from day one.
8. The immortal's mortal Gu move with them (Q17), keeping identity, allegiance and nourishment.
9. Everything survives save and fresh-process reload and caravan travel. **When the immortal dies, the land survives as a dropped land** (minimum continuity, Q16 amended): death is never refused and never erases it.

### Systems

| System | Approach | Reuse | Tier |
|---|---|---|---|
| Qi profile | Derived at the chosen site from biome, terrain, spring presence and the cultivator's history. Computed on demand. Only the outcome is saved. | Spring and site profiles | T2 |
| Ascension process | Durable timed process with one commitment and exactly one outcome. Save and resume mid-channel. | Breakthrough process from Chunk 6; channel jobs | T3 |
| Ascension calamity and tribulation | A bounded set of wave types (two or three) fired as native incidents and conditions at the site during the channel; wave state saved with the process; results feed land grade and health | Native incidents, map conditions, raid and weather precedents | T3 |
| Land health and essence generation | A land-health value on the environment record; periodic immortal essence generation scheduled from it (event-driven, no per-tick work) | `GuSpringResource` production pattern | T3 |
| Records | `ApertureRecord` tier Immortal; `EnvironmentRecord` with owner cultivator ID, kind, seed, grade, path affinity, `lastLoadedTick`. Single authority per region (RFC-0006 §4.1). | Durable cultivator and aperture IDs exist; probe record design | T3 |
| Map | Strategy A, always loaded while owned. **Labelled experimental (S11).** A separate address pool from underground levels (RFC-0006 §3). | Independent-level parent, route graph, lifecycle guards | T3 |
| Entry and exit | Gate at the immortal's position; physical entry; admitting others; return to the entry point or nearest safe cell; refusal reasons; emergency return. Retraction if in scope (Q37) | Probe case 2 and 4 behaviour as technical basis | T3 |
| Immortal essence | A second balance on the aperture; display through B31 | Essence stock pattern | T3 |
| Gu migration | One coordinated operation: every occupant from `Contained(MortalAperture)` to `Contained(ImmortalAperture)` (RFC-0005 §8) | Custody revisions and transactions | T3 |
| Production | One resource producer on the land map | `GuSpringResource` pattern | T2 |
| Death (Q16, required) | Owner dies: the land becomes a fixed sealed world site; contents and Gu are retained under existing custody rules. No production and no claiming until I-3. | Probe case 7 and 8 (L3 pass) | T3 |

### Explicitly not in I-1

> **Amended by IM4 (2026-12-14):** internal time acceleration for immortal essence generation and one production process is now **in** I-1; Dao mark representation is in I-1 where marks are gained (IM8).
**Recurring** tribulations and calamities (the ascension ones are in), internal time acceleration, land spirit (not proposed for a living immortal; CR30, Q18), Dao marks, immortal Gu, immortal killer moves, Treasure Yellow Heaven, grotto-heavens, NPC immortals, unloading, and claiming or annexing dropped lands.

### Verification
- **T3 native campaign, all five DLCs:** ascension success and failure; a save taken during a tribulation wave and resumed in a fresh process; entry and exit drafted and undrafted, with and without admitted guests; caravan entry; land building, production and immortal essence generation across reload; Gu migration conservation; and the death branch (owner dies inside and outside the land).
- **T4 measurement:** a colony with one and with two furnished blessed lands. Tick time, memory, save size and generation time, using the S14 method, so the experimental cap (Q13) rests on numbers.
- **Rendered:** ascension, land arrival and land presentation for owner art review.

### Fallback if the date is at risk

> **Withdrawn (2026-12-14).** Steps 1, 2 and 4 below would remove ratified mechanics (retraction, ongoing production, the death branch). The owner's alternatives are in [18.8](18-IMMORTAL-SLICE-PLAN.md#188-revised-delivery-forecast). The list is kept for the record.
Each step keeps the identity, custody and persistence guarantees intact. Reduce in this order, and only with the owner's agreement (amended: the earlier step that deferred death handling is withdrawn; death is never refused and the land is never erased):
1. Retraction moves to I-2.
2. The physical production resource becomes a fixed starter stock instead of ongoing production. Immortal essence generation stays.
3. The ascension tribulation uses one wave type instead of two or three. It is never removed.
4. Ascension failure is limited to a setback (no death branch), as in Q12 option B.

The minimum is: ascension **with its calamity and tribulation**, immortal essence (initial grant and periodic generation), an enterable persistent land, Gu migration and minimum dropped-land continuity. Below that, the slice is not "playable immortal cultivation". If even that cannot be accepted by December 31, the date moves; the scope does not.

## 5.4 Phases after I-1

| Phase | Chunk | Content | Depends on | Key risk |
|---|---|---|---|---|
| **I-2 Living blessed land** | 9 | Time flow with catch-up on exit (RFC-0006 §8.1, option 2); **recurring** announced earthly calamities and heavenly tribulations as native incidents on the loaded land, damaging land health and essence generation; first Dao marks; retraction if not in I-1; the first immortal Gu with the uniqueness index; land expansion inside a preallocated map (RFC-0006 §11.1) | I-1 | Catch-up spikes: settlement must be bounded per update |
| **I-3 Death and inheritance** | 12 | Dropped lands beyond the I-1 minimum: production, claiming; Blessed Land Roots (RFC-0006 §9); land spirits if CR30 places them here; a dying immortal's choices; inheritance trials; first annexation report | I-1, L3 | Exactly-once transfer of everything in the land |
| **I-4 Immortal economy** | 15 | Treasure Yellow Heaven with dynamic listings; immortal essence stones; immortal refinement; global circulation of immortal Gu | I-2, Chunk 8 | Must not grow into a global market simulator |
| **I-5 Scale** | 17 | Production unloading (L2) for lands the player has not built in (strategy B); abstract NPC immortal lands; grotto-heavens; multiple regions | Dedicated probe | Native plant ticks without a map; compression changing Thing IDs (S14 findings) |

## 5.5 Immortal decisions needed now
Q11–Q18 in the [questionnaire](08-OWNER-QUESTIONNAIRE.md), with Q15, Q16 and Q18 revised and Q36 (ascension calamity and tribulation) and Q37 (placement, ownership, entry and retraction) added in [Amendment 1](12-QUESTIONNAIRE-AMENDMENT-1.md). Q11, Q12, Q13, Q15, Q16, Q36 and Q37 shape I-1 directly.

## 5.6 Use of the feasibility probe
The probe is development-only and lives in the test mod on `research/immortal-feasibility`. It is preserved and must not be merged into `main` without authorization (S14). I recommend **reimplementing** I-1 in the production assembly. Use the probe's verified behaviour, census and runner profiles as the specification and regression oracle, and do not lift test-mod code wholesale. The runner's census and integrity checks should become the I-1 campaign's checks. **Technical behaviour is not a gameplay ruling (Amendment 1):** the probe's entry from anywhere by channel, its always-loaded separate map and its fixed site after death prove what the engine can persist. Where the aperture sits, who may enter, how the immortal enters and what retraction does are canon-led gameplay decisions (Q37, CR41). Using the probe this way needs the owner's authorization when I-1 is assigned.
