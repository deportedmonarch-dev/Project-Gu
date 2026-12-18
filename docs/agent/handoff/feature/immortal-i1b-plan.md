# I-1b ascension design for review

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
   Revalidate eligibility, location and custody at commitment. Record the irreversible phase before consuming the mortal aperture.
   Drive gathering through a native channeling job and capability-based balance. Persist progress and disruption across pause and reload.
   Derive collapse from the observed disruption and phase. Distinguish severe injury and permanent loss from late lethal collapse.
   Coordinate the aperture transition with the Track A owner of `Hediff_Aperture*.cs` and copy the existing breakthrough precedents.
3. **Resolve and form.** Propose `Immortal/GuAscensionResolution.cs` beside `GuImmortalEnvironments.cs`.
   Use a stable resolution ID and one ordered, recoverable transaction for environment formation, aperture conversion, Gu custody and initial essence.
   Classify grade from the amount of successfully balanced qi. Provision size, resource budget, time ratio and essence from approved grade data.
   Use the provider seam on `TryCreate` and the I-1d ledger for spring and initial essence. Publish I2 outcomes after committed state changes.
   Keep each Gu's identity, allegiance, vital link where present, feeding state and properties. For permanent loss, apply an explicit outcome per Gu.
   Reuse I5 and the owning track's custody transaction. Coordinate before touching `GuIndividualRegistry*.cs` or `Domain/GuRecord.cs`.

## Save and recovery

- Add an optional `guImmortalAscension*` session child on a reviewed save owner. Absent data means no session.
- Persist phase, stable pawn and resolution IDs, site anchor, progress and committed custody recovery data. Keep a bounded resolution receipt.
- Preserve existing Def names, aperture keys, registry links and land records. A save from before I-1b loads with its existing aperture and Gu custody.
- Reload must resume or reconcile the same resolution. Retries must preserve exactly one owner, land, aperture outcome and initial grant.

## Verification and visual criteria

- Managed checks cover rank gating, deterministic balance and grade boundaries, safe cancellation, stage-specific failure and idempotent resolution.
- T3 native with all five DLCs covers save and fresh-process reload before commitment, during channeling, after aperture destruction and after resolution.
- Exercise all three approved grades, success with injuries, permanent loss and death, and a forced interruption at each custody or formation boundary.
- Compare Gu identity, placement, feeding, vital links, unrelated progression, land identity and essence before and after each outcome.
- Run foundation, environment, rendered economy and hash-verified legacy regressions. Include an existing Rank 5 save with refined Gu.
- Render the itemized preview, visible channeling and its disruption, and the resulting grade or failure with readable on-screen consequences.

## Owner questions

- CR52: Which provisional contributor weights, site factors and balance thresholds are acceptable while canon research remains open?
- G1 and CR56: What numerical grade bands and map-size, resource, time and essence budgets should be tested? Which values may be provisional?
- G10: Which explicit custody outcomes apply to refined and vital Gu on catastrophic loss, and what decides release, escape or loss?
- IM2 and IM5: What injury and lethal-collapse thresholds and initial green grape grant should anchor the first balance pass?
