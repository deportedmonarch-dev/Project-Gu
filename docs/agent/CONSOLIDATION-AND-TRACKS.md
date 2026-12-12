# Repository consolidation and parallel tracks (FR-01a)

Audit date 2026-12-12, by read-only Git inspection. Owner authorization: [S8](../DECISIONS.md#strategy-and-process).

**Executed 2026-12-12 ([S13](../DECISIONS.md#strategy-and-process)):**
- `scripts/verify.ps1` passed on `7db1d3a` (exit 0, no failures, clean tree).
- `feature/alpha6-gu-hunting` was pushed (`3c405cc..7db1d3a`) with its upstream set.
- `main` was fast-forwarded (`229df4e..7db1d3a`).
- All five tags in §2 were pushed.

Local cleanup (§2) was **not** done: no branch was deleted and no worktree removed. Section 5 gives the track worktree commands.

## 1. Audit findings

**Integration head.** `feature/alpha6-gu-hunting` at `26275c7` contains every accepted line:
- 0.2.5 / `v0.2.5`;
- Gu Framework V2 (`09555fb`);
- M1 clan start (`bd45fef`);
- Alpha 1–3;
- Alpha 4A (`95725cb`) and 5A (`d82c723`);
- Alpha 5B owner-accepted `c86bf6b` and integration `155806c`;
- Alpha 6 Slices 0–4 (`4faad1f`);
- Black Boar integration (`cf79ee1`);
- hunting Slices 5A-1 through 5A-4a.

Each was confirmed with `git merge-base --is-ancestor`.

**Unpublished work.** Local `feature/alpha6-gu-hunting` has no upstream set. It is **2 commits ahead** of `origin/feature/alpha6-gu-hunting` (`3c405cc`): `4b10ebe` (scouting waypoints) and `26275c7` (spring passage artwork). These are the only unpublished commits on the accepted line.

**main.** `main` = `origin/main` = `229df4e` (0.2.5 merge). It is an **ancestor of `26275c7`**, 84 commits behind. **main can be fast-forwarded.** No merge commit is needed.

### Branches with commits not in `26275c7`

| Branch | Unique commits | Content check | Action |
|---|---|---|---|
| `feature/m0-tps-harness` (local and origin, `1ff75b2`) | 1, patch-unique | TPS measurement harness: `tests/ProjectGu.TpsProbe/*`, `TpsProbeChecks.cs`, `docs/TPS-MEASUREMENT.md`, runner changes. **Not present in HEAD.** | **Preserve.** It is the candidate T4 performance tool. Forward-port it when a T4 budget is first needed. |
| `feature/alpha6-wild-gu-ecology` (local `2cd6d0b`, origin `93a562b`) | 1, local only, unpublished | Black Boar wild artwork. All four PNG blobs are **byte-identical** to HEAD. | Content is superseded. Tag before deleting the local branch. |
| `research/alpha6-wild-gu-ecology` (`a2217d5`, also on origin) | 1, patch-unique | Research closeout docs. RFC-0007 and the readiness docs were later evolved in HEAD. | Preserve via the remote branch or a tag. Safe to drop locally after tagging. |
| `feature/alpha6-owner-art-integration` (`c863a3b`, origin) | 3, all patch-equivalent to HEAD | Already integrated under different SHAs | Safe to archive |
| `agent-foundation-local` / `origin/docs/agent-foundation-pilot` (`38022cb`) | 2, patch-equivalent | Agent onboarding docs, already in HEAD | Safe to archive |
| `ao/aperture-requirements/root`, `ao/project-gu-agent-foundation-{2,3}/root` (`2afe8c8`) | 1, patch-equivalent | Orchestrator pilot roots, stale | Safe to archive after the orchestrator is re-pointed (section 4) |

**Fully contained in `26275c7`, safe to archive:**
- `feature/alpha1-clan-gu-loop`, `alpha2-moonlight-gu-combat`, `alpha3-liquor-worm`, `alpha4a-aperture-tab`, `alpha5a-gu-feeding`, `alpha5b-playtest-corrections`;
- `alpha6-regional-ecology`, `alpha6-site-continuity`, `alpha6-spring-diversity`, `alpha6-stone-skin`, `alpha6-white-boar`;
- `gu-bodily-cultivation`, `gu-framework-0.2.5`, `gu-framework-v2`, `m1-clan-start`, `phase3b-multi-gu-aperture`, `rank1-cultivation-foundation`;
- `spirit-spring-ecology-visual-overhaul`, `underground-pocket-probe`, `underground-spirit-spring`;
- `fix/alpha3-spirit-spring-encounters`, `integration/alpha5b`, `integration/alpha6-black-boar`;
- local `main`.

### Worktrees with local state (do not remove)

| Worktree | State |
|---|---|
| `gu-s0r` (detached at `a4d40a5`, an ancestor) | **4 modified and 2 untracked test files** (Slice 0 repro fixture: `LiveSlice0Repro.cs`, `Defs/Slice0.xml`, runner and live-check edits). This is unique uncommitted work. Preserve it, or commit it to `archive/slice0-repro` with owner approval. |
| `Project-Gu-alpha6-implementation` | Untracked `ArtInbox/`, which may hold owner artwork. Do not remove. |
| `Project-Gu-github-ready-0.2.4` | One untracked stray file `System.Drawing.Bitmap`. Ask the owner before removing. |

The other 16 worktrees are clean on fully contained branches.

## 2. Integration procedure (for Codex, after owner go-ahead)

Run from `Project-Gu-alpha6-gu-hunting`. Do not use force-push, history rewrites, remote branch deletion, or removal of dirty worktrees.

```powershell
git fetch origin
git status                                   # must be clean
# 1. Publish the accepted line and the FR-01a docs commit (docs/fr01a-consolidation fast-forwards 26275c7).
git switch feature/alpha6-gu-hunting
git merge --ff-only docs/fr01a-consolidation
git push -u origin feature/alpha6-gu-hunting
# 2. Archive tags for superseded unique commits and the pre-consolidation main.
git tag archive/pre-consolidation-main 229df4e
git tag archive/alpha6-wild-gu-ecology-local 2cd6d0b
git tag archive/research-alpha6-wild-gu-ecology a2217d5
git tag archive/m0-tps-harness 1ff75b2
git tag accepted/alpha6-hunting-5a4a 26275c7
git push origin archive/pre-consolidation-main archive/alpha6-wild-gu-ecology-local archive/research-alpha6-wild-gu-ecology archive/m0-tps-harness accepted/alpha6-hunting-5a4a
# 3. T1 gate on the head being promoted (docs-only delta since accepted 26275c7).
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1
# 4. Fast-forward main (owner-authorized; no merge commit).
git merge-base --is-ancestor origin/main HEAD   # must succeed
git push origin HEAD:main                       # rejected unless it is a fast-forward
git fetch origin
git branch -f main origin/main                  # local main is not checked out in any worktree
```

Notes:
- If step 4 is rejected, stop and report. Do not merge or force.
- Tag main's new head `v0.3.0-alpha6` **only** if the owner wants a version tag. About.xml currently has no version number.
- Afterward, new work branches from `main`. `feature/alpha6-gu-hunting` stays as the historical acceptance line.

### Local cleanup (optional, after step 4)
1. Remove clean worktrees on fully contained branches with `git worktree remove <path>`. This refuses dirty trees; never pass `--force`.
2. Then delete local branches with `git branch -d <branch>`. This refuses unmerged work; never use `-D`.
3. Keep `feature/m0-tps-harness`, the `gu-s0r` worktree, `Project-Gu-alpha6-implementation` and `Project-Gu-github-ready-0.2.4` until the owner decides.
4. Remote branches stay. Deleting merged remote branches is a separate owner decision once tags exist.

## 3. Parallel tracks

| Track | Base | Branch / worktree | Write scope | Agent |
|---|---|---|---|---|
| **A, foundational gameplay** | consolidated `main` | `feature/fr01b-reinforcement`, then `feature/alpha6-slice5b-*`; worktree `Project-Gu-trackA` | Production source, Defs, tests for FR-01b and then 5B | Codex implements and verifies natively. Claude reviews the habitat transaction (T3). |
| **B, immortal feasibility** | consolidated `main` | `research/immortal-feasibility`; worktree `Project-Gu-trackB` | **New files only**: a separate probe (test mod or dev-gated `Source/ProjectGu/Immortal/` behind Development Mode), its runner profile, and `docs/IMMORTAL-FEASIBILITY-GATE.md` results | Claude designs and reviews. Codex runs the native experiment. |

Coordination rules:
- **Shared-file freeze.** While FR-01b is open, Track B must not edit:
  - `Domain/GuRecord.cs`;
  - `GuIndividualRegistry*.cs`;
  - `Sustenance/*`;
  - `Underground/GuPocketProbeComponent*.cs`.

  Track B reads them and wraps or extends from new files. New container kinds (`ImmortalAperture`) land through Track A after FR-01b's `Habitat` kind merges, so `GuContainerKind` has one author at a time.
- **Native game mutex.** Run one native RimWorld campaign at a time on this machine, with the runner's `-Parallel` cap inside that campaign. Never touch the real installation while the game runs.
- **Merge order.** Track A merges to main first. Track B rebases before any production change.

## 4. Agent Orchestrator activation

**Evidence (local, read-only):**
- The Agent Orchestrator desktop app is installed (`%USERPROFILE%\.ao`).
- One registered project, `project-gu-agent-foundation`, has a single worktree on `ao/aperture-requirements/root` at `2afe8c8`. That commit is a stale docs pilot, 18 commits behind HEAD.
- `docs/ORCHESTRATOR-RULES.md` and `docs/agent/EVALUATION.md` are **proposed pilot** documents. No pilot results are recorded.
- I did not inspect the app's own capabilities or configuration database.

**Recommendation: activate in limited mode for exactly the two tracks above, after consolidation.** Do not run the evaluation pilot first; treat this track pair as the pilot. Minimum requirements:
1. Re-point the orchestrator project to the consolidated repository and `main`. Retire the stale `ao/*` roots once archived.
2. One worker per track, each in its own worktree from section 3. No nested delegation.
3. Each task packet holds:
   - the objective;
   - the branch and worktree;
   - the frozen-file list;
   - links to [DECISIONS](../DECISIONS.md), [verification tiers](../VERIFICATION-TIERS.md) and the relevant slice or gate doc;
   - stop conditions.

   Do not attach history.
4. Enforce the native game mutex (one campaign at a time) in the orchestrator or by manual scheduling.
5. The owner keeps sole authority over merges to main, installs and acceptance.
6. Record per assignment: harness and model, commits, tier actually run, retries, and usage if exposed. Review after the first completed pair.

Focused sequential assignments (patches, single content chunks, reviews) keep using the native agent workflows directly. The orchestrator adds value only while both tracks are active.

## 5. Track worktree setup (do not start implementation until assigned)

Run from the consolidated worktree (`Project-Gu-alpha6-gu-hunting`). Base both tracks on `main` once the FR-01a corrections commit (S10–S13) is on `main`. Until then, base Track B on `docs/fr01a-corrections` so it carries the corrected gate document.

```powershell
git fetch origin
# Track A: FR-01b reinforcement (Codex implements; Claude reviews the habitat transaction)
git worktree add -b feature/fr01b-reinforcement ..\Project-Gu-trackA origin/main
# Track B: immortal feasibility gate (Claude designs; Codex runs the native probe)
git worktree add -b research/immortal-feasibility ..\Project-Gu-trackB origin/main
#   (before the corrections reach main: ... ..\Project-Gu-trackB docs/fr01a-corrections)
git worktree list
```

**Local state that Git does not carry:**
- `local-references/` and `tests/obj/` are ignored. They hold historical saves, payloads and campaign evidence.
- When a native profile needs a historical input, copy only that file into the track worktree, verify its SHA-256 against the slice record, and never modify the source copy.
- Build output (`1.7/Assemblies/`) is per worktree.

**Trial rules:**
- Section 3 applies: frozen files for Track B while FR-01b is open, one native campaign at a time, and Track A merges first.
- Record per assignment: harness and model, commits, tier run, retries and usage if exposed.
- Review after both assignments complete ([S12](../DECISIONS.md#strategy-and-process)).
