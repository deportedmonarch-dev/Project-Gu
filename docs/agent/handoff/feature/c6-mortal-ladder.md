# Track A handoff

This note preserves the `feature/c6-mortal-ladder` Deliverable B stop point and the continuation on `feature/c6-breakthroughs`. Claude accepted A1 at integration level. Owner acceptance is pending the combined A1+B1 build.

## K-C checkpoint for Claude

- The `feature/c6-breakthroughs` continuation started from transferred draft `4397398`. I4 defines committed session snapshots, phase and lifecycle events, interruption, resume and single terminal resolution. I6 defines attributed aptitude and integrity adjustments and uses the existing I2 integrity notification. Track A owns both contracts.
- The standalone `guCultivationBreakthrough` child persists integrity and, when present, the attempt snapshot, preparation and debit ledger. Omission represents full integrity and no attempt. The aperture's existing aptitude, nourishment and essence remain authoritative. The child is connected to the aperture in C after the freeze.
- `scripts/verify.ps1` exited 0. The K-C managed check covered a missing legacy child, pause and phase transitions, restoration of the attempt and its paid inputs, and single resolution across a Scribe round trip. Log `projectgu-kc-managed-20261214-231637.log` in the session temp directory. No retries or native launch. Native T3 remains at C1.
- Resume with C only when Claude freezes K-C and confirms the aperture/save integration. Use the authorized provisional model v2 coefficients, then verify migration, fresh-process reload and the C1 visual criteria.

## Deliverable C implementation

- Claude froze K-C at `2378d69`, approved the additive child on the mortal aperture and clarified that Active or Paused attempts prevent starting another. The managed checkpoint covers that guard. The aperture job and UI now use the durable attempt, with native interruptions, a paid mixed-quality ledger, stone resupply under live policy, crack repair, and attributed aperture condition changes.
- The provisional model v2 coefficients are in `GU_Breakthrough.xml`. The gameplay adaptation uses partial nourishment to vary the wall's resistance and allows the player to permit stones when starting. Lower-rank essence is currently ineligible against higher-rank walls pending CR2. The inspector uses the existing Aperture tab controls and the pawn uses a native progress bar and flecks.
- Managed verification passed after routing all tab commands through revalidating aperture actions. The initial managed run failed that UI architecture assertion. `MortalBreakthrough` adds the fresh-process and visual scenarios and reuses the four hash-verified historical fixtures.
- Initial C T3 (`9dcedd8`) passed 5/5 units on Waylith 1.7.5028 rev893 with all five DLCs and Society Core. Every historical fixture passed migration and fresh-process reload. The play scenario passed draft interruption, exact in-flight reload and native eating, return and shatter. Evidence `tests/obj/Priority0-971ab57c61e74fefb938402d1040c3d3`, with four reviewed screenshots under `MortalBreakthrough/breakthrough-screenshots`. Log `C:/Users/monve/AppData/Local/Temp/projectgu-c1-native-20261214-232633.log`. The tab was readable at the captured zoom, and the pawn's progress bar needed more visibility.
- `9b304dd` elevates the native pawn bar, settles partial-pulse wall repair at interruption, guards stone work against a changed attempt ID and adds the mental break, damaging backlash, leakage and recovery, stone resupply and ordinary failure checks. Latest managed and live build passed. Retained payload `tests/obj/c1-payload-20261214-233544`, DLL SHA-256 `A844743CAF2FE8D9008B3F077C7D202DBCE9EC08455E9666DDF25598B472CB45`. C1 awaits the follow-up native results.
- Waylith binds a deserialized `JobDriver` to its `Job` after `LoadingVars`. The stone driver now reads the optional attempt ID without dereferencing the unbound job. The managed suite passed again. The corrected payload is `tests/obj/c1-regression-payload-20261214-234912`, DLL SHA-256 `F6D4715CD1B81E592E1DF10C4E44AFF4805D2B398DB9D209CE7D832EDE54E555`. The native `StoneAbsorption` mid-job reload is the direct regression check for this change.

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
2. Continue Track A on `feature/c6-breakthroughs` after Claude freezes K-C, as described above.
3. Replace the provisional stone tuning when the owner accepts calibration. B has no open implementation decision.

## Operational traps

- Native runs use the lock wrapper, one profile per acquisition. Check lock status and existing game processes first. The B run released its lock. Use disposable copies of fixtures and keep original saves and the installed game read-only.
- The B campaign reported that system sleep events could not be read. Its functional results passed, and its timing remains unverified.
- The B reserve counts eligible spawned stacks on player-home maps and the current work map, plus the acting pawn's carried stone at completion. Other carried or inventory stacks are omitted conservatively.
- Keep the approved save child inside `GuCultivationSave.ExposeData`. Shared save-root changes require Claude's review.
