# 4. Playable development chunks and the Chunk 6 recommendation

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED. No chunk is authorized by this document.**

**Amendment 1 (2026-12-14).** The review keeps the cultivation ladder as the preferred Chunk 6 and this sequence as the plan. Changes: I-1 gains the ascension calamity and tribulation, renewable immortal essence, minimum dropped-land continuity and the placement and entry rules; land spirits move from I-2 to I-3 pending canon research; Refinement workshop I alongside I-1 is the preferred provisional direction; a content catalog gate precedes it; and the *k* balance sketch is replaced by the [balance model](09-BALANCE-MODEL.md).

Chunk numbering continues from the assignment, which starts at Chunk 6. Immortal-track chunks also carry their phase label (I-1 to I-5) from the [immortal delivery plan](05-IMMORTAL-DELIVERY-PLAN.md).

## 4.1 Sequencing principles

1. **Critical path first, without hollowing.** The December objective needs Ranks 2–5 and ascension. Each chunk on that path must still be playable on its own (S3, S5).
2. **Spend existing foundations.** Identity, custody, feeding and ecology are strong. Progression and conflict are thin ([coverage](02-DEPENDENCIES-AND-COVERAGE.md#23-implementation-coverage)). Favour chunks that turn the former into the latter.
3. **Group T3 work.** Each chunk adds at most one or two new save shapes, so one fresh-process campaign covers them.
4. **Two tracks converge (S4).** Track A: mortal progression and production. Track B: immortal environments. Shared systems (rank, essence, custody) land on Track A first.
5. **Each chunk names its consumer, its tier and what it leaves out.**

## 4.2 Proposed sequence

Estimates are **inferences** from recent throughput: 5B, spring completion and the combined candidate each took a few working days including native verification. They are not commitments.

| Chunk | Track | Name | Player gets | Key new systems | Tier | Estimate | Target window |
|---|---|---|---|---|---|---|---|
| **6** | A (critical path) | **The cultivation ladder** | Ranks 1–5, breakthroughs, stone absorption, essence display, a Cultivate schedule | Generalized rank stock, breakthrough process, schedule pursuit | T3 | 4–6 days | Dec 15–20 |
| **7 (I-1)** | B | **Ascension and the first blessed land** | Rank 6 ascension **with its ascension calamity and tribulation**; immortal essence from ascension **and periodic generation by a healthy land**; an enterable loaded blessed land with one production; **physical entry by the owner**; **minimum dropped-land continuity** | Environment and immortal aperture records (probe reimplemented), qi profile, tribulation waves, land health | T3 + T4 measurement | **8–10 days** (was 6–8) | Dec 20–31, at risk (see 05 §5.2) |
| *Gate C* | A | *Gu and resource content catalog* (planning, no code) | — | A concrete catalog of the species, recipes, methods, materials and sources Chunk 8 will ship ([amendment §7](11-AMENDMENT-1.md#7-gu-and-resource-content-catalog-gate)) | — | 1–2 days | Before Chunk 8; can be prepared Dec 15–20 |
| **8** | A | **Refinement workshop I** | Recipes with several methods; personal and station refinement; manuals and personal knowledge; proficiency; **vital-Gu failure protection**; first Rank 2 Gu by fusion and advancement | Knowledge store, recipe Defs, Gu-as-ingredient custody, PA-9 gating proof | T3 | 6–8 days | **Preferred provisional: in parallel with 7** (review), pending a second worker and an integration plan (Q2, amended); otherwise early January |
| 9 (I-2) | B | **The living blessed land** | Accelerated time, **recurring** announced earthly calamities and heavenly tribulations, first Dao marks, the first immortal Gu, retraction if not in I-1 | Clock catch-up, tribulation incidents, uniqueness index | T3/T4 | 6–8 days | January |
| 10 | A | **Combat cultivators** | Hostile and allied NPC cultivators who fight with Gu; first mortal killer moves; beast phantoms | NPC aperture generation, AI Gu use, killer-move Defs | T2/T3 | 6–8 days | January |
| 11 | A + Society Core | **Clan academy** | Teaching sessions, transcription, contribution rewards from clan Gu storage, specialist roles | Teaching session, Society Core duty hooks | T3 | 5–7 days | January–February |
| 12 (I-3) | B | **Death and inheritance** | Dropped blessed lands **beyond the I-1 minimum** (production, claiming, annexation), **land spirits if CR30 confirms they belong here**, mortal inheritance sites, dying-cultivator choices | Extend the I-1 dropped-land path; inheritance generation from real history | T3 | 5–7 days | January–February |
| 13 | A | **Formations and defences** | Village formations with installed Gu; concealment and investigation | `Formation` container, cached area effects | T3 | 5–7 days | February |
| 14 | A | **Regional world I** | Beast kings and tides, variant humans, regional factions and auctions | Native animals and xenotypes; sparse leaders | T2/T3 | 8–10 days | February |
| 15 (I-4) | B | **Immortal economy** | Treasure Yellow Heaven listings, immortal essence stones, immortal refinement | Listing generator, immortal Gu circulation | T3 | 6–8 days | February–March |
| 16 | A | **Soul and wisdom** | Soul foundation, soul trial site, Wisdom Path deduction | Soul stat, deduction jobs | T3 | 6–8 days | March |
| 17 (I-5) | B | **Scale and grotto-heavens** | Several lands without loading them all; abstract NPC lands; grotto-heavens | L2 production design and verification | T4 | Research first | After a dedicated probe |

Later, not sequenced: extreme physiques, lifespan and longevity, luck, Refinement II (deduction, experimentation, industrial lines), Spring Autumn Cicada, Heaven's Will storyteller, and the reserved dream and fate topics.

## 4.3 Chunk 6 recommendation: the cultivation ladder

> **Ratified 2026-12-14 (MC1).** The owner approved the cultivation ladder with a wider scope than the table below: aperture integrity, damage and leakage; continuous aptitude barriers; removal of the two-Gu limit; species-specific activation requirements; an initial Relic Gu family; and the essence gizmo. The [implementation plan](16-CHUNK-6-IMPLEMENTATION-PLAN.md) and [content catalog](15-CHUNK-6-CONTENT-CATALOG.md) supersede this table where they differ.

### Why this chunk
- It is the **only** missing mortal dependency of ascension (S3 objective 2).
- Rank feeds refinement limits, Gu use, NPC strength, Gu capacity and ascension. Doing it first stops each later consumer from inventing its own rank rule.
- It activates two **already ratified** items that wait for "meaningful expanded cultivation gameplay": the B31 essence display and the PA-7 Cultivate schedule.
- It gives the springs' primeval stones the cultivation use they have in canon.
- It is mostly an extension of accepted code (`Hediff_Aperture`, Rank 1 stages, channel jobs, the Aperture tab). The risk is concentrated in one save migration.

### Contents

| # | Feature | Detail | Decision needed |
|---|---|---|---|
| 6.1 | **Ranks 1–5, four stages each** | Generalize `RankOneStage` to rank and stage. Each rank has its own essence colour from `GuApertureRankDef`, its own wall requirements and its own quality weights. The existing Rank 1 numbers remain unchanged. | Q8 pace |
| 6.2 | **Major breakthrough** | At Peak with a complete wall, **Attempt breakthrough** starts a timed, saved process: a channel of a few in-game hours with visible effects. Inputs: essence in the sea, stones carried, location, aptitude and optional aid. Outcomes: success, setback (wall progress lost, a temporary "aperture strain" hediff) or, if the owner chooses, injury. Interruption preserves progress. | Q3, Q4 |
| 6.3 | **Rank-qualified essence** | The stock records rank and stage quality. **Lower-rank essence stays after a breakthrough and mixes with the new rank's essence** [C·R 92]. Ability and refinement costs follow per-species and per-method requirements, with a default rank-gap surcharge and **no universal ban** (Amendment 1). | Q4, Q10 (amended) |
| 6.4 | **Primeval stone absorption** | A native job: hold a stack and absorb it over a short duration into essence at the current quality. Exactly one stack decrement per committed unit. Usable by command, and autonomously during Cultivate time if the pawn is allowed to use clan stones (default-allow seam, C2). | Q5 |
| 6.5 | **Essence display (B31)** | A psyfocus-style gizmo: units or percentage, rank colour and stage. Works without Royalty or the full Aperture tab. Accounts for capacity and quality, and leaves room for immortal essence. | — (ratified) |
| 6.6 | **Cultivate schedule (PA-7)** | A `TimeAssignmentDef` "Cultivate" and a rate-limited think-tree giver. During Cultivate hours an awakened pawn chooses: nourish walls, absorb stones (if allowed), or attempt a breakthrough (only if the player has allowed autonomous breakthroughs for that pawn). It yields to needs, danger and duties (PA-5, PA-7). Verify schedule persistence and missing-Def behaviour, as PA-7 requires. | Q7 |
| 6.7 | **Aperture Gu capacity** | Replace the fixed two-Gu limit with the chosen policy. Recommendation: no hard slot count; essence and feeding upkeep constrain it, with a large technical safety cap. | Q6 |
| 6.8 | **Presentation** | Aperture tab shows rank and stage, the breakthrough readiness and the risk preview with reasons. The orb renderer recolours by rank (grayscale art already supports this). Breakthrough effects use restrained native motes and flecks. | Owner art review (B28) |
| 6.9 | **Development tools** | Development-mode set-rank and fill-wall actions, so ascension can be tested without days of play. Gated like other development fixtures. | — |
| 6.10 | **Optional content: Relic Gu** | Consumable Gu that raise one minor stage at its own rank [C?]. Rare in the wild and from traders. Gives the stone and Gu economy a breakthrough aid. Uses existing consumption outcomes. **Balance (Amendment 1):** one per rank nearly halves a wealthy cultivator's time to Rank 5 Peak, so rarity and price are the control. | Q3 (amended) |

### Explicitly excluded from Chunk 6
Recipe refinement, the knowledge store, proficiency, attainment, Rank 2+ Gu species (except optional Relic Gu), NPC cultivators with higher ranks, Dao marks, ascension and any new work type.

### Provisional balance sketch (for Q8): superseded

> **Amendment 1.** This sketch is kept for the record but **superseded** by the [balance model](09-BALANCE-MODEL.md). The per-rank multiplier is not ratified. The model shows that with today's nourishment rate, cultivation is limited by hours, not essence, so stones would not change the pace as claimed below. It also shows that today's Rank 1 numbers reach Rank 2 in about a week of game time.
>
> **Q8 decided (2026-12-14, P3).** Chunk 6 balance follows the [Q8 recalibration](09-BALANCE-MODEL.md#97-q8-recalibration-accelerated-default-pacing): Rank 1 walls ×7.25, *k* = 2.8, and an accelerated default with custom and canon-inspired presets. It adds [A] mechanics that Chunk 6 would need to carry: breakthrough preparation and failure cost, cultivation proficiency, opportunities, and grade-dependent wall growth. Proficiency touches the P1 dimension and may need its own small consumer decision.

Today, Rank 1 needs 120 raw units at its own qualities (24 + 40 + 56). If each rank multiplies the raw requirement by *k*, the total from awakening to Rank 5 Peak is 120 × (1 + k + k² + k³ + k⁴) raw units.

| *k* | Raw units to Rank 5 Peak | Continuous B-grade recovery alone (6 per hour) | In RimWorld years (60 days) |
|---|---:|---:|---:|
| 3 | 14,520 | ≈ 101 days | ≈ 1.7 |
| 4 | 40,920 | ≈ 284 days | ≈ 4.7 |
| 5 | 93,720 | ≈ 651 days | ≈ 10.8 |

Two further effects decide the real pace:
- **Time, not essence, can become the limit.** At today's work rate of 10 raw units per hour, a B-grade pawn needs about 14 hours of nourishment a day to spend everything it recovers. A sensible Cultivate schedule is 4–6 hours. **Recommendation:** scale the nourishment rate with rank, so a resourced cultivator is limited by essence and stones, not by hours.
- **Stones are the accelerator.** A wealthy or spring-rich clan should progress markedly faster, as the aptitude spec requires.

**Original recommendation (withdrawn by Amendment 1; see the balance model):** *k* = 4, with stones able to roughly double the pace. That puts Rank 5 within a twenty-year campaign for dedicated, resourced cultivators (owner direction), keeps Rank 5 rare, and leaves D-grade progress slow but possible.

### Verification (T3)
- **Migration:** a genuine older save with Rank 1 essence and active nourishment (disposable copy, never the source) loads into the generalized stock with identical totals.
- **Breakthrough:** success, setback, interruption and a save during the channel resumed in a fresh process. Exactly one outcome.
- **Stones:** absorption conserves stack counts exactly across interruption and reload.
- **Schedule:** the Cultivate assignment survives save and load; removing the mod Def leaves a valid schedule (PA-7).
- **Rendered:** gizmo, Aperture tab and breakthrough effects captured for review (T1).
- **Regression:** RankOne, Alpha1, Alpha2, Slice3B3B and SpringCultivation profiles.
- **Performance:** the think-tree giver measured with 20 cultivators. It must be rate-limited, with no per-tick scans.

### Acceptance criteria (proposed)
1. A colonist awakened in a fresh Southern Border Clan can, through ordinary play, reach Rank 2. With development tools, the colonist can reach Rank 5 Peak.
2. Breakthroughs are visible, explained beforehand and recoverable after interruption.
3. Stones measurably change the pace, and the player can see why.
4. Cultivators use Cultivate hours on their own without disturbing needs, danger handling or other work.
5. Older saves load without loss.

### Alternatives considered

| Option | For | Against |
|---|---|---|
| **A. Cultivation ladder (recommended)** | On the critical path; activates ratified B31 and PA-7; low engineering risk | Ranks 2–5 have no new Gu species to use until Chunk 8 (mitigated by Relic Gu and the Rank 1 Gu becoming cheaper) |
| B. Refinement workshop first | Realizes R1–R3 at once; the greatest variety | Delays the December path by about a week; Rank 2 recipes would have no Rank 2 users |
| C. Compressed ladder (the feasibility gate's fallback) | 2–3 days | Thin gameplay; drops stones and schedule; this is the silent scope reduction the assignment forbids |
| D. Combat cultivators first | Closes the largest conflict gap | Off the critical path; needs ranks anyway |

### Interaction with the installed combined candidate
Chunk 6 would branch from the accepted line after the owner's playtest of the combined candidate concludes, never from this research branch. Its migration must accept saves made with the installed candidate (DLL `542061D5…`).
