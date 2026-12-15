# Track A handoff

This note preserves the `feature/c6-mortal-ladder` Deliverable B stop point and the continuation on `feature/c6-breakthroughs`. Claude accepted A1 at integration level. Owner acceptance is pending the combined A1+B1 build.

## K-C checkpoint for Claude

- The `feature/c6-breakthroughs` continuation started from transferred draft `4397398`. I4 defines committed session snapshots, phase and lifecycle events, interruption, resume and single terminal resolution. I6 defines attributed aptitude and integrity adjustments and uses the existing I2 integrity notification. Track A owns both contracts.
- The standalone `guCultivationBreakthrough` child persists integrity and, when present, the attempt snapshot, preparation and debit ledger. Omission represents full integrity and no attempt. The aperture's existing aptitude, nourishment and essence remain authoritative. The child is connected to the aperture in C after the freeze.
- `scripts/verify.ps1` exited 0. The K-C managed check covered a missing legacy child, pause and phase transitions, restoration of the attempt and its paid inputs, and single resolution across a Scribe round trip. Log `projectgu-kc-managed-20261214-231637.log` in the session temp directory. No retries or native launch. Native T3 remains at C1.

## Deliverable C implementation

- Claude froze K-C at `2378d69`, approved the additive child on the mortal aperture and clarified that Active or Paused attempts prevent starting another. The managed checkpoint covers that guard. The aperture job and UI now use the durable attempt, with native interruptions, a paid mixed-quality ledger, stone resupply under live policy, crack repair, and attributed aperture condition changes.
- The provisional model v2 coefficients are in `GU_Breakthrough.xml`. The gameplay adaptation uses partial nourishment to vary the wall's resistance and allows the player to permit stones when starting. Lower-rank essence is currently ineligible against higher-rank walls pending CR2. The inspector uses the existing Aperture tab controls and the pawn uses a native progress bar and flecks.
- Managed verification passed after routing all tab commands through revalidating aperture actions. The initial managed run failed that UI architecture assertion. `MortalBreakthrough` adds the fresh-process and visual scenarios and reuses the four hash-verified historical fixtures.

## C1 wind-down checkpoint

- C1 is not yet verified on the corrected payload. All native campaigns used the shared lock with one profile per acquisition, Waylith 1.7.5028 rev893, all five DLCs and Society Core. Persistent logs and the contact sheet are under `C:/Users/monve/.projectgu/logs/`.
- Initial C T3 (`9dcedd8`) passed 5/5 units on DLL SHA-256 `37DA3DB48463B0CE25EF8E722FC2143031954D3215CB514A0A143D39FD683907`. Every historical fixture passed migration and fresh-process reload. The play scenario passed draft interruption, in-flight reload, native eating, return and shatter. Evidence `tests/obj/Priority0-971ab57c61e74fefb938402d1040c3d3` and `track-a-c1-initial-37DA-native.log`.
- `9b304dd` elevates the pawn bar, settles partial-pulse wall repair on interruption and guards stone work against a changed attempt ID. It passed 5/5 T3 units in 13 fresh processes, including the four hash-checked migration and reload pairs. Consequences passed mental break and return, injury backlash, integrity leakage and recovery, physical stone resupply and ordinary failure preservation. Evidence `tests/obj/Priority0-551d5b2306954b32b3122c69ea206b0a` and `track-a-c1-A844-native.log`. Retained payload `tests/obj/c1-payload-20261214-233544`, DLL SHA-256 `A844743CAF2FE8D9008B3F077C7D202DBCE9EC08455E9666DDF25598B472CB45`.
- Waylith binds a deserialized `JobDriver` to its `Job` after `LoadingVars`. `8763a9a` reads the optional stone job attempt ID without dereferencing the unbound job. The managed suite passed again. The corrected payload is `tests/obj/c1-regression-payload-20261214-234912`, DLL SHA-256 `F6D4715CD1B81E592E1DF10C4E44AFF4805D2B398DB9D209CE7D832EDE54E555`.
- The F6D4 replay (`196bddd` runner) hash-checked both saved inputs, passed the fresh-process active-session reload and the native visual scenario, then timed out at consequences after 180 seconds. The last stdout entry at 00:05:40 Central was the headless Waylith `DrawTexture` stub warning from `StaticTextureAtlas.Bake` during `PlayDataLoader`. A844 emitted the same warning and began loading `autostart` one second later. F6D4 produced neither the `Loading game` line nor the handler's `LoadedGame` marker. The runner used `-NoFileLog`, so there is no separate Player log for the process. Stdout contains no Project GU or Scribe frames. The available evidence does not establish why startup stopped or implicate the stone driver change, which runs during job deserialization. Retained run `tests/obj/Priority0-d58790c9db5f494c8786d3959cd8ecb3`. See `track-a-c1-F6D4-replay-native.log` and the paired `track-a-c1-F6D4-consequences-stdout.log` and `track-a-c1-A844-consequences-stdout.log`.
- Visual review of the F6D4 replay shows the assault bar, tab crack percentage, native eating pause, resumed assault and legible shatter with Rank 2 / Red Steel. Crack imagery remains open under S32. Proposed treatment is a crack overlay on the aperture orb scaled by crack progress, plus a visible pawn overlay or mote. Four original frames are under `MortalBreakthrough/breakthrough-screenshots` in the replay run. The persistent contact sheet is `track-a-c1-F6D4-contact-sheet.jpg`.
- M1 tuning was deferred at wind-down. The tested Def retains `W1=55`, `w=1.3`, `H1=2.7`, `hh=1.5` and `sigma=3.6`. The production/base `8e51ffd` M1 update calls for `w=1.2` and `H1=3.1`, plus Def-driven per-attempt concentration of ±0.15 and hourly repair variation of ±0.2 drawn from a deterministic attempt seed. None of those M1 changes were applied.

## Completed

- `ef9f44e` froze K-A. `5411509` implemented the mortal ladder, rank-qualified mixed essence, Def-driven pacing, nondestructive migration, and a separate personal progression store. `0300cd6` added the A1 migration fixture.
- `1aaa14b49a981285d1e28d4ba6b733dcea6bcd81` completed Deliverable B. It adds manual and autonomous primeval stone absorption, a native-style essence gizmo, and persistent stone permission, daily budget, treasury reserve, and protection settings. It adds the approved versioned save child and additive test profile. The K-A contract remains frozen.
- The provisional Def gives a whole-stone yield of `floor(15 × (0.3 + effective aptitude / 100))`, minimum one, with 1,250 ticks per stone at every aptitude and rank. Automatic use requires stock below 25% of capacity and space for the full yield. The Def records the calibration reference.

## Verified

- A1 `CultivationFoundation` passed migration and fresh-process reload for all four hash-verified historical saves. Run `1803AF…` refers to that campaign's DLL prefix.
- A1 regression reruns `Alpha4AVisual`, `RankOne`, and `SpringCultivation` all exited 0 on the same DLL built from clean commit `0300cd6`. The staging hash was `C2C135C342148BD897FD1A432F8314232767190BE037D56177BEE85DCED09AFC`. Logs under `C:/Users/monve/.projectgu/logs/` are `track-a-2026-12-14-175611-Alpha4AVisual-native.log`, `track-a-2026-12-14-180111-A1-RankOne-native.log`, and `track-a-2026-12-14-180542-A1-SpringCultivation-native.log`.
- B managed verification exited 0. Log `C:/Users/monve/.projectgu/logs/track-a-2026-12-14-181727-b-approved-managed.log`.
- B native T3 exited 0 with two units, six fresh processes, all five DLCs and Society Core, and no retries. It covered draft interruption, exact debit and yield, mid-job reload, native autonomous work, unresolved pawn row cleanup, and migration and reload of the manifest-verified A6 baseline copy. Both UI screenshots were inspected. Log `C:/Users/monve/.projectgu/logs/track-a-2026-12-14-181811-StoneAbsorption-native.log`.
- B evidence is in `tests/obj/Priority0-12f5e0a8637e482498ce33d7c3422479`. The retained staged mod is in `tests/obj/track-a-b-tested-payload`. Its DLL SHA-256 is `97D72282A703FBF812DF55653C5E3CFA805CD56C8043F404F9557311A5853E5C`.

## Pending and next steps

1. Claude integrates A1 and B1 and resolves any shared test-runner text overlap. The StoneAbsorption profile and dispatch are additive. Reverify the combined payload before owner acceptance.
2. Resume C1 with S32 crack imagery and a full corrected-payload T3 run. Investigate the replay's pre-load stall if it recurs and retain startup output. The four C-specific fixture checks and consequences pass recorded above belong to A844.
3. Replace the provisional stone tuning when the owner accepts calibration. B has no open implementation decision.

## Operational traps

- Native runs use the lock wrapper, one profile per acquisition. Check lock status and existing game processes first. The B run released its lock. Use disposable copies of fixtures and keep original saves and the installed game read-only.
- The B campaign reported that system sleep events could not be read. Its functional results passed, and its timing remains unverified.
- The B reserve counts eligible spawned stacks on player-home maps and the current work map, plus the acting pawn's carried stone at completion. Other carried or inventory stacks are omitted conservatively.
- Keep the approved save child inside `GuCultivationSave.ExposeData`. Shared save-root changes require Claude's review.

## Claude addendum at wind-down (2026-12-15)

- **F6D4 replay failure diagnosis (from preserved evidence only).** The "stack trace" at 00:05:40 is a headless `Graphics.DrawTexture` stub warning during static atlas baking; the passing A844 run logs the same warning. After it, the F6D4 consequences process never reached "Loading game from file autostart" and was killed at 180 s; the crash folder holds only the startup context (no exception). This is a startup stall before the save loaded, so it points away from the breakthrough and stone-loader code, but it is not proven. Before any repeat: one consequences-only run on F6D4 with startup output retained (no longer timeout); if it stalls again, capture a process dump. Logs: `~/.projectgu/logs/track-a-c1-F6D4-replay-native.log`, `track-a-c1-F6D4-consequences-stdout.log`, `track-a-c1-A844-consequences-stdout.log`.
- **StoneAbsorption on F6D4: PASS 2/2** (StoneAbsorption, StoneAbsorptionHistorical; migration and fresh-process reload). This verifies fix `8763a9a`. Log `~/.projectgu/logs/track-a-c1-F6D4-StoneAbsorption-native.log`.
- **RankOne on F6D4: FAIL at peak**: `LiveRankOne.VerifyRankOnePeak` requires that Rank 1 Peak exposes no "Nourish aperture walls" option and zero wall nourishment. The ratified design (deliverables B and C) intentionally adds Rank 2 wall nourishment at Rank 1 Peak, so this is most likely a stale expectation from `36721b4`, not a regression. Confirm which clause fails, then update the check to the ratified behaviour (nourishment available; advancement only through the breakthrough). Log `~/.projectgu/logs/track-a-c1-F6D4-RankOne-native.log`.
- **S35 visual direction (owner, 2026-12-15):** wall fractures must be visible in the aperture interface (tab and orb). Pawn effects convey essence assault, instability and breakthrough; literal skin cracks are not required. A bounded Gemini asset assignment is proposed (~/.projectgu/plans/ART-BREAKTHROUGH-PROPOSAL.md).
- **C1 remains incomplete.** No further native verification until the stall is investigated as above.

## Claude remediation (2026-12-15, branch `remediation/c1-claude`)

Base: worker checkpoint `cb872e1` (preserved).

| Commit | Change | Basis |
|---|---|---|
| `6b8dcec` | RankOne Peak check: minor stages and essence upgrades stop; rank-wall nourishment toward the Rank 2 breakthrough is offered and gates it | At Peak `WallGoal` is `GuBreakthroughDef.Nourishment(Rank)` (`Hediff_Aperture.Cultivation.cs`); the old "no further progression" wording came from the superseded RANK-1-CULTIVATION note and contradicts ratified breakthroughs |
| `6b8dcec` | `GU_Breakthrough`: wallGrowth 1.3 → 1.2, repairAtRankOne 2.7 → 3.1 | Owner-approved provisional M1 point (09 §9.11). Minor-wall refit and per-attempt variation not applied |
| `6b8dcec` | Runner `-StallDiagnostics`: per-thread CPU/wait, thread-info minidump, texture-cache listings | For the one authorized instrumented rerun |
| `bed4b14` | Runner resets `Config/Prefs.xml` to its baseline before every stage | Cause of the consequences stall, below |

Breakthrough startup stall: the one authorized instrumented rerun (F6D4 payload, hash-verified; reload → visual → consequences; 180 s timeout unchanged) reproduced it. Evidence: main thread 100% CPU for 178 s in `PlayDataLoader → GlobalTextureAtlasManager.BakeStaticAtlases → StaticTextureAtlas.Bake`; the 27.9 MB atlas page archive written by the visual stage was present at launch and deleted at the stall; the visual stage had persisted full prefs (devMode False, fullscreen resolution) into the shared Config. All four observed stalls (F6D4 replay twice, B1 environment-retracted twice) follow such a save; no retained stage folder without one stalled. The engine-side mechanism (Waylith `TextureCompressionSettings`) is outside the decompiled reference. The prefs reset was verified natively on B1 (`b0f5070`: environment-retracted 19 s, PASS). Not yet re-run here: the MortalBreakthrough replay/campaign (needs owner authorization for another breakthrough run).

Results (logs in `~/.projectgu/logs`, local only):

- Managed suite on `6b8dcec` content: exit 0, 181 PASS (`claude-c1-remediation-20261215-011451-managed.log`).
- Instrumented F6D4 replay: reload PASS, visual PASS, consequences timeout (diagnosed above; `claude-c1-F6D4-instrumented-replay-20261215-011536-native.log`).
- RankOne on `bed4b14`: new, reload, peak PASS (`claude-c1-bed4b14-20261215-012909-RankOne-native.log`); mod DLL SHA-256 `965EDF56037C28A1545CD897788577492800A453E44D2611B08A8870B719208F` (not packaged).

Still open for C1: breakthrough native verification with the M1 point and the prefs fix; crack imagery integration (assets on `art/breakthrough-assets` `57b2c3e`, awaiting owner review); minor-wall refit and per-attempt variation decisions.

### C1 verification (owner-authorized campaign, 2026-12-15 01:38)

Full MortalBreakthrough campaign on `d6998bf` with a frozen payload (179 files, manifest `tests/obj/c1-campaign-payload-d6998bf.sha256`, verified before launch; ProjectGu.dll SHA-256 `0EB13E7C890D5800449087BA7FF8575520695F5DDE51FAF1E6FB8CFCE9E775BD`): PASS for all five units — MortalBreakthrough (bootstrap, exercise, reload, visual, consequences) and migration + fresh-process reload of the legacy SpringVisit, NewArrivals21, NewArrivals18 and GU-A6-S2 saves. Log: `claude-c1-d6998bf-20261215-013845-MortalBreakthrough-campaign-native.log`.

Disproven hypothesis retained for the record: orphaned texture-cache `.zip.lock` files were first blamed for the stall; a lock-cleanup remedy still stalled and passing runs keep such locks, so it was reverted. Evidence and diagnosis: `~/.projectgu/evidence/stall-diagnosis-20261215/DIAGNOSIS.md` (local only).
