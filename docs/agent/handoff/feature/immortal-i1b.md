# 2026-12-18 · I-1b S3a visual checkpoint, resolution blocked

Goal: make both phases visible and resolve success with exactly one land, owner and starting grant.

- `8f398d0` adds visible channeling, inspect progress and instability, and required frame captures without the cancel message.
- Managed `20261218-143702-track-b-verify`: 184 PASS. Initial invocation `20261218-143653-track-b-verify` could not write the log.
- Native all-DLC `track-b-i1b-s3a-visual-20261218`: rendered capture and fresh-process S2 lifecycle, economy and death regressions PASS. Three nonempty PNGs exported to `~/.projectgu/evidence/track-b-i1b-s3a-visual-20261218` with manifest. Visual review pending.
- The S2 fixture reached the job. The channel report suppressed the custom inspect line by design. The bar fix attaches and updates an enlarged native mote on channel ticks. The previous frame's exact render failure remains unconfirmed.
- Success is blocked on custody. `GuContainerKind` only has MortalAperture, WorldSite and Habitat. `TryWithdrawDormant` requires a live aperture, supports dormant item projections, and places them in inventory. The S2 hook preserves the records on the shattered aperture only while the session lives. Closing it without a destination would break custody.
- Next: supply the Track A I5 transfer seam for immortal held Gu, or have the owner authorize a specific alternative that preserves IM7. Then implement the attempt-keyed success transaction, grade inputs, time flow and ledger changes, and run the all-grade fresh-process and legacy verification with the four required captures.
- Files: `Jobs/JobDriver_GuAscension.cs:12–64`, `Immortal/GuAscensionSession.cs:43–63`, `Immortal/GuAscensionHooks.cs:50–61`, `tests/ProjectGu.LiveVerification/Immortal/LiveImmortalAscension.cs:100–123`, `GuIndividualRegistry.Aperture.cs:94–159` (source paths relative to `Source/ProjectGu/`).

# 2026-12-18 · I-1b S2

Goal: commit Rank 5 Peak ascension from readiness, channel through shattering and balancing, and persist a pending outcome.

## Commits

- Base `81373c5` completed S1. This checkpoint adds S2 lifecycle, the S1 readiness corrections, and checkpoint 2 fixtures.
- `434dc54` implemented the S2 lifecycle.
- `874b3ad` captures the reload census in `LoadedGame`, before the engine's pause-on-load tick.
- `f2ef04e` verifies damage, instability and channeling resumption separately.
- `51ccf0b` compares the serialized census and makes death entrance selection resilient to the generated map.
- `971fac0` looks up held custody by canonical record ID after the aperture is destroyed.
- `b661708` uses an existing surface colonist for the sealed gate refusal.

## Verification

- Managed `20261218-134345-track-b-verify` passed with 184 PASS lines. Earlier attempts stopped on log permissions, then managed fixture preferences and pawn equality. The fixture now runs with native Scribe initialization and sessions are indexed by pawn reference.
- Native T3 `track-b-i1b-s2-20261218`: rendered stage, economy and death passed. Shattering reload failed the census comparison; balancing and pending reloads were skipped.
- Native retry `track-b-i1b-s2-20261218-r2`: exact fresh-process Phase 1 census passed. The later combined damage and presentation-job assertion failed. Rendered, economy and death stages passed.
- Native retry `track-b-i1b-s2-20261218-r3`: rendered and economy passed. Shattering reload printed identical serialized censuses but failed record equality. Death fixture failed to find an endpoint in its local search radius.
- Native retry `track-b-i1b-s2-20261218-r4`: rendered, Phase 1 reload, forced damage and channeling recovery, economy and death passed. The Phase 2 fixture used an action lookup that requires a live aperture, so it failed to read the canonical held record.
- Native retry `track-b-i1b-s2-20261218-r5`: all four S2 stages and economy passed. Death preparation and the reload census passed. Death reload then failed while spawning a new visitor beside the sealed gate.
- Rendered evidence from r5 exported to `~/.projectgu/evidence/track-b-i1b-s2-20261218`. Three required PNGs and two logs with SHA-256 manifest. Visual review pending.
- Targeted death regression `track-b-i1b-s2-20261218-death-r6`: passed both death continuity and fresh-process reload on `b661708`.

## Open issues and next step

- Claude reviews the three exported PNGs for contributor rows, native phase bars, and inspect phase labels. The next assignment is S3 after checkpoint review.
- S2 keeps the exact held Gu record at its original aperture address across the transient destruction/reload gap. S3 owns custody transfer and outcome consequences. This checkpoint installs no replacement aperture and grants no rewards.

## Files

- `Source/ProjectGu/Immortal/GuImmortalEnvironments.Ascension.cs:13–179` owns commitment, cancellation, active ticks, and saves.
- `Source/ProjectGu/Immortal/GuAscensionSession.cs:10–124` holds the durable fields, disruption math, and write-once outcome.
- `Source/ProjectGu/Hediff_Aperture.Ascension.cs:5–19` guards removal. `Source/ProjectGu/Immortal/GuAscensionHooks.cs:11–61` records mental breaks and holds existing Gu custody.
- `Source/ProjectGu/Jobs/JobDriver_GuAscension.cs:9–48` provides both phases' channeling presentation. `Source/ProjectGu/Interface/Dialog_GuAscensionReadiness.cs:9–148` provides readiness and confirmed commitment.
- `tests/ProjectGu.LiveVerification/Immortal/LiveImmortalAscension.cs:13–158` covers fresh-process reloads and captures. `tests/ProjectGu.Verification/AscensionChecks.cs:63–156` covers the managed lifecycle.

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
