# 2. System relationships, dependencies and implementation coverage

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED.**

**Amendment 1 (2026-12-14).** The ascension calamity and tribulation, land health with immortal essence generation, and minimum dropped land join the December critical path. Land spirits now depend on dropped lands, not on a living immortal's land. Recurring calamities stay off the critical path.

## 2.1 Dependency map

Arrows read "is needed by". Solid boxes exist today; dashed boxes are missing. The highlighted chain is the critical path to the December 31 immortal objective.

```mermaid
flowchart LR
  classDef have fill:#dfe9d8,stroke:#4a6b3a;
  classDef miss fill:#fff,stroke:#999,stroke-dasharray:4 3;
  classDef crit fill:#f6e7c8,stroke:#a8741a,stroke-width:2px;

  ID[Gu identity and custody V2]:::have
  CR[Cultivator and aperture IDs]:::have
  R1[Rank 1 stages and essence quality]:::have
  FEED[Feeding and sustenance]:::have
  SPR[Springs, stones, managed Moonlight]:::have
  ECO[Wild and regional ecology]:::have
  ABL[Gu abilities: cast, channel, sustained]:::have
  WILL[Will-enforcement refinement]:::have
  BOOK[Physical manual and colony research]:::have
  LVL[Independent levels and route graph]:::have
  PROBE[Immortal probe: L1, L3 proven, dev-only]:::have

  LAD[Ranks 1-5 and breakthroughs]:::crit
  STONE[Primeval stone absorption]:::crit
  QI[Heaven, earth, human qi profile]:::crit
  ASC[Rank 6 ascension]:::crit
  ENV[Environment and immortal aperture records]:::crit
  IESS[Immortal essence]:::crit
  BL[First blessed land, loaded]:::crit
  ATRIB[Ascension calamity and tribulation]:::crit
  HEALTH[Land health and essence generation]:::crit
  DMIN[Minimum dropped land]:::crit

  KNOW[Personal knowledge store]:::miss
  PROF[Proficiency counters]:::miss
  ATT[Path attainment]:::miss
  REC[Recipe refinement: create, fuse, advance]:::miss
  STN[Refinement stations and bills]:::miss
  KM[Killer moves]:::miss
  NPC[NPC cultivators with Gu]:::miss
  FORM[Formations]:::miss
  TIME[Internal time catch-up]:::miss
  CAL[Recurring calamities and tribulations]:::miss
  DAO[Dao marks]:::miss
  SPIRIT[Land spirit]:::miss
  UNI[Immortal Gu uniqueness]:::miss
  DROP[Dropped lands and inheritance]:::miss
  TYH[Treasure Yellow Heaven]:::miss
  SC[Society Core duties and access]:::miss

  R1 --> LAD --> ASC
  STONE --> LAD
  SPR --> STONE
  CR --> ENV
  LVL --> PROBE --> BL
  ENV --> BL
  QI --> ASC --> ENV
  ASC --> IESS --> BL
  ATRIB --> ASC
  BL --> HEALTH --> IESS
  BL --> DMIN
  PROBE --> DMIN
  ID --> ENV

  BOOK --> KNOW --> REC
  PROF --> REC
  ATT --> REC
  WILL --> REC
  ID --> REC
  STN --> REC
  LAD --> REC
  REC --> UNI
  ABL --> KM
  KNOW --> KM
  ABL --> NPC
  LAD --> NPC
  ID --> FORM
  BL --> TIME
  BL --> CAL
  DROP --> SPIRIT
  ASC --> DAO --> CAL
  IESS --> UNI
  DMIN --> DROP
  UNI --> TYH
  IESS --> TYH
  SC --> KNOW
  SC --> FORM
  ECO --> REC
  FEED --> REC
```

### Genuine dependencies of the December 31 objective

| Needed | Why | Exists? |
|---|---|---|
| Ranks 2–5 with breakthroughs | Ascension starts from Rank 5 Peak. S3 lists Ranks 2–5 as objective 2. | No |
| Primeval stone absorption | Without it, Rank 3–5 requirements cannot be paced reasonably at C and D grade. It is the canon fuel [C]. | No |
| Durable cultivator and aperture IDs | Environment ownership references them (RFC-0005 §3–4). | **Yes** (`GuCultivatorRecord.Id`, `guApertureId`) |
| Environment record, association, entry and exit, loaded persistence | Objectives 5–7. | **Probe only** (dev test mod, L1 passed) |
| Minimal qi profile | Ascension outcome and land generation. | No |
| Immortal essence | Objective 4. Initial grant at ascension and periodic generation by a healthy land (Amendment 1). | No |
| Ascension calamity and tribulation | Part of ascension itself (review item 3, Q36). | No |
| Minimum dropped-land continuity | Death must not erase the land or be refused (review; Q16). | **Probe only** (L3 passed) |
| One land production | Objective 8. | Pattern exists (`GuSpringResource`) |
| Managed Moonlight production | Objective 1. | **Yes**, accepted (S20) |

### Not dependencies of December 31: introduced afterwards

Recipe refinement, knowledge, proficiency, attainment, killer moves, NPC Gu combat, formations, internal time, tribulations, land spirit, Dao marks, dropped-land production, Treasure Yellow Heaven, immortal Gu, Society Core duties, souls, luck, lifespan, variant humans and beast kings.

**Dropped-land continuity** is not required by S3. The probe proved it (L3), and immortal death without it would erase the land, which contradicts "death has consequences, not erasure" (vision). I recommend it as the **first item after the slice**, or as a stretch inside it (Q16).

## 2.2 Cross-cutting relationships worth protecting

1. **Rank feeds everything.** Refinement resistance already reads rank (`GuRefinementRules`). Recipe limits, NPC strength, Gu capacity and ascension all read it. Generalizing rank first (Chunk 6) avoids rewriting each consumer twice.
2. **Knowledge feeds refinement and killer moves.** One sparse store serves both. Build it once in Chunk 8, not separately.
3. **Custody feeds every new container.** Ingredients, formations, immortal apertures and environments each add a container kind or a terminal path. Each is T3. Group them so one T3 campaign covers several.
4. **Society Core sits on the permission side of every access check** (C1, PA-5). Project GU keeps default-allow seams and never waits for Society Core to ship gameplay.
5. **Environments reuse independent levels.** Every immortal feature must respect the shared address budget (32) and the loaded-map cost measured in S14.

## 2.3 Implementation coverage

Coverage is assessed against the design register, at the accepted line (`main` and the installed combined candidate). **Implemented** means accepted gameplay. **Partial** means a foundation or seam exists without the gameplay. **None** means nothing usable.

| Domain | System | Coverage | Evidence | Gap |
|---|---|---|---|---|
| I | Rank and stages | **Partial** | Rank 1 Initial–Peak accepted ([RANK-1](../../RANK-1-CULTIVATION.md)); rank Defs for 1–5 are presentation only | Ranks 2–5; breakthrough |
| I | Aptitude | **Implemented** | Grades and recovery ([aptitude spec](../../APTITUDE-SPEC-0.1.1.md)) | Physiques are saved but inert |
| I | Essence and quality | **Partial** | Four-quality stock, Liquor Worm upgrade | Rank-qualified quality; stones |
| I | Breakthroughs | **None** | — | Process, risk, aids |
| I | Heaven, earth, human qi | **None** | — | Profile |
| I | Vital Gu | **None** | — | Designation |
| II | Personal knowledge | **Partial** | B21 manual study via native book outcomes; colony research | Personal store |
| II | Institutional research | **Implemented (small)** | Five research projects | Tree growth per chunk |
| II | Proficiency, attainment | **None** | P1 boundary; P2 deferred | Everything |
| II | Teaching, transcription | **None** | `IGuEducationProvider` seam only | Everything |
| III | Souls, luck, lifespan, wisdom | **None** | — | Everything |
| IV | Identity and custody | **Implemented** | V2 Phases 1–2, Slice 0 transactions | New containers |
| IV | Allegiance refinement | **Implemented (mortal)** | Phase 3B increment 3; PA-8 | Contest, backlash |
| IV | Recipe refinement | **None** | Rules seam, transaction foundation | Defs, processes, bills |
| IV | Feeding and propagation | **Implemented** | 5A, 5B (S20), spring completion (S24) | Diet derivation, capacity data (S16) |
| IV | Immortal Gu uniqueness | **Partial** | Preservation policy from Rank 6 | Index |
| V | Abilities | **Implemented (4 kinds)** | Moonblade, Liquor Worm, Stone Skin, Boar | NPC use; more species |
| V | Killer moves, formations | **None** | — | Everything |
| V | Strength Path | **Partial** | Permanent bodily strength | Phantoms |
| VI | Plants and habitats | **Implemented** | Plant framework, Moon Orchid, Spirit Grass, managed habitats | More species |
| VI | Ingredients, intermediates, workshops | **None** | Hunting bench only | Everything |
| VII | Immortal environments | **Partial (probe)** | Feasibility gate S14: L1 and L3 pass, L2 and L4 partial | Production code, ascension, essence |
| VIII | Clan roles, scenario | **Partial** | M1 clan start with elder, disciple and mortal worker roles | Society Core duties |
| VIII | Access policy | **Proposed** | C2 seam | Implementation |
| IX | Regional ecology and site continuity | **Implemented** | Slices 2–4 | Region boundaries; beasts |
| IX | Beasts, variant humans, off-map factions | **None** | Design notes only | Everything |

**Summary.** The accepted base is strong in identity, custody, ecology, feeding and spring production, which are the hardest engineering problems. It is thin in **progression** (ranks, knowledge, recipes) and **conflict** (NPC cultivators, killer moves). The next chunks should spend the custody investment on visible progression rather than on new foundations.
