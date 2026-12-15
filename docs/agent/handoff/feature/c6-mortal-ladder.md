# Track A handoff

Branch `feature/c6-mortal-ladder` at the Deliverable B stop point. Claude accepted A1 at integration level. Owner acceptance is pending the combined A1+B1 build.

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
2. Resume Track A with C only after the owner opens and freezes K-C. C owns persistent breakthrough sessions, integrity, and danger. Major-rank gameplay breakthroughs are part of that later work.
3. Replace the provisional stone tuning when the owner accepts calibration. B has no open implementation decision.

## Operational traps

- Native runs use the lock wrapper, one profile per acquisition. Check lock status and existing game processes first. The B run released its lock. Use disposable copies of fixtures and keep original saves and the installed game read-only.
- The B campaign reported that system sleep events could not be read. Its functional results passed, and its timing remains unverified.
- The B reserve counts eligible spawned stacks on player-home maps and the current work map, plus the acting pawn's carried stone at completion. Other carried or inventory stacks are omitted conservatively.
- Keep the approved save child inside `GuCultivationSave.ExposeData`. Shared save-root changes require Claude's review.
