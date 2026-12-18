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

## Claude remediation (2026-12-15, branch `remediation/b1-claude`)

Base: worker checkpoint `1a00851` (preserved). All defects found were fixture or harness defects; no gameplay behaviour changed (no `Source/` change since the base).

| Commit | Change | Basis |
|---|---|---|
| `c972ff0` | Placed-open entrance picks a currently clear inside cell | The preceding haul drops cargo beside the first inside endpoint (`JobDriver_GuImmortalCrossEntrance`, `TryDrop … Near`); the game correctly refused the occupied cell |
| `65546a2` | Location checks and census accept `map.spawnedThings` as a spawned pawn's holder | RimWorld 1.7 `Thing.SpawnSetup` adds every spawned thing to `map.spawnedThings`; `holdingOwner == null` is never true for a spawned pawn |
| `76c6feb` | environment-visual waits (bounded) for each asynchronous `ScreenCapture` file | First rendered run failed reading a capture that was still being written |
| `72b8697` | Reverts the texture-cache lock cleanup from `76c6feb` | Disproved by native rerun: leftover locks are normal |
| `b0f5070` | Runner resets `Config/Prefs.xml` to its baseline before every stage | Rendered stages persisted full prefs; every following headless stage spun in static atlas baking past 180 s (4/4 observed, incl. instrumented C1 rerun); no folder without such a save stalled |

Results (logs in `~/.projectgu/logs`, local only):

- Managed suite `65546a2`: exit 0, 169 PASS (`claude-b1-65546a2-20261215-005407-managed.log`).
- Native foundation + fresh-process reload: PASS (`…-005407-foundation-native.log`).
- Native archived legacy load: PASS (`…-005407-legacy-native.log`).
- Native environment, environment-reload, environment-visual (rendered), environment-retracted on `b0f5070`: PASS (`claude-b1-b0f5070-20261215-012540-environment-rendered-native.log`; retracted 19 s, previously timed out at 180 s).
- Mod DLL built for that run: SHA-256 `ED74C0D7544D8EC2D0751136740384BB19A5124A16E97A70FEC30CD946A5BB78` (not packaged; an acceptance candidate needs `verify-install.ps1` on the exact payload).

Visual review (S32): the abstract-land dialog is clear. The surface entrance reads only as a small dark marker under the selection brackets, and the land interior is a featureless dark ground in which the inside entrance cannot be distinguished; both are functional but presentation-incomplete.

## I-1f death continuity verification queue (2026-12-17)

`feature/immortal-i1f` starts at `a441d73`. The owner decisions about location when death supplies no valid tile, and visitor access to sealed lands before I-3, are pending. A native caravan can supply a tile. A free world pawn without a holder cannot.

The native fixture uses the .NET 10 SDK. Managed checks ran using installed Roslyn, the .NET 10 reference pack and the .NET 10 runtime during the SDK outage. SDK 10.0.405 is restored. The native I-1d campaign results are below. Retain full logs in `~/.projectgu/logs` using `track-b-<yyyyMMdd-HHmmss>-<what>.log`.

After the gameplay decisions and implementation, run these cases with `scripts/verify-priority0-live.ps1` under the native lock, all five DLCs, and `-Parallel 1`:

1. Death continuity with a fresh-process reload for each outcome. Cover death inside a placed land, death outside with a placed land, carried death with open and closed entrances, and off-map death with and without a known tile. Cover an abstract land, witnessed versus undiscovered death, and visitor entry and exit under the approved rules. Compare owner history, placement, routes, map identity, terrain, inhabitants, physical goods and Gu, ledger, Dao marks, and clock before and after the relevant transitions.
2. `ImmortalFoundation` generation and fresh-process reload, then the separate environment campaign with its fresh-process reloads.
3. `ImmortalFoundationLegacy` with SocietyCore, using the existing hash-verified archived save on a disposable copy. Verify the old save loads with an empty immortal component and its underground address intact.
4. A rendered death continuity stage. Capture the land and entrance after death, the notification or letter, and the ownership state as displayed to the player.

## I-1d internal time and economy verification queue (2026-12-17)

K-E is frozen at `7bc8cee` with the clarifications recorded in the shared interfaces freeze log. That row was committed in `0f517b4`. The settlement engine passed the focused managed suite under Roslyn, including historical ratios, input exhaustion and resupply, replay, native production spans, and a 400-million-tick gap processed across bounded updates. The production, managed, and live fixture assemblies all compiled. Logs are `~/.projectgu/logs/track-b-20261217-135343-i1d-settlement-*.log`.

The review follow-up verifies that consecutive settlements debit and produce the same amounts with retained or pruned ratio history. Retained entries also survive the bounded catch-up case, while unordered and uncovered histories are refused. Roslyn compilation and all 178 focused managed checks passed. Logs are `~/.projectgu/logs/track-b-20261217-140352-i1d-ratio-history-*.log`.

Newly formed lands accrue green grape essence in an independent I1 stock under the land ledger. Provisional generation rates are one, two and three units per internal day for low, medium and high grade respectively, before the condition multiplier. Each land saves its rate, time ratio and capacity (initially 60 units), so editing the provisional Def does not retune an existing stock retroactively. Roslyn compiled production, managed and live fixture assemblies, and all 178 focused groups passed, including the new stock and overflow case. Logs are `~/.projectgu/logs/track-b-20261217-142631-i1d-essence-*.log`.

B1 lands with a missing essence child initialize empty at the saved game tick during PostLoadInit. The `ImmortalFoundationLegacy` queue now runs both the hash-verified pre-B1 archive and an independent generated B1-shaped fixture. The generated case removes the economy children from a disposable save containing loaded and abstract lands, then reloads in a fresh process to check the load-tick watermark, no retroactive accrual and normal generation thereafter. The archive stays untouched. Roslyn compilation, runner syntax checks and all 178 focused groups passed. Logs are `~/.projectgu/logs/track-b-20261217-143046-i1d-legacy-essence-*.log`.

The dedicated essence fixture is queued as `-Profile ImmortalFoundation -ImmortalFoundationEconomy -Parallel 1`. It saves a loaded and an abstract land with the same grade, condition, ratio, capped stock, partial progress and reservation, then uses a fresh-process reload and materialization to check replay. It compiled but has yet to run natively.

K-E amendment 1 (`d9937f4`) adds I15's finite `Reserve` resource. The spring spends one unit of its own qi per stone. Only development formation and fixtures provision the provisional grade-based reserve (20/40/60). The land ledger composes `GuSpringResource` and saves the stock, losses, ratio, rate, fractional cycle and watermark. Production runs at one stone per internal day before the land condition multiplier. Materialization settles the abstract span before activating native rare ticks on the bound anchor. Harvest uses a native job to place paid output in haulable stacks and debits the delivered stones from the ledger.

The economy fixture queues both spring paths, explicit overflow, fresh-process replay, materialization partway through a cycle, native harvest, and depletion under the regular rare tick. It also injects a spring activation exception after attaching the anchor, checks that rollback leaves the abstract ledger without an anchor, then retries materialization. Check that the rendered spring can be found and reached on the materialized map, and that the harvest visibly places haulable stones. The generated legacy fixture also removes the timing fields from two spring ledgers with paid stones and checks that both paths initialize at the saved tick while preserving past accounting. Roslyn compiled all three assemblies, both changed Defs parsed, and all 178 focused managed groups passed. Logs are `~/.projectgu/logs/track-b-20261217-145723-i1d-spring-timed-*.log`.

Under E1, inhabited lands stay loaded, so the spring has no Native-to-Settlement transition. A future unload implementation must settle native production through the unload tick before detaching the anchor and switching to abstract settlement.

The spring rollback follow-up compiled under Roslyn, and all 178 focused managed groups passed. Logs are `~/.projectgu/logs/track-b-20261217-150117-i1d-spring-rollback-*.log`.

### Restored SDK and native results

The normal `scripts/verify.ps1 -Focused` passed with SDK 10.0.405. At `db1e0fa`, the native-lock campaigns passed with all five DLCs and `-Parallel 1`: economy including fresh-process replay, failed spring activation and retry, native harvest and depletion; hash-verified archive and generated B1/pre-clock legacy reload; generation and reload; and environment transfers, placement, retraction and reload. All five units passed across ten native processes. PowerShell initially rejected the wrapper before any native launch. The retry used its documented execution-policy invocation.

Full logs are in `~/.projectgu/logs/track-b-20261217-202226-i1d-verify-focused.log` and `~/.projectgu/logs/track-b-20261217-202342-i1d-native-{economy,legacy,generation,environment}.log`. Each native log links to its disposable campaign directory and per-process evidence.

### Daylight baseline

Native campaign `f64501f1b91640d488eb896641a2cf9f` passed on a fresh land and in a fresh reload process. Its address was at longitude −90.00°, latitude 52.69°N. The owner's surface tile was at −50.15°, 28.83°N. Both native celestial and sky glow cycled from 0% to 100% on both measured days. The map ran exactly 60,000 native ticks on each day, and the I12 essence watermark advanced from 0 to 60,000 to 120,000 across the save. At surface hour 12, the land was at hour 9 and its sky glow measured about 85% while the surface was at 100%. The hidden address geometry sets the wrong time zone and seasonal latitude for this land. The tested tile had a normal day/night cycle. The separate I10 land clock snapshot stayed at its formation epoch while the I12 producer advanced. Log: `~/.projectgu/logs/track-b-20261217-203921-daylight-baseline.log`.

At colony hour 7 the interior sky glow was 0% while the colony's sun glow was about 82%. At colony hour 8 the interior sky glow was about 8% while the colony's sun glow was at 100%. Both results repeated after reload. The generated interior's saved fog bitset and roof grid decoded to all zeroes. The rendered comparison exercises the actual remote view and measures camera position, windows, fog, roofs and ground glow at colony morning and noon and at interior noon and midnight.

The remaining gameplay and visual checks are:

1. Compare loaded and abstract accrual with the owner inside and outside. Check event boundaries for inspection, entry, harvest, materialization, and changes to ratio, condition, inputs, and ownership once each transition is implemented. Confirm that native pawn and crop ticks still run at 1×.
2. Save with partial progress and accrued output, then reload in a fresh process. Repeat an already-settled event, fill storage, and verify archived saves initialize without retroactive output. Check the persisted watermark, exact input debits, retained output, explicit overflow, and physical harvest against the same accounting.
3. Harvest the blessed spring, stockpile the stones, and haul them through a working entrance. Capture the spring harvest and storage and the player-facing essence stock and spend. Run the existing foundation and hash-verified legacy regressions after the new native profile.

I-1b is absent from this branch, so the ascension grant has no production call site. Claude deferred G5 to the owner. I-1f remains paused on the separately reported owner decisions.
