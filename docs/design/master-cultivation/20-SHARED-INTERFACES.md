# 20. Interfaces shared by Chunk 6, the immortal slice and refinement

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED.**

This is the single list of contracts that let the Chunk 6 [cultivation ladder](16-CHUNK-6-IMPLEMENTATION-PLAN.md), the [immortal slice](18-IMMORTAL-SLICE-PLAN.md) (I-1) and Refinement workshop I (Chunk 8) be built in parallel without building on moving ground. It extends [16.6](16-CHUNK-6-IMPLEMENTATION-PLAN.md#166-interfaces-to-stabilize-before-parallel-work).

Each interface:
- is introduced with its first consumer, not ahead of it (S2);
- is documented when stable;
- changes after that only with a note to every consumer.

## Interfaces

| # | Interface | Contract (summary) | Introduced by | Consumers | Gate |
|---|---|---|---|---|---|
| **I1** | Essence quality and stock | A quality is rank plus stage. Stocks of several qualities share capacity. Spend policies: lowest first, preserve high, minimum quality. Reservations. A potency function. **Immortal essence is a separate kind** (`essenceKind`) with its own stock, never mixed with primeval essence (IM5). | Chunk 6 A | Activation (6E), refinement costs (Chunk 8), ascension and immortal essence (I-1b, I-1d) | **Parallel gate** |
| **I2** | Cultivation state and events | Rank, minor stage and at-Peak queries; events for minor advance, breakthrough success or failure, integrity change, **ascension started, committed and completed or failed** | Chunk 6 A, C; I-1b | Letters, ascension (I-1), attainment (Chunk 8), NPCs (Chunk 10) | **Parallel gate** |
| **I3** | Gu requirement schema | Refinement, containment and activation requirements kept separate (MC8): essence quality and quantity, will resistance, proficiency; immortal Gu requirements as a distinct kind | Chunk 6 E | Activation, recipe refinement (Chunk 8), Immortal Gu (later) | Gate for Chunk 8 |
| **I4** | Durable cultivation session | A multi-phase process with saved progress, interruption, decay and abandon semantics, preparation inputs and exactly one outcome | Chunk 6 C | Breakthroughs, **ascension with calamity phases (I-1b, I-1c)**, long refinement (Chunk 8) | **Parallel gate** |
| **I5** | Containment boundary | Mortal aperture claims; immortal aperture holding refined Gu; environment containment for stored and ecological Gu. Held, stored and ecological Gu stay distinct (IM7): refined collections, captured commercial inventories and ecological populations (C6-H1). Residence never grants allegiance. No ownership cap (C6-D6). | Chunk 6 E; I-1b | Capacity, Gu migration, dropped lands | **Parallel gate** |
| ↳ 2026-12-18 | I-1b extension | `ImmortalAperture = 4` holds the canonical Gu by owner pawn with the land ID as reference. Ascension moves the claims once per attempt and preserves allegiance and nourishment. | I-1b S3a | Notify Track A as the custody consumer. | |
| I6 | Aptitude and integrity modification | Raise or lower the aptitude %, damage or repair integrity, with reasons | Chunk 6 C | Aptitude Gu, Man-Beast, healing, ascension failure (cultivation loss) | — |
| I7 | Cultivation proficiency | The first progression kind in the store (I17, C6-D3) | Chunk 6 P | Breakthrough absorption, **human qi (I-1b)**, refinement proficiency (Chunk 8) | — |
| I8 | Resource permission seam | Who may consume stones and rare aids; budgets; treasury reserve. Society Core default-allow (C1). | Chunk 6 B | Refinement materials, stipends, **hauling out of a blessed land** | — |
| I9 | Pacing provider | The accelerated, canon-inspired and custom presets | Chunk 6 A | NPC generation, immortal pacing | — |
| **I10** | Environment record and representation | Identity, owner, grade, condition, ratio, ledger and Dao marks; loaded, unloaded-persistent and abstract states with a single authority (RFC-0006 §4.1); independent of map loading (IM3) | I-1a | All immortal work; dropped lands; later NPC immortals | Gate for I-1b onward |
| **I11** | Placement and transfer transaction | Carried, entrance and placed states; a crossing is one idempotent operation; the single-location invariant; return locations | I-1a, I-1e | Entry, retraction, hauling, death continuity | Gate for I-1e and I-1f |
| **I12** | Internal time and process settlement | Each eligible process declares inputs, outputs and a rate; it is settled against a watermark at `outside elapsed × ratio`; idempotent; bounded per update; never also produced natively | I-1d | Essence generation, the industry, **later refinement industries and recurring tribulations** | Gate for I-1d |
| I13 | Dao mark ledger | Counts per path on the cultivator and the environment; gained by events; read by consumers | I-1c | Productive potential (first consumer), future attainment and immortal progression | — |
| I14 | Qi profile and human qi providers | Site heaven and earth qi from map and world data; human qi as a sum of **providers** (aptitude, proficiency, bodily cultivation now; attainment, soul, luck and Wisdom later), each returning a contribution and a reason | I-1b | Ascension; later blessed-land qi replenishment (IM9 future) | — |
| I16 | Essence converter | Data-driven conversion: the converter (a Gu species and ability), input kind, rank range and stage, ratio, output quality, its feeding needs. Conserving in fixed-point units. The Liquor Worm is the first entry: 4:1, Rank 1, one stage (C6-D1). | Chunk 6 F | Liquor Worm; later converters (Four Flavors Liquor Worm [C?]); refinement recipes that change essence | — |
| I17 | Personal progression store | Definition-driven kinds (knowledge, proficiency, attainment; aptitude stays on the aperture), compact per-pawn values, event-driven updates, no per-tick scans, versioned save (C6-D3) | Chunk 6 P | Cultivation proficiency (I7), refinement proficiency and recipe knowledge (Chunk 8), human qi (I14), Dao attainment (later) | **Gate for Chunk 8** |
| I18 | Gu collection and population accounting | Three categories (refined, stored inventory, ecological). Each category reports how many it holds and what it costs to feed, scheduled by events; the counts are queried by index, never by scanning every Gu. Existing population records are the ecological base. | Chunk 6 E (shape only); husbandry research R8–R10 | Feeding capacity as the collection limit (C6-D6); blessed-land Gu (IM7); large-scale husbandry (C6-H1) | — |
| I15 | Production process contract | A mod-owned producer with inputs, outputs, storage and haul targets, usable under I12 | I-1d (blessed spring) | Chunk 8 workshops and bills, large autonomous industries (IM5 future) | Shared with Chunk 8 |

## Minimum contracts to begin parallel work

Parallel work does not need the systems built. It needs their **contracts agreed and frozen**: types and method signatures with documented semantics, a test double each, and an owner for changes. One short contract step at the start of Chunk 6 (about one to two days, by the integration owner) writes these and nothing else.

| Track that starts | Contracts it needs frozen | What it may use until the real system lands |
|---|---|---|
| **Immortal foundation** (I-1a environment, I-1e entrances and placement) | I10 environment record, I11 placement and transfer | Nothing from Chunk 6. Neither step touches the aperture. |
| **Ascension** (I-1b) | I1 (with the separate immortal essence kind), I2 events, I4 durable session, I5 containment, I14 human qi providers | Test doubles: a Rank 5 Peak pawn set up by a debug action; a stub session |
| **Immortal time and economy** (I-1d) | I12 settlement, I15 production, I1 immortal essence kind | The spring producer (`GuSpringResource`) |
| **Refinement workshop I** (Chunk 8) | I1, I3 requirement schema, I4, I15, I16, **I17** | The existing refinement domain (`GuRefinementProcess`, `GuRefinementRules`) |
| **Husbandry research** (R8–R10) | I5, I18 | Existing feeding and population records |

**The minimum set to unlock both immortal and refinement work is therefore I1, I2, I3, I4, I5, I10, I11 and I17.** I12, I14, I15, I16 and I18 can be frozen when their first consumer starts. A frozen contract changes only with the integration owner's agreement and a note to every consumer.

## Parallel-work gates

- **Before the immortal slice starts ascension work (I-1b):** I1, I2, I4, I5 and I14 contracts frozen and I10 built. **Before I-1b is accepted:** the real Chunk 6 A and C behind those contracts.
- **Before Refinement workshop I starts:** I1, I3, I4, I15, I16 and I17 frozen; the Chunk 8 content catalog approved (Gate C).
- **Independent of Chunk 6:** I-1a (I10) and I-1e (I11) can start as soon as implementation is authorized.

One integration owner reviews every change to a gated interface and records it here.

**Production freeze sequence (review R6, Q2).** Contracts are frozen per consumer, not all at once: K-A (I1, I2, I9, I17 for Track A) and K-B (I10, I11 and address allocation for Track B) on the first days, then the rest when their first consumer starts. Owners, the four serialized shared areas and the semantic integration checks are in [25.2](25-PRODUCTION-HANDOFFS.md#252-contract-freeze-by-consumer-review-r6). That sequence supersedes the single contract step described above.

## Freeze log

| Date | Step | Contract | Commit | Owner | Notes |
|---|---|---|---|---|---|
| 2026-12-14 | K-A | I1 `IGuEssenceStock`, `IGuEssencePotency`; I2 `IGuCultivationState`, `IGuCultivationEvents`; I9 `IGuCultivationPacing`; I17 `IGuPersonalProgressionStore` with I7 `GU_ProgressionCultivationProficiency`; essence and progression save versions | `ef9f44e` (feature/c6-mortal-ladder) | Track A | Fixed-point essence units (10⁹ per essence); reservations by caller-supplied ID. Ascension event kinds are defined in Track A's enum and emitted by Track B (K-D). I17 values are scalar per pawn and Def; keyed knowledge (for example individual recipes) will need an additive extension when its consumer starts (Chunk 8) |
| 2026-12-14 | K-B | I10 `IGuImmortalEnvironment`, `IGuImmortalEnvironments`, `IGuImmortalLedger`; I11 `IGuImmortalTransfers`; address allocation `IGuImmortalAddressAllocator` | `6269477` (feature/immortal-environment) | Track B; the allocator's implementation in `GuUndergroundAddressLayer` is reviewed by the integration owner | Five independent properties as in 18.3.1; allowance, materialization and settlement semantics as in 18.3.2–18.3.3 |
| 2026-12-14 | K-C | I4 `IGuCultivationSession` (generic durable session: process, phase, pause and resume, single resolution, six outcomes); I6 `IGuApertureCondition` (aptitude and persistent integrity, attributed adjustments); save child `guCultivationBreakthrough` under the mortal aperture, keys `guCultivation*` | `2378d69` (feature/c6-breakthroughs) | Frozen with one clarification: **at most one unresolved attempt per pawn** (the save holds one `Attempt`; a new attempt is refused while one is Active or Paused). Integrity is separate from wall nourishment and from session progress (cracks). The session contract is reusable by later refinement and ascension processes. |
| 2026-12-17 | K-E | I12 `IGuProductionSettlement` (`GuProductionSettlementResult`: Current, Partial, Blocked); I15 `IGuProductionProcess` with `GuProductionState`, `GuProductionSettlement`, `GuProductionReceipt` and the resource, amount, recipe, input, output and ratio-segment types | `7bc8cee` (feature/immortal-i1f) | Track B | Frozen with clarifications: (1) **Conservation is exact per commit, in whole units**: inputs are debited in proportion to completed cycles, and accrued plus overflow equals gross output for each resource. Rates, ratios and fractional progress are doubles, so splitting one settlement at an intermediate tick may differ from a single settlement by at most one unit per resource. Tests assert conservation and idempotency, not split invariance. (2) Records that hold lists compare those lists by reference; compare contents explicitly. (3) Ticks are `int` outside game ticks (`TicksGame`). (4) `Item` resources are Def-only; quality or stuff is an additive extension when a consumer needs it (Chunk 8). (5) Overflow is written to the environment ledger as lost at settlement (18.3.3), never accrued later. |
| 2026-12-17 | K-E amendment 1 | I15 `GuProductionResource.Reserve(string Key)`: an additive case for finite producer-owned reserves | (this commit) (feature/immortal-i1f) | Track B | Agreed by the integration owner. Additive: existing cases and I12 semantics are unchanged. A reserve is not physical, not transferable and never essence; depletion stops output without backlog. Consumers: I-1d blessed-land spring (first); Chunk 8 may reuse it. |

**Join point between the tracks.** Track A identifies pawns by the stable save load ID (`Pawn.GetUniqueLoadID()`). Track B holds `Pawn` references. Wherever Track B consumes Track A's events (ascension, K-D), it matches on `GetUniqueLoadID()` of its owner. Neither contract changes for this.
