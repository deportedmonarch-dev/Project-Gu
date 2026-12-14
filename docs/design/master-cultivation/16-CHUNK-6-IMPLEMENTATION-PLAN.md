# 16. Chunk 6 implementation plan: the cultivation ladder

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED for owner and ChatGPT review. Production implementation, native campaigns, worker mobilization, installation, push and merge remain unauthorized.** Estimates are speculative and are not commitments.

Inputs:
- the owner's decisions [MC1–MC8 and P3](../../DECISIONS.md#mortal-cultivation-chunk-6-ratification);
- the balance results ([14](14-Q3-BREAKTHROUGH-RESULTS.md), method in [09 §9.8](09-BALANCE-MODEL.md#98-q3-circumstance-driven-breakthroughs));
- the [content catalog](15-CHUNK-6-CONTENT-CATALOG.md);
- the [Codex handoff](17-CODEX-HANDOFF-CHUNK-6.md), which turns this plan into an assignment.

## 16.1 Gameplay deliverables

Six deliverables, each a playable step. Presentation is built with each one, not saved for the end (observable gameplay, S25). Tiers follow [VERIFICATION-TIERS](../../VERIFICATION-TIERS.md).

| # | Deliverable | What the player gets | Main work | Tier |
|---|---|---|---|---|
| **A** | **The ladder** | Ranks 1–5 × four stages; the aperture changes colour with rank; walls fill as essence is spent; a pacing setting | Generalize the essence stock to rank-qualified quality (20 qualities); wall requirements from data; minor-stage advance for every rank; pacing presets (accelerated default, canon-inspired, custom); save migration from schema 1 | T3 |
| **B** | **Stones and the essence gizmo** | Pawns sit and absorb stones, which visibly leave the stack; the player chooses which essence to spend or keep | Absorption job (manual order and autonomous); per-pawn permission and daily budget; colony treasury reserve; native-style essence selection gizmo (B31) with a spend policy that preserves higher qualities where practical (MC3) | T2, T3 for conservation |
| **C** | **Breakthroughs and aperture integrity** | A dramatic, interruptible breakthrough session; cracks spread, then the wall shatters or recovers; preparation matters; failures cost essence and time, never nourishment | Durable assault process (planner, temporary damage, crack recovery, concentration, session limit); outcomes and messages; aperture structural integrity, damage and leakage as a separate state; hooks for dangerous circumstances, methods, assistance and aptitude modification | T3 |
| **D** | **Autonomous cultivation** | A Cultivate block in the timetable; pawns cultivate on their own, absorb stones within budget and attempt breakthroughs only when permitted and feasible | Cultivate time assignment (PA-7); voluntary cultivation in suitable Anything periods; four permissions (autonomous cultivation, minor breakthroughs, major breakthroughs, rare aids); feasibility check so hopeless attempts are explained, not spammed | T2; T3 for the timetable and priority save check (S17) |
| **E** | **Gu capacity and activation requirements** | Apertures hold more than two Gu; each Gu has its own requirements; higher-quality essence powers lower-rank Gu more cheaply | Remove the two-Gu limit; a generous technical cap; requirement schema separating refinement, containment and activation (MC8); data for existing species | T3 for custody, T2 for activation |
| **F** | **Content and presentation** | The Relic Gu family; Liquor Worm working at every rank; Rank 2–5 aperture art; breakthrough effects | Relic Gu species and acquisition; Liquor Worm generalization; optional green bamboo wine (owner decision); art integration | T1/T2 |

**Suggested order:** A → B → C → D → E → F. A, B and C make the ladder playable from start to finish, which is a sensible first owner check. E is independent of C and D and could be done earlier if useful. Art for F can be produced in parallel by a separately authorized art worker; integration comes last.

**Speculative effort** for one implementation agent, including verification at the given tier:

| Deliverable | Working days |
|---|---:|
| A | 3–5 |
| B | 2–4 |
| C | 4–7 |
| D | 2–4 |
| E | 2–3 |
| F (code; art separately) | 2–4 |
| **Total** | **15–27** |

These ranges are not guarantees.

## 16.2 Effect on the December 31 target (S3)

Today is 2026-12-14. The ratified Chunk 6 is larger than the earlier Chunk 6 sketch, and the immortal slice I-1 depends on it: ascension needs Rank 5 Peak, the breakthrough process and stable essence and rank interfaces. **With one implementation agent, completing Chunk 6 and then I-1 by December 31 is unlikely.** The blocker is scope against single-worker throughput, not a technical obstacle.

> **Superseded by the immortal ratification (2026-12-14):** the full forecast, covering Chunk 6 and the ratified immortal slice, is in [18.8](18-IMMORTAL-SLICE-PLAN.md#188-revised-delivery-forecast).

The smallest meaningful options, for the owner:
1. **Keep the sequence** (Chunk 6, then I-1) and move the date.
2. **Stabilize interfaces I1, I2, I4 and I5 (16.6) during deliverables A and C**, then build I-1 alongside D–F with a second worker. This needs authorization for that worker and an integration plan.
3. Reduce within the immortal slice using the existing [fallback ladder](05-IMMORTAL-DELIVERY-PLAN.md#fallback-if-the-date-is-at-risk). No Chunk 6 scope is reduced by this plan.

## 16.3 Decisions still needed

The plan can start without these, but each must be settled before the deliverable named.

| # | Question | Needed before | Recommendation |
|---|---|---|---|
| 1 | **Liquor Worm's breakthrough effect** (CR50). Canon says it helps; the mechanism is unknown, and today it cannot refine Peak essence. The model shows the barrier is very sensitive to potency (a +25 % effect lifts a 40 % C-grade past Rank 2→3). | C, F | Generalize its refining to every rank and stage now. Give it no Peak or breakthrough effect until CR50 is answered. |
| 2 | **Green bamboo wine:** include in Chunk 6? | F | Include it if art capacity allows; it is small and gives Liquor Worm its proper food. |
| 3 | **Where cultivation proficiency lives.** Stone absorption during a breakthrough depends on experience [C·V 92], and the model shows it is load-bearing. This is the first concrete consumer of practical proficiency (P1, P2). | C | A single practice value on the aperture now, labelled as the seed of the proficiency store, migrated into the general store when Chunk 8 introduces it. |
| 4 | **Existing saves and pacing.** The accelerated preset multiplies the Rank 1 walls by 4, so walls in progress take longer; nothing is lost. | A | Apply the accelerated default to existing saves, with a one-time letter explaining the change; keep nourishment. |
| 5 | **Breakthrough session length:** 12 game hours for an ordinary cultivator, longer with preparation (model). Canon assaults last days; a pawn must eat and sleep. | C | Accept the single-session rule; provisions and a sealed chamber lengthen it. |
| 6 | **Technical Gu cap** per mortal aperture | E | 64, justified by interface layout and worst-case inspection cost, never reached in normal play |
| 7 | **Relic Gu in Chunk 6:** all five ranks or Ranks 1–3; acquisition through traders and events | F | All five, one template, tinted art; effect provisional until CR3 |
| 8 | **Which dangerous circumstances ship in Chunk 6.** Canon gives no lasting damage for ordinary failure, and pressure and leakage are unverified (CR51). | C | Ship the integrity state, its presentation and one clearly dangerous case: forcing a breakthrough while injured or under attack can cause backlash and integrity damage. Add method-specific dangers with their Gu. |

## 16.4 Save migrations and compatibility

**Current state** (read from source on the research branch, which matches `main` in these files):
- `Hediff_Aperture.Cultivation.cs`:
  - essence schema 1 (`guEssenceSchema`), with four Rank 1 quality keys (`guEssenceInitial`, `guEssenceMiddle`, `guEssenceUpper`, `guEssencePeak`), `guRankOneStage`, `guWallNourishment` and `guWallWorkTicks`;
  - wall goals hard-coded for Rank 1 only (line 27);
  - Liquor Worm refining limited to Rank 1 (line 73).
- `Hediff_Aperture.cs`: `guAptitude`, `guRank`, `guExtremePhysiqueId`, `guApertureId`. Capacity equals the aptitude percentage.
- `GuIndividualRegistry.Aperture.cs:16`: `MortalApertureCapacity = 2`, used by the gizmos and the Aperture tab.
- `GU_Cultivation` work type ("Cultivate", spring nourishment), and the `GU_NourishAperture` and `GU_NourishAtSpring` jobs.

| Change | Migration | Risk and check |
|---|---|---|
| Essence stock to 20 rank-qualified qualities (A) | Schema 2. On loading schema 1, read the four existing keys into the Rank 1 slots and `guRankOneStage` into the minor stage. Schema 0 keeps its existing path. Write new keys; never reinterpret old ones. | Fresh-process load of genuine older saves. Conservation: total essence before equals total after. |
| Wall requirements from data and pacing (A) | Keep `guWallNourishment` as is. **Replace the destructive load clamp** (`Math.Clamp(wallNourishment, 0, WallGoal)`, line 197): if a faster pace lowers the goal, the wall is simply ready, and nothing is cut. | A save made under a slower pace and loaded under a faster one keeps every unit |
| Pacing setting (A) | Stored per save, so player and NPC rules agree and saves are portable. Existing saves get the accelerated default (decision 4). | Load an old save: letter shown once; values unchanged |
| Breakthrough state (C) | New keys for temporary damage, session progress and preparation snapshot. On load mid-assault, the job resumes if the pawn continues; otherwise temporary damage recovers by the rule. | Save mid-assault, fresh-process load, both branches |
| Aperture integrity (C) | New key, default intact for old saves | Old saves load intact |
| Practice value (C) | New key, default 0 (decision 3) | — |
| Permissions and budgets (B, D) | New per-pawn keys, default **off** for major breakthroughs and rare aids and **on** for autonomous cultivation and stone recovery within a modest budget [A]. Colony reserve stored per save. | Old saves: no stones spent until permitted beyond the default budget |
| Cultivate time assignment (D) | New `TimeAssignmentDef`; timetables save Def references, so existing hours are untouched | **S17 lesson:** check work priorities and timetables on a genuine older save, including third-party work types and time assignments. Removing the mod leaves missing Def references: document it. |
| Two-Gu limit removed (E) | No data migration; existing claims stay valid. Interface paths that assumed two slots must handle more. | Save with more than two claims; fresh-process load; custody audit |
| Activation requirements (E) | Data only; existing species get explicit defaults that keep today's behaviour at Rank 1 | Existing ability tests unchanged |
| Relic Gu and wine (F) | New Defs only | — |

**Preserved:** package ID, every existing Def name (`GU_ApertureRank1`–`5`, `GU_LiquorWorm`, `GU_PrimevalStone`, `GU_Cultivation`, `GU_NourishAperture`), every existing Scribe key, custody semantics, and the mortal-aperture and immortal-environment split.

**Downgrade:** a save written by schema 2 is not supported by older builds. The release notes must say so.

**Compatibility:**
- Society Core keeps its default-allow permission seams (C1, C2). Stone and aid permissions call a seam that a later stipend system can override.
- The five DLCs remain canonical (D1); Core-only is a smoke test.
- Mods that add time assignments or replace the timetable need a check.
- The installed combined candidate is not touched. Testing uses disposable copies of the owner's saves only with permission.

## 16.5 Verification plan

Risk tiers per [VERIFICATION-TIERS](../../VERIFICATION-TIERS.md). Results are reported as actual execution, static analysis, stub tests or owner reports, never mixed.

| Area | Tier | Tests |
|---|---|---|
| **Essence arithmetic and planner** | Stub (domain) | Stock operations across 20 qualities. Spend policies: lowest first, preserve high, require a minimum quality. The breakthrough planner checked against golden cases from [14](14-Q3-BREAKTHROUGH-RESULTS.md): the natural-barrier table, rows 25–95 %. |
| **Realistic progression** | T2 native, T4 domain | **Native:** a test-only custom pace (for example ×0.05) runs Rank 1 to Rank 5 Peak in minutes with real jobs, stones and breakthroughs. **Domain:** a long-horizon run of the shipped rules reproduces the model's tendencies (D 2, C 3, B 4, A 5 at ordinary investment) within tolerance. **Natural barrier:** a 40 % C-grade stalls at Rank 2 Peak with ordinary means and passes with preparation or a permitted aid. |
| **Interrupted breakthroughs** | T3 | Draft, mental break, injury, hunger, sleep, fire or raid alarm, and leaving the map during an assault. Each ends the session cleanly: temporary damage lost or recovering by rule, nourishment untouched, stones consumed only for elapsed time. Save mid-assault, then a **fresh-process load**, on both the resume and the abandon branch. |
| **Resource conservation** | T3 | Stones consumed equal essence gained divided by yield; nothing lost or duplicated by interruption, load or rejected jobs. Essence ledger closed across a breakthrough. A Relic Gu is consumed exactly once (custody registry). |
| **Autonomous cultivation** | T2/T3 | The Cultivate block is honoured; voluntary cultivation happens in Anything periods only when needs are met. Each of the four permissions blocks its action. Rare aids are never used without permission. Budgets and the treasury reserve hold. Emergencies (raid, draft, fire) pre-empt cultivation; assigned duties keep priority (PA rules). |
| **Gu capacity and activation** | T3/T2 | More than two claims, inspection and the interface; save and fresh-process load; custody audit. Activation requirements and the quality-efficiency rule. No penalty applies merely for a rank gap. |
| **Migration** | T3 | Disposable copies of genuine older saves (a 5B-accepted save and the combined-candidate save, with owner permission). Schema 0 and 1 to 2, with conservation. Work priorities and timetables unchanged (S17). |
| **Presentation** | T1 | Rendered checks of the Aperture tab for Ranks 1–5, cracks and integrity, the gizmo, effects and letters |
| **Performance** | T4 | 25 and 50 autonomous cultivators on one map: tick cost per cultivator, breakthrough planner cost, no per-tick allocation in hot paths |
| **Environment** | — | All five DLCs canonical; a Core-only smoke test |
| **Owner acceptance** | — | `scripts/verify-install.ps1` with the exact native-tested payload and a SHA-256 receipt; no rebuild after native verification |

**Not run here.** Native campaigns are not authorized by this plan. Every test above is planned, not executed.

## 16.6 Interfaces to stabilize before parallel work

Parallel refinement (Chunk 8) and immortal (I-1) development both depend on Chunk 6. These interfaces must be fixed first, so the parallel work does not build on moving ground.

| # | Interface | Consumers | Stabilize by |
|---|---|---|---|
| **I1** | **Essence quality and stock:** a rank-plus-stage quality type; spend policies; reservations; the potency function. Immortal essence is a separate kind (`essenceKind` already exists on `GuApertureRankDef`). | Activation (E), refinement costs (Chunk 8), ascension (I-1) | End of A |
| **I2** | **Cultivation state and events:** rank, minor stage, at-Peak, and events for minor advance, breakthrough success or failure and integrity change | Letters, ascension trigger (I-1), attainment (Chunk 8), NPCs (Chunk 10) | End of A, events completed in C |
| **I3** | **Gu requirement schema:** refinement, containment and activation kept separate (MC8) | Activation (E), recipe refinement (Chunk 8), immortal Gu | Start of E; **before Chunk 8 starts** |
| **I4** | **Durable cultivation session:** saved progress, interruption and decay semantics, preparation inputs | Breakthroughs (C), ascension calamity and tribulation (I-1), long refinement (Chunk 8) | End of C |
| **I5** | **Containment boundary:** mortal aperture claims against immortal environment custody | Capacity (E), immortal aperture (I-1) | Start of E |
| I6 | Aptitude and integrity modification | Aptitude Gu, Man-Beast, healing, dangerous methods | During C |
| I7 | Cultivation proficiency (decision 3) | Assault absorption (C), refinement proficiency (Chunk 8) | During C |
| I8 | Resource permission seam (stones, aids, budgets, reserve; Society Core default-allow) | Refinement materials (Chunk 8), stipends | During B |
| I9 | Pacing provider | NPC generation (Chunk 10), immortal pacing (I-1) | End of A |

I1–I5 are the gate for parallel work; I6–I9 may follow. The combined list, including the immortal interfaces I10–I15, is in [20-SHARED-INTERFACES.md](20-SHARED-INTERFACES.md).

## 16.7 What this plan avoids

The plan stays within the owner's "avoid unnecessary infrastructure" direction:
- no new work type (PA-1);
- no generic experience bar;
- no new building framework: preparation uses native rooms and needs;
- no universal Gu pressure or weight penalty;
- no soul, Wisdom or mental systems, only hooks;
- no Bone Flesh Unity, Man-Beast or aptitude Gu items.
