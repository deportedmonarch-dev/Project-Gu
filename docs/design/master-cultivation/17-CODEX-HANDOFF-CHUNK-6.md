# 17. Codex implementation handoff: Chunk 6, the cultivation ladder

Part of the [Master Cultivation Design Specification](README.md). **Status: DRAFT, prepared for owner review. Do not start until the owner authorizes implementation and names the base branch.** This page is the assignment text, ready to send once authorized.

---

## Assignment

Implement Chunk 6, the cultivation ladder, as six gameplay deliverables (A–F). Follow the [implementation plan](16-CHUNK-6-IMPLEMENTATION-PLAN.md) and the owner's decisions [MC1–MC8 and P3](../../DECISIONS.md#mortal-cultivation-chunk-6-ratification).

## Authority and boundaries

- Work in an isolated worktree on a new branch, for example `feature/chunk6-cultivation-ladder`, from the base the owner names. Candidates: `main` (`31f1006`), or the combined candidate once accepted and integrated. Re-read the files listed under "Code facts" on that base, because they may differ.
- No push, merge, installation or release action without explicit owner authorization. The installed combined candidate stays untouched.
- Gameplay questions not settled in the [open decisions](16-CHUNK-6-IMPLEMENTATION-PLAN.md#163-decisions-still-needed) go to the owner. Do not resolve them in code. Engineering choices within the plan are yours.
- No additional workers. Art is produced separately; integrate only accepted art.
- Follow `AGENTS.md`:
  - risk-tiered verification;
  - disposable save copies;
  - fresh-process save and load for T3;
  - full logs outside Git;
  - exact-payload receipt for owner acceptance;
  - no proprietary assemblies or decompiled source in Git.

## Read first (only these)

1. [16 implementation plan](16-CHUNK-6-IMPLEMENTATION-PLAN.md): deliverables, migrations, verification, interfaces.
2. [15 content catalog](15-CHUNK-6-CONTENT-CATALOG.md).
3. [09 §9.8](09-BALANCE-MODEL.md#98-q3-circumstance-driven-breakthroughs): the breakthrough rules and values. Read [14 results](14-Q3-BREAKTHROUGH-RESULTS.md) for golden cases. The model script is `tools/balance-model.js q3`.
4. [01 register, I.1–I.4 and V.1](01-DESIGN-REGISTER.md#i-fundamental-cultivation), and the [standing principles](01-DESIGN-REGISTER.md#standing-design-principles).
5. `docs/PAWN-ACTIVITY-ARCHITECTURE.md` (PA-1 to PA-9) and `docs/RANK-1-CULTIVATION.md`.

## Code facts to start from

Confirmed on the research branch, identical to `main` in these files:

| Location | Fact | Chunk 6 consequence |
|---|---|---|
| `Hediff_Aperture.Cultivation.cs:12` | `EssenceSchema = 1`; four Rank 1 qualities in fixed-point billionths | Schema 2 with 20 rank-qualified qualities (A) |
| `:27–33` | `WallGoal` hard-coded for Rank 1 (24, 80, 224) | Data-driven per rank and stage, times the pacing preset |
| `:73–81` | `TryUpgradeEssence` (Liquor Worm) is Rank 1 only; Peak has no output | Generalize (F); no Peak effect until CR50 is answered (decision 1) |
| `:94–111` | Wall nourishment spends the **highest** quality first (potency 1/2/4/8) | Keep for walls; expose as a spend policy (I1) |
| `:137–146` | General spending drains the **lowest** quality first | Matches MC3 "preserve higher reserves"; make it an explicit policy |
| `:122–127` | Recovery adds essence at the current stage's quality | New essence follows the new rank and stage (MC3) |
| `:197` | Load clamps `wallNourishment` to `WallGoal` | **Remove the destructive clamp:** a lower goal makes the wall ready; never cut progress |
| `Hediff_Aperture.cs:45` | Capacity equals the aptitude percentage (extreme physique 100) | The barrier rules use the continuous percentage directly (MC2) |
| `GuIndividualRegistry.Aperture.cs:16` | `MortalApertureCapacity = 2`, used in `GuApertureGizmos.cs`, `Interface/ApertureView.cs` and `Interface/GuApertureActions.cs` | Replace with a technical cap (decision 6) and natural constraints (E) |
| `Defs/GuApertureRankDefs/GU_ApertureRanks.xml` | Ranks 1–5 named with colours; only Rank 1 has art and `implemented` | Ranks 2–5 art and stage colours (F) |
| `Defs/.../GU_SpringCultivation.xml` | Work type `GU_Cultivation` ("Cultivate") for spring nourishment | No new work type (PA-1); add the Cultivate time assignment (PA-7) |

## Deliverables and exit criteria

| # | Exit criteria (all verified at the stated tier) |
|---|---|
| **A. The ladder** (T3) | Ranks 1–5 × 4 stages playable; walls from data; pacing presets with the accelerated default; schema 1 → 2 migration with conservation on genuine older saves; I1, I2 and I9 documented and stable |
| **B. Stones and the gizmo** (T2/T3) | Manual and autonomous absorption that takes time and consumes stones; per-pawn permission and budget; colony reserve; native-style essence gizmo with quality selection; conservation tests pass; I8 documented |
| **C. Breakthroughs and integrity** (T3) | Assault session matching the planner (golden cases); temporary damage separate from nourishment and integrity; failure wastes only essence, stones and time; interruptions clean; mid-assault fresh-process load on both branches; integrity state with presentation and one dangerous case (decision 8); hooks for assistance, methods and aptitude modification; I4, I6 and I7 documented |
| **D. Autonomy** (T2/T3) | Cultivate time assignment; voluntary cultivation in Anything; four permissions; rare aids never used without permission; hopeless attempts explained to the player; needs, emergencies and duties preserved; priority and timetable check on an older save (S17) |
| **E. Capacity and activation** (T3/T2) | More than two Gu per aperture with a technical cap; requirement schema (refinement, containment, activation); quality efficiency; no automatic rank-gap failure; custody audit and fresh-process load; I3 and I5 documented |
| **F. Content and presentation** (T1/T2) | Relic Gu family (decision 7); Liquor Worm at every rank; wine if approved (decision 2); Ranks 2–5 aperture art and crack overlays integrated; rendered screenshots reviewed |

**Owner checkpoints:**
1. After A–C: the ladder is playable from Rank 1 to Rank 5 Peak with breakthroughs.
2. After D–F: the full chunk.

Each checkpoint gets an exact-payload acceptance package with a receipt. **No installation without authorization.**

## Reporting

At each checkpoint, report:
- commits and the payload hash;
- tests by kind (actual execution, static analysis, stub, owner report);
- failures and limitations;
- log paths (outside Git);
- interface notes (I1–I9);
- any deviation from this plan, with its reason.

Do not invent results. Ask the owner before any change to scope, a Def name, a Scribe key, a save-compatibility promise or a gameplay rule.
