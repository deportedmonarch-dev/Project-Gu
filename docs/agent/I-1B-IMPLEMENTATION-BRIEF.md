# I-1b immortal ascension: implementation brief (2026-12-18)

Branch `feature/immortal-i1b`, from `feature/immortal-i1f` 0da1e5c (contains a441d73, I-1d, I-1f, daylight).
Authority: [owner decisions 2026-12-18](I-1B-OWNER-DECISIONS-2026-12-18.md) (register rows I1B-1 to I1B-10). Where the
revised plan (`handoff/feature/immortal-i1b-plan.md`, 292c4f9) conflicts with them, the decisions win. Items marked
**PROPOSED** are agent detail, provisional, centralized in data and reported to the owner; they are not owner decisions.

## Reconciliation: plan 292c4f9 versus owner decisions

| Topic | Plan 292c4f9 | Now |
|---|---|---|
| Duration | 600 ticks (300 gather + 300 balance) | ~5,000: Phase 1 Aperture Shattering 2,000; Phase 2 Three-Qi Balancing 3,000 |
| Interaction | one channeling job, no inputs | unchanged: preparation + autonomous ascension; no minigame |
| Human qi | six equal-weight contributors | CR52 factor groups from existing data and vanilla records, diminishing returns, centralized weights |
| Heaven/earth | sky exposure / natural terrain | non-depletable suitability via `AscensionContext` (pawn, tile, optional map, optional cell); no-op consumption hook |
| Grade | from balanced qi | quality score = minimum of the three **absorbed** pools; 0 never succeeds |
| Failure | spread >25 injury, >50 loss, >75 late death | old spread thresholds dropped; instability = imbalance + disruptions, mapping below |
| Time ratio | 1× / 1.5× / 2× | BaseTimeFlow 1.5× / 2× / 3×; EffectiveTimeFlow derived (no modifiers yet) |
| Owned land | blocks ascension | confirmed: existing immortal or land owner is refused; eligibility kept extensible |
| Gu on loss | release, clear refinement/vital links | confirmed (G10 row): identity and nourishment kept, bond cleared, released or recoverable storage |
| Essence | 1/2/3 per internal day | unchanged base; production = base × EffectiveTimeFlow × ecological eff. × qi-balance eff. (both 1.0 now) |

Plan elements retained: stable attempt ID; one ordered recoverable resolution transaction; irreversible phase recorded
before the aperture is consumed; optional Scribe child (missing = no session, pre-I-1b saves unchanged); idempotent
retries; I-1d ledger for spring and starting essence; provider seam on `TryCreate`; I5 custody transaction.

## State owner (decision I1B-6)

**PROPOSED:** one authoritative ascension session per attempt, owned by `GuImmortalEnvironments` (keys from the plan:
`guImmortalAscensionSessions`, bounded `guImmortalAscensionReceipts`). Reason: the mortal aperture (`Hediff_Aperture`) is
destroyed at the end of Phase 1, so it cannot own Phase 2 state; the world component already owns land lifecycle and works
off-map for future NPC ascension. The job driver and UI read the session; no copy lives on the hediff or job. Persist: phase,
elapsed ticks, aperture-destroyed flag, available and absorbed qi (three each), instability components (imbalance, damage,
mental break, physique), attempt seed and, once resolved, the outcome. If the worker finds a better-fitting existing
lifecycle owner, it states why in its first checkpoint before writing persistence code.

## Provisional instability mapping (decision I1B-5): PROPOSED, all parameters in one Def

Scale 0–100. `imbalance = max(absorbed) − min(absorbed)`. Disruptions accumulate during Phase 2 only, each capped:
damage `+1 per 2% of max health lost` (cap 30); mental break `+15 each` (cap 30); exceptional physique volatility constant
(0 when no such physique exists). `instability = clamp(imbalance × 0.6 + disruptions, 0, 100)`.
- **Low (< 30):** guaranteed success.
- **Moderate (30–59):** failure chance rises linearly 0 → 40%. Failure = failed ascension, cultivation loss, injury; no death.
- **Extreme (≥ 60):** failure chance 40 → 90%. A failure is catastrophic: cultivation loss and severe injury, and death with
  chance rising 0 → 50% across the band.
- Quality < 1 (any absorbed pool zero) is a deterministic failure; the readiness check refuses commitment when the projected
  quality is 0.
- One attempt seed is drawn and saved at commitment; the outcome is a pure function of (seed, final instability) and is saved
  on resolution. Reload never rerolls.

## Slices and checkpoints (one fresh worker session per slice; compact handoff at each boundary)

**S1 Assessment and readiness.** `AscensionContext`; human qi (verify 1.7 `Pawn_RecordsTracker` record defs in
`C:\RimWorldRef`; diminishing returns per record; best-N lifestyle groups so combat is optional; neutral documented value for
attainment; existing aptitude, aperture foundation, physique and health data); heaven/earth from sky exposure, terrain,
biome, hilliness, weather and springs within a bounded radius; tile-only path off-map; no-op consumption hook. One
`GU_AscensionBalance` Def holds all weights, bands, instability and grade parameters. Readiness UI in a new Interface file
with a minimal entry in the cultivation tab: three qi conditions (lacking/sufficient/abundant), projected land quality and
grade, risk band, actionable reasons, fatal-risk confirmation. UI and ascension call the same assessment.
*Checkpoint 1:* managed tests; T1 capture of the readiness UI (Claude visual review).

**S2 Lifecycle.** Session, eligibility (rank gate, breakthrough mutual exclusion, refuse immortal/land owner), commitment,
one native channeling job with visible progress and phase label, Phase 1 safe cancel/interrupt with nothing consumed,
exactly-once aperture destruction at Phase 1 completion (new `Hediff_Aperture` partial file to limit conflicts with Track A),
Phase 2 irreversibility (interruptions do not cancel; they add disruption), bounded event hooks for damage and mental breaks.
*Checkpoint 2:* managed tests; T3 fresh-process save/load in Phase 1 and Phase 2.

**S3 Resolution.** Grade table (size 50/60/70, springs 20/40/60, BaseTimeFlow 1.5/2/3, essence 1/2/3 per internal day,
starting green grape essence 1/2/3), `BaseTimeFlow` stored with derived `EffectiveTimeFlow`, efficiency factors in the
production formula, exactly-once land creation and grants, G10 Gu conservation, injury/death outcomes, outcome letter.
Existing saves keep their stored ratio and properties. Update fixtures that assumed old ratios and record why.
*Checkpoint 3:* T3 all three grades, failure, catastrophic death, disruption, cancellation, repeat refusal, legacy save,
no duplication (Gu, essence, aperture, land), essence per external day 1.5/4/9; rendered captures of readiness, channeling
and outcome. Visual runs fail on any missing or empty screenshot.

**Checkpoint 4:** regressions (foundation, environment, I-1d economy, I-1f death, daylight); Claude review; owner candidate
report. Consolidating Track A and Track C into one build is proposed to the owner at this point, not done earlier.

## Boundaries

Deferred: tribulations/I-1c, dynamic qi fluctuation, manual balancing, finite or regional qi reserves, comprehensive
ecology, Time Path Gu/formation/Dao-mark modifiers, attainment system, blanket vanilla tick acceleration (no extra
`MapSingleTick` passes). Preserve package IDs, Def names, Scribe keys, I-1d/I-1f/Track A/Track C behavior. No unrelated
refactoring, install, push or merge. Worker rules: `~/.projectgu/ops/acu/WORKER-RULES.md`.
