# 16. Chunk 6 implementation plan: the cultivation ladder

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED for owner and ChatGPT review. Production implementation is subject to Q2; native campaigns, worker mobilization, installation, push and merge remain unauthorized.** Estimates are speculative and are not commitments.

Inputs:
- the owner's decisions [MC1–MC8 and P3](../../DECISIONS.md#mortal-cultivation-chunk-6-ratification);
- the eight implementation decisions [C6-D1–C6-D8](../../DECISIONS.md#mortal-cultivation-chunk-6-implementation-decisions), the husbandry requirement C6-H1 and the functional significance principle S27 (all 2026-12-14);
- the balance results ([14](14-Q3-BREAKTHROUGH-RESULTS.md) for breakthroughs; [22](22-C6-BALANCE-RESULTS.md) for the Liquor Worm recalibration; method in [09 §9.8–9.9](09-BALANCE-MODEL.md#99-chunk-6-final-decisions-the-liquor-worm-recalibration));
- the [content catalog](15-CHUNK-6-CONTENT-CATALOG.md);
- the [Codex handoff](17-CODEX-HANDOFF-CHUNK-6.md);
- the [shared interfaces](20-SHARED-INTERFACES.md) and the [critical-path review](23-CRITICAL-PATH-REVIEW.md).

## 16.1 Gameplay deliverables

Seven deliverables, each a playable or observable step. Presentation is built with each one (S25). Tiers follow [VERIFICATION-TIERS](../../VERIFICATION-TIERS.md).

| # | Deliverable | What the player gets | Main work | Tier |
|---|---|---|---|---|
| **A** | **The ladder** | Ranks 1–5 × four stages; the aperture changes colour with rank; walls fill as essence is spent; a pacing setting | Essence stock generalized to rank-qualified quality (20 qualities); wall requirements from data; minor-stage advance at every rank; pacing presets (accelerated default, canon-inspired, custom); schema 1 → 2 migration that keeps every achievement, unit of essence and nourishment and **removes the destructive load clamp** (C6-D4) | T3 |
| **P** | **Personal progression store** | Cultivation proficiency grows with practice and is visible on the pawn | A separate, lightweight, definition-driven store (C6-D3): a `Def` per progression kind, compact per-pawn values, updated by events (session completed, stones absorbed), never scanned per tick. Cultivation proficiency is the first consumer. Knowledge, proficiency, aptitude and attainment stay distinct kinds. | T3 |
| **B** | **Stones and the essence gizmo** | Pawns sit and absorb stones, which visibly leave the stack; the player chooses which essence to spend or keep | Absorption job (manual and autonomous); per-pawn permission and daily budget; colony treasury reserve; native-style essence gizmo (B31) with spend policies (MC3) | T2, T3 for conservation |
| **C** | **Breakthroughs, integrity and dangers** | A dramatic, persistent breakthrough: cracks spread, the pawn can pause to eat or sleep and return, then the wall shatters or holds. Preparation matters. Dangerous circumstances can hurt the aperture. | Durable assault session (C6-D5): duration emerges from essence, wall resistance, repair, concentration and circumstances; the session persists through native needs and interruptions, and cracks repair while it is paused. Autonomous preparation. Failure semantics (C6-D8): **ordinary** (wastes essence, stones and time; nourishment kept), **damaging** (aperture integrity loss and essence leakage, with recovery), **catastrophic** (only through specialized dangerous methods, as hooks). Native physical and mental interruptions (mental breaks, injury, drafting). | T3 |
| **D** | **Autonomous cultivation** | A Cultivate block in the timetable; pawns cultivate on their own, absorb stones within budget and attempt breakthroughs only when permitted and feasible | Cultivate time assignment (PA-7); voluntary cultivation in Anything periods; four permissions; feasibility explanations instead of hopeless attempts | T2; T3 for timetable and priorities (S17) |
| **E** | **Gu collections and activation** | No ownership cap: a cultivator keeps as many Gu as they can feed; each Gu has its own requirements; higher-quality essence powers lower-rank Gu more cheaply | Remove the two-Gu limit with **no gameplay cap** (C6-D6). Feeding capacity is the sustainable limit, through the existing feeding system. Acquisition, activation and exceptional aperture-pressure rules stay separate from ownership. Interface lists that scale (grouping, scrolling). A technical safeguard only if the large-collection measurement (16.5) shows one is needed. Requirement schema separating refinement, containment and activation (MC8). | T3 for custody, T2 for activation, T4 for collection size |
| **F** | **Content and presentation** | The Liquor Worm's real value; green bamboo wine; all five Relic Gu; Rank 2–5 aperture art; breakthrough effects | **Liquor Worm** (C6-D1): systemic, data-driven essence conversion; the Liquor Worm converter follows canon (16.3). **Alcohol** (C6-D2): green bamboo wine through native brewing, compatible alcohol sources, feeding and luring, mortal brewers. **Relic Gu** (C6-D7): five species, one minor stage, rank-matched, consumed on success. Art integration. | T1/T2; T3 for Relic consumption |

**Order and dependencies** (detail in the [critical-path review](23-CRITICAL-PATH-REVIEW.md)): A first. P can be built alongside A, since it touches no aperture code. B after A. C after A and P. D after B and C. E after A; it is otherwise independent of B–D. The F parts are independent of one another: wine, brewing and Relic Gu Defs can start at once; the Liquor Worm converter needs A; Relic use needs A and the rare-aid permission (D). Art is produced in parallel by a separately authorized worker.

**Speculative effort** for one implementation agent, including verification at the given tier:

| Deliverable | Working days | Change from the earlier plan |
|---|---:|---|
| A | 3–5 | — |
| P | 1–2 | New (C6-D3 replaces a single value on the aperture) |
| B | 2–4 | — |
| C | 5–8 | +1 for persistent sessions (C6-D5) and the three failure grades (C6-D8) |
| D | 2–4 | — |
| E | 2–4 | +1 for interface scaling and the collection-size measurement (C6-D6) |
| F (code; art separately) | 4–7 | +2 for wine and brewing (C6-D2), the converter (C6-D1) and five Relic Gu (C6-D7) |
| **Total** | **19–34** | was 15–27 |

These ranges are human-style working-day estimates. The [critical-path review](23-CRITICAL-PATH-REVIEW.md#assumptions-behind-the-forecast) states why they may not describe agent-assisted throughput and splits them into implementation, testing, uncertainty and integration.

## 16.2 Effect on the December 31 target (S3)

The forecast and the December 31 foundation checkpoint are in the [critical-path review](23-CRITICAL-PATH-REVIEW.md). In short: the ratified Chunk 6 and the immortal slice cannot both be finished by December 31. A foundation checkpoint is achievable without removing ratified scope. Nothing in this plan reduces ratified scope.

## 16.3 Implementation decisions (resolved)

All eight are settled ([C6-D1–C6-D8](../../DECISIONS.md#mortal-cultivation-chunk-6-implementation-decisions)). The table records how each enters the plan.

| # | Decision | How the plan applies it | Before |
|---|---|---|---|
| C6-D1 | **Liquor Worm**: systemic essence-quality conversion with cultivation, combat and economic value; Chapter 29 as the reference; functional significance (S27) | A data-driven **essence converter** contract: input kind, rank range and stage, ratio, output quality, the feeding it needs. The Liquor Worm entry follows canon checked on 2026-12-14: **4:1 volume** for one stage of quality ("20 % of initial stage" for "5 % of middle stage") [C·V 29]; refined essence is "at least twice" as efficient [C·V 34]; **Rank 1 only**, since it is "useless to a Rank two or Rank three Gu Master" [C·V 43, 44]. Its value: faster Rank 1 nourishment when stones supply the volume (the shipped throughput of 10 per seated hour binds), stronger and cheaper Gu activation with refined essence (MC8; "far stronger" [C·V 34]), and a costly economy of stones and wine. No flat breakthrough bonus. The model result is in [22](22-C6-BALANCE-RESULTS.md). **Note:** the earlier plan proposed the Liquor Worm at every rank. Canon contradicts that, so higher-rank conversion belongs to later converters (for example the Four Flavors Liquor Worm [C?]) through the same contract. This is flagged for confirmation in the [critical-path review](23-CRITICAL-PATH-REVIEW.md#owner-questions-and-when-they-block). | F |
| C6-D2 | **Alcohol**: green bamboo wine, compatible sources, feeding, luring, native brewing, mortal participation; VBE as an optional reference | A green bamboo wine item from a native brewing chain (a recipe on native brewing infrastructure, made by any colonist). Native beer and other alcohol stay as lesser sources. Feeding data (`daysPerMeal`) and lure properties (`GuLureProperties`) for each. VBE (Workshop 2186560858) is an optional compatibility patch target, never required. Canon price: 2 stones a jar; 20 jars "support the Liquor worm for a long time" [C·V 29]. | F |
| C6-D3 | **Proficiency**: separate, definition-driven progression storage | Deliverable **P** | C |
| C6-D4 | **Pacing and migration**: preserve everything; no trimming; no granted, erased or regressed progress | Migration in 16.4. Existing saves receive the accelerated default. A wall whose goal falls under a faster preset is simply ready; the pawn still advances through the normal action, so no breakthrough is granted. A slower preset never removes nourishment. | A |
| C6-D5 | **Breakthrough duration**: 8–20 hours is a reference; duration emerges; persistent sessions | The session is a durable process (interface I4). Needs and interruptions pause it, cracks repair at the wall's repair rate while it is paused, and the pawn resumes when able. There is no fixed session limit. The model's session lengths are calibration references only. | C |
| C6-D6 | **Gu capacity**: no gameplay cap; feeding is the limit; safeguards only on evidence | Deliverable **E**. There is no 64-Gu cap; the earlier recommendation is withdrawn. | E |
| C6-D7 | **Relic Gu**: all five; one minor stage; rank-matched; consumed on success | Five species on one template: Green Copper (Rank 1), Red Steel (2), White Silver (3), Yellow Gold (4) and Purple Crystal (5) [C? names, CR3]. A use is refused, and nothing is consumed, if the rank does not match or the pawn is at Peak. Rarity: traders, events and the scenario. | F |
| C6-D8 | **Dangers**: ordinary, damaging and catastrophic failure by circumstance | Deliverable **C**. Damaging outcomes come from circumstances: forcing an assault while injured, under attack or after a mental break. Catastrophic outcomes only through specialized dangerous methods, provided as hooks in Chunk 6. Leakage is a logged essence sink while integrity is reduced. Recovery: integrity heals with rest; medical and Gu treatments are hooks. | C |

## 16.4 Save migrations and compatibility

**Current state** (read from source on the research branch, which matches `main` in these files):
- `Hediff_Aperture.Cultivation.cs`:
  - essence schema 1 (`guEssenceSchema`) with four Rank 1 quality keys, `guRankOneStage`, `guWallNourishment` and `guWallWorkTicks`;
  - wall goals hard-coded for Rank 1 (line 27);
  - nourishment pulses every 250 ticks, at up to one raw essence each (10 per hour);
  - Liquor Worm refining via `TryUpgradeEssence` at Rank 1 only, converting **1:1** (line 73).
- `Hediff_Aperture.cs`: `guAptitude`, `guRank`, `guExtremePhysiqueId`, `guApertureId`.
- `GuIndividualRegistry.Aperture.cs:16`: `MortalApertureCapacity = 2`.

| Change | Migration | Risk and check |
|---|---|---|
| Essence stock to 20 rank-qualified qualities (A) | Schema 2. Schema 1 keys are read into the Rank 1 slots; schema 0 keeps its path. New keys are written; old ones are never reinterpreted. | Fresh-process load of genuine older saves; total essence conserved |
| Wall requirements from data and pacing (A, C6-D4) | `guWallNourishment` kept. The load clamp at line 197 is **removed**; a lower goal makes the wall ready, and nothing is cut. | A save made under a slower pace and loaded under a faster one keeps every unit; no stage is granted on load |
| Pacing setting (A) | Stored per save; existing saves get the accelerated default with a one-time letter | Values unchanged on load |
| Progression store (P) | New per-pawn store with its own schema version; empty by default; no aperture key reused | Old saves load with zero proficiency; no per-tick work (profiled) |
| Breakthrough session (C) | New keys for temporary damage, session progress, pause state and preparation snapshot | Save mid-assault and mid-pause; fresh-process load on resume and abandon branches |
| Aperture integrity and leakage (C) | New keys, default intact | Old saves load intact |
| Liquor Worm ratio 1:1 → 4:1 (F) | No data change. Essence already refined stays; only future conversion uses the new ratio. The release notes say so. | Conservation of the conversion in fixed-point units (4 units in, 1 unit out; remainders never lost) |
| Two-Gu limit removed, no cap (E) | No data migration; existing claims stay valid | Saves with many claims; custody audit |
| Wine, brewing, Relic Gu (F) | New Defs only | Removing the mod leaves missing Def references; document it |

**Preserved:** package ID, every existing Def name, every existing Scribe key, custody semantics, and the mortal-aperture and immortal-environment split. **Downgrade** from schema 2 is unsupported and stated in the release notes. **Compatibility:**
- Society Core default-allow seams (C1, C2);
- the five DLCs canonical (D1), Core-only as a smoke test;
- mods that add time assignments or brewing need a check;
- VBE optional.

The installed combined candidate is not touched.

## 16.5 Verification plan

Results are reported as actual execution, static analysis, stub tests or owner reports, never mixed. All rows are planned, not executed.

| Area | Tier | Tests |
|---|---|---|
| **Essence arithmetic, planner and converter** | Stub (domain) | Stock operations across 20 qualities; spend policies; the breakthrough planner against golden cases from [14](14-Q3-BREAKTHROUGH-RESULTS.md); the converter's 4:1 ratio, exact in fixed-point units, refused beyond Rank 1 and at Peak |
| **Realistic progression** | T2 native, T4 domain | Fast test pace: Rank 1 to Rank 5 Peak with real jobs, stones and breakthroughs. Domain: the shipped rules reproduce the model's tendencies within tolerance, including the Liquor Worm's Rank 1 effect ([22](22-C6-BALANCE-RESULTS.md)). |
| **Persistent and interrupted breakthroughs** | T3 | Pause for food and sleep, then resume. Draft, mental break, injury, fire or raid alarm, leaving the map. Cracks repair while paused; nourishment is never touched; stones are consumed only for elapsed time. Save mid-assault and mid-pause; fresh-process load on both branches. |
| **Dangers** | T2/T3 | Ordinary failure keeps nourishment. A forced assault while injured or under attack can cause integrity damage. Leakage appears in the essence ledger. Recovery restores integrity. Catastrophic outcomes cannot happen without a dangerous-method hook. |
| **Progression store** | T3, T4 | Event-driven updates only (no per-tick allocation or scan in a profiler sample); fresh-process persistence; kinds kept distinct |
| **Resource conservation** | T3 | Stones, essence, conversion and leakage ledgers close. A Relic Gu is consumed exactly once, and only on success. Wine is consumed by feeding at the declared rate. |
| **Autonomous cultivation** | T2/T3 | Timetable, permissions, budgets, reserve and emergencies, as before |
| **Gu collections** | T3, **T4** | Many claims per pawn, inspection and the tab; save and fresh-process load; custody audit. **Collection-size measurement:** 50, 200 and 1,000 refined Gu across the colony, with 200 on one pawn. Measure feeding scheduling, tab rendering, save size and load time; this decides whether any technical safeguard is needed (C6-D6). |
| **Alcohol** | T2 | Green bamboo wine brewed by a mortal colonist; Liquor Worm fed; lure strengths by alcohol; works without VBE |
| **Migration** | T3 | Disposable copies of genuine older saves; schema 0 and 1 to 2 with conservation; no granted or lost stage under each preset; priorities and timetables unchanged (S17) |
| **Presentation** | T1 | Aperture tab Ranks 1–5, cracks, integrity, gizmo, effects, letters |
| **Performance** | T4 | 25 and 50 autonomous cultivators: tick cost per cultivator; planner cost; no per-tick allocation in hot paths |
| **Environment** | — | All five DLCs canonical; Core-only smoke test |
| **Owner acceptance** | — | `scripts/verify-install.ps1` with the exact native-tested payload and receipt |

## 16.6 Interfaces to stabilize before parallel work

The minimum contracts needed before parallel immortal and refinement work are defined in [20-SHARED-INTERFACES.md](20-SHARED-INTERFACES.md#minimum-contracts-to-begin-parallel-work). Chunk 6 introduces I1–I9 and the converter and progression contracts (I16, I17).

## 16.7 What this plan avoids

- No new work type (PA-1).
- No generic experience bar: proficiency is a named, definition-driven kind.
- No new building framework: preparation uses native rooms and needs.
- No universal Gu pressure, weight penalty or ownership cap.
- No soul, Wisdom or mental systems, only hooks.
- No Bone Flesh Unity, Man-Beast or aptitude Gu items.
- No industrial Gu husbandry. C6-H1 is preserved by architecture only: refined, stored and ecological Gu stay distinct, and feeding is scheduled by events.
