# CM-1 colony cultivation management: status

Brief: [CM-1-IMPLEMENTATION-BRIEF.md](../CM-1-IMPLEMENTATION-BRIEF.md). Decisions: CM1-1..4. Branch `feature/cm1-cultivation-management` (local), base `main` ff666d8.

## Baseline reconciliation (2026-12-20)
Managed verification on ff666d8 has **188** PASS lines, identical to the 9f1cccd run. The earlier "187" was a counting error: the log starts with a UTF-8 BOM, which hid the first `PASS:` line from `grep ^PASS`. The 9f1cccd log is UTF-16 and had to be converted before comparing. A normalized line-by-line diff of the two runs differs only in the encoding of two characters (– and →).

## Slice 1: policies, rules and migration (checkpoint, awaiting owner review before S2)

**Model** (`Source/ProjectGu/Cultivation/GuCultivationPolicies*.cs`)
- `GuCultivationPolicies` in `GuCultivationSave` (Scribe `guCultivationPolicies`, schema `guCultivationPolicySchema` 1) is the single authority for cultivation settings.
- Policies have a category, `Mortal` or `Immortal`. The defaults are "Mortal default", which carries the exact pre-CM-1 defaults (cultivate on; breakthroughs, rare aids off; default stone use), and "Immortal default". Immortals currently have no cultivation controls: the mortal aperture hediff is removed at ascension and no immortal autonomy exists. So the immortal category is structural only for now.
- A pawn row holds: mortal and immortal policy ids (null = follow the category default), an override mask plus override values, and an assignment source (`Player`, or `Delegated` with an authority id). The source field is reserved for future delegated institutional authority (CM1-1); nothing uses it yet. Rows exist only when they differ from the defaults.
- Effective = assigned policy with the masked fields overridden. An individual change overrides only the fields that differ and never edits the shared policy. Editing or assigning a policy keeps overrides, except overrides that now equal the policy, which are dropped. Deleting a policy returns its pawns to the category default. The default policies cannot be deleted.
- `GuStonePolicySettings` keeps the treasury reserve and the daily ledger. `ForPawn`/`SetForPawn` now read and write the policy store. Stone schema is now 2 (ledger-only rows). Schema 1 rows are read and their preferences are handed to migration.
- The hediff flags `guAutonomous*Allowed` stay readable but are no longer written when a colony store exists. The `AutonomousCultivationAllowed`, `AutonomousBreakthroughAllowed` and `AutonomousRareAidsAllowed` properties now read the effective policy, and writing one records an individual override.

**Rules** (`GuCultivationRules`, contract `IGuCultivationAuthority`)
- Order: eligibility, then player policy (autonomous actions only), then the external authority. All layers must permit.
- Eligibility: a breakthrough at Rank ≥ 5 is refused with `AscensionRefusal` even when breakthroughs are allowed, and in manual mode too. `GuCultivationOperation` has no ascension member. Ascension stays a direct order (`TryTakeOrderedJob`) and its code never consults policies; this is statically checked.
- The external authority is `GuWorldComponent.CultivationAuthority`: optional, not saved, registered at runtime by the providing mod. It can only add refusals, and a throwing authority refuses (fail closed, logged once). Project GU has no assembly, namespace or reflective reference to Society Core; this is statically checked.
- Consumers: `JobGiver_GuCultivate` (cultivate, breakthrough), `JobDriver_GuBreakthrough` (autonomous assault), `GuStoneAbsorption.PawnRefusal` (authority after the stone settings and budget; the treasury reserve and per-stack I8 policy are unchanged), and the manual breakthrough and nourish actions (authority only, as before for the player policy).

**Migration**
- On a pre-CM-1 save the store loads as pending. Schema 1 stone rows hand their preferences over during load. In `GuWorldComponent.LoadedGame`, every aperture loaded with the game supplies its legacy flags. Each pawn then gets the mortal default plus overrides for exactly the fields that differ, so effective settings are unchanged and default pawns get no row. Migration always completes, so a pending store can never be saved.

**Evidence**
- Build: 0 warnings, 0 errors (`~/.projectgu/logs/cm1-s1-build.log`).
- Managed `scripts/verify.ps1`: exit 0, 247 PASS = all 188 baseline checks unchanged + 59 CM-1 checks (`~/.projectgu/logs/cm1-s1-managed-r4.log`). The CM-1 checks cover resolution, overrides, shared edits, the full migration table (8 flag combinations × stone row present or absent), stone delegation, rules conjunction with a stub authority (allow, deny, throwing), ascension exclusion, Scribe round trip (engine harness), and static independence and routing checks.
- Owner-save migration scan (real migration code over a disposable copy of `GU-OwnerTest-Ascension-corrdb668f2.rws`, parsed only): 3 apertures, 0 stone rows. Thing_Human93 (Fiona, Rank 4) keeps breakthrough on as one override; the two Rank 5 pawns keep the defaults (`~/.projectgu/logs/cm1-s1-owner-save-scan.log`).
- **Not yet run:** native T3 (all five DLCs, fresh-process save/load, autonomous behaviour). Blocked: the owner's RimWorld (Steam install) was running, and the native runner refuses while any RimWorld runs.

**Compatibility note:** saves written by CM-1 can't be loaded by abc-corr-db668f2 or earlier, because those builds reject stone schema 2 and ignore the policy store. CM-1 reads all earlier saves.

## Compatibility: "Cultivator PostLoadInit did not complete" (CM1-5, 2026-12-20)
- **Report:** the owner's Player.log, 23:23. The error appeared once while loading "Standing Table - Circle Identity" with the mods Core + 5 DLCs + projectgu.livingcultivation + Society.Core. Log copies are in `~/.projectgu/evidence/cm1-postloadinit-20261220/` (private, outside Git).
- **Cause: absent serialized data, surfaced by initialization ordering. Not older valid data and not corruption.** Both "Standing Table" saves were created with Society Core only: their mod lists have no Project GU and they contain no Project GU data. The engine creates the missing `GuWorldComponent` in `Game.FillComponents` and never calls its `ExposeData`. So the PostLoadInit marker was never set, `CompleteLoad` failed closed, and every save of that colony was blocked (both Scribe writers refuse). The other Project GU components loaded their absent data without error. The 54 "Could not find think node" warnings are vanilla job think-tree keys that changed with the mod list; they're unrelated.
- **Fix** (`GuWorldComponent.AdoptAbsentSaveData`): when this component's Scribe load begins, it marks the game (a weak per-game table). At LoadedGame, a component with no mark provably had no saved data, so it starts an empty committed store, exactly as a new game does, and logs that mid-save addition is not a supported gameplay path. A component whose saved data began loading and failed keeps the mark and stays blocked. Every other guard is unchanged. The work-priority migration still runs as before.
- **Tests:** managed 252 PASS (`~/.projectgu/logs/cm1-s1-managed-r5.log`) = 247 + 5 compatibility checks: absent data loads saveable, in either LoadedGame order; saved data whose load began and was discarded stays blocked.
- **Forward compatibility:** older valid data is handled by the existing Legacy/Committed envelopes and the CM-1 policy migration. Project GU saves nothing about Society Core: `CultivationAuthority` is runtime-only. So adding Society Core to an existing colony leaves Project GU's data unaffected.
- **Engine note:** the owner's game now reports RimWorld 1.7.5041 rev1065. The local decompiled reference is 1.7.5028 rev893, and the accepted candidate was verified on 5028.

## Native verification 2026-12-21 (CM1-6; RimWorld 1.7.5041, five DLCs + Society Core) — wound down, findings open

**Test harness added (test code only; product code unchanged since 4170013):**
- `tests/ProjectGu.LiveVerification/LiveSaveCompatibility.cs`: new C3 cases.
  - `compat-absent`: a save without Project GU data loads with an empty, saveable store; one save, then two fresh-process reloads.
  - `compat-valid`: an older Project GU save migrates per-aperture permissions into shared policies; one save, then two fresh-process reloads.
  - `compat-invalid`: the same save with `guCultivatorMigrationComplete` removed; must stay blocked from saving.
- Runner: `scripts/verify-priority0-live.ps1`.
  - New parameters `-CompatAbsentSave` and `-CompatValidSave`, under `-Profile CultivatorMigration`.
  - The invalid copy is derived from the valid save in the disposable folder.
- `LiveAutonomousCultivation.cs`: when the stone-absorption wait times out, the check now reports diagnostics (refusals, schedule, danger, job, stones, settings).

**Runs** (results in `~/.projectgu/runs/cm1-s1-native-r*.json`; logs in `~/.projectgu/logs/`; source copies and hashes in `~/.projectgu/evidence/cm1-native-20261221/`):

| Run | What ran | Result |
|---|---|---|
| r1 | — | Did not start: compile error in the new probe (missing `using RimWorld`). |
| r2 | CultivatorMigration (compat ×3), AutonomousCultivation, MortalBreakthrough | Mixed, see below. Evidence `tests/obj/Priority0-6e8fd2d6da534c06ac9388bd00553048`. |
| r3 | — | Refused by the runner: these profiles require `-SocietyCore`. No game launched. |
| r4 | CultivatorMigration (compat-valid, compat-invalid), AutonomousCultivation | Mixed, see below. Evidence `tests/obj/Priority0-865700086dd441569c960b314eec3081`. |

r2 details:
- **compat-absent** (Standing Table copy): PASS on migrate, reload1 and reload2.
- **compat-invalid**: PASS. Saving was refused, and the input was unchanged.
- **compat-valid**: FAIL at migrate, on the strict identity count.
- **AutonomousCultivation exercise**: FAIL on "Native AI absorbs one stone during Cultivate".
- AutonomousCultivation, 4 legacy-save migrations and reloads: PASS.
- **MortalBreakthrough**: PASS on all 5 stages, plus 4 legacy migrations and reloads.

r4 details:
- **AutonomousCultivation**: PASS on all stages, including the stone absorption that failed in r2.
- AutonomousCultivation, 4 legacy-save migrations: PASS.
- **compat-invalid**: PASS.
- **compat-valid**: FAIL at migrate on "All 3 saved apertures loaded". The identity-by-ID check passed this time.

**Verified natively:**
- The Standing Table correction holds. A save without Project GU data loads, saves and reloads twice in fresh processes, with Society Core present.
- A broken cultivator envelope still blocks both new saves and overwrites.
- Mortal breakthrough behaviour and the autonomous-cultivation jobs and policy stages pass. The legacy-save migrations pass on both profiles.
- In both runs, the product log on the older save reported "Cultivation policies created from existing settings: 3 aperture(s), 1 individual setting row(s)". This matches the managed owner-save scan.

**Unresolved findings (not corrected; owner directed no further runs that night):**
- **F1 — intermittent stone absorption.**
  - "Native AI absorbs one stone during Cultivate" failed in r2 and passed in r4. The product code was identical; only the test's failure message changed.
  - It passed on 2026-12-19 (313f182, on the older engine build).
  - Cause unknown. Candidates: the tick budget (`1500 + absorptionTicks`), AI job selection under 5041, or the S1 changes.
  - The diagnostic message will print the refusal reasons on the next failure.
  - Not claimed fixed.
- **F2 — compat-valid probe mismatch.**
  - The live store and aperture counts differ from the saved nodes. r2 found the store count ≠ 3 saved records; r4 found the live aperture count ≠ 3 saved Hediff nodes.
  - Every saved identity ID was present (r4).
  - Not yet known whether this is the probe or the product. The probe counts apertures from `PawnsFinder.All_AliveOrDead`; the save may also hold apertures elsewhere, or the store may legitimately add records.
  - Unverified natively: per-aperture permission preservation and the save/reload stages for the older save. The managed migration tests and the owner-save scan cover these, natively they don't yet.

**Resume instructions:**
1. Precondition: RimWorld is closed. Work in this worktree, on `feature/cm1-cultivation-management`.
2. F2: make the compat-valid checks print the live aperture list and the store records against the saved IDs and loadIDs. Then decide whether the extras are legitimate before changing any expectation. Any product-side cause is a correction and needs the owner's say-so.
3. Rerun `powershell -NoProfile -ExecutionPolicy Bypass -File "$env:USERPROFILE\.projectgu\run-native.ps1" -Owner CM1-S1 -Profile "CultivatorMigration,AutonomousCultivation,MortalBreakthrough" -RunnerArgs "-SocietyCore -CompatAbsentSave <evidence>\standing-table-circle.rws -CompatValidSave <evidence>\owner-abc.rws"`.
   - `<evidence>` = `C:\Users\monve\.projectgu\evidence\cm1-native-20261221`.
   - Verify the hashes in `SHA256-SOURCE-COPIES.txt` first.
4. F1: if it recurs, read the diagnostic. If it stays unexplained, compare with `main` ff666d8 on 5041 in a separate worktree before changing code.
5. Report the S1 native results to the owner. S2 starts only after owner approval. No install, push or merge.

## Native verification resumed 2026-12-21 (CM1-7; RimWorld 1.7.5041, five DLCs + Society Core)

Test code only (9738ab1); product code unchanged since 4170013. RimWorld access was shared with the owner's Society Core acceptance session (it blocked r6 after the compat cases; r7 ran once it closed).

| Run | Profiles | Result |
|---|---|---|
| r5 | CultivatorMigration, AutonomousCultivation, MortalBreakthrough | compat-valid FAIL on the new reconciliation check, which printed the live state (the source of F2); everything else PASS, including stone absorption. |
| r6 | same, at 9738ab1 | compat-absent, compat-valid and compat-invalid PASS (all stages); AutonomousCultivation bootstrap and exercise PASS; stopped after that by the external session. |
| r7 | AutonomousCultivation, MortalBreakthrough, at 9738ab1 | MortalBreakthrough PASS (all stages, 4 legacy saves); AutonomousCultivation legacy saves PASS; **exercise FAIL on stone absorption (F1), with the full diagnostic**. |

**F2 resolved: the probe was wrong, the product is right.** The owner save (`owner-abc.rws`, SHA-256 c106cf35…) holds 3 apertures and 3 records: Wonder Thing_Human79 (aperture 106), Isyanov Thing_Human82 (108) and Fiona Thing_Human93 (110, breakthrough on). It was written with `guFoundingPending=True`. In the first ticks after load, `ScenPart_GuClanStart.CompleteFounding` (pre-CM-1) awakens Elder Glau Thing_Human99, creating aperture 112. It also records the unrecorded founders Glau, Disciple Thunder Thing_Human96 and Mortal Worker Boyle Thing_Human102. That accounts for the store count in r2 and the aperture count in r4. The probe now:
- matches every saved aperture and record to its saved pawn;
- admits extras only from completing the saved pending founding, exactly for the unrecorded founders, with an aperture only for an unrecorded elder;
- requires the newly awakened cultivator to follow the mortal default.

r6 results: records 6, apertures 4, 1 policy row. Every pawn's effective settings are identical at migrate, reload1 and reload2, and the save holds one policy store and no legacy permission keys.

**F1 explained: a fixture precondition, not a product defect.** In r7 the diagnostic showed:
- `interruption=medical rest` and `cultivateNow=False`;
- the elder wandering for the whole 2,750-tick wait;
- every absorption gate open: no refusal from the policy or the authority, `autoJob60=GU_AbsorbPrimevalStone`, the 2-stone stack reachable at d=17 and unreserved, schedule allowed, danger none.

`Hediff_Aperture.InterruptionReason` returns "medical rest" when `HealthAIUtility.ShouldSeekMedicalRest`. That rule is unchanged since main ff666d8, and refusing cultivation in that case is correct gameplay. The exercise sets the elder's food and rest but never their health, so a randomly generated elder who needs tending fails the check. That explains r2 and r7 failing, and r4–r6 and 313f182 passing. The exact hediff wasn't captured. Proposed test-only fix, awaiting the owner: make the elder fit before the wait (remove tendable conditions), assert `InterruptionReason == null` as a precondition, and keep the absorption check and budget unchanged. Then rerun AutonomousCultivation once.

Evidence: `~/.projectgu/runs/cm1-s1-native-r5..r7.json`, logs `~/.projectgu/logs/cm1-s1-native-r5..r7.log`, per-stage folders `tests/obj/Priority0-237dd55c…` (r5), `Priority0-1a6063d7…` (r6), `Priority0-62cc41d2…` (r7).

## Slice 1 native evidence complete (CM1-8, 2026-12-21) — accepted at ad9a4a2

- **F1 fixture fix (a64837d, test only, owner-approved Option A):** `EnsureCultivationEligible` (`tests/ProjectGu.LiveVerification/LiveCultivationEligibility.cs`) records and clears only what `HealthAIUtility.ShouldSeekMedicalRest` counts, then asserts eligibility before the absorption measurement. The interruption rules, the absorption assertion and the tick budget are unchanged. The convention is recorded in `docs/VERIFICATION-TIERS.md` ("Reusable fixtures").
- **r8** (AutonomousCultivation, a64837d, five DLCs + Society Core): PASS 5/5 units. Covers bootstrap, exercise (including stone absorption), fresh-process reload, visual, and 4 legacy-save migrations. The elder needed no normalization this run, so no condition was recorded. `~/.projectgu/runs/cm1-s1-native-r8.json`, evidence `tests/obj/Priority0-785064b617aa4253a8e2897ad512851a`.
- **Slice 1 native coverage on 1.7.5041:** compat-absent, compat-valid and compat-invalid (r6); MortalBreakthrough (r5, r7); AutonomousCultivation (r8). Product code unchanged since 4170013; managed suite 252 PASS (r5 managed log). Per owner, no further regression campaign.
- Next: owner final approval of Slice 1, then S2 (Cultivation main tab). No install, push or merge.

## Slice 2: Cultivation main tab (CM1-8, 2026-12-21) — presented for owner review

**What it is.** The `GU_Cultivation` main button, order 35 (between Assign and Animals), opens `MainTabWindow_GuCultivation`, a native `MainTabWindow_PawnTable` on `PawnTableDef GU_Cultivation`.
- Rows start with the core `LabelShortWithIcon` column: clickable portrait and name.
- Columns: realm, essence (bar, or immortal beads), progress (walls, rank wall, Rank 5 Peak, Blessed land), activity (with the reason when idle in Cultivate time), policy, individual settings, the four autonomous permissions, stones today against the limit, Gu upkeep (fed, hungry or starving count) and auto-feed. Every data column sorts natively.
- Toolbar: filter (all, mortal, immortal), needs attention, search by name or policy, assign a policy to shown or selected, and the treasury reserve with stock.
- Footer: counts and the last bulk result, with a tooltip naming every changed and skipped cultivator.
- `Dialog_GuCultivationPolicies`: a native-style editor (list, new, duplicate, rename, make default, delete with confirmation). Its banner reads "Editing shared policy X: affects N cultivators". The Immortal tab explains that no immortal controls exist yet.

**Rules.**
- Every change goes through `GuCultivationBulk` over the S1 `GuCultivationPolicies` store.
- Assignment never creates overrides. Toggles are labelled individual settings; setting a value equal to the policy removes the override. Header shift-click opens an explicit bulk menu.
- Cultivators the player cannot direct (away, mental break, not controlled) are skipped and named. Immortals are skipped for mortal controls.
- Rows are cached and rebuilt at most once a second, or on change. Enumeration covers player free colonists only, plus their own apertures, land and inventory Gu. No Society Core reference.
- Additive only: `GuCultivationPolicies.ClearOverrides`. No schema, Scribe-key or Def-name change to existing data.

**Verification.**
- Managed suite: 293 PASS, including `CultivationTabChecks` (41: bulk assign, permissions, limits, follow-policy, summaries and structure).
- Native profile `CultivationTab`, five DLCs, no Society Core: bootstrap, small, large (rendered), then a fresh-process reload.
  - small: clan elder and 2 disciples, a shared policy, one individual setting, a hungry Gu.
  - large: 27 mortals at ranks 1–5 in all stages, 3 immortals, 50 Gu (one starving, some hungry), 4 policies, a mental-break refusal, a bulk toggle over the shown mortals, and Aperture tab consistency.
  - reload: every assignment, individual setting and auto-feed choice survives.
- Row rebuild cost: 0.53 ms for 30 cultivators and 50 Gu (r5).
- Defects found natively and fixed:
  - `AllRows` returned the stale cache;
  - the editor intro was clipped;
  - immortal essence text was truncated (now a bead mark and count);
  - the stage PASS marker was missing;
  - starving Gu were labelled "hungry".
- Test-side corrections:
  - the attention fixture had auto-feed off only on fed Gu;
  - the realm sort used the inverted native `descending` flag. Native `PawnTable.SortBy(col, descending: true)` lists in `Compare` order, which is the first header click.

**Visual acceptance (1920×1080 or larger).**
- Rows readable at 30 cultivators.
- Irrelevant cells blank for immortals.
- Overrides marked by the "Policy \*" label, an orange "N setting(s)" button and a corner mark on the changed toggle.
- Refused rows dimmed and read-only, with the reason in the tooltip.
- Stones show "not allowed" when the policy disallows them.
- Known artefact: the native "Architect" hover text covers the footer's left edge in large-colony screenshots, because the automated mouse rests there. Not a layout fault.

**Owner decisions (CM1-9).** Automatic Gu feeding becomes a mortal and immortal policy setting with individual overrides in Slice 4. Attention: starving Gu always; hungry Gu when feeding is off (done in S2) or cannot work (no food, persistent obstruction: Slice 3); ordinary hunger with working feeding never alerts.

Evidence: `~/.projectgu/runs/cm1-s2-tab-r1..r6.json`, logs `~/.projectgu/logs/cm1-s2-*.log`, screenshots `tests/obj/Priority0-c3a83e95…/CultivationTab/cultivation-tab-screenshots/01..09` (r6, final; PASS 4/4 stages, rebuild 0.58 ms). No install, push or merge.

**Owner gameplay candidate (CM1-9).** `~/.projectgu/candidates/cm1-s2-5a99552` (outside Git), not rebuilt.
- ProjectGu.dll SHA-256 `03BB6FD4…FEF33`, 194 files.
- Exact-payload runs `cm1-s2-cand-r1` and `cm1-s2-cand-keep`: PASS 4/4 each.
- `verify-install.ps1 -PreparedPayload -NativeStagingPath`: PASS.
- Prepared saves `GU-OwnerTest-Cultivation-Small/Large.rws`: test mod stripped, reload verified.
- Instructions in `OWNER-TEST.md`, receipt in `RECEIPT.md`.
- Not installed; the accepted installation and saves are untouched. Slice 3 waits for owner acceptance.

**Installed for owner gameplay acceptance (2026-12-21, owner-authorized).** `cm1-s2-5a99552` is in the real Mods folder.
- Installed under the native lock with `install.ps1 -PreparedPayload`, no build.
- 194 files verified against the candidate manifest; DLL `03BB6FD4…`.
- Saves `GU-OwnerTest-Cultivation-Small/Large.rws` copied without overwrite (59 → 61 saves; earlier saves unchanged).
- ModsConfig and Society Core untouched.
- Backup of the previous installation (abc-corr-db668f2), saves and ModsConfig: `~/.projectgu/backups/pre-cm1-s2-5a99552-20261221`.
- Receipt: `INSTALL-RECEIPT.md` in the candidate folder.
- Awaiting owner gameplay acceptance; Slice 3 not started.

**Accepted (CM1-10, 2026-12-21).** The owner accepted S2 and `cm1-s2-5a99552` (usability A-, native fit A+). Feedback is recorded in CM1-10: optional collapsible grouping by realm and policy; native right-click prioritized spirit spring bills; aperture capacity revisit (Vital Gu milestone); Moonlight Gu retention deferred; ownership economy deferred (treasury unchanged). Slice 3 is authorized, with consolidated Gu feeding warnings. Grouping and the spring interaction are bounded follow-ups.

## Slice 3: actionable alerts (CM1-10, 2026-12-21) — presented for owner review

Commit `3f73ff8`. Native `Alert` subclasses read one cache (`GuCultivationAlerts`), rebuilt at most every 250 ticks (once a second while paused) and immediately after a relevant setting changes. No letters; no repeated messages.

- **Gu starving** (critical): every starving Gu, grouped by obstacle, with where it is and the fix. The native "Critical alert" message appears once when it activates.
- **Gu feeding blocked**: hungry Gu whose automatic feeding is off or has failed twice in a row (no food in reach, nothing feeds it where it is, empty habitat or storage bowl, access policy). Ordinary hunger with working feeding never alerts (CM1-9).
- **Breakthrough not permitted**: mortals ready to break through whose settings forbid it. A click opens the Cultivation tab filtered to "Needs attention".
- **Cannot cultivate**: mortals idle in Cultivate time with no essence source, or whose stones are held back by the daily limit, the treasury reserve, a disabled setting, or no usable stones on the map. Each comes with its action.
- **Consolidation**: per-Gu hunger, starving and withering messages are gone; one alert per concern lists affected pawns as "Name ×N", grouped by obstacle, at most 12 place lines. The starvation death letter remains.
- Cost: an alert rebuild takes 0.81 ms for 30 cultivators and 6 hungry Gu.
- Limitation: failure counts are transient, so after a load a food obstacle alerts only after two failed attempts (about 2 in-game hours). Feeding-off and starving Gu alert at once.
- **Open question for the owner**: the breakthrough alert stays while the player deliberately forbids breakthroughs.

## CM1-10 follow-ups (bounded usability work)

**Spirit spring right-click orders** (`8ece275`).
- Inside the cavern the native bill work giver already offered "Prioritize nourishing spirit spring" for a valid bill (probe run).
- The surface entrance now offers the same order while a nourishment bill below needs doing. The pawn travels with the existing job, does the bill at once as prioritized work, then returns home as after autonomous spring work.
- When the order is not available, the option is disabled and shows the native wording: not assigned to Cultivation, incapable, bill restrictions or the bill's own reason, spring reserved, no path, passage state.
- Nothing is offered when no bill needs doing, as with native bills.
- Rule: a prioritized order ignores the schedule, as native prioritized work does; the work type still applies.

**Collapsible grouping** (`4d6ef85`).
- "No grouping" (the default and unchanged; the group column takes no width), "Group by realm" (immortals, then rank high to low) and "Group by policy" (mortal default first, then the other mortal policies, then immortal policies).
- Built the native way, as in the mechanoid table: a pawn table worker keeps groups contiguous, so column sorting applies within each group, and a groupable column spans each group with an arrow, name and size.
- Click hides or shows a group; shift-click, or the menu, hides or shows all. A hidden group keeps one "N hidden" row.
- An alert that opens the tab expands every group.
- Session view state only; nothing is saved.
- Grouped rebuild: 0.04 ms for 30 cultivators.

**Native evidence.**
- Spring orders: runs `cm1-spring-order-r1..r7` and `cm1-spring-final` (screenshots `spring-order-screenshots/01..03`).
- Grouping: runs `cm1-group-r1..r2` (screenshots `cultivation-grouping-screenshots/20..25`).
- Alerts: runs `cm1-s3-alerts-r1..r3` and `cm1-alerts-r4` (screenshots `cultivation-alerts-screenshots/10..16`).
- Regression: `cm1-spring-regress-r1` (SpringCultivation) and managed verify (320 PASS).
- Single-build evidence: `cm1-followups-final` (`tests/obj/Priority0-fa9f0ee8…`), DLL SHA-256 `66DEAC4F…46A22`. CultivationTab, CultivationAlerts, SpringOrders and SpringCultivation all PASS, 0 FAIL. Alert rebuild 0.38 ms, grouped rebuild 0.04 ms.
- No install, push or merge.

## CM1-11: deliberate limits are not alerts; S3 candidate installed (2026-12-21)

The owner found S3 and both follow-ups satisfactory, and authorized a candidate after one adjustment.

**Adjustment** (`cc5b3e6`, plus the colour fix `e27b26c`): alerts report only actionable obstacles that prevent otherwise permitted cultivation.
- **Breakthrough prohibited by effective permissions** (policy, individual setting or another authority): the tab shows "Ready · held" on a green bar, with the reason in the tooltip. No alert, no "needs attention". The breakthrough alert class is removed, because every current case is a deliberate prohibition or ordinary essence build-up.
- **Stone settings, daily limit, treasury reserve**: the tab shows "Held by your limits: …" in grey, with how to change it. No alert.
- **Still alerts**: "Cannot cultivate" for no usable primeval stone, shown in orange in the tab. Gu starving and Gu feeding blocked are unchanged, including feeding off, which is kept by CM1-9 because the consequence is the Gu's death.
- **Unchanged**: grouping, both spring orders, the starvation death letter.

**Candidate** `~/.projectgu/candidates/cm1-s3-e27b26c` (outside Git), not rebuilt.
- DLL `8DB6BD4B…D65C4`, 194 files.
- Exact-payload run `cm1-s3-cand-r2`: CultivationAlerts, SpringOrders and CultivationTab all PASS.
- `verify-install`: PASS.
- One owner save, `GU-OwnerTest-Cultivation-Alerts`, verified by the fresh-process `alertsowner` stage.
- Acceptance guide: `OWNER-TEST.md`. Receipts: `RECEIPT.md` and `INSTALL-RECEIPT.md`.
- `cm1-s3-cc5b3e6` was superseded before installation; its colour issue was found in rendered review.

**Installed** in the real Mods folder under the native lock.
- Backup at `~/.projectgu/backups/pre-cm1-s3-e27b26c-20261221` holds accepted `cm1-s2-5a99552`, 13 saves and ModsConfig.
- Saves went from 13 to 14 without overwrite. ModsConfig and Society Core are untouched.

**Awaiting owner gameplay acceptance.** No push, merge or Slice 4.

**Remaining limitations:**
- After a load, food-obstacle alerts take about 2 in-game hours to reappear.
- A prioritized spring order ignores the schedule, like native prioritized work.
- A hidden group's placeholder row highlights one member on hover.
- Still to come or deferred: policy auto-feed (S4), immortal policy controls, the ownership economy, aperture capacity, Moonlight retention.

**Accepted (CM1-12, 2026-12-22).** The owner accepted `cm1-s3-e27b26c`. Grouping, navigation and alert volume are confirmed in play. Prioritized spring work is accepted on native verification only: autonomous nourishment finished the bill before the owner could order it. The candidate was re-hashed against `payload.sha256` and is intact; all 194 installed mod files match it (only the installer-written manifest differs, in layout). Local tags: `accepted/cm1-s3-e27b26c` (product), `checkpoint/cm1-s3-dff2e5a` (Slice 4 base).

## Slice 4: upkeep audit and policy-level automatic feeding (2026-12-22)

**Audit of routine Gu upkeep.** Method: code reading of every feeding, provisioning, attention and custody path; a native repro where marked.

| # | Finding | Result |
|---|---|---|
| G1 | Automatic feeding was one switch per cultivator. No policy could set it, and immortal policies had no controls at all. | Built in this slice. |
| G2 | The "nothing found" memory of the stockpile search was shared by every cultivator on a map. One who could not reach the food, or whose Gu needs a bigger meal than is stored, hid it from all others for 1250 ticks. | Reproduced natively, then fixed (see Evidence). |
| - | Downed, drafted or mentally broken cultivators; caravans; habitats, bowls and altars; reload; treasury. | No gap: they are still provisioned, hunger is paused off-map, native hauling stocks containers, feeding resumes, and no species eats primeval stones. |

Limits found and left alone, outside this slice:
- A cultivator inside a cavern cannot draw on surface stockpiles.
- A cultivator who is not on the map as a pawn (for example in cryptosleep) can use only their inventory.
- Captured, unrefined Gu outside bowls are fed by hand; the Slice 3 alert covers them.
- Storing and withdrawing Gu stays a deliberate custody choice, not routine upkeep.

**Built** (`154d494`).
- Automatic feeding is a setting of mortal and immortal policies, with individual overrides. It is available in the policy editor, the Auto-feed column (click, or shift-click the header), "Assign policy to…", and the Aperture tab.
- The policy store is the only authority. `AutoTendEnabled` and `SetAutoTend` remain as entry points. Background provisioning and the manual feeding job are reused unchanged.
- Migration: an old switched-off entry becomes an individual setting in the cultivator's current category. Policy schema is now 2; older builds refuse it.
- Ascension: an individual feeding choice follows the cultivator. A value that came only from a mortal policy does not.
- Alerts: feeding-off still alerts when a Gu is hungry (CM1-9), now naming the policy or individual setting, with one fix per policy.

**Evidence.**
- G2 before the fix: `cm1-s4-g2-repro` (the check fails). After: `cm1-s4-feeding-r3` and the candidate run.
- Candidate `~/.projectgu/candidates/cm1-s4-154d494` (outside Git), DLL `8C73D229…33C48`. `RECEIPT.md` lists every run, including the failures.
- New native profile: `CultivationFeeding -CultivationFeedingSave <a Slice 3 save> -Rendered`.
- `-KeepGameCopy` staging is deleted by the next native run. Run `verify-install` straight after the run it compares with; the staged folder is `RimWorld/Mods/ProjectGu`.

**Open.**
- The Alpha5B profile is out of date. It passes provisioning, then stops at the spirit spring description text. Not investigated further.
- Owner gameplay acceptance of the candidate, and approval to install it.
- Owner approval of the [final CM-1 verification plan](../CM-1-FINAL-VERIFICATION-PLAN.md).
- No install, push or merge.

## Slice 4 installed; awaiting owner acceptance (CM1-13, 2026-12-22)

- `cm1-s4-154d494` is in the real Mods folder: 194 files verified. Backup: `~/.projectgu/backups/pre-cm1-s4-154d494-20261222` (accepted Slice 3, 15 saves, ModsConfig). Saves, ModsConfig and Society Core verified unchanged.
- **Alpha5B:** obsolete expectation, reproduced on Slice 3 (`cm1-s4-a5b-control2-s3`). Correct it during final verification, together with `LiveAlpha5BVisual.cs:115` and `LiveHunting.cs:103`.
- **Usability follow-up, not started: Liquor Worm guidance.** The lure's descriptions ("prepared as a scent lure for wild Gu", "set out to attract nearby wild Gu") never mention Liquor Worms or placing the lure within range of a spirit spring. Suggested: say so in the lure item, the deployment order and the hunting research. This changes the payload, so do it separately from final verification or before it starts.
- **Next:** owner acceptance, then the revised [final verification plan](../CM-1-FINAL-VERIFICATION-PLAN.md).

## CM-1 accepted and finally verified (CM1-14, 2026-12-22)

- Slice 4 `cm1-s4-154d494` accepted, tag `accepted/cm1-s4-154d494`. Final verification passed with no product regression: [report](../CM-1-MILESTONE-REPORT.md), [branch audit](../CM-1-BRANCH-AUDIT.md).
- New runner parameter: `-CompatCurrentSaves a,b` (with `-Profile CultivatorMigration`) checks colonies already saved with shared policies.
- Windowless runs longer than an in-game day must set `autosaveIntervalDays` high, or the queued autosave stops them.
- **Waiting for the owner:** push, merge, Liquor Worm guidance, old-branch cleanup, next milestone.

## Consolidation done; Liquor Worm guidance ready for review (CM1-15, CM1-16, 2026-12-22)

- `main`, `feature/cm1-cultivation-management` and both `accepted/cm1-*` tags are on GitHub. `origin/main` is `ba94719`; its product source is identical to `cm1-s4-154d494`.
- **Guidance** (`fix/liquor-worm-lure-guidance`, product change `2885f31`, local only, not installed): the lure, deploy order, hunting zone and research name Liquor Worms and moon orchid caverns. The 10-cell scent ring shows while placing a lure. The spring's text is unchanged. No save or balance change.
- **Verified:** managed suite, 369 checks (`lure-guide-verify`); Hunting with five DLCs, rendered, all five stages (`lure-guide-r3`). The test drew the ring at a fixed cell; following a live mouse was not observed.
- **OPEN, not fixed: intermittent lure order refusal.** In `lure-guide-r1`, stage `legacy`, the third deployment in `VerifySurfaceLingerReturn` was refused although the fixture had chosen an empty, standable, unfogged cell. It did not recur in `lure-guide-r2` or `lure-guide-r3`, and the same stage passed in `cm1-final-text-r1`. Cause unknown; the placement rules were not changed. The assertion now prints every input to the decision. Evidence: `tests/obj/Priority0-ec970ce08c014de3a8ca4ca3aafff57d/Hunting`.
- `lure-guide-r2` failed only because the workbench review tried to destroy a steam geyser; corrected.

## Liquor Worm guidance installed (CM1-17, 2026-12-22)

- Candidate `~/.projectgu/candidates/lure-6a23522`, DLL `87C134FD…A5473`. The payload tested in `lure-guide-r3` had not been frozen, so Hunting was repeated on this exact payload: `lure-cand-r1`, all five stages pass.
- Installed over `cm1-s4-154d494`: 194 files match. Backup: `~/.projectgu/backups/pre-lure-6a23522-20261222`. 19 saves, ModsConfig and Society Core unchanged. Receipt: `RECEIPT.md` in the candidate folder.
- **Still open, not fixed:** the intermittent lure placement refusal described above.
