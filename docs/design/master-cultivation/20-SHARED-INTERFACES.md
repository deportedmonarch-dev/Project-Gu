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
| **I5** | Containment boundary | Mortal aperture claims; immortal aperture holding refined Gu; environment containment for stored and ecological Gu. Held, stored and ecological Gu stay distinct (IM7); residence never grants allegiance. | Chunk 6 E; I-1b | Capacity, Gu migration, dropped lands | **Parallel gate** |
| I6 | Aptitude and integrity modification | Raise or lower the aptitude %, damage or repair integrity, with reasons | Chunk 6 C | Aptitude Gu, Man-Beast, healing, ascension failure (cultivation loss) | — |
| I7 | Cultivation proficiency | Per-pawn practice (decision 3 in the Chunk 6 plan) | Chunk 6 C | Breakthrough absorption, **human qi (I-1b)**, refinement proficiency (Chunk 8) | — |
| I8 | Resource permission seam | Who may consume stones and rare aids; budgets; treasury reserve. Society Core default-allow (C1). | Chunk 6 B | Refinement materials, stipends, **hauling out of a blessed land** | — |
| I9 | Pacing provider | The accelerated, canon-inspired and custom presets | Chunk 6 A | NPC generation, immortal pacing | — |
| **I10** | Environment record and representation | Identity, owner, grade, condition, ratio, ledger and Dao marks; loaded, unloaded-persistent and abstract states with a single authority (RFC-0006 §4.1); independent of map loading (IM3) | I-1a | All immortal work; dropped lands; later NPC immortals | Gate for I-1b onward |
| **I11** | Placement and transfer transaction | Carried, entrance and placed states; a crossing is one idempotent operation; the single-location invariant; return locations | I-1a, I-1e | Entry, retraction, hauling, death continuity | Gate for I-1e and I-1f |
| **I12** | Internal time and process settlement | Each eligible process declares inputs, outputs and a rate; it is settled against a watermark at `outside elapsed × ratio`; idempotent; bounded per update; never also produced natively | I-1d | Essence generation, the industry, **later refinement industries and recurring tribulations** | Gate for I-1d |
| I13 | Dao mark ledger | Counts per path on the cultivator and the environment; gained by events; read by consumers | I-1c | Productive potential (first consumer), future attainment and immortal progression | — |
| I14 | Qi profile and human qi providers | Site heaven and earth qi from map and world data; human qi as a sum of **providers** (aptitude, proficiency, bodily cultivation now; attainment, soul, luck and Wisdom later), each returning a contribution and a reason | I-1b | Ascension; later blessed-land qi replenishment (IM9 future) | — |
| I15 | Production process contract | A mod-owned producer with inputs, outputs, storage and haul targets, usable under I12 | I-1d (blessed spring) | Chunk 8 workshops and bills, large autonomous industries (IM5 future) | Shared with Chunk 8 |

## Parallel-work gates

- **Before the immortal slice starts ascension work (I-1b):** I1, I2, I4 and I5 stable from Chunk 6, and I10 from I-1a.
- **Before Refinement workshop I starts:** I1 and I3 stable; I4 and I15 agreed in outline; the Chunk 8 content catalog approved (Gate C).
- **Independent of Chunk 6:** I-1a (I10) and I-1e (I11) can start as soon as implementation is authorized.

One integration owner reviews every change to a gated interface and records it here.
