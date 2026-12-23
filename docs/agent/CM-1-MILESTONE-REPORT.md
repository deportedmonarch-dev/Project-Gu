# CM-1 milestone report: colony cultivation management

2026-12-22. **Result: final verification passed, with no product regression found.** Accepted by the owner, with push and fast-forward merge authorized (CM1-15).

**Accepted build:** `cm1-s4-154d494`, ProjectGu.dll `8C73D229…33C48`, installed. Nothing in the product has changed since acceptance; later commits touch only tests, scripts and docs.
**Baseline:** `main` at `ff666d8`, using the exact accepted payload `abc-corr-db668f2` (same product source).

## What CM-1 delivers

- **Slice 1:** shared cultivation policies with individual overrides, and migration of older settings.
- **Slice 2:** the Cultivation tab, with bulk management.
- **Slice 3:** alerts only for actionable problems, grouping, and prioritized spirit spring orders.
- **Slice 4:** automatic Gu feeding as a policy setting for mortals and immortals.

## Final verification

All native runs used five DLCs unless stated, under the shared lock. "Accepted build" means the exact payload, not rebuilt.

| Area | Result on the accepted build | Run |
|---|---|---|
| Cultivation autonomy | Pass, with Society Core | `cm1-final-systems-r1` |
| Stone absorption and conservation | Pass, with Society Core | same |
| Breakthroughs, needs and consequences | Pass, with Society Core | same |
| Prioritized spring orders | Pass | same |
| Archived pre-CM-1 colonies: migration and reload | Pass; 4 colonies | same |
| Owner colonies and adding Society Core | Pass, 3 of 3; damaged save stays protected | `cm1-final-colonies-r2` |
| Ascension success, three grades, one resumed after interruption | Pass, 4 of 4 | `cm1-final-ascension-r1` |
| Core only: Cultivation tab, bulk management, reload | Pass | `cm1-final-core-r1` |
| Hunting | Pass | `cm1-final-text-r1` |
| Alpha5B play and reload | Pass | same |
| Alpha5B visual stage | Pass on replay after a fixture fix | `cm1-final-a5bvisual-replay3` |
| Gu feeding: migration, inheritance, overrides, conservation, interruption, reload | Pass (Slice 4 evidence, not repeated) | `cm1-s4-cand-r1` |
| Managed suite | Pass, 369 checks | `20261222-185258` |

**Owner colonies.** Copies of "Economy test faction" (before CM-1), Autosave-3 (saved during CM-1) and a Slice 4 colony without Society Core. Each kept every saved Gu, primeval stone, petal, beer and seed, and every cultivation setting. Two fresh reloads were identical. Originals were not opened.

## Performance

Fixture: 27 mortals (25 awakened) and 3 immortals, 105 Gu, stocked food and stones, created and saved by `main`. Both builds loaded copies of the same file. No other RimWorld was running; total PC load was steady at 16-18%.

| Measurement | `main` | Slice 4 |
|---|---|---|
| Average tick, uncapped (3 runs each) | 0.89, 0.94, 0.92 ms | 1.01, 0.90, 0.86 ms |
| Average tick, all 105 Gu starving and no food (2 long runs each) | 0.69, 0.68 ms | 0.68, 0.67 ms |
| Ticks per second, rendered at the third speed button (target 360) | 360 | 360; also 360 with the Cultivation tab open |
| Typical frames per second in those runs | 156-161 | 148-160; 146-160 with the tab open |
| Memory allocated per tick, headless | about 4.5 KB | about 6.3 KB |

- **No measurable slowdown.** Slice 4's averages overlap `main`'s in every case. One Slice 4 uncapped run was slower than all three `main` runs and one was faster.
- **Memory:** about 1.8 KB more per tick. No full garbage collection occurred in any run.
- **Tab and alert rebuilds:** at most 1.61 ms and 0.86 ms with 30 cultivators (Slice 4 evidence; limit 5 ms).
- Two shorter no-food runs per build were inconclusive (Slice 4 1.15 and 1.35 ms, `main` 1.13 and 1.23 ms), so the case was repeated with longer runs.

**Limits.** This was a young, quiet colony with no raids, on one PC, without Society Core. It does not show performance in a mature multi-year colony.

## Failures, by cause

**Product regressions:** none.

**Obsolete test expectations, corrected (CM1-13)**
- Alpha5B, Alpha5BVisual and Hunting expected spring guidance that is now Development Mode only. They now check both the short text and the detailed text.

**Fixture and tool problems, corrected**
- Alpha5BVisual: one of the two colonists at home could not haul because of their random background. The setup now provides two who can. The assertion is unchanged.
- Colony check: its first version miscounted stone chunks, which the engine saves in compressed form. Chunks are now left out of the count.
- Speed driver: too many Gu per aperture, a leftover autostart save, and an edit that broke the script.
- **Apparent freeze in the no-food case:** `main` stopped at the same point. The daily autosave waits for a window that windowless tests never draw. The simulation was not looping, and normal play is unaffected.

## Deferred coverage

- **Mature-colony performance:** multi-year, several maps, raids, Society Core active. The 30-day fixture on `qa/qa-01` is kept for this.
- Alpha5B's Alpha 5A save stage: that save is not in this worktree.
- SpringCultivation and ascension failure outcomes: CM-1 did not change that code.

## Open items

1. **Liquor Worm guidance** for ordinary players, in the lure's own description (CM1-13). Not started; it changes the product.
2. The speed probe is still only on `feature/m0-tps-harness`. An adapted copy ran from outside the branch.
3. The branch audit's decisions: see [CM-1-BRANCH-AUDIT.md](CM-1-BRANCH-AUDIT.md).

**Evidence (outside Git):** `~/.projectgu/runs` and `logs` (`cm1-final-*`), `~/.projectgu/evidence/cm1-final-perf-20261222` and `cm1-final-colonies-20261222`, `tests/obj/Priority0-*`.
