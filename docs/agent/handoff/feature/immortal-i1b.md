# 2026-12-18 · I-1b S1

Goal: provide on-demand ascension suitability and readiness before S2 commitment.

## Commits

- Base `e4eb267` records owner decisions and the implementation brief.
- S1 checkpoint (this commit): shared assessment, readiness dialog, and managed and rendered verification.

## Verification

- Managed `20261218-132100-track-b-verify`: passed, 183 PASS lines.
- T1 rendered all-DLC `track-b-i1b-s1-20261218`: passed, exit 0, `PASS readiness-visual`. Native run used the S1 worktree on `e4eb267`. No verification retries.

## Implementation notes

- Provisional availability tuning lives in `Defs/GuAscensionBalanceDefs/GU_AscensionBalance.xml:3–100`. Human Qi counts the best two of four lifestyle groups. Each record has its own diminishing-returns curve. Attainment is a flat neutral 8 points. The existing extreme physique adds 15 Human Qi and 30 instability.
- Records: `PlantsHarvested`, `AnimalsTamed`, `ThingsConstructed`, `ThingsCrafted`, `ResearchPointsResearched`, `TimesTendedOther`, `KillsHumanlikes`, `PawnsDownedHumanlikes`. Confirmed in installed 1.7.5041 rev1065 Core XML. The local 1.7.5028 rev893 reference has a different SHA-256, and the managed compile targeted the installed assemblies.
- The preview assumes full absorption and no Phase 2 event disruptions. The spring bonus is capped at one spring within eight cells. Tile-only calls take biome and hilliness from the tile and use provisional estimates for local factors.
- Visual criteria: both captures show all three qi conditions, projected land quality and grade, risk, and readable site advice. The extreme-risk case also has a clear fatal confirmation. S1 presents no commitment control.

## Files

- `Source/ProjectGu/Immortal/GuAscension.cs:25–165` assessment, local and tile-only paths, projection.
- `Source/ProjectGu/Interface/ITab_Pawn_Aperture.Cultivation.cs:55–62` one readiness entry.
- `Source/ProjectGu/Interface/Dialog_GuAscensionReadiness.cs:28–115` readiness and warning.
- `tests/ProjectGu.Verification/AscensionChecks.cs:11–110` managed checks.
- `tests/ProjectGu.LiveVerification/Immortal/LiveImmortalReadinessVisual.cs:11–94` two pawns, two sites, three required PNGs.

## Open issues and next step

- Evidence: `~/.projectgu/evidence/track-b-i1b-s1-20261218-frames/` contains `ascension-ready.png`, `ascension-lacking.png`, `ascension-fatal-warning.png`, `readiness-visual.stdout.txt`, and `MANIFEST.sha256`. The first export stopped on a shader-cache path and remains partial. The shader cache was moved within `tests/obj` before cancellation. The original PNGs stayed in the run directory.
- Next: Claude reviews the three exported PNGs against the visual criteria. Begin S2 in a fresh assigned session after the checkpoint review.
