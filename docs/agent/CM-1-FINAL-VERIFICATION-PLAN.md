# CM-1 final verification plan (PROPOSED, awaiting owner approval)

**Purpose:** the last CM-1 check before a merge decision. It covers performance on a larger colony (T4) and compatibility (CM1-5). Nothing here has run. It adds no gameplay.

**Build under test:** the exact accepted Slice 4 payload, not a rebuild. **Baseline:** `main` at `ff666d8`.

## 1. Performance

**Fixture.** 30 cultivators (27 mortals of ranks 1 to 5, 3 immortals), 100+ living Gu, several shared policies, stocked food and stones, five DLCs.
- The baseline build writes the save, because `main` cannot read a CM-1 save. Both builds then load a copy of the same file, pinned by SHA-256.
- Each copy settles for one in-game day before measuring, so migration and first-load work are not counted.

**Tool.** The TPS probe on `feature/m0-tps-harness`. It has never run natively and is not merged. Bring in only the probe and its runner profile, as test code, and first prove it by comparing the baseline with itself.

| Case | Build | Cultivation tab |
|---|---|---|
| A | `main` ff666d8 | - |
| B | Slice 4 | closed |
| C | Slice 4 | open, grouped by policy |

- **Uncapped tick cost:** 3 fresh processes for each of A and B, in alternating order. Report mean, p95 and p99 tick time, and allocations.
- **Paced at 3x, rendered:** 3 processes for each of A, B and C. Report achieved ticks per second and frame rate.
- **Attribution:** separate timings for the feeding sweep, the food search, the alert rebuild and the tab rebuild. This includes the worst case for the Slice 4 food-search change: every cultivator has hungry Gu and no reachable food.

**Pass criteria**
1. B is not measurably slower than A: the difference is within the spread between A's own processes, and both are reported.
2. C's cost is reported. A tab rebuild stays under 5 ms, at most once a second.
3. An alert rebuild stays under 5 ms, at most once per 250 ticks.
4. No work grows with every pawn on every tick.

The standing target of 300 TPS at 3x is reported against, not used as a gate: it also depends on the base game and the machine.

## 2. Compatibility

| # | Case | Source | Pass |
|---|---|---|---|
| C1 | Saves from before CM-1 | Copy of the owner's pre-CM-1 ABC save | Effective settings identical; Gu, stones and food identical |
| C2 | Slice 2 and Slice 3 saves | Copies of the accepted candidates' owner saves | Same, including feeding switches |
| C3 | Society Core added to an existing colony | A Slice 4 save, then loaded with Society Core | Loads; policies apply; both mods' limits are respected (CM1-1) |
| C4 | Both mods from the start | New clan colony | Tab, policies, feeding and alerts work; reload is identical |
| C5 | Project GU added to a colony without it | Existing save with no Project GU data | Loads safely, no errors (desirable, not a gate) |
| C6 | Damaged cultivation data | Disposable corrupted copy | The load guard still refuses it, and nothing is overwritten |
| C7 | Core only | New colony | Smoke test: loads, tab opens, reload |

Each case is a load, a save and two fresh-process reloads, except C6 (guarded load only) and C7 (smoke test).

**Not covered:** opening a Slice 4 save in an older build. Policy schema 2 is refused there by design; going back means using a backup save.

## 3. Regression on the same payload

CultivationTab, CultivationAlerts, CultivationFeeding, SpringOrders, AutonomousCultivation, StoneAbsorption, MortalBreakthrough, SpringCultivation, Alpha5A and Alpha5B feeding, and the ascension success and failure outcomes. These run once, as independent units under the shared native lock.

## 4. Decisions needed from the owner

1. Approve this scope.
2. Approve bringing the test-only TPS probe onto this branch.
3. If B turns out slower than A: fix it inside CM-1, or accept the measured cost.

Performance runs need the machine otherwise idle, so they should be scheduled when the owner is not playing.
