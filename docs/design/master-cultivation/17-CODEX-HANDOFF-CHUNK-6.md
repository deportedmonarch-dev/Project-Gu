# 17. Codex implementation handoff: Chunk 6, the cultivation ladder

Part of the [Master Cultivation Design Specification](README.md). **Status: DRAFT, prepared for owner review. Do not start until the owner answers Q2 (authorizing implementation) and names the base branch.** This page is the assignment text, ready to send once authorized.

---

## Assignment

Implement Chunk 6, the cultivation ladder, as seven gameplay deliverables (A, P, B–F). Follow:
- the [implementation plan](16-CHUNK-6-IMPLEMENTATION-PLAN.md);
- the owner's decisions [MC1–MC8 and P3](../../DECISIONS.md#mortal-cultivation-chunk-6-ratification);
- the final implementation decisions [C6-D1–C6-D8](../../DECISIONS.md#mortal-cultivation-chunk-6-implementation-decisions), with the husbandry compatibility requirement C6-H1 and the functional significance principle S27.

**Start with the contract step:** freeze the contracts I1–I5 and I17 (and I10 and I11 with the immortal track, if one is authorized), with test doubles, as described in [20](20-SHARED-INTERFACES.md#minimum-contracts-to-begin-parallel-work). After that, change a frozen contract only with the integration owner.

## Authority and boundaries

- Work in an isolated worktree on a new branch, for example `feature/chunk6-cultivation-ladder`, from the base the owner names. Candidates: `main` (`31f1006`), or the combined candidate once accepted and integrated. Re-read the files listed under "Code facts" on that base, because they may differ.
- No push, merge, installation or release action without explicit owner authorization. The installed combined candidate stays untouched.
- The eight implementation decisions are settled ([16.3](16-CHUNK-6-IMPLEMENTATION-PLAN.md#163-implementation-decisions-resolved)); do not reopen them. Open owner questions are listed in the [critical-path review](23-CRITICAL-PATH-REVIEW.md#owner-questions-and-when-they-block): the Liquor Worm's rank range (Q-A, default canon: Rank 1) and a possible balance trade-off (Q-B). Any other gameplay question goes to the owner; do not resolve it in code. Engineering choices within the plan are yours.
- Breakthrough **values** wait for the M1 model refit ([09 §9.9](09-BALANCE-MODEL.md#99-chunk-6-final-decisions-the-liquor-worm-recalibration)); the code for deliverable C does not. Load the values from data so they can change without a code change.
- Keep these files serialized to one track: the aperture core, the custody registry and `GuWorldComponent.Load.cs` ([conflict zones](23-CRITICAL-PATH-REVIEW.md#concurrent-work-without-shared-file-conflicts)).
- No additional workers. Art is produced separately; integrate only accepted art.
- Follow `AGENTS.md`:
  - risk-tiered verification;
  - disposable save copies;
  - fresh-process save and load for T3;
  - full logs outside Git;
  - exact-payload receipt for owner acceptance;
  - no proprietary assemblies or decompiled source in Git.

## Read first (only these)

1. [16 implementation plan](16-CHUNK-6-IMPLEMENTATION-PLAN.md): deliverables, resolved decisions, migrations, verification.
2. [15 content catalog](15-CHUNK-6-CONTENT-CATALOG.md).
3. [20 shared interfaces](20-SHARED-INTERFACES.md), especially the minimum contracts, and the [critical-path review](23-CRITICAL-PATH-REVIEW.md).
4. [09 §9.8–9.9](09-BALANCE-MODEL.md#98-q3-circumstance-driven-breakthroughs): the breakthrough rules and the Liquor Worm recalibration. Golden cases: [14](14-Q3-BREAKTHROUGH-RESULTS.md) for breakthroughs and [22](22-C6-BALANCE-RESULTS.md) for the Liquor Worm. The model script is `tools/balance-model.js q3` or `c6`.
5. [01 register, I.1–I.4 and V.1](01-DESIGN-REGISTER.md#i-fundamental-cultivation), and the [standing principles](01-DESIGN-REGISTER.md#standing-design-principles).
6. `docs/PAWN-ACTIVITY-ARCHITECTURE.md` (PA-1 to PA-9) and `docs/RANK-1-CULTIVATION.md`.

## Code facts to start from

Confirmed on the research branch, identical to `main` in these files:

| Location | Fact | Chunk 6 consequence |
|---|---|---|
| `Hediff_Aperture.Cultivation.cs:12` | `EssenceSchema = 1`; four Rank 1 qualities in fixed-point billionths | Schema 2 with 20 rank-qualified qualities (A) |
| `:27–33` | `WallGoal` hard-coded for Rank 1 (24, 80, 224) | Data-driven per rank and stage, times the pacing preset |
| `:73–81` | `TryUpgradeEssence` (Liquor Worm) is Rank 1 only, converts **1:1**, and Peak has no output | Replace with the essence converter (I16). The Liquor Worm entry is 4:1, Rank 1, one stage (C6-D1); essence already refined is kept |
| `:11`, `:94–111` | Nourishment pulse every 250 ticks consuming at most one raw essence (10 per hour); spends the **highest** quality first (potency 1/2/4/8) | Keep. This throughput is what makes refined essence worth having (C6-D1); expose the spending order as a spend policy (I1) |
| `:137–146` | General spending drains the **lowest** quality first | Matches MC3 "preserve higher reserves"; make it an explicit policy |
| `:122–127` | Recovery adds essence at the current stage's quality | New essence follows the new rank and stage (MC3) |
| `:197` | Load clamps `wallNourishment` to `WallGoal` | **Remove the destructive clamp:** a lower goal makes the wall ready; never cut progress |
| `Hediff_Aperture.cs:45` | Capacity equals the aptitude percentage (extreme physique 100) | The barrier rules use the continuous percentage directly (MC2) |
| `GuIndividualRegistry.Aperture.cs:16` | `MortalApertureCapacity = 2`, used in `GuApertureGizmos.cs`, `Interface/ApertureView.cs` and `Interface/GuApertureActions.cs` | Remove. **No gameplay cap** (C6-D6): feeding is the limit; add a technical safeguard only if the collection-size measurement shows one is needed (E) |
| `Defs/GuApertureRankDefs/GU_ApertureRanks.xml` | Ranks 1–5 named with colours; only Rank 1 has art and `implemented` | Ranks 2–5 art and stage colours (F) |
| `Defs/.../GU_SpringCultivation.xml` | Work type `GU_Cultivation` ("Cultivate") for spring nourishment | No new work type (PA-1); add the Cultivate time assignment (PA-7) |

## Deliverables and exit criteria

| # | Exit criteria (all verified at the stated tier) |
|---|---|
| **A. The ladder** (T3) | Ranks 1–5 × 4 stages playable; walls from data; pacing presets with the accelerated default; schema 1 → 2 migration with conservation on genuine older saves; the load clamp removed, with no stage granted, erased or regressed by a pace change (C6-D4); I1, I2 and I9 documented and stable |
| **P. Progression store** (T3) | Definition-driven per-pawn store with cultivation proficiency as its first kind; knowledge, proficiency, aptitude and attainment distinct; event-driven, no per-tick scan (profiler sample); fresh-process persistence; I7 and I17 documented (C6-D3) |
| **B. Stones and the gizmo** (T2/T3) | Manual and autonomous absorption that takes time and consumes stones; per-pawn permission and budget; colony reserve; native-style essence gizmo with quality selection; conservation tests pass; I8 documented |
| **C. Breakthroughs, integrity and dangers** (T3) | Persistent assault session (C6-D5): pauses for needs and interruptions, cracks repair while paused, resumes; duration emerges, with no fixed limit. Temporary damage is kept separate from nourishment and integrity. Ordinary failure wastes only essence, stones and time. Damaging failure from circumstances costs integrity and causes logged leakage, with recovery. Catastrophic failure only through dangerous-method hooks (C6-D8). Mid-assault and mid-pause fresh-process load on both branches. Values from data (M1). Hooks for assistance, methods and aptitude modification. I4 and I6 documented. |
| **D. Autonomy** (T2/T3) | Cultivate time assignment; voluntary cultivation in Anything; four permissions; rare aids never used without permission; hopeless attempts explained to the player; needs, emergencies and duties preserved; priority and timetable check on an older save (S17) |
| **E. Collections and activation** (T3/T2/T4) | No gameplay ownership cap; feeding as the sustainable limit; acquisition, activation and pressure rules separate from ownership; interface lists that scale; collection-size measurement (50, 200 and 1,000 Gu; 200 on one pawn) deciding whether any safeguard is needed; requirement schema (refinement, containment, activation); quality efficiency; no automatic rank-gap failure; custody audit and fresh-process load; refined, stored and ecological Gu kept distinct (C6-H1); I3, I5 and the shape of I18 documented |
| **F. Content and presentation** (T1/T2/T3) | Essence converter with the Liquor Worm at 4:1, Rank 1, conserving in fixed-point units (C6-D1, I16). Green bamboo wine brewed by mortal colonists on native brewing; compatible alcohol sources; feeding and luring; no VBE dependency (C6-D2). All five Relic Gu: one minor stage, rank-matched, consumed exactly once and only on success (C6-D7). Ranks 2–5 aperture art and crack overlays integrated; rendered screenshots reviewed. |

**Owner checkpoints:**
1. **Foundation** (target December 31, if authorized in time): the contracts frozen, A and P verified ([checkpoint](23-CRITICAL-PATH-REVIEW.md#december-31-foundation-checkpoint-no-ratified-scope-removed)).
2. After B and C: the ladder is playable from Rank 1 to Rank 5 Peak with breakthroughs.
3. After D–F: the full chunk.

Each checkpoint gets an exact-payload acceptance package with a receipt. **No installation without authorization.**

## Reporting

At each checkpoint, report:
- commits and the payload hash;
- tests by kind (actual execution, static analysis, stub, owner report);
- failures and limitations;
- log paths (outside Git);
- interface notes (I1–I9, I16–I18);
- any deviation from this plan, with its reason.

Do not invent results. Ask the owner before any change to scope, a Def name, a Scribe key, a save-compatibility promise or a gameplay rule.
