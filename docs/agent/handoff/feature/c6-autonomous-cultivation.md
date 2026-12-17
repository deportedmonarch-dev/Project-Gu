# Deliverable D design and handoff

## Job flow

- Add `GU_Cultivate` as a `TimeAssignmentDef`. Use the native colonist priority sorter, with stronger preference in Cultivate and lower preference in Anything. Let native duties, emergency behaviour, food and rest take precedence. Verify the native timetable's missing-Def behaviour before considering the schedule complete.
- Select work for a single eligible cultivator at a time. Walk to a reachable, allowed place and use the existing nourishment job, including minor advancement when ready. Use the existing absorption job and Deliverable B checks for automatic permission, threshold, daily budget, treasury reserve and access. Recheck conditions when work starts and as the job runs.
- Before starting a rank breakthrough, apply C1's entry checks and project its assault pulses using the current unreserved, unprotected essence, spend order, potency, resistance, repair, concentration and integrity. Require enough committed resources for the projection to reach the wall. Show the current refusal in the Aperture tab. Use C1's durable job and session for the actual attempt. Stones can be absorbed during preparation under the existing policy. Leave future recovery and stone deliveries out of the start estimate.

## Persistence and defaults

- `Pawn_TimetableTracker` saves the schedule in native `times`. Add an assignment Def only, with existing schedules retaining their saved hours and work priorities.
- Add three optional values to the mortal aperture: `guAutonomousCultivationAllowed` (true), `guAutonomousBreakthroughAllowed` (false), and `guAutonomousRareAidsAllowed` (false). Reuse `guCultivationStoneAutomatic` for the automatic stone permission, with its existing true default and `guCultivationStoneAllowed` as the global stone-use gate. Legacy saves read the same defaults. Keep the existing stone ledger and C1 session keys. Rare aid consumption will use this permission when the content arrives in F.
- Any new job-specific persistence stays with its native job driver. Existing direct orders remain available through the Aperture controls.

## Verification

Run managed verification, focused T2 behaviour and T3 fresh-process reload and migration on all five DLCs. Re-run RankOne, StoneAbsorption and MortalBreakthrough. Capture the Cultivate schedule block, a pawn walking to and sitting at cultivation, the four permission controls and a feasibility refusal in place of a hopeless attempt.
