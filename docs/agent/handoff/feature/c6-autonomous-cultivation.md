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
- `AutonomousCultivation` adds an exercise, fresh-process reload, rendered screenshots and migration/reload for the four historical inputs. The source fixture SHA-256 checks passed. The XML, PowerShell parse and managed verification passed using the installed Visual Studio Roslyn compiler and .NET 10 reference pack/runtime. The standard verification script stops at its .NET SDK check because `dotnet --list-sdks` is empty on this host.
- Native T2/T3, the three regression profiles and screenshot evidence are pending a .NET 10 SDK for the native runner's `dotnet build`. Run `AutonomousCultivation`, `RankOne`, `StoneAbsorption` and `MortalBreakthrough` through the native lock with all five DLCs, Society Core for the historical fixtures, and one worker. No native launch was attempted at this checkpoint.
