# I-1b ascension design for review

> **2026-12-18:** Owner authorized I-1b with decisions I1B-1..10 that supersede this plan where they conflict. Implement from [the I-1b implementation brief](../../I-1B-IMPLEMENTATION-BRIEF.md).

Scope follows IM1, IM2, IM5, IM7 and the I-1b slice plan. G1 requires grade differences in size, resource potential, essence and internal time.
G2 derives human qi from personal foundation. G10 preserves unrelated development and resolves each Gu's custody when cultivation is lost.
CR52 and CR56 are open in the canon research register. The numerical model and exceptional rooting conditions have no verified canon basis yet.
I-1c owns calamities, tribulations and Dao-mark awards. G5 essence spending remains deferred to CR53.

## Implementation slices after review

1. **Survey and preparation.** Propose `Immortal/GuAscensionQi.cs` and a site survey entry point. Read Rank 5 Peak through I2.
   Produce an itemized heaven/earth survey and a human qi breakdown using aptitude, proficiency, essence quality, bodily cultivation, age and experience.
   Leave zero-contribution providers for absent systems. Show site, capability, warnings and safe abandon before commitment.
   Coordinate the player entry point with Track C. Reuse its existing UI surface and avoid duplicating aperture controls.
2. **Commit, gather and balance.** Propose `Immortal/GuAscensionSession.cs` and `Immortal/JobDriver_GuAscend.cs`. Reuse I4's durable session semantics.
   Revalidate eligibility, site and custody at commitment. An existing owned land blocks preparation and commitment. Preserve its identity and contents.
   Record the irreversible phase before consuming the mortal aperture. Drive gathering and balance autonomously through one native channeling job.
   S25 duration proposal is 600 active game ticks (10 seconds at 1×), with gathering in the first 300 and balancing in the next 300. Persist progress across reload.
   Preparation, site and disruption affect balance and consequences. Use a bounded channel with no repeated inputs or extra time to improve the outcome.
   Derive collapse from the observed disruption and phase. Distinguish severe injury and permanent loss from late lethal collapse.
3. **Resolve and form.** Propose `Immortal/GuAscensionResolution.cs` beside `GuImmortalEnvironments.cs`.
   Use a stable resolution ID and one ordered, recoverable transaction for environment formation, aperture conversion, Gu custody and initial essence.
   Classify grade from the amount of successfully balanced qi. Provision size, resource budget, time ratio and essence from approved grade data.
   Use the provider seam on `TryCreate` and the I-1d ledger for spring and initial essence. Publish I2 outcomes after committed state changes.
   Keep each Gu's identity, allegiance, vital link where present, feeding state and properties. For permanent loss, apply an explicit outcome per Gu.
   Reuse I5 and the owning track's custody transaction. Obtain cross-track review before making the changes below.

## Save and recovery

- `Immortal/GuImmortalEnvironments.cs` owns the optional deep-scribed `guImmortalAscensionSessions` list and bounded `guImmortalAscensionReceipts` list. Missing keys mean empty lists.
- Session keys: `guImmortalAscensionPawn`, `guImmortalAscensionId`, `guImmortalAscensionPhase`, `guImmortalAscensionSite`, `guImmortalAscensionProgressTicks`, `guImmortalAscensionQi`, `guImmortalAscensionDisruption`, `guImmortalAscensionCustody`. Receipts key by `guImmortalAscensionId` and retain `guImmortalAscensionOutcome` and `guImmortalAscensionLandId`.
- Preserve existing Def names, aperture keys, registry links and land records. A save from before I-1b loads with its existing aperture and Gu custody.
- Reload must resume or reconcile the same resolution. Retries must preserve exactly one owner, land, aperture outcome and initial grant.

## Cross-track file changes for review (paths relative to `Source/ProjectGu`)

- Track A `Hediff_Aperture.cs`: add a guarded committed-removal path after custody staging. Keep ordinary removal behavior.
- Track A `Hediff_Aperture.Breakthrough.cs`: expose the existing breakthrough-active gate for mutual exclusion. `Hediff_Aperture.Cultivation.cs` needs no edit.
- Track A `GuIndividualRegistry.Aperture.cs`: stage, commit and reconcile per-Gu custody using the resolution ID and expected placement. `GuIndividualRegistry.cs` and other partials need no planned edits.
- Track A `Domain/GuRecord.cs`: reuse existing identity and placement transitions. No planned record or Scribe edits.
- Track C `Interface/ITab_Pawn_Aperture.Cultivation.cs`: add preview and confirmation on its cultivation surface. Keep job and transaction logic in Track B.

## Verification and visual criteria

- Managed checks cover rank gating, deterministic balance and grade boundaries, safe cancellation, stage-specific failure and idempotent resolution.
- T3 native with all five DLCs covers save and fresh-process reload before commitment, during channeling, after aperture destruction and after resolution.
- Exercise all three approved grades, success with injuries, permanent loss and death, and a forced interruption at each custody or formation boundary.
- Compare Gu identity, placement, feeding, vital links, unrelated progression, land identity and essence before and after each outcome.
- Run foundation, environment, rendered economy and hash-verified legacy regressions. Include an existing Rank 5 save with refined Gu.
- Render the itemized preview, visible channeling and its disruption, and the resulting grade or failure with readable on-screen consequences.

## Owner questions

- CR52: Approve a provisional 0–100 scale? Average the six normalized human contributors at equal weights (absent providers contribute zero and are excluded from the average). Score heaven from sky exposure and earth from local natural terrain. Propose balanced qi as the minimum of the three, with spread above 25 causing injury and above 50 causing collapse.
- G1/CR56: Approve low/medium/high bands 1–39, 40–69, 70–100 balanced qi? Propose 50/60/70-square maps, initial spring reserves of 20/40/60, time ratios of 1×/1.5×/2× and existing essence rates of 1/2/3 per internal day.
- G10: Approve releasing each refined Gu from the lost aperture through the existing custody transaction? Preserve identity and feeding, clear refinement and vital links, and place surviving Gu at the site with recoverable custody if placement fails. Propose no additional random escape or loss.
- IM2/IM5: Approve severe injury at spread >25, permanent loss at >50 or zero balanced qi, and lethal collapse at >75 during the final 300 ticks? Propose an initial green grape grant of 1/2/3 by grade, once per resolution.
- Keep approved provisional values together in `Defs/GuAscensionDefs/GU_AscensionBalance.xml` for tuning. Owner review gates implementation.
