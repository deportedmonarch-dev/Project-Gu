# Track B handoff: immortal environment

## B1 foundation verification (2026-12-14, Track B)

The I-1a foundation passed the contract check and both T3 native campaigns on RimWorld Waylith 1.7.5028 rev893. Each campaign used the native lock, one profile, `-Parallel 1`, and all five DLCs. The legacy case also used SocietyCore to match the archive.

| Check | Result | Local evidence |
| --- | --- | --- |
| I-1a contract check | Managed verification and live fixture build exit 0 | `~/.projectgu/logs/track-b-2026-12-14-231633-i1a-foundation-managed.log`, `track-b-2026-12-14-231633-i1a-foundation-fixture-build.log` in the same directory |
| Managed address bytes | Original native Scribe values `0,1`, `1,1`, `2,1`; managed and fixture builds exit 0 | `~/.projectgu/logs/track-b-2026-12-14-232148-i1a-address-bytes-managed.log`, `track-b-2026-12-14-232148-i1a-address-bytes-fixture-build.log` in the same directory |
| Generation and fresh-process reload | Exit 0 in two processes. The underground and immortal tiles were disjoint before and after load. The census preserved both loaded lands, the abstract land, their owners (including one off-map and one deceased), terrain, and steel. | `~/.projectgu/logs/track-b-2026-12-14-231850-i1a-native.log`, `tests/obj/Priority0-598cc320498a43c2a0672187b3eca56c` |
| Archived legacy load | Exit 0. The loaded component was empty with allowance two. The existing cavern retained its exact `0,2` address. The archive remained unchanged at manifest SHA-256 `76E1C137AFB8234D645D450F4D0CFD48408B7ABB9CA0000E94C6A608F7B63BEB`. | `~/.projectgu/logs/track-b-2026-12-14-232101-i1a-legacy-native.log`, `tests/obj/Priority0-035228c29a214795bd433343dc558b16/source-save-hashes.json` |

Address-layer diff against `production/base`: the original underground resolver delegates to an overload taking a `PlanetLayerDef`, with the same `GU_UndergroundAddresses` lookup. The new `GU_ImmortalAddresses` Def uses the shared layer type in its own native layer. Underground tile allocation, layer registration, Scribe fields and the underground Def are unchanged. Review with `git diff production/base...HEAD -- Source/ProjectGu/Underground/GuUndergroundAddressLayer.cs Defs/PlanetLayerDefs`.

Next B1 milestone is I-1e per file 25.4, including entrance travel with goods, placement and retraction, location census, abstract admission refusal, the two-land cost measurement and S32 screenshots. No gameplay acceptance yet.

## I-1e implementation in verification

The branch implements paired physical entrances, admission checks, placing and retracting the world marker, native walking and hauling orders, and persisted return anchors and transfer receipts. Formation in the player interface remains a Development Mode action. The native fixture includes an unselected visitor who stays inside after retraction and a fresh-process reload of the retracted land.

The I-1e managed suite and fixture build exited 0 (logs `~/.projectgu/logs/track-b-2026-12-14-233225-i1e-environment-managed.log` and `track-b-2026-12-14-233225-i1e-environment-fixture-build.log` in the same directory). The subsequent build including the final location census and visitor check also exited 0 with zero warnings. The all-DLC I-1e campaign was queued on the native lock at 23:30:55 Central (log `~/.projectgu/logs/track-b-2026-12-14-233055-i1e-native.log`). As of 23:41 Central it was waiting for Track A2 and Orchestrator was notified. Native entrance and retraction results, the loaded-land cost sample, and the rendered screenshots were pending at that point.

## Previous wind-down (2026-12-14, Claude)

Codex usage ran out before Track B reached B1. Claude committed the uncommitted work as found, unchanged, so nothing is lost. **Not natively verified.**

## State
- Base: `production/base` `ea7f5de`; K-B contracts frozen at `6269477` (I10, I11, address allocator; see `docs/design/master-cultivation/20-SHARED-INTERFACES.md` freeze log and 25.9).
- This commit: work in progress for I-1a (foundation). New: `GuImmortalEnvironments` GameComponent and record, `GuImmortalAddressAllocator`, `GU_ImmortalAddresses` planet layer, `GU_ImmortalLandParent` world object, `GenStep_GuImmortalLand` and map generation Def, materialization, remote view, a main button (`GU_ImmortalLands`), a development action, and the `ImmortalFoundation` live fixture with an additive runner profile. Modified: `GuUndergroundAddressLayer` (Resolve overload), `UndergroundAddressChecks`.

## Verified
- Managed `scripts/verify.ps1` on this exact tree: exit 0, 170 PASS, 0.7 min (Claude; log `~/.projectgu/logs/track-b-2026-12-14-winddown-managed-claude.log`). Earlier Track B fixture builds passed at 17:03-17:13.
- Not run: the `I-1a foundation` contract check (managed + live fixture build) and any native `ImmortalFoundation` run. Its approval requests twice failed to reach the AO approval queue.

## Approved conditions still to prove at B1 (Claude, 2026-12-14)
1. Existing underground addresses byte-identical: managed test plus a native load of the legacy fixture (`~/.projectgu/fixtures/c6-migration`, hash-verified, read-only, copies only).
2. Underground and immortal sites never claim the same tile, including after reload.
3. Land ownership stays traceable after the owner dies or leaves the map (`GetUniqueLoadID` in the record; world-pawn keep set for references).
4. Old saves load with an empty component.
5. Report the address-layer diff at B1.

## Next steps at the previous wind-down
1. Run `tests/obj/track-b-contract-check.ps1 -Phase 'I-1a foundation' -LogStem i1a-foundation` (untracked local helper; recreate if `tests/obj` was cleaned).
2. Native `ImmortalFoundation` under the native lock, `-Parallel 1`, all five DLCs; then the legacy-save case. Prefer the hash-checked copy path used by Track A's `prepare-cultivation-foundation-fixtures.ps1` over the `PROJECTGU_IMMORTAL_OLD_SAVES` folder copy.
3. Commit, then report B1 to Claude.

## Traps
- `verify-priority0-live.ps1` ValidateSet line conflicts with Track A (`CultivationFoundation`, `StoneAbsorption`); Claude resolves at integration. Keep runner changes additive.
- If a command waits more than 10 minutes, report `--needs-input` naming it; AO lost two approvals in this session.

## Claude addendum at wind-down (2026-12-15)

- Codex usage ran out mid-task. Claude committed the two uncommitted test edits as **WIP, not built or verified** (`verify-priority0-live.ps1`: environment launches no longer rendered; `LiveImmortalEnvironment.cs`: DevMode off, a check that the development action cannot grant land in ordinary play, travel orders issued without jobs).
- **Native results this campaign (canonical, all five DLCs):** `ImmortalFoundation` generation and fresh-process reload PASS (`track-b-2026-12-14-231850-i1a-native.log`); legacy run on the hash-checked archived fixture **PASS** (`track-b-2026-12-14-232101-i1a-legacy-native.log`); **environment stage FAIL twice** with `InvalidOperationException: Clear both entrance cells.` from `GuImmortalEnvironments.Transfers` via `LiveLifecycleChecks.PrepareImmortalEnvironment` (`track-b-2026-12-14-233055-i1e-native.log`, rendered `track-b-2026-12-15-001118-i1e-rendered-native.log`; evidence `tests/obj/Priority0-6fdc3449…`). The test's entrance placement picks cells that are not clear; it is deterministic, not intermittent.
- **B1 remains incomplete:** fix entrance placement in the environment fixture (choose verified-clear standable cells, or clear them first), then run the environment stage (non-rendered, then rendered for screenshots), the five conditions and section 25.4 functions. B1 is the priority for the next combined acceptance candidate.
