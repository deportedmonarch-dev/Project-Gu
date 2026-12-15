# Track B handoff: immortal environment (written by Claude at wind-down, 2026-12-14)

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

## Next steps
1. Run `tests/obj/track-b-contract-check.ps1 -Phase 'I-1a foundation' -LogStem i1a-foundation` (untracked local helper; recreate if `tests/obj` was cleaned).
2. Native `ImmortalFoundation` under the native lock, `-Parallel 1`, all five DLCs; then the legacy-save case. Prefer the hash-checked copy path used by Track A's `prepare-cultivation-foundation-fixtures.ps1` over the `PROJECTGU_IMMORTAL_OLD_SAVES` folder copy.
3. Commit, then report B1 to Claude.

## Traps
- `verify-priority0-live.ps1` ValidateSet line conflicts with Track A (`CultivationFoundation`, `StoneAbsorption`); Claude resolves at integration. Keep runner changes additive.
- If a command waits more than 10 minutes, report `--needs-input` naming it; AO lost two approvals in this session.
