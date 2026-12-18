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

## Implementation checkpoint

- The native Cultivate picker uses the installed Waylith 1.7.5028 rev893 timetable controls. The work priority fallback matches Meditate. Rest and joy retain their Anything thresholds. If the assembly is loaded and `GU_Cultivate` is missing, its saved name resolves to Anything.
- Autonomous rank assaults use essence already in the sea. They can follow scheduled stone absorption under the B budget and reserve. A started assault retains C1 continuation semantics across routine needs and interruptions. Rare aids have a saved opt-in ready for the F content.
- The restored .NET SDK 10.0.405 ran the normal `scripts/verify.ps1` on `5afa2ea`, including `build.ps1`. Exit 0 with 181 PASS lines. Full log: `C:/Users/monve/.projectgu/logs/track-a-20261217-202128-d-standard.log`.
- The all-five-DLC and Society Core `AutonomousCultivation` run on `5afa2ea` passed T2/T3 with 5 units and 12 game processes, with zero isolation problems. Bootstrap, exercise, fresh-process reload and visual execution passed. SpringVisit, NewArrivals21, NewArrivals18 and A6-S2 each passed migration and fresh-process reload on copies matched to the source SHA-256. Full logs: `C:/Users/monve/.projectgu/logs/track-a-20261217-202416-d-AutonomousCultivation.log` and `C:/Users/monve/.projectgu/logs/track-a-20261217-202416-d-AutonomousCultivation-stages.log`.
- The first screenshot review found stale draw positions in the walk and seated frames. Test-only `20816dc` advances ticks between rendered frames and verifies the intended stool. The live fixture build passed with zero warnings and errors. Full log: `C:/Users/monve/.projectgu/logs/track-a-20261217-204824-d-live-fixture-build.log`.

## Queued native verification

Check the lock holder and for a running RimWorld process before each acquisition. Run `scripts/verify-priority0-live.ps1` through `~/.projectgu/Invoke-NativeLocked.ps1`, one profile per acquisition, with `-Parallel 1 -SocietyCore -Expansions royalty,ideology,biotech,anomaly,odyssey`. Invoke the wrapper via PowerShell `-Command` with `-Arguments @(...)`. The wrapper forwards to a disposable script that binds `-Expansions` as an array in PowerShell. Full campaign logs go to `C:/Users/monve/.projectgu/logs/track-a-<yyyyMMdd-HHmmss>-d-<profile>.log`.

1. `AutonomousCultivation` at T2/T3. Check scheduled and voluntary behaviour, stone limits, feasibility and the four permission values. Retain the fresh-process timetable and permission results, all four hash-verified migration and reload pairs, and the rendered timetable, permissions, walking, seated cultivation and feasibility frames.
2. `RankOne`. Check stage advancement, wall nourishment and the Peak regression.
3. `StoneAbsorption`. Check conservation, the treasury reserve and daily budget across fresh-process loads.
4. `MortalBreakthrough`. Check the existing C1 session lifecycle, outcomes, needs interruptions and fresh-process migration against the same implementation revision.

The owner authorized local verification and commits. Publishing, installation and merging are on hold. The stacked PR base is `integration/foundation-candidate`.
