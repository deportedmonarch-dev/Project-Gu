# UPDATE 2026-12-20 night: consolidated (ABC-17); CM-1 approved, brief ready

- `main` = origin/main = ff666d8 (fast-forward from 31f1006; source identical to the accepted abc-corr-db668f2 build, later commits docs/tests only). Managed verify PASS on ff666d8 (log `~/.projectgu/logs/consolidation-managed-ff666d8.log`).
- Tags pushed and verified on origin: `archive/main-pre-abc-consolidation` 31f1006, `accepted/abc-corr-db668f2` db668f2, `archive/breakthrough-assets` 57b2c3e, `archive/acu-bench-a-21efc96`, `archive/acu-bench-b-a05a71b`, `archive/qa-01-longrun`.
- Register: S41 (restored combined-foundation row), ABC-17, CM1-1..4. All branches, worktrees and evidence preserved; cleanup and breakthrough art integration deferred.
- Next: CM-1 per `docs/agent/CM-1-IMPLEMENTATION-BRIEF.md` on local branch `feature/cm1-cultivation-management` (one Codex session; Claude reviews S1 and final). Nothing started.

# START HERE (fresh session, 2026-12-20): abc-corr-db668f2 ACCEPTED (ABC-16)

**State.** Owner gameplay acceptance of abc-corr-db668f2 confirmed. All development stopped; no native runs queued; nothing pushed or merged.
- Accepted head: `fix/abc-corrections` (worktree `C:\Users\monve\Downloads\Project-Gu-integration-foundation`), local only. Contains `main` (31f1006, ~210 commits behind it) and `integration/abc-playable` (20c94c6).
- Accepted build (preserve, never rebuild): `~/.projectgu/candidates/abc-corr-db668f2/` with payload/, payload.sha256, RECEIPT.md, INSTALL-RECEIPT.md, OWNER-TEST.md, results/ (run JSONs, logs, owner save, screenshots). ProjectGu.dll `E1E756069F8B298E5A5C80CD93CA434CF7483A5C7FEB6DA04C3B83CD19E44904`. Installed in the real Mods folder.
- Backups (preserve): `~/.projectgu/backups/pre-abc-corr-db668f2-20261220` (abc-corr-1379bd5 mod + 56 saves), older `pre-abc-corr-1379bd5-20261220`, `pre-abc-8cc2da9-20261219`. Earlier candidates under `~/.projectgu/candidates/`.
- Owner saves: `GU-OwnerTest-Ascension-corrdb668f2.rws` plus all earlier saves untouched.
- Deferred limitations (ABC-16, keep recorded): old fixture saves lack registered apertures (ABC-13); Gu description bullets quote mortal costs; provisional Moonlight manual art; no manual stage without Royalty; empty faction list on the manual research panel (vanilla); immortal refinement unavailable; bead pricing reserved for Immortal Gu/killer moves; Alpha5A final stage intermittent (2/7, diagnostics in messages); ascension redesign ABC-9 / design 27 section 9.

**Next milestone (ABC-16).**
1. **Branch consolidation.** Plan how `fix/abc-corrections` reaches `main` (procedure: `docs/agent/CONSOLIDATION-AND-TRACKS.md`). Branches not contained in the accepted head (review, don't assume): acu-bench-a/b, agent-foundation-local, ao/* roots, art/breakthrough-assets, feature/alpha6-owner-art-integration, feature/alpha6-wild-gu-ecology, feature/m0-tps-harness, production/base, qa/qa-01, research/alpha6-wild-gu-ecology. Merging into main and pushing require explicit owner authorization.
2. **Colony-wide cultivation management and automation**, after consolidation: present a scoped design for owner approval first (respect-the-player's-time S25, observable gameplay, existing autonomous cultivation `JobGiver_GuCultivate` / per-aperture `AutonomousCultivationAllowed`).

Do not begin implementation or launch tests until the owner assigns the next step. Operational notes: a Society-Research RimWorld (separate engine copy) may be running; the native runner refuses while any RimWorld runs; never stop processes you did not start. The real ModsConfig currently also enables Loading Progress and Society Core (set outside this work).

---

# abc-8cc2da9 corrections (branch fix/abc-corrections)

Authorized 2026-12-19 (ABC-10). Base: integration/abc-playable. Baseline candidate abc-8cc2da9 untouched.
Owner evidence (disposable copies, never commit): `~/.projectgu/evidence/abc-owner-playtest-20261219/` (Player.log, Player-prev.log, Autosave-1/4/5, Economy test faction).

## Investigation findings (2026-12-19, static analysis of code + owner saves/log; no native runs yet)

### Origin of the owner's game
- All four owner saves descend from the fixture-built `GU-OwnerTest-Ascension.rws` (test stage `LiveOwnerTestSave`, commit 73304be). "Economy test faction" is the same colony renamed (Caio, Hildunn, Pitou; same load IDs).

### F4 Moonblade and F7 reservation failures: same root cause, fixture-made state
- No cultivator record in any owner save has an aperture link (`<apertures>` absent everywhere, including the original fixture save).
- Caio's aperture (Rank 4 Peak) has no `guApertureId` at all: the fixture added it with `HediffMaker` + `Initialize(80)` and never called the awakening path (`PublishAwakening`).
- `TryGetRegisteredAperture` needs an aperture ID listed in the cultivator record. It fails for all three cultivators, so:
  - F4: `GuAbilityService.GrantsFor` yields nothing, so there is no Moonblade command. The Techniques tab says "stored in the aperture: its techniques are available" from the placement alone.
  - F7: `JobGiver_GuCultivate` finds the aperture with `FindAperture` (no registration check) and issues the job. `JobDriver_GuNourishAperture.TryBind` uses the registered aperture and refuses. Result: one warning every ~8 s, all at cell (100,0,145) (222 lines in Player.log).
- Ordinary scenario awakening (`GuAwakeningService.TryAwaken` → `PublishAwakening`) does write the link. So F4/F7 are **not yet reproduced in ordinary gameplay**; the code-level inconsistencies are real and get fixed regardless.
- The log also shows `Research GU_GuYueCultivation locked but no reasons given` (F1: custom research lock without native reasons).

### F8
- Caio: Rank 4 with all essence in the Rank 1 quality slot (40 units). Fixture artifact: `TrySetDevelopmentState(4, Peak)` after `Initialize` does not convert essence. Ordinary breakthrough conversion still to be verified.
- Pitou: `extremePhysiqueId = readiness-fixture` (a fixture physique). Outcome model (`GuAscensionSession.EvaluateOutcome`): failure chance is 40% at the start of the extreme band, rising to 90% at instability 100. So success at extreme risk is 60%→10%: Pitou's success is legitimate under the approved model unless the instability was near 100. No balance change.

### F3 ecology
- `CompGuSpiritSpring.TickManifestations` runs once per ecology day (~24 h). It physically spawns one wild Gu (`SpringAmbient` trigger) from every natural cohort whose species has no lure. The authored Moon Orchid cavern profile seeds natural cohorts of Hope Gu 3, Moonlight Gu 2 and Liquor Worm 2 (Liquor Worm is lure-based). This is the 24-hour Moonlight and Hope Gu manifestation.
- Awakening uses the spring's Hope Gu count (`HopeGuAvailable`), not a physical Gu.
- **Open design point:** for Hope Gu and Moonlight Gu, ambient manifestation is currently the only path to a capturable physical individual (lures exist only for species with `encounterLures`; surface ecology covers Liquor Worm). Removing automatic manifestation (ABC-3) without a replacement removes their capture, which conflicts with "existing unmanaged Gu remain available for capture and founding" (ABC-2). Escalate to the owner before changing F3.

## Next
Priority order (ABC-10): immortal interface (F5), Moonblade (F4), reservations (F7), daylight (F6), Moon Orchid (F2), Gu Yue production and techprint (F3, F1).

## Progress (2026-12-19, afternoon)

Commits on fix/abc-corrections (local, unpushed):
- 99a1f72 F5 immortal aperture interface (tab stays for immortals: overview with immortal essence, blessed land, retained Gu; Gu page feed/store/withdraw; Techniques as reference) + F4 shared technique eligibility in the tab (`GuIndividualRegistry.AbilityRefusal`).
- 66f7c20 F7 job giver offers nourishment only with the driver's registered aperture and a reservable spot (`JobGiver_GuCultivate.FindCultivationSpot`); fixtures awaken cultivators through the ordinary path (`AwakenFixtureCultivator`).
- ca7365c F6 carried blessed land uses the owner's last known surface tile for daylight (`GuImmortalDaylight.LongLatForDaylight`).
- F2 inspect pane states how a harvestable plant's yield is gathered (growing zone = automatic; otherwise how to make it automatic). Native growing zones on qi soil already auto-harvest Moon Orchids (5B test covers sowing).
- Native stage `-AbcCorrections` (ImmortalFoundation profile, rendered, + fresh-process reload): `tests/ProjectGu.LiveVerification/Immortal/LiveAbcCorrections.cs`.
  Run: `run-native.ps1 -Owner "ABC" -Profile ImmortalFoundation -RunnerArgs "-AbcCorrections"`.
  r1: F4 PASS (drafted Moonblade command present and usable), F7 occupied PASS, blocked case failed on a test-ordering bug (fixed). r2 running.

Interim choices to report to the owner:
- Immortal aperture capacity = mortal capacity (no approved immortal rule).
- Immortals: mortal Gu techniques shown as reference only; refinement unavailable (`CanOrderRefinement` needs a mortal aperture). Both await an owner expenditure rule (ABC-4 escalation).

Still to do: F3 (needs owner answer on capture path, see above), F1 techprint (ABC-1/ABC-8), F2 native check of zone harvest over wild habitat orchids, visual review of screenshots, combined regression campaign.

## Native results (2026-12-19)
- abc-corrections-r3 PASS (all five DLCs, rendered + fresh-process reload): F4 Moonblade command usable when drafted; F7 occupied/blocked/competing destinations, 0 reservation warnings over 15000 ticks; F5 immortal tab overview/Gu/Techniques, withdraw/store keeps identity; F6 carried land daylight matches surface at 8h/12h/0h before and after reload. Screenshots reviewed.
- abc-techprint-r1 PASS (all five DLCs): generated techprint named and illustrated as the manual; scenario supplies one; native apply option; research tree 0/1; no faction/generator distribution; legacy book converted on load; studied colony credited on load; no manual/techprint/scenario errors.
- abc-techprint-noroyalty-r2 PASS (Ideology, Biotech, Anomaly, Odyssey; no Royalty): no techprint Def, ordinary research, old book kept untouched across reloads, no errors.
- Visual note for owner: with Royalty the native research panel shows "Techprints are available from these factions via trade and quests:" with an empty list (no faction holds it; vanilla text). Item artwork close-up still to capture in the final regression.

Remaining: SpringCultivation stage rerun (now techprint-based), F2 pawn harvest evidence, F8 breakthrough essence check, final combined regression. Owner decisions pending: F3 capture path; immortal placeholders (capacity, techniques, refinement).

## F3 (ABC-11) and F8 (2026-12-19, evening)
- F3 implemented in 734e4c1: daily automatic spring materialization removed; spring right-click "Catch a <species>" (GU_CatchSpringGu: walk, 300-tick search, then one spring-catch draw beside the colonist, then the existing GU_CaptureWildGu job). Last mature Hope Gu refused ("kept for awakening"). Cavern wild Moonlight pair catchable the same way (finite; ABC-2 founding), managed production unchanged. Native stage `-AbcEcology` (abc-ecology + abc-ecology-reload).
- F8 closed without code change: ordinary breakthroughs keep existing essence at its quality and regenerate at the new rank, sharing capacity, exactly as ratified (MC3 / design register Q4 "mixed-rank essence"). Caio's Rank 4 stock of only Rank 1 essence is a fixture artifact (rank set directly, no play). Pitou's 60%->10% extreme-band success follows EvaluateOutcome; no balance change (owner directive).
- abc-ecology-r6 PASS (all five DLCs, rendered + reload): F3 as above, plus F2: a mature wild orchid states how to make its harvest automatic; covered by a moon orchid growing zone, a grower harvested 6 petals with no order and the orchid stayed to regrow. Screenshots abc-f2-wild-orchid / abc-f2-zone-harvest / abc-f3-catch-menu reviewed.
- abc-spring-r1 FAIL found a test gap: vanilla forbids scenario starting items, so the techprint's apply order read "Forbidden"; abc-techprint-r1 had passed only because it matched the name in the refusal label. Tests now click the native Allow toggle and require an actionable order (game code unchanged). Reruns abc-spring-r2, abc-techprint-r2.
- abc-spring-r2 FAIL (no job started: the bench was still held by the researcher of the previous project); test frees the bench, adds reservation diagnostics. abc-spring-r3 PASS (new + fresh-process reload) with the native techprint flow. abc-techprint-r2 PASS (all three stages, actionable apply order).
- Managed suite on 9f1cccd: VERIFY PASSED, 188.
- Final combined regression queued on 9f1cccd (reg-*): the 13 abc-8cc2da9 campaign runs with their recorded arguments, the four ABC correction stages (with and without Royalty), and ClanStart, Botanical, Alpha1, ManagedProduction, Slice0, Alpha5A, Awakening (touched by the spring/manual changes). Core-only smoke: the native wrapper requires at least one expansion; to be run separately.
- ABC-12 recorded (owner answers): wild Moonlight pair stays catchable, finite, Gu Yue/authored contexts only; Hope Gu capture approved; immortal placeholders accepted for this candidate only, deferred to design 27 section 9. Verified the restriction already holds: only GU_AuthoredMoonOrchidSpring (origin Authored) has a Moonlight cohort, placed only by ScenPart_GuClanStart and the Development Mode debug action. New managed check pins it (clan start checks 75 -> 77; VERIFY PASSED 188 lines). No game code changed.

## Corrected candidate abc-corr-1379bd5 (2026-12-19, night)
- Regression: all 24 reg-* runs PASS after test-only fixes (stale Alpha1/Botanical spring text that also fails on abc-8cc2da9; F6 daylight expectation; F7 needs; F2 growers-only window and colony grazers kept off the orchid; reg4-a diagnostics showed vanilla grazing set the orchid back to Growing). Core-only smoke PASS (ClanStart, SpringCultivation; run under the native lock via a scratch adapter because run-native requires an expansion).
- Candidate: `~/.projectgu/candidates/abc-corr-1379bd5` (payload 193 files, ProjectGu.dll 79777E99…, manifest D5B70E38…, owner save E51D2D6A…). Exact-payload native runs PASS (I1B-14 ×3, corrections, techprint, ecology ×3, owner save); verify-install PASS (193 files match native staging). RECEIPT.md and OWNER-TEST.md with visual criteria.
- Operational note: a later run's stale-copy cleanup deletes even -KeepGameCopy copies; run verify-install right after the keep run, with the queue idle.
- Open for the owner: existing playtest saves keep fixture-made unregistered apertures (no Moonblade there) unless a load-time repair is authorized; manual artwork close-up not captured (owner visual check).
- Not installed, pushed or merged.

## Installed for owner gameplay acceptance (2026-12-20, ABC-13)
- Owner authorized installation. abc-corr-1379bd5 installed from the exact payload (no build) into the real Mods folder; installed tree identical to the payload and `payload.sha256` (ProjectGu.dll 79777E99…, manifest D5B70E38…). Receipt: `~/.projectgu/candidates/abc-corr-1379bd5/INSTALL-RECEIPT.md`.
- Backup of the previous install (abc-8cc2da9) and all 55 saves, verified byte-identical: `~/.projectgu/backups/pre-abc-corr-1379bd5-20261220`.
- New owner save copied without overwrite as `GU-OwnerTest-Ascension-corr1379bd5.rws` (E51D2D6A…); the older abc-8cc2da9 owner save is untouched.
- Known test-fixture limitation (deferred, ABC-13): existing playtest saves derived from the old fixture keep unregistered apertures, so no Moonblade there. No load-time repair; revisit only if ordinary gameplay saves are affected.
- Owner test instructions: `~/.projectgu/candidates/abc-corr-1379bd5/OWNER-TEST.md`.
- State: all development stopped; no native runs queued; branch `fix/abc-corrections` not pushed or merged. Next: wait for the owner's gameplay acceptance findings. No new milestone before that.

## ABC-14 / ABC-15 corrected candidate abc-corr-db668f2 (2026-12-20)
Owner findings after abc-corr-1379bd5: Blessed Land works; Gu abilities vanished after ascension; manuals should be cultivation manuals; immortal essence should be discrete rank-specific beads. Decisions ABC-14 and ABC-15 in the register.
- **Shared ability host** (`Combat/GuAbilityHost.cs`): one host for mortal apertures and immortal lands; commands, channels, bodily cultivation and sustained effects all read eligibility and expenditure from it. Immortals keep their Gu techniques (command bar).
- **Expenditure rule (ABC-15):** `GuAbilityHost.ExpenditureFor`: a mortal Gu (max rank ≤ 5) costs an immortal nothing; mortals pay primeval essence as before. Cooldowns, nourishment, targeting, allegiance and custody still apply. Liquor Worm refuses immortals ("An immortal aperture holds no primeval essence for this Gu to refine."). Bead pricing (`primevalExpenditurePerBead` 10000, fixed-point, rounds up) is kept only for future Immortal Gu and killer moves; no conversion.
- **Beads:** uncapped rank-specific reserves shown as quantities (gizmo "Immortal essence · R6", tab header); load migration sets capacity to uncapped; production and accrual unchanged.
- **Manuals:** data-driven `GuCultivationManualExtension` renames/re-illustrates the native Royalty techprint as a cultivation manual (letters, research panel, locked reason, node icon) using the Moonlight manual art provisionally. Native jobs, consumption, prerequisites and counts unchanged; vanilla techprints untouched; Core-only unchanged.
- **Intermittent failures (bounded investigation, assertions unchanged):**
  - Withdrawal flake: autonomous wall nourishment spent 1 essence per 250 ticks inside the measured window. Test cultivators now have autonomous cultivation off for those windows; walls asserted unchanged.
  - Liquor Worm resume: autonomous cultivation broke the disciple through to Middle mid-stage. Whole bodily stage isolated.
  - StoneSkin (exposed once the withdrawal check passed): the scout was placed in a region of the mountain map walled off from the wild Gu. Fixture now places it where the scene is reachable.
  - WhiteBoar passage: the test teleport refused because the pawn stood on the pass-through spirit spring; fixture steps it to a standable cell first (the player's travel job never departs from such a cell).
  - Alpha5A final: two different intermittent checks failed once each (nourishment/grants; letter count). Diagnostics added; later repeats passed. Not reproduced since.
  - Core-only SpringCultivation "old book" check failed once and passed on rerun; diagnostic reports the book's provenance if it recurs.
- Candidate: `~/.projectgu/candidates/abc-corr-db668f2` (built once at db668f2; later commits tests/docs only). RECEIPT.md, OWNER-TEST.md.
- Not installed, pushed or merged. abc-corr-1379bd5 stays installed; saves untouched.
- Verification (exact payload, all five DLCs): abc14 abilities, manual with/without Royalty, economy, owner save, corrections, legacy, Alpha2/3/4A/5A, Bodily, WhiteBoar, StoneSkin, I1B-14 keep run PASS; Core-only ClanStart + SpringCultivation PASS; verify-install PASS (193 files match native staging). Managed suite 188 PASS. Details and hashes in the candidate RECEIPT.md (ProjectGu.dll E1E75606…).
- Next: owner gameplay acceptance per `~/.projectgu/candidates/abc-corr-db668f2/OWNER-TEST.md`. Installation needs separate authorization.

## Installed for owner gameplay acceptance (2026-12-20, evening)
- Owner authorized installation of abc-corr-db668f2. Installed from the exact payload (no build); installed tree identical to `payload.sha256` (ProjectGu.dll E1E75606…). Receipt: `~/.projectgu/candidates/abc-corr-db668f2/INSTALL-RECEIPT.md`.
- Backup of abc-corr-1379bd5 and all 56 saves, verified: `~/.projectgu/backups/pre-abc-corr-db668f2-20261220`.
- New owner save `GU-OwnerTest-Ascension-corrdb668f2.rws` (C106CF35…); earlier saves untouched.
- State: development stopped; no runs queued; not pushed or merged. Next: owner acceptance findings per OWNER-TEST.md.
