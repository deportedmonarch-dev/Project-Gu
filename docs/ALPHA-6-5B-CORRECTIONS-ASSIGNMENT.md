# Alpha 6 — 5B Owner Acceptance and Gameplay Correction Patch

(Verbatim owner assignment, received 2026-12-12.)

## Assignment

The owner provisionally accepts Alpha 6 Slice 5B against installed gameplay commit 7276872, test commit 47608d6 and branch HEAD 13603f0.

Final artwork remains deferred.

Mobilize one Codex worker at medium effort on the existing 5B development line for a bundled gameplay, presentation and navigation correction patch.

Do not reopen the complete 5B architecture or divide these corrections into separate development campaigns.

## 1. World-map navigation — high priority

The owner reports:

- Opening the world map from the spirit spring centers the camera on an incorrect location.
- Opening the world map from either surface or underground colony pawns may display the entire planet instead of the relevant colony tile.
- Clicking the jump-to-location gizmo produces red text.

Captured exception:

System.NullReferenceException
Ref 21BE0BB3
RimWorld.Planet.WorldObject.get_ExpandingIconColor()
RimWorld.Planet.WorldGizmoUtility.GetJumpToGizmo

Investigate native world navigation, hidden planet layers, independent map parents, world selection and associated surface location resolution.

The owner playtest used Core, Harmony, Project GU and Society Core. Reproduce with isolated Project GU and, where practical, the owner's combination.

Expected behavior:

- Surface colony navigation centers on the appropriate world tile at normal native zoom.
- Spirit spring navigation resolves to the associated surface site.
- Jump-to-location works without errors.
- Switching maps does not corrupt camera or world selection state.
- Ordinary caravan and vanilla settlement navigation remain unaffected.

Do not globally override native navigation or suppress exceptions without addressing the cause.

Consider future immortal environment compatibility.

## 2. Research tree and manual presentation

Separate general Gu storage and feeding infrastructure from specialized Gu Yue cultivation.

Preferred research structure:

- Spirit spring cultivation leads to Gu Yue cultivation.
- Gu Yue cultivation terminates its specialized branch.
- Gu storage bowls form an independent general research root.
- Gu feeding pillars require Gu storage bowls.

Preserve previously completed research in existing saves.

Represent the ancestral Moonlight manual requirement visibly in the research interface, using native techprint prerequisite presentation as a reference.

Show whether the manual has been studied, not merely a description mentioning it.

Retain the reusable physical manual and current Core-compatible research implementation.

Do not introduce mandatory Royalty or Biotech dependencies.

If Royalty becomes integrated or mandatory later, appropriate techprint graphics may be adapted into manual graphics.

## 3. Spirit spring terminology

Rename the entrance interaction to Enter spirit spring when its actual destination is a spirit spring.

Other underground destinations should retain appropriate destination-specific terminology.

Remove the prototype suffix from the ordinary player-facing spirit spring name.

Do not unnecessarily rename internal technical classes or the independent-map framework.

## 4. Spirit spring inspection interface

The owner finds the current inspection text unnecessarily extensive and technical.

Reduce the ordinary inspection panel to meaningful gameplay information.

Present graphical reserve bars toward the right side of the selected spring's inspection or associated gizmo area, following native RimWorld conventions:

- Primeval reserve, current and maximum.
- Basic nourishment reserve.
- Specialized nourishment reserve where applicable.

Use real underlying values. Do not introduce duplicate resource state.

Show numerical values or appropriate percentages alongside the graphical bars.

Keep ordinary information concise, including purity, habitat identity and relevant ecological capacity.

Move raw tick counters, internal support calculations and verbose diagnostics into appropriate tooltips, detailed inspection sections or Development Mode.

Avoid oversized custom windows, decorative dashboard panels and unnecessary scrolling.

Use native drawing and layout conventions.

The exact placement should be evaluated in the rendered game rather than assumed from a conceptual mockup.

Correct the empty-line inspection error reported for GU_SmallStorageBowl38962. Check the large bowl and feeding pillar for equivalent formatting problems.

## 5. Nourishment eligibility and visible consequences

Cultivators incapable of Growing must not be excluded from spirit spring nourishment solely because of that work restriction.

Nourishment is a cultivation activity, not ordinary agriculture.

Preserve normal restrictions for actual planting and harvesting.

The owner observed little or no visible vegetation expansion between nourishment completion screenshots.

The reserve is already visible in the existing inspection text. The problem is insufficient observable environmental consequences, not simply missing numerical information.

Measure:

- Nourishment reserve before and after the operation.
- Actual plant growth and healing.
- New vegetation establishment.
- Suitable available terrain.
- Habitat saturation and current spread limits.
- Scheduled update timing and consumption rates.

Determine whether the behavior is a defect, delayed growth, insufficient balancing or habitat saturation.

Correct demonstrated issues.

Where suitable ground and biological sources exist, nourishment should produce meaningful observable vegetation development over a reasonable gameplay interval.

Do not merely increase an abstract reserve while leaving the player unable to recognize its practical effects.

Do not manufacture cosmetic vegetation or force growth onto unsuitable terrain.

If a habitat is saturated, communicate that condition and preserve the meaningful maintenance benefits.

Retain existing ecological performance constraints and avoid frequent unnecessary map-wide scans.

## 6. Spirit spring ritual behavior

### Awakening

The pawn physically walks into the spirit spring as part of the awakening ceremony.

Begin the ritual progress bar when the ceremony is initiated at the spring.

Progress continues while the pawn walks toward or beyond the luminous center.

The duration and walking distance correlate with the determined aptitude. Higher aptitude corresponds to a longer ceremony and greater walking distance.

Preserve existing aptitude rules. Movement speed, pathfinding and interruptions must not become ways of rerolling or manipulating aptitude.

### Nourishment

Pawns approach the luminous center before performing basic or specialized nourishment.

The associated visual effects occur at the actual working location.

### Managed Gu propagation

Pawns carrying a retained Moonlight Gu approach the luminous center before completing the habitat transfer.

Preserve canonical identity, transactional custody, interruption safety and population conservation.

Investigate suitable ritual traversal cells without globally modifying ordinary water terrain behavior.

## 7. Future spirit spring discovery event

Record the owner's requirement for a native monolith-inspired discovery event.

Inspect Anomaly's actual monolith discovery conditions and use those conditions as the intended reference for the future spirit spring event.

The event informs the player of the spring's presence and includes a functional Jump to spirit spring action.

Preserve Core compatibility.

Implementation belongs to the appropriate upcoming scenario presentation chunk, after navigation is reliable.

## 8. Future cultivator resource presentation

Record the owner requirement for a readily visible primeval essence indicator when selecting a cultivator.

Use native Royalty psyfocus presentation as a reference, without requiring Royalty.

Players should be able to see available essence as units or percentages without opening the complete aperture interface.

Develop this alongside future cultivation ranks and aperture presentation work.

Account for differing aperture capacities, essence qualities and eventual immortal essence.

Do not expand this correction patch into a complete aperture redesign.

## 9. Standing visual and gameplay principle

Record the following owner direction in the project design and agent documentation:

Mechanically functioning systems must produce understandable, observable gameplay when the player is present.

Favor native pawn movement, visible work, meaningful environmental changes, physical resource handling and appropriate interface feedback.

Background computation may be abstracted for efficiency, especially for distant or unloaded environments. However, abstraction must not unnecessarily eliminate the visible manifestations of gameplay.

A numerical state change alone is not always sufficient to establish satisfactory gameplay.

Apply this principle to cultivation, ecology, hunting, refinement, resource production, tribulations and future blessed-land development.

## 10. Verification and delivery

Use focused risk-tiered verification.

Prioritize:

- Graphical world-map navigation from surface and spirit spring maps.
- Jump-to-location before and after save/load.
- Research prerequisite visibility and independence.
- Nourishment by a cultivator incapable of Growing.
- Measurable and observable vegetation development.
- Spring reserve-bar presentation.
- Awakening movement and duration across representative aptitude grades.
- Interrupted awakening and founder-deposit safety.
- Storage inspection without empty-line errors.

Rendered graphical evidence is required for interface, camera and ritual presentation changes.

Preserve the accepted 5B gameplay, current owner artwork and native execution safeguards.

Prepare one corrected native-tested acceptance candidate.

Do not install, push or merge without owner authorization.

Do not initiate another foundation reinforcement campaign.
