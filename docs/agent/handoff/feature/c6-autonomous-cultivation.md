# Deliverable D design and handoff

## Job flow

- Add `GU_Cultivate` as a `TimeAssignmentDef`. Use the native colonist priority sorter, with stronger preference in Cultivate and lower preference in Anything. Let native duties, emergency behaviour, food and rest take precedence. Verify the native timetable's missing-Def behaviour before considering the schedule complete.
- Select work for a single eligible cultivator at a time. Walk to a reachable, allowed place and use the existing nourishment job, including minor advancement when ready. Use the existing absorption job and Deliverable B checks for automatic permission, threshold, daily budget, treasury reserve and access. Recheck conditions when work starts and as the job runs.
- Before starting a rank breakthrough, apply C1's entry checks and project its assault pulses using the current unreserved, unprotected essence, spend order, potency, resistance, repair, concentration and integrity. Require enough committed resources for the projection to reach the wall. Show the current refusal in the Aperture tab. Use C1's durable job and session for the actual attempt. Stones can be absorbed during preparation under the existing policy. Leave future recovery and stone deliveries out of the start estimate.

## Persistence and defaults

- `Pawn_TimetableTracker` saves the schedule in native `times`. Add an assignment Def only, with existing schedules retaining their saved hours and work priorities.
- Add three optional values to the mortal aperture: `guAutonomousCultivationAllowed` (true), `guAutonomousBreakthroughAllowed` (false), and `guAutonomousRareAidsAllowed` (false). Reuse `guCultivationStoneAutomatic` for the automatic stone permission, with its existing true default and `guCultivationStoneAllowed` as the global stone-use gate. Legacy saves read the same defaults. Keep the existing stone ledger and C1 session keys. Rare aid consumption will use this permission when the content arrives in F.
- Any new job-specific persistence stays with its native job driver. Existing direct orders remain available through the Aperture controls.

## 2026-12-18 closeout

- The native Cultivate picker uses the installed Waylith 1.7.5028 rev893 timetable controls. The work priority fallback matches Meditate. Rest and joy retain their Anything thresholds. If the assembly is loaded and `GU_Cultivate` is missing, its saved name resolves to Anything.
- Autonomous rank assaults use essence already in the sea. They can follow scheduled stone absorption under the B budget and reserve. A started assault retains C1 continuation semantics across routine needs and interruptions. Rare aids have a saved opt-in ready for the F content.
- `f5a8b73` implements the autonomy schedule and permissions. Test commits `20816dc` and `f663f9b` advance rendered frames and refresh paused pawn rendering for the visual replay.
- `29ecb98` checks RankOne immediately after clan founding and opts the elder out of autonomy for the remaining manual steps. The earlier fixture advanced time through the disciple's journey and awakening before checking the elder. Voluntary cultivation during that interval is approved by MC6.
- Relevant fixture code is in `tests/ProjectGu.LiveVerification/LiveClanStart.cs:161–173` and `tests/ProjectGu.LiveVerification/LiveRankOne.cs:16–31`.

### Verification evidence

- Focused managed verification on the RankOne fix passed with 181 PASS lines. Log `~/.projectgu/logs/20261218-015756-track-a-verify-focused.log`.
- RankOne passed 1/1 on `29ecb98`, including new game, active cultivation reload and Peak reload in three processes with zero isolation problems. Receipt `~/.projectgu/runs/20261218-015911-track-a-RankOne.json`. Evidence `tests/obj/Priority0-c892dcd6be2f41739ecfe79af86d0276/RankOne`.
- AutonomousCultivation passed T2/T3 5/5 with all five DLCs and Society Core. SpringVisit, NewArrivals21, NewArrivals18 and A6-S2 passed migration and fresh-process reload from hash-verified fixture copies. Log `~/.projectgu/logs/track-a-20261217-202416-d-AutonomousCultivation.log`.
- StoneAbsorption passed 2/2 and MortalBreakthrough passed 5/5. Logs `~/.projectgu/logs/track-a-20261217-212251-d-StoneAbsorption.log` and `~/.projectgu/logs/track-a-20261217-213244-d-MortalBreakthrough.log`.
- Visual replay execution passed 1/1. Log `~/.projectgu/logs/track-a-20261217-211220-d-AutonomousCultivation-visual-replay.log`. The log records the replay frame paths for Claude's visual review.

Engineering verification for D is complete. RankOne was the only native unit affected by the fixture fix. Replay frame review is assigned to Claude, and gameplay acceptance remains with the owner.

## 2026-12-18 owner decision 3 corrections

- Scope from `73b81b3`: retain the abandonment label for a resolved abandonment at the same Peak rank wall for one in-game hour. It hides when the wall no longer matches, a new attempt replaces it, or the hour expires. Preserve the saved attempt and the other panel rows.
- New cultivators and saves without the key already default to rare aids off. Stored choices and the replay's explicit opt-in are preserved.
- Focused managed verification passed, 182 PASS lines, `20261218-032615-track-a-verify-focused`.
- Run `track-a-D-corrections-20261218`: one rendered AutonomousCultivation replay using the regenerated `~/.projectgu/evidence/track-a-D-replay-20261218/autostart.rws`. On completion read the receipt first, then export its `AutonomousCultivation` directory with `export-evidence.ps1 -Owner Track-A -Name track-a-D-corrections-20261218`. Claude checks that the stale orange abandonment label is absent in the aperture frames and the fixture opt-in remains visible.
- Relevant code: `Hediff_Aperture.Breakthrough.cs` (abandonment display condition), `Interface/ITab_Pawn_Aperture.Cultivation.cs` (Aperture walls), and `CultivationFoundationChecks.cs` (managed display and Scribe cases).
- The first replay passed the in-game checks but wrote no PNGs. The owner-authorized retry, `track-a-D-corrections-20261218-r2`, uses the previous successful argument shape with a hash-verified local fixture copy. `LiveAutonomousCultivation.cs` now requires each requested PNG to be nonempty. Export only the PNGs to the new `-r2` evidence folder after the receipt. The original partial export stays in place.

## 2026-12-18 replay capture diagnosis

- Goal: diagnose the missing AutonomousCultivation PNGs with one rendered replay.
- `73b81b3` produced five PNGs in `20261218-021442-track-a-AutonomousCultivation`. `052337c` returned from the same five capture calls with matching relative frame spacing and produced zero PNGs. `b76bd6d` reached capture at tick 4951, frame 1415, and failed the first PNG check. The fixture bytes match across the two missing-PNG attempts.
- Likely failure point: intermittent loss of PNG output after the capture API returned. The schedule screenshot fails before the replay opens the changed aperture panel. In the diagnostic replay all five requests produced PNGs within 0.19–0.27 seconds. The window was fullscreen, in the background and unminimized at every request and result. Background focus alone cannot explain the failures. The earlier window state and exact cause remain unconfirmed.
- `ca61225` logs window presence, foreground and minimized state, screen mode and size, frame and elapsed time at request and result. The PNG requirement stays in place.
- Verification: `20261218-131530-track-a-verify-focused` PASS (182 checks). `track-a-capture-diag-20261218` PASS (five nonempty PNGs).
- Next: visual review of `~/.projectgu/evidence/track-a-capture-diag-20261218-frames`, which contains the five PNGs, capture log and verified `MANIFEST.sha256`. The initial broad export to `track-a-capture-diag-20261218` stopped at a shader-cache file after copying the PNGs and before writing a manifest. The single diagnostic run is complete.
- Relevant code: `tests/ProjectGu.LiveVerification/LiveAutonomousCultivation.cs:201–235`, `tests/ProjectGu.LiveVerification/LiveAlpha2Visual.cs:33–77`, `scripts/verify-priority0-live.ps1:611–618` and `1295–1325`.
