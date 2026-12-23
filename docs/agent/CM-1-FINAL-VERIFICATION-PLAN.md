# CM-1 final verification plan (revised 2026-12-22)

**Completed 2026-12-22: passed.** Results: [CM-1-MILESTONE-REPORT.md](CM-1-MILESTONE-REPORT.md). It adds no gameplay and decides whether CM-1 is ready for a merge decision.

**Build:** the exact accepted Slice 4 payload, not rebuilt. **Baseline:** `main` at `ff666d8`.

**Owner request (CM1-13):** remove redundancy; put affected systems, existing colonies and performance first.

## 1. Existing colonies

| Case | Pass |
|---|---|
| Copies of up to three of the owner's real colonies that use Project GU, chosen from the pre-install backup | Loads without errors; Gu, stones, food and effective settings identical; save and fresh reload identical |
| Society Core added to a colony saved with Slice 4 | Loads; policies apply; both mods' limits are respected (CM1-1) |

Originals are never opened; each copy is checked by SHA-256.

## 2. Affected systems

CM-1 changed the code behind the first three, and they last ran natively at Slice 1.

| Profile | Why |
|---|---|
| AutonomousCultivation, with Society Core | Policies now decide who cultivates. Also covers a new colony with both mods |
| StoneAbsorption, with Society Core | Policy limits and treasury reserve |
| MortalBreakthrough | Breakthrough permission |
| Ascension success, including the interrupted case | Slice 4 added the feeding hand-over there |
| SpringOrders | Quick check on the final payload |
| Alpha5B, Alpha5BVisual, Hunting | Obsolete text expectations corrected first (section 4) |
| Core only | Loads, tab opens, reload |

## 3. Performance

**Fixture:** 30 cultivators, 3 of them immortal, 100+ living Gu, stocked food and stones, five DLCs. `main` writes the save, because it cannot read CM-1 saves. Both builds load copies of that one file and settle for an in-game day first.

| Measurement | Builds | Processes |
|---|---|---|
| Tick cost, uncapped | `main`; Slice 4 | 3 each, alternating |
| Ticks per second at 3x, rendered | `main`; Slice 4 with the tab closed; Slice 4 with the tab open | 3 each |
| Worst case for the new food search: every cultivator has hungry Gu and no reachable food | Slice 4 | 1 |

**Pass**
1. With the tab closed, Slice 4 is no slower than `main` beyond the spread between `main`'s own runs. Both are reported.
2. The open tab's cost is reported. A tab rebuild and an alert rebuild each stay under 5 ms.
3. The worst case causes no visible stall, and its cost is reported.

The 300 TPS target is reported, not used as a gate.

**Tool:** the test-only TPS probe from `feature/m0-tps-harness`. It has never run natively, so it first compares `main` with itself. Bringing it onto this branch needs owner approval. The PC should otherwise be idle.

## 4. Obsolete test expectations (approved, CM1-13)

- `LiveAlpha5B.cs:465`, `LiveAlpha5BVisual.cs:115` and `LiveHunting.cs:103` expect spring text that is now shown only in Development Mode.
- Corrected expectation: the short text with Development Mode off; the lure guidance and "catch one at the spring" with it on.
- Gameplay, conservation and persistence assertions stay as they are. If a later stage fails, compare with Slice 3 before changing anything, and report it.

## 5. Removed as redundant

| Removed | Already covered by |
|---|---|
| Pre-CM-1 save, save without Project GU data, damaged save | Passed on this payload: `cm1-s4-cand-compat-r1` |
| Slice 3 save migration | Passed on this payload: CultivationFeeding. Slice 2 saves use the same policy format |
| CultivationTab, CultivationAlerts, CultivationFeeding, Alpha5A | Passed on this payload |
| SpringCultivation | Passed at `4d6ef85`; no spring or cavern code changed since |
| Ascension failure outcomes | CM-1 changed only the success path |

If the payload changes for any reason, the removed rows count again for the systems that changed.
