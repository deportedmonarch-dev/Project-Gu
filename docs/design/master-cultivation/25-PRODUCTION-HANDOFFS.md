# 25. Production handoffs after Q2 (Tracks A and B)

Status: **in force.** The owner accepted the combined candidate as the production base on 2026-12-14 ([S28](../../DECISIONS.md#strategy-and-process)). The exact `production/base` commit is in the launch record (`~/.projectgu/ops/PRODUCTION-LAUNCH.md`) and is added to the register with the first integration commit. The ChatGPT review amendments R1–R8 apply throughout. This file does not reopen design decisions.

## 25.1 Production base

| Item | State found on 2026-12-14 |
|---|---|
| Combined candidate | `integration/spring-manual-arch` at `f945666` (worktree `Project-Gu-combined`), clean. Payload source `ca5473a`; `674fef2` and `f945666` change only live-verification tests |
| Relation to `main` | `main` = `origin/main` = `31f1006` is an ancestor; the candidate is 22 commits ahead and `main` 0 ahead, so it fast-forwards |
| Installed build | Real Mods DLL SHA-256 `542061D5…9218`, the candidate's native-tested DLL (receipt `~/.projectgu/install-combined-candidate/INSTALL-RECEIPT.txt`, RESULT PASS); rollback kept |
| Design branch | `research/master-cultivation-design` is `f945666` plus documentation commits only. Outside `docs/` it changes one line of `AGENTS.md` |
| Recorded acceptance | S24 approved *building and verifying* the candidate. On 2026-12-13 the owner accepted its engineering verification and QA-01 closure and installed it for playtesting. **No decision-register entry yet accepts it as the production base** |

**Gate:** consolidation waits for the owner's acceptance. The shortest meaningful checklist, in the installed build:

1. An existing save loads without errors, and its cultivators, Gu and springs are intact.
2. A colonist cultivates at a spirit spring, leaves, and the managed return works after a save and reload.
3. The Ancestral Moonlight Manual looks right closed, while reading and shelved, and reading works.
4. Nothing you played before (5B feeding, hunting, apertures) has regressed.
5. Two open items are accepted as they are: the duplicate wild placeholder, and preliminary spring performance figures.

A reply such as *"Combined candidate accepted as the production base"* is enough. Claude then records it in the decision register.

**Consolidation once accepted** (local only; no push, no change to `main` without separate authorization):
1. Create the local branch `production/base` from the design branch head (the candidate plus the approved design documents). This is a fast-forward of `main`, so nothing is merged and no research or test-only branch is brought in.
2. Check that `git diff f945666 production/base` is empty outside `docs/` and `AGENTS.md`. The payload source is then byte-identical to the native-tested candidate.
3. Base verification: build and run the managed verification (`scripts/verify.ps1`). The native evidence of campaign `a53a5b2c` is reused because the code has not changed. No new native campaign is needed.
4. Record the exact `production/base` commit in the decision register. Both workers start from it.

## 25.2 Contract freeze by consumer (review R6)

A contract is frozen when it has types and method signatures, documented semantics, a test double and one owner. Contracts are frozen **only when their first consumer needs them**.

| Step | When | Contracts | Owner | Test double |
|---|---|---|---|---|
| **K-A** | Track A, days 1–2 | I1 essence quality and stock (mortal kind; the immortal kind name reserved), I2 cultivation state and events, I9 pacing provider, I17 personal progression store with I7 proficiency, migration versioning | Track A | Track A's own fixtures |
| **K-B** | Track B, days 1–2, in parallel | I10 environment record and representation, I11 placement and transfer, the address-allocation contract on `GuUndergroundAddressLayer` | Track B (address layer reviewed by the integration owner) | A development action that gives a chosen pawn an environment, with no Chunk 6 dependency |
| K-C | Before Track A deliverable C | I4 durable session, I6 aptitude and integrity | Track A | Stub session |
| K-D | Before Track B starts ascension (I-1b) | I5 containment, I14 human qi providers; I1, I2 and I4 already frozen | A and B jointly, through the integration owner | Debug Rank 5 Peak pawn |
| K-E | First consumer of each | I3 (Chunk 6 E), I16 (Chunk 6 F), I12 and I15 (I-1d), I13 (I-1c), I18 (husbandry) | Producer of each | As listed in file 20 |

**Integration owner: Claude.** It serializes every change to four shared areas:

- **the mortal aperture core** (`Hediff_Aperture*`, `GuCultivatorRecord`, `AptitudeRules`), changed only by Track A, which owns it;
- **the Gu custody registry** (`GuIndividualRegistry*`, `GuIndividualMapCustody`);
- **the shared save roots** (`GuWorldComponent.Load.cs` and every other `ExposeData` root);
- **environment address allocation** where it meets the existing underground systems (`GuUndergroundAddressLayer`, `GuPocketSiteDef`, `GuIndependentSite`).

A worker that needs a change in one of these areas asks for it and does not make it. Claude reviews it and the owning track applies it.

**Semantic integration checks.** File isolation is not enough. Each checkpoint, and each change to a shared area, checks:

- that every Def name is unique: Track B's new Defs use the prefix `GU_Immortal`/`GU_BlessedLand`, and Track A keeps the existing names;
- the Harmony patch targets: any method patched by both tracks triggers an integration review (18 files patch today; none are Track B's yet);
- that Scribe keys are unique: Track B's new keys use the prefix `guImmortal`, and existing keys are never renamed;
- the initialization order (`GameComponent` construction, `FinalizeInit`, `PostLoadInit`) for every new component;
- world serialization: one save made with both tracks' work loads correctly in a fresh process;
- shared event behaviour: I2 events have no ordering assumptions between subscribers.

## 25.3 Track A assignment: mortal cultivation (Codex)

- **Branch and worktree:** `feature/c6-mortal-ladder`, worktree created by the Orchestrator and fast-forwarded to `production/base`. Do not reuse `Project-Gu-trackA` (`feature/alpha6-5b`, already consolidated).
- **Read first:**
  - [16](16-CHUNK-6-IMPLEMENTATION-PLAN.md), [17](17-CODEX-HANDOFF-CHUNK-6.md) and [20](20-SHARED-INTERFACES.md);
  - this file;
  - `docs/DECISIONS.md`, rows MC1–MC8, C6-D1–C6-D8, S25 and S27;
  - `AGENTS.md` and `docs/VERIFICATION-TIERS.md`.
- **Scope, in order:**
  1. **K-A.** Then deliverables **A** and **P**:
     - the Rank 1–5 ladder with four minor stages per rank;
     - a rank-qualified, mixed-quality essence stock;
     - non-destructive save migration (it removes the destructive load clamp);
     - data-driven pacing and wall requirements;
     - the separate personal progression store, with cultivation proficiency as its first consumer.
  2. Then, following their dependencies, **B** (stone absorption and the native-style essence gizmo), **C** (persistent breakthrough sessions, integrity and danger, after K-C), **D** (autonomous preparation and cultivation), **E** (Gu capacity and activation requirements) and **F** (Liquor Worm 4:1 at Rank 1, alcohol, Relic Gu and approved presentation).
- **Numbers.** Wall and pacing values are Def data. Use the values in file 16 until M1 replaces them. **The ladder and the store do not wait for M1.** Final breakthrough tuning needs the corrected M1 evidence and the unchanged owner targets.
- **Owns:**
  - the mortal aperture core;
  - aperture and cultivation Defs;
  - the progression store;
  - its own new save sub-objects;
  - the migration code (save-root edits go through the integration owner).
- **Does not touch:** `Underground/`, the pocket and site code, custody internals, or the spring code except as a consumer.
- **Checkpoint A1 (foundation, target 31 December):**
  - the ladder and minor stages are visible in the aperture tab;
  - the mixed-quality stock is visible;
  - disposable copies of existing saves migrate with nothing lost (the legacy save from `665312bd` and current playtest saves);
  - proficiency grows and persists;
  - fresh-process save and load passes (T3);
  - the existing regression profiles still pass.
- **Verification tiers:** A, P, B and C are T3, with fresh-process save and load and migration from disposable copies. D and E are T2 (T3 where they persist). F is T2, plus T1 for presentation, and must show the refined-essence activation advantage.
- **Stop and report if:**
  - migration would require renaming a Scribe key or Def name;
  - a frozen contract must change;
  - a file outside its ownership must change;
  - the same unit fails native verification twice without an identified cause;
  - the work reaches checkpoint A1, before starting B;
  - any install, push or merge is involved.

## 25.4 Track B assignment: immortal environments (Codex)

- **Branch and worktree:** `feature/immortal-environment`, created by the Orchestrator and fast-forwarded to `production/base`. `research/immortal-feasibility` and `trackB/probe` are evidence to consult, not a base.
- **Read first:**
  - [18](18-IMMORTAL-SLICE-PLAN.md), especially 18.3, 18.3.1–18.3.3 and E1–E8;
  - [19](19-IMMORTAL-CONTENT-CATALOG.md) and [20](20-SHARED-INTERFACES.md);
  - this file;
  - `docs/DECISIONS.md`, rows IM1–IM9 and S26;
  - RFC-0006 §4.1 and §4.4;
  - the feasibility evidence on `research/immortal-feasibility`.
- **Scope, in order:**
  1. **K-B.** Then **I-1a**:
     - persistent environment identity, ownership and location records;
     - address allocation compatible with the underground layer;
     - physical generation and persistence;
     - remote viewing.
  2. Then **I-1e**:
     - opening and closing entrances;
     - physical placement, with owner entry only when the aperture is placed;
     - retraction as one conserving transaction;
     - authorized transfers of goods and pawns.
  3. Then death continuity (I-1f) and internal time and economy (I-1d, settlement per 18.3.3) as their contracts permit.
  4. Ascension and calamities may be built against test doubles. Their acceptance needs the real Track A systems and the owner's content decisions.
- **Rules:**
  - Carried state, placement, entrance openness, pawn location and map loading stay separate (18.3.1).
  - The owner ordinarily stays outside a carried aperture.
  - The allowance of two loaded lands is configurable and experimental. It does not limit the world's immortals.
  - Abstract lands materialize from their seed plus their ledger (18.3.2).
  - Never claim that unloading an inhabited land is solved.
  - Reuse accepted production mechanisms (`GuUndergroundAddressLayer`, pocket sites, `GuIndependentSite`, transfer transactions). Do not transplant probe gameplay semantics.
- **Owns:** a new `Immortal/` source folder, new `GU_Immortal*` Defs, `guImmortal*` save keys, and the assigned address-layer changes (reviewed by the integration owner).
- **Checkpoint B1 (target 31 December where achievable):**
  - A development action creates a blessed land for a pawn, and it persists through fresh-process save and load.
  - It can be viewed remotely.
  - An entrance opened on the carried aperture lets a colonist and goods cross while the owner stays outside.
  - The aperture is placed at a world site; the owner enters and leaves.
  - Retraction returns the owner outside and keeps the environment.
  - The census reports zero location violations.
  - A third land beyond the allowance starts abstract and refuses entry with an explanation.
  - Verification is T3, plus the T4 loaded-map cost of two lands.
- **Stop and report if:** an existing underground address or save key would change; a Track A file needs editing; a frozen contract must change; the same unit fails native verification twice without an identified cause; the work reaches checkpoint B1; any install, push or merge is involved.

## 25.5 Launch (after 25.1 is recorded)

The Orchestrator daemon was not running on 2026-12-14. In PowerShell:

```powershell
$ao   = "$env:LOCALAPPDATA\Programs\agent-orchestrator\resources\daemon\ao.exe"
$base = git -C "$env:USERPROFILE\Downloads\Project-Gu-master-design" rev-parse production/base
& $ao start
& $ao spawn -p project-gu-agent-foundation --harness codex --effort medium --base main --branch feature/c6-mortal-ladder `
  --name "Track A - mortal cultivation" --prompt "Read and follow docs/design/master-cultivation/25-PRODUCTION-HANDOFFS.md section 25.3 after fast-forwarding to $base. Start with contract step K-A."
& $ao spawn -p project-gu-agent-foundation --harness codex --effort medium --base main --branch feature/immortal-environment `
  --name "Track B - immortal environments" --prompt "Read and follow docs/design/master-cultivation/25-PRODUCTION-HANDOFFS.md section 25.4 after fast-forwarding to $base. Start with contract step K-B."
& $ao session ls
```

`--base main` starts from `origin/main` (`31f1006`). The base is local, so fast-forward each new worktree before the worker begins. Use the path that `ao session ls` reports:

```powershell
git -C <worktree> merge --ff-only $base
git -C <worktree> rev-parse HEAD   # must equal $base
```

Claude runs the approval supervisor (`~/.projectgu/ops/supervisor/supervisor.js`) for routine approvals. Owner-reserved operations stay with the owner.

## 25.6 Native verification allocation

- One machine-wide lock: `~/.projectgu/native.lock`, through `Invoke-NativeLocked.ps1`. On 2026-12-14 it was free and no RimWorld process was running.
- Before each campaign, a worker checks the lock and RimWorld processes. It never stops a process it did not start.
- **One charter per lock acquisition.** Owner acceptance runs take priority. Track A and Track B otherwise take turns. Claude settles conflicts.
- Use disposable save copies only. Original saves and the installed candidate are protected.
- Each run appends its start and end times, profile, tier and result to `~/.projectgu/ops/throughput.csv`. Future forecasts use these measurements (R7).

## 25.7 Supporting workers

- **Now: one art worker (Antigravity).** It prepares aperture artwork for the rank and minor-stage display and the blessed-land entrance (open and closed, both sides), using the vanilla-art skill. Art is slow and off the critical path, so starting it now shortens the path to the checkpoints. It writes no code; integration is done by the owning track.
- **Deferred until a trigger:**
  - wine and Relic Gu definitions: when I16 is frozen, before deliverable F;
  - independent regression fixtures: if migration fixtures delay Track A;
  - canon research: Claude, as needed;
  - Prove the Floor investigations: only for a real engineering barrier, such as the unloading of inhabited lands.
- The corrected M1 investigation stays with Claude (file 24, 09 §9.10).

## 25.8 Checkpoints

- **31 December 2026, the foundation checkpoint.** It is ambitious, and it is not completion of the immortal slice:
  - the reconciled base;
  - frozen K-A and K-B contracts;
  - checkpoint A1;
  - checkpoint B1 where achievable, with placement and retraction as the demonstration target;
  - the corrected M1 investigation;
  - aperture artwork in progress.

  Ratified scope and persistence are not cut to meet the date.
- **Next owner acceptance checkpoint:** A1 and B1 together in one disposable-copy native build, played by the owner. The test is to see a cultivator's ladder and stock after migration, then place a blessed land, walk in and retract it.
- **G1–G10** (file 18.4) remain stage-specific decisions, each needed only before its stage. No further questionnaire is needed before the environment foundation (R8).

## 25.9 Freeze record (2026-12-14)

The semantics of K-A and K-B are frozen as written in [20](20-SHARED-INTERFACES.md) (I1, I2, I9, I10, I11, I17), [18.3.1–18.3.3](18-IMMORTAL-SLICE-PLAN.md) and 25.2. The following are frozen now:

| Item | Track A | Track B |
|---|---|---|
| Source folder | Existing aperture files plus `Cultivation/` and `Progression/` for new types | `Immortal/` |
| New Def names | Existing names kept; new ones `GU_Cultivation*`, `GU_Progression*`, `GU_Essence*` | `GU_Immortal*`, `GU_BlessedLand*` |
| New Scribe keys | `guCultivation*`, `guProgression*`, `guEssence*`; existing keys never renamed | `guImmortal*` |
| Save root | Its own sub-object under `GuWorldComponent`, registered through the integration owner | Its own `GameComponent` (`GuImmortalEnvironments`) or a sub-object, registered through the integration owner |
| Harmony | New patches listed in the checkpoint report; none on methods the other track patches | Same |

**Each track's first commit** contains only the contract code: interfaces, value types, events, the test double, and an XML-documented summary of semantics. It has no feature behaviour. The integration owner reviews it and records the freeze in 20. Feature code starts after that review. A later change to a frozen contract needs the integration owner's agreement and a note to the other track.

## 25.10 Wind-down and resumption (2026-12-14)

Codex usage ran out; both workers were wound down on the owner's instruction. Codex workers are not relaunched until the owner authorizes it ([S30](../../DECISIONS.md#strategy-and-process)). All work is local; nothing is pushed, installed or merged.

| Track | Branch | Head | State | Handoff |
|---|---|---|---|---|
| A | `feature/c6-mortal-ladder` | `2585d59` | **A1** and **deliverable B** complete; A1 accepted at integration level; StoneAbsorption T3 exit 0 (DLL `97D72282…`) | `docs/agent/handoff/feature/c6-mortal-ladder.md` on the branch |
| B | `feature/immortal-environment` | `8817bce` | I-1a foundation **in progress**; committed unchanged by Claude at wind-down; managed verification exit 0 (170 PASS); no native run | `docs/agent/handoff/feature/immortal-environment.md` on the branch |

**Track A next step.** Deliverable **C** (persistent breakthrough sessions, integrity and danger) needs **K-C** frozen first (integration owner), then follows file 16. Final breakthrough tuning needs the M1 evidence (09 §9.10 leaves the H1 2.7–2.8 cliff unresolved). Per S32, C's acceptance criteria include visible crack spread, a visible pause to eat or sleep and return, and a legible shatter or hold.

**Track B remaining requirements for B1.**
1. Run the I-1a contract check (managed plus live fixture build).
2. Native `ImmortalFoundation` (`-Parallel 1`, all five DLCs): generation and fresh-process reload.
3. Prove the five approved conditions: existing underground addresses byte-identical (managed plus a native load of the hash-verified legacy fixture); no shared tile between underground and immortal sites, including after reload; owner traceable after death or leaving the map; old saves load with an empty component; address-layer diff reported.
4. Replace the folder-copy legacy path (`PROJECTGU_IMMORTAL_OLD_SAVES`) with the hash-checked, read-only fixture copy used by Track A.
5. Commit and report B1. Then I-1b onward, applying G1–G10 as decided in S30.

**Integration.** The shared runner's `ValidateSet` line conflicts between the tracks (`CultivationFoundation`, `StoneAbsorption` versus `ImmortalFoundation`); the integration owner resolves it when combining A1 + B with B1. The combined build is then verified and offered for owner acceptance.

**Applies to every future handoff.** State visual acceptance criteria (S32). Respect the observer-oriented simulation doctrine (S31): name the gameplay consumer of any new framework, bound recurring work, and measure where a scaling risk is plausible rather than running longevity campaigns by default.

**Approval queue fault.** AO lost a Codex approval twice, both times after it hibernated and woke the session's chat host. Idle chat hibernation is now off, and the supervisor flags `LOST-APPROVAL` after five minutes (`~/.projectgu/ops/supervisor/README.md`).
