# 6. Architectural and performance risks

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED.** Likelihood and impact are judgements, not measurements, except where S14 data is cited.

## 6.1 Architectural risks

| # | Risk | Where | Likelihood | Impact | Mitigation |
|---|---|---|---|---|---|
| A1 | **Rank stock migration loses or reinterprets essence.** The Rank 1 stock is saved under `guRankOneStage` and `guEssenceInitial/Middle/Upper/Peak` in integer billionths. | Chunk 6 | Medium | High (save integrity) | Read old keys once; write a versioned generalized stock under `guEssenceSchema`; T3 load of a genuine older save; identical totals asserted |
| A2 | **Promoting the probe as code instead of as a specification** brings test-mod assumptions (development gating, controlled climate, disabled storyteller) into production. | I-1 | Medium | High | Reimplement; reuse the census as the oracle ([plan §5.6](05-IMMORTAL-DELIVERY-PLAN.md#56-use-of-the-feasibility-probe)) |
| A3 | **Always-loaded lands become permanent by inertia** (S11 forbids this). | I-1 onward | High | High at scale | Experimental label in UI and docs; a cap (Q13); I-5 kept on the plan with a probe |
| A4 | **Container proliferation.** Ingredients, formations, immortal apertures and environment regions each add a custody path. | Chunks 7, 8, 13 | Medium | High | Each new container goes through the existing transaction and terminal paths; group T3 campaigns; no bespoke shortcuts |
| A5 | **A generic progression framework** grows ahead of its consumers. | Chunks 6, 8 | Medium | Medium | P2: one sparse store, added in Chunk 8 with refinement as the consumer; no attainment before a gating use |
| A6 | **Society Core coupling.** Gameplay waits on permissions that Society Core does not yet provide (it has no duty system). | Chunks 8, 11, 13 | High | Medium | Default-allow seams (C2); Project GU never blocks on Society Core; PA-5 boundaries |
| A7 | **Work-type churn.** Refinement or husbandry columns would move priorities in existing saves (S17 lesson). | Chunk 8+ | Medium | High | PA-1: none without approval; PA-4 layout restoration must exist before any new type |
| A8 | **Recipe Gu ingredients via native bills.** `WorkGiver_DoBill` may treat Gu Things as fungible and bypass custody. | Chunk 8 | Medium | High | Commit ingredient consumption through the registry at the bill's completion toil; refuse fungible stacking; T3 interruption cases |
| A9 | **Breakthrough and ascension processes** that save mid-channel and resume twice. | Chunks 6, 7 | Low | High | Reuse the durable process and event-key pattern from refinement and Slice 0 |
| A10 | **Immortal Gu uniqueness** violated by a race between creation paths. | I-2 | Low | High | Check the index inside the registry transaction; rebuild the index from records on load |
| A11 | **Canon drift.** Unverified details become rules. | All | Medium | Medium | [C?] labels; [canon research](07-CANON-RESEARCH.md) before each chunk; balance in Defs, not code |
| A12 | **Dropped-land gap.** I-1 without death handling could erase a land. | I-1 | Low (amended) | High | Amendment 1: minimum dropped-land continuity is required in I-1 (Q16); the fallback can no longer defer it or refuse death |
| A13 | **I-1 schedule overrun** (Amendment 1). The ascension tribulation, essence generation, placement and entry rules and the dropped-land minimum add about two days. | I-1 | High | Medium (date, not scope) | Finish the I-1 detailed design during Chunk 6; second worker for Chunk 8 (Q2); fallback trims only inside each item; the date moves before the scope does |
| A14 | **Rank 1 re-base** (Q8). Changing provisional Rank 1 requirements alters accepted fixtures and lengthens in-progress walls in existing saves. | Chunk 6 | Medium | Medium | Saved paid nourishment and stage stay valid (no loss); update the RankOne fixtures; owner acceptance; pace exposed as a mod setting |
| A15 | **Unchecked chapter citations** (Amendment 1). [C·R n] items rest on the review's citations, not on a reading of the text. | Chunks 6–8, I-1 | Low | Medium | Keep the label; confirm against the text when available; data-driven rules make corrections cheap |

## 6.2 Performance risks

Budget references: [performance boundaries](../../reviews/FR-01-FOUNDATION-REVIEW.md#performance-boundaries-r) and the S14 measurements.

| # | Risk | Cost driver | Mitigation | Measure in |
|---|---|---|---|---|
| P1 | **Loaded blessed lands.** S14 measured about 105 MiB more heap and 174 MiB more working set for eight bare loaded maps, about 120 KB of save per furnished map, and no defensible tick ceiling. Furnished, populated lands will cost more. | Native map ticks | Cap (Q13); small land size; T4 measurement in I-1 with one and two furnished lands | I-1 |
| P2 | **Cultivate pursuit think-tree giver.** Runs per pawn per think pass. | Number of cultivators | Rate-limited; O(1) predicates; cached decisions per schedule block | Chunk 6 (20 cultivators) |
| P3 | **Qualification predicates** in WorkGiver scans (PA-3). | Targets × pawns | One O(1) predicate; `ShouldSkip` first; no registry iteration | Chunk 8 |
| P4 | **Bill ingredient search over dormant Gu.** | Gu count in storage | Native region search with species filters; never iterate the registry | Chunk 8 |
| P5 | **Formation area effects.** | Cells × ticks | Cached cell sets refreshed on change; no per-tick radius scans | Chunk 13 |
| P6 | **Time catch-up settlement** on leaving a land. | Elapsed time × producers | Bounded settlement per update; schedule-based, never tick replay (RFC-0006 §8.1) | I-2 |
| P7 | **Many Gu per aperture** after the capacity change (Q6). | Records per cultivator | Records only, no projections (vision); compaction; event-scheduled feeding; the collection-size measurement in Chunk 6 E. A technical safeguard only if that measurement shows one is needed (C6-D6). Large-scale husbandry research R8–R10 (C6-H1). | Chunk 6 |
| P8 | **NPC cultivators with Gu.** Each generated raider adds records. | Raid size × Gu | Generate contained records lazily; retire insignificant NPCs' Gu by policy (RFC-0005 §7) | Chunk 10 |
| P9 | **Beast tides.** | Native animal count | Bounded tide sizes; regional incident pacing | Chunk 14 |
| P10 | **Save size over twenty-year campaigns.** | History, knowledge, receipts | Sparse stores; ordinary history fades (vision); integrity data kept | Each T3 campaign |

## 6.3 Verification tier by chunk

| Chunk | Highest tier | Why |
|---|---|---|
| 6 Cultivation ladder | T3 | Save shape change; resumable process; stone conservation |
| 7 / I-1 Ascension | T3 + T4 | New records, container, map lifecycle; loaded-map cost |
| 8 Refinement I | T3 | Gu consumed and created; knowledge persistence |
| 9 / I-2 Living land | T3 + T4 | Clock settlement; incidents on lands |
| 10 Combat cultivators | T3 | NPC aperture records; host loss |
| 11 Clan academy | T3 | Teaching session state |
| 12 / I-3 Inheritance | T3 | Exactly-once transfers |
| 13 Formations | T3 | New container |
| 14 Regional world | T2–T3 | Native animals; xenotypes |
| 15 / I-4 Economy | T3 | Immortal Gu circulation |
| 16 Soul and wisdom | T3 | New persistent stats |
| 17 / I-5 Scale | T4 | Multi-environment scaling |
