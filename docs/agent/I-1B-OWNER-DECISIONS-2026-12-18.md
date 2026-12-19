# I-1b immortal ascension: owner decisions (2026-12-18)

Source record for the I-1b rows in the [decision register](../DECISIONS.md). The owner authorized I-1b implementation on
2026-12-18. These decisions supersede conflicting provisional values and mechanics in the revised I-1b plan
(`docs/agent/handoff/feature/immortal-i1b-plan.md`, revision 292c4f9). The reconciliation and slice plan are in the
[I-1b implementation brief](I-1B-IMPLEMENTATION-BRIEF.md). The text below is the owner's, unchanged in substance.

## 1. Ascension interaction

- Preparation followed by autonomous ascension is approved.
- No mandatory manual qi-balancing minigame.
- Player influence comes through preparation, location, resources and the decision to attempt ascension.
- Optional player intervention is a future extension.
- The same underlying mechanics must support autonomous NPCs and eventual off-map ascensions.

## 2. Human Qi — CR52

Use existing pawn and cultivation data to determine Human Qi. Relevant factors include cultivation foundation, life
experiences, attainment, physical condition, cultivation talent and exceptional physiques.

- Reuse vanilla Pawn_RecordsTracker values and relevant existing memories/traits instead of introducing a heavy custom life-event tracking system.
- Verify the actual RimWorld 1.7 records and APIs.
- Use diminishing returns to discourage repetitive experience farming.
- Support multiple meaningful lifestyles; combat must not be mandatory.
- Evaluate on demand, not through continuous pawn scanning.
- Keep factor weights centralized and tunable.

Where a future system such as attainment is unavailable, use an explicitly documented neutral contribution or appropriate
existing proxy. Do not implement that entire future system as part of I-1b.

## 3. Heaven and Earth Qi

Implement non-depletable environmental suitability for I-1b behind an extensible calculation interface.

- Use an AscensionContext or equivalent carrying the pawn, world tile, optional map and optional local cell.
- Consider existing environmental information: sky exposure, terrain, biome, hilliness, weather and nearby spirit springs as appropriate.
- Keep spirit spring searches local and bounded.
- Off-map evaluation must not require loading or materializing a map.
- Provide an extensible qi-consumption hook. It is a no-op for I-1b.
- Future finite reserves, regional depletion and regeneration are deferred.
- No continuous map-wide or world-wide qi scanning.

Distinguish available environmental qi from the amount actually absorbed.

## 4. Ascension readiness UI

Provide clear, vanilla-adjacent player feedback before ascension: Human, Heaven and Earth Qi condition; lacking, sufficient
or abundant assessments; potential blessed land quality; ascension risk; actionable explanations of unfavorable conditions;
explicit confirmation warning when the attempt is potentially fatal. Use the same underlying calculation for readiness and
actual ascension; do not create contradictory UI estimates.

## 5. Ascension lifecycle — IM2/IM5

Two phases, approximately 5,000 game ticks total.

**Phase 1 — Aperture Shattering (2,000 ticks):** draw in Heaven and Earth Qi; permit safe early cancellation or
interruption; at phase completion, destroy the mortal aperture exactly once. This establishes the point of no return.

**Phase 2 — Three-Qi Balancing (3,000 ticks):** irreversible following aperture destruction. Blessed land quality is
strictly determined by the lowest of the three absorbed qi pools. Instability derives from their imbalance plus relevant
external disruptions. Damage, mental breaks and exceptional physique volatility may contribute through bounded event
handling. Low instability guarantees survival. Moderate instability risks failed ascension, cultivation loss and injury.
Extreme instability risks catastrophic failure and death. Quality and eligibility are deterministic; failure probability is
bounded by instability. Persist the attempt RNG or resolved outcome to prevent save/reload rerolling.

Do not apply the old raw availability-spread failure thresholds directly. Propose a simple provisional instability mapping
consistent with the revised mechanics and centralize its parameters. Dynamic qi fluctuations, comprehensive tribulations
and manual balancing are deferred.

## 6. Persistent ascension state

Persist: current phase and elapsed time; aperture-destroyed flag; available and absorbed qi quantities; accumulated
instability and disruption contributions; persistent RNG or resolved result. Choose the appropriate existing cultivation
lifecycle component as state owner; avoid duplicating authoritative state. Ensure exactly-once aperture destruction,
blessed land creation and resource generation. Save/load must work during either phase and after resolution.

Ordinary mortal-to-immortal ascension cannot be repeated by an existing immortal or a pawn already owning a blessed land.
Preserve extensibility for exceptional future aperture acquisition mechanics.

## 7. Blessed land initial grades — G1/CR56 (provisional defaults)

| Property | Low | Medium | High |
|---|---:|---:|---:|
| Quality score | 1–39 | 40–69 | 70–100 |
| Initial map size | 50×50 | 60×60 | 70×70 |
| Starting spring reserve | 20 | 40 | 60 |
| Base internal time flow | 1.5× | 2× | 3× |
| Base essence/day | 1 | 2 | 3 |
| Starting green grape essence | 1 | 2 | 3 |

A zero quality score cannot produce successful ascension. Grade determines the initial foundation, not an immutable size
or development ceiling. Existing saves must retain their established land properties. Update conflicting test assumptions
where appropriate and document why.

## 8. Time flow architecture

- Store BaseTimeFlow separately from future modifiers and derive EffectiveTimeFlow.
- Keep the calculation extensible for Time Path Gu, formations and Dao marks.
- Separate simulation rate from full map tick frequency. Do not multiply MapSingleTick passes indiscriminately.
- Reuse the existing verified blessed land clock and daylight architecture.
- Use internal elapsed-time accounting for compatible economy and cultivation processes.
- Keep abstract simulation and materialized simulation consistent without double advancement.

Future growth, aging, hunger, feeding, crafting, refinement and tribulation acceleration must observe consistent
internal-time semantics. Do not expand I-1b into blanket patches of every vanilla ticking system.

## 9. Immortal essence economy

Generate immortal essence per internal blessed land day. At healthy efficiency the approved grades yield 1.5, 4 and 9
essence per external day at their initial time-flow multipliers. Production = base generation × effective time flow ×
ecological health efficiency × qi-balance efficiency.

- Support fractional accumulation without resource duplication or rounding exploits.
- Ecological and qi efficiency must be extensible. Reuse existing relevant environmental state where reliable.
- Default to neutral/full efficiency when the corresponding ecological system does not yet exist.
- Do not invent arbitrary vegetation penalties. Ecological health is relative to the land's intended path and environment.
- Future damage and tribulations can reduce productivity until ecological recovery.
- Use cached/event-driven assessments or bounded on-demand evaluation, not continuous whole-map scans.

Comprehensive ecological health scoring, tribulation damage and restoration gameplay remain deferred.

## 10. Gu conservation — G10

On failed ascension resulting in cultivation loss: preserve refined Gu identity and nourishment; clear their bond to the
former cultivator; release them into the world where valid; preserve unreleasable Gu in recoverable storage; no arbitrary
deletion or additional random loss.

## 11. Implementation and verification

Review the revised I-1b plan against these decisions and reconcile differences before implementation. Proceed with a
bounded I-1b implementation. Avoid unrelated refactoring and preserve I-1d, I-1f, Track A and Track C behavior.

Required focused verification: successful ascension for all three grades; safe early cancellation; irreversible
post-shattering state; failed and catastrophic outcomes; damage or mental-break disruption; save/load during both phases
in fresh game processes; no duplicate aperture creation, Gu, essence or other resources; correct blessed land properties
and internal-time essence production; Gu conservation after cultivation loss; invalid or repeat ascension refusal; legacy
save compatibility; readable readiness UI and visible ascension progression. Use deterministic seeded fixtures for outcome
testing. A visual test must fail if any required screenshot is missing or empty. Preserve evidence outside disposable
worktrees using approved wrappers.

## 12. Operational priorities

Maintain ACU-01 context discipline, the two-worker cap and the deterministic dispatcher; fresh bounded sessions and compact
handoffs. I-1b is the development priority. Resolve Track A's screenshot blocker with at most one diagnostic run. Do not
reopen LAI-01, introduce new infrastructure initiatives or download local models. The objective is a consolidated, playable
immortal cultivation build for owner acceptance, not completion of every future immortal mechanic in this slice.

## Balance adjustments (evening)

Continue S3a, S3b and focused regression verification as planned.
- Increase the significance of life experience in Human Qi. Suggested maximum contributions: cultivation foundation 25, aptitude 15,
  health 10, attainment 10, life experience 40. Retain the existing lifestyle grouping and diminishing returns. Keep the unavailable
  attainment contribution appropriately neutral.
- Reduce the provisional exceptional physique instability modifier from +30 to +15. Preserve extensibility for future
  physique-specific preparation and control mechanics.
Verify that instability is calculated from absorbed qi pools rather than merely available environmental qi. Preserve the distinction
established in the owner decisions.
Batch these adjustments into an appropriate upcoming checkpoint instead of interrupting the current worker or initiating additional
native campaigns.
Keep ascension visually recognizable, with distinct phases, readable progression, instability feedback and a clear point of no
return. Final artistic effects remain deferred.
Continue toward the consolidated playable build.

## Owner direction, late evening 2026-12-18 (I1B-13, I1B-14)

- Keep absorption efficiency and dynamic qi control deferred until after the initial playable I-1b build. Preserve the distinction between available and absorbed qi, and record the current limitation for a future balancing pass.
- The additive ImmortalAperture custody contract is accepted, subject to integration verification with Track A. Ensure identity, allegiance, vital links and feeding are conserved without duplication.
- Do not begin another major feature until immortal ascension and blessed lands have been evaluated together in-game.
