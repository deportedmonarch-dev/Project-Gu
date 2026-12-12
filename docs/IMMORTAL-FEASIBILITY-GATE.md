# Immortal Environment Feasibility Gate — proposed assignment

**Status:** PROPOSED. Scope is prepared; **not executed**. Owner direction: [S3, S4, S9](DECISIONS.md#strategy-and-process).
**Track:** B. Worktree `Project-Gu-trackB`, branch `research/immortal-feasibility`, from consolidated `main`. See [tracks](agent/CONSOLIDATION-AND-TRACKS.md#3-parallel-tracks).
**Agents:**
- **Claude** designs the probe, reviews engine evidence and writes up results.
- **Codex** implements the probe and runs the native campaign.

One worker per role. No nested delegation.

## Question

Can RimWorld 1.7 and Project GU's existing architecture support persistent environments associated with individual cultivators? These include immortal apertures and blessed lands, dropped blessed lands after death, and discoverable inheritances.

Keep three questions separate:
- **Platform feasibility:** can it work at all?
- **Scalability:** how many environments, at what cost?
- **Production readiness:** what player-facing guarantees can we give?

A passing prototype proves only the first.

## Read first (do not repeat this research)

- [RFC-0006](RFC-0006-PERSISTENT-IMMORTAL-ENVIRONMENTS.md), especially §2 engine facts, §4 environment model and §5 materialization strategies.
- [Engine investigation](ENGINE-1.7-GU-V2-INVESTIGATION.md) F3, F4, F7 and F9.
- [Underground independent levels](UNDERGROUND-INDEPENDENT-LEVELS.md): lifecycle matrix, 0.2.5 Phase A colony reset.
- The registry's `WorldSite` container and preservation policy (V2 Phase 2, [journal](IMPLEMENTATION-V2.md#phase-2--lifecycle-outcomes-recovery-and-hauling)).

## Proven vs. unverified (from existing records)

| Capability | Status | Evidence |
|---|---|---|
| Native map address on a hidden planet layer | **Proven** | RFC-0006 §2; underground provider |
| Engine-owned `MapParent` per level; route graph; lifecycle guards; emergency return | **Proven**, Core plus Ideology and Odyssey, fresh-process reload | Underground lifecycle |
| Environment survives removal of its surface colony (Ideology reset) | **Proven** for the underground cavern | 0.2.5 Phase A |
| Gu identity retained at abstract world locations (`WorldSite` container) | **Proven** | V2 Phase 2 |
| All maps share one clock; there is no per-map time rate | **Engine fact.** Internal time must be scheduled or lazily settled, not faster ticks. | F7 |
| Map removal discards contents; world-pawn GC ignores mod references | **Engine fact.** Removing a map is not a safe unload. | F3, F4 |
| Loaded maps are costly; the current provider caps at 8 levels | **Fact.** It limits environments that are always loaded. | RFC-0006 §2 |
| Association with a **travelling** cultivator (no physical surface passage) | **Unverified** | — |
| Pawn entry and exit by ability rather than by passage | **Unverified** in Project GU (native cross-map spawn is a known pattern) | — |
| Unload and exact restore of player-built content | **Unproven, high risk** (strategy C) | F9 (Odyssey precedent only) |
| Transfer to a fixed world site on the owner's death | **Unverified** | — |
| Discovery and entry by another pawn | **Unverified** (site discovery exists for springs) | — |

## Native experiment (smallest useful)

A development-only probe built from **new files**, gated behind Development Mode. It reuses:
- the independent level provider;
- `GuPocketProbeComponent` site, level and route records, without editing them during FR-01b;
- `WorldSite` custody.

It uses strategy A (always loaded while owned) unless a case says otherwise.

1. **Associate.** A debug action creates an environment record bound to one pawn's cultivator ID and generates its level.
2. **Enter and exit.** A gizmo on that pawn moves them in and back with no surface passage. Test drafted and undrafted, carried items, and an interrupted transfer.
3. **Preserve.** Build a wall, plant a crop, drop a stack and leave a second pawn inside. Leave and return.
4. **Travel.** The owner forms a caravan and travels to another tile. The association holds, and entry and exit work from the new location (or the refusal is principled).
5. **Unload and restore.**
   - **5a.** Snapshot metadata, remove the map through the guarded path, and regenerate it from the layout seed plus a structure and stock ledger (strategy B). Measure fidelity loss.
   - **5b (time-boxed, about 1 day).** A strategy C probe of native snapshot and restore. A failure here is an acceptable, informative result.
6. **Persist.** Save and reload in a fresh process after each of steps 2–5.
7. **Death transfer.** Kill the owner, inside and outside the environment. It becomes a fixed world site with its contents, pawns and Gu (via `WorldSite` and site custody) intact. No loss or duplication.
8. **Discovery.** A different pawn discovers and enters the dropped environment.
9. **Integrity.** Across all steps: no duplicated or lost pawns, Things or Gu records; no quarantine; invalid transitions are refused with reasons. Use the existing registry conservation checks.

**Measure:**
- tick cost per loaded environment (0, 1, 4, 8);
- save-size growth;
- generation time.

Use the TPS harness from `feature/m0-tps-harness` if it is forward-ported cheaply; otherwise record the runner's engine tick statistics.

**Verification:** T3 and T4 per [tiers](VERIFICATION-TIERS.md). This is a probe: no installation and no owner payload.

**Deliverable:** a results section appended here. For each of the 9 cases, give pass, fail or partial, with evidence. Report against the four separate outcome levels below, add a scalability table, and finish with a go / reduce / no-go recommendation for the first playable immortal slice.

### Outcome levels (owner direction 2026-12-12, [S11](DECISIONS.md#strategy-and-process))

An always-loaded blessed land is acceptable **only as an experimental limitation**. It is not the final, scalable architecture. Report each level separately; passing one never implies the next.

| Level | Covers cases | Question |
|---|---|---|
| **L1. Functional persistence** | 1–4, 6, 9 | With the environment kept loaded, do association, entry and exit, preservation, travel and fresh-process reload work without loss or duplication? |
| **L2. Unload and restore** | 5a, 5b, 6 | Can an environment leave the loaded set and return with acceptable fidelity, by regeneration (strategy B) or by snapshot (strategy C)? |
| **L3. Dropped-land continuity** | 7, 8, 6 | Does an environment survive its owner's death as a fixed world site that another pawn can discover and enter? |
| **L4. Multi-environment scalability** | measurements | What do tick cost, save growth and generation time look like at 0, 1, 4 and 8 environments? What is the practical ceiling under strategy A, and what does L2 change? |

A first playable slice may ship on L1 alone if it is clearly labelled experimental. The production architecture needs L2 or a documented alternative, plus L3, before immortal gameplay is promised at scale.

**Seamless Pockets:** if the owner supplies the link, Claude reviews its pocket persistence, entry and exit, and unload approach for engineering lessons (licence permitting, read-only). Do this before step 5. Its identity is currently unverified.

## Effort estimate and the December 31 target [inference]

- **Gate:** about 3–4 working days, assuming the native runner and fixtures behave as in recent slices.
- **Overall assessment:** the eight December objectives (S3) cannot all reach Alpha 6 gameplay depth by 2026-12-31 alongside FR-01b and Slice 5B. The binding constraints are calendar time and native verification throughput, not the engine. The main *technical* blocker for later scale is unproven map unloading. It does **not** block a first slice that uses a few always-loaded environments.

**Owner correction (2026-12-12, [S10](DECISIONS.md#strategy-and-process)):** the approved 5B scope, **including spring nourishment**, is preserved. Scope cuts happen only when measured development throughput calls for them. Feeding pillars may be reconsidered separately. The reduction below therefore applies only to the immortal objectives.

**Candidate reduction for 12-31, if throughput requires it:**
- FR-01b.
- Slice 5B at its approved scope.
- This gate.
- A **development-gated immortal vertical slice**, consisting of:
  - Ranks 2–5 as compressed progression (advancement and breakthrough only, no new per-rank content);
  - Rank 6 ascension as a simple ritual job, with no tribulation;
  - immortal essence as a second resource on the aperture;
  - one always-loaded blessed land per immortal (strategy A, an **experimental limitation**; see the outcome levels), generated from a spring-style profile;
  - ability-based entry and exit;
  - one produced resource through the existing `GuSpringResource` pattern;
  - fresh-process persistence.

Dropped lands, internal time, Dao marks, tribulations and economies follow in January, based on the gate's results.
