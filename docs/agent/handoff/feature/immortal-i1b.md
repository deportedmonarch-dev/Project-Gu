# 2026-12-18 · I-1b S3b

- Goal: resolve failed ascensions, rebalance Human Qi and physique volatility, and complete the S3b and checkpoint 4 regression campaign.
- `5ceb53c` implements I1B-11/I1B-12, one pending resolution queue and attempt receipt, failure custody, phase presentation, and the two verification stages.
- `4d5a357` selects a channeling fixture pawn who clears native medical rest and accepts comma-separated retry units through the native wrapper.
- Moderate failure applies a severity 6 vanilla core-part bruise. Catastrophe applies severity 18. The injury is reduced or skipped if the pawn lacks enough safe health. A saved Death calls native pawn death after custody and receipt commit. The letter reports survival or death, cultivation loss, and counts for release and recovery.
- Every eligible bonded Gu and held mortal aperture claim keeps its record and nourishment. The registry clears the bond, retires superseded native projections, and releases a wild projection near the site when possible. The fallback is existing recoverable world-site custody, addressed to the original map parent.
- Runtime imbalance is max minus min of the three absorbed pools in `GuAscensionSession.cs:67–78`. Quality is the minimum of those pools and outcome uses that quality and instability in `GuAscensionSession.cs:96–116`. Readiness projects full absorption. The roofed fatal-warning fixture now uses rain for a further 12-point Heaven Qi penalty with physique volatility reduced to 15.
- Native visual criteria: bright shattering pulse and a distinct balancing ring centered at the pawn, wider progress bar, readable instability on the map, aperture destruction message, readable failure letter, and released Gu at the site. Six PNGs must exist and be nonempty.
- Managed `20261218-152418-track-b-verify`: PASS, 186 checks. The earlier invocation could not write the shared log, and the authorized retry found an unavailable test dependency. The fixture now uses standard reflection.
- Managed `20261218-194337-track-b-verify`: PASS, 186 checks after the fixture fix.
- Native T3 all-DLC `track-b-i1b-s3b-20261218-t3`: low, high, pinned legacy, catastrophe, death and damage units passed. Medium success and moderate failure hit the fixture's medical-rest refusal. The process stopped after damage and its result JSON stayed queued.
- Native T3 all-DLC `track-b-i1b-s3b-20261218-t3-r2`: PASS, all ten targeted units. This covered medium success, moderate failure, mental break, lifecycle, foundation, economy, economy migration, death continuity, daylight and environment, including fresh-process reloads.
- Rendered all-DLC `track-b-i1b-s3b-20261218-rendered`: PASS, exit 0. Claude reviewed all six required frames.
- Evidence: Claude verified the `tests/obj` archive at `~/.projectgu/evidence/track-b-i1b-worktree-s3b-20261218`. The rendered source folder was `Priority0-227ae6765a474827b541d5b62c4d6d49/ImmortalFoundation/ascension-evidence`. The evidence wrapper reported `PathNotFound` for these folders.
- S3b worker checkpoint complete. The orchestrator has the verification and reviewed evidence.
- Files: `GuIndividualRegistry.Immortal.cs:38–111`, `GuImmortalEnvironments.AscensionSuccess.cs:34–85`, `GuImmortalEnvironments.AscensionFailure.cs:8–55`, `GuAscensionHooks.cs:60–68`, `JobDriver_GuAscension.cs:45–67`, `LiveImmortalAscensionFailure.cs:13–175`, `scripts/verify-priority0-live.ps1:1138–1207`.

# 2026-12-18 · I-1b S3a

Goal: make both phases visible and resolve success with exactly one land, owner and starting grant.

- `8f398d0` adds visible channeling, inspect progress and instability, and required phase captures without the cancel message. `344ba10` records the initial native checkpoint.
- `e1f7e11` adds the I5 transfer, stable land/grant ID, immortal marker, bounded receipts, approved grade properties, and T3 fixtures.
- Managed visual `20261218-143702-track-b-verify`: 184 PASS after log permissions. Success `20261218-150018-track-b-verify`: 185 PASS. Earlier runs `20261218-145748-track-b-verify` (name collision) and `20261218-145918-track-b-verify` (fixture pawn had no ThingDef) failed and were fixed.
- Native all-DLC `track-b-i1b-s3a-visual-20261218`: rendered capture and fresh-process S2 lifecycle, economy and death regressions PASS. Three nonempty PNGs exported to `~/.projectgu/evidence/track-b-i1b-s3a-visual-20261218` with manifest. Visual review pending.
- The S2 fixture reached the job. The channel report suppressed the custom inspect line by design. The bar fix attaches and updates an enlarged native mote on channel ticks. The previous frame's exact render failure remains unconfirmed.
- Cross-track review confirmed E6/I5, and the FR-01b tip is in `main`. `ImmortalAperture = 4` is append-only. Track A is the I5 consumer. Held Gu retain their canonical records and the existing cultivation identity used by refinement. They gain no new allegiance from placement. Failure outcomes remain in S3b.
- New ecology and qi-balance factors are independently neutral. Legacy condition is the historical general production multiplier, not ecological health. Legacy saves keep their stored ratio, 75×75 geometry and ledger. The daylight fixture is Medium at 2×, death is Low at 1.5×, and the migration fixture deliberately keeps a pre-I-1b Low land at 2×.
- Native T3 all-DLC `track-b-i1b-s3a-20261218`: Low, Medium, High and pre-I-1b archive PASS. Low resumed a fresh process after land creation and before custody. All three grades passed the completed fresh-process census and repeat refusal. No native retries.
- Four nonempty Medium PNGs and capture logs exported with SHA-256 manifest to `~/.projectgu/evidence/track-b-i1b-s3a-20261218`. Next: Claude checks both pawn progression frames, letter legibility and the opened land. S3b follows its separate assignment after review.
- Files: `Source/ProjectGu/Immortal/GuImmortalEnvironments.AscensionSuccess.cs:10–78`, `Source/ProjectGu/Immortal/GuImmortalEnvironmentRecord.cs:18–150`, `Source/ProjectGu/GuIndividualRegistry.Immortal.cs:9–46`, `tests/ProjectGu.LiveVerification/Immortal/LiveImmortalAscensionSuccess.cs:33–190`, `scripts/verify-priority0-live.ps1:1124–1143`.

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
