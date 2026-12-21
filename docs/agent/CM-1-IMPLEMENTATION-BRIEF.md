# CM-1 implementation brief: colony cultivation management

Base: `main` @ ff666d8 (consolidated accepted baseline, ABC-17). Branch: `feature/cm1-cultivation-management`.
Owner decisions: [CM1-1..4](../DECISIONS.md#colony-cultivation-management-cm-1). Standing: S25 (respect the player's time), S39 (gameplay visibility), S40 (player management burden), S31 (observer-oriented simulation), S32 (visual completion), C1/PA-5 (Society Core boundary), MC4/MC6 (stone and cultivation permissions).

## Goal

The player manages every cultivator from one Cultivation main tab with shared policies, instead of opening each pawn's Aperture tab. Pawns then cultivate, absorb stones, attempt breakthroughs and look after their Gu on their own, within those policies and the treasury reserve.

## Current state (verified 2026-12-20 by static reading; confirm before building on it)

- Per-aperture flags on `Hediff_Aperture`: `AutonomousCultivationAllowed` (Scribe `guAutonomousCultivationAllowed`, default true), `AutonomousBreakthroughAllowed` (`guAutonomousBreakthroughAllowed`), `AutonomousRareAidsAllowed` (`guAutonomousRareAidsAllowed`).
- Colony stone policy `GuStonePolicySettings` (Scribe `guCultivationStonePolicySchema` v1, `guCultivationTreasuryReserve`, `guCultivationStonePolicyRows`). Per-pawn `GuPawnStoneSettings(Allowed, Automatic, DailyLimit, ProtectFromSlot, SpendOrder)`; only non-default rows are saved.
- Player controls: `GuApertureActions` / `GuCultivationPermission { Cultivate, AbsorbStones, Breakthrough, RareAids }`, drawn by `ITab_Pawn_Aperture.Cultivation.cs`.
- Consumers: `JobGiver_GuCultivate`, `WorkGiver_GuAbsorbPrimevalStone`, `JobDriver_GuBreakthrough`, the `GU_Cultivate` schedule (`GuCultivationSchedule`).
- Social seam: `GuIndividualRegistry.AccessPolicy` (`IGuAccessPolicy`, default allow-all) covers Gu custody operations only, not cultivation.
- Existing main button: `GU_ImmortalLands`. No Project GU alerts and no pawn-table tab yet.

## Slices

Each slice ends in a focused commit, a managed test run and a short status line in `docs/agent/handoff/cm1.md`.

### S1. Policy model, effective rules and migration (T3)

- **One rules service** (for example `GuCultivationRules.Permits(pawn, operation, out reason)`) is the only path every consumer above uses. It combines, in order: Project GU eligibility (physical and rank facts) → the pawn's effective player policy → every registered external contributor. All of them must allow the action (CM1-1). The service is read-only and never mutates state (PA-5).
- **Policies.** `GuCultivationPolicy` with a category, `Mortal` or `Immortal`, and a stable id and label. It holds only the controls relevant to that category (CM1-2). Mortal: cultivate, stone absorption (allowed, automatic, daily limit, protected quality, spend order), breakthrough, rare aids. Immortal: whichever of those the immortal state actually uses (derive the list from `ApertureView` and the immortal tab; report it, don't invent controls). Policies are stored in a colony-level store next to `GuStonePolicySettings`, with its own schema version.
- **Assignment and overrides.** Each pawn gets: a policy id for their current category, plus optional per-field overrides, plus an assignment `source` (default `Player`). The source field is there so a future, explicitly delegated institution can be recorded as the setter without a schema change (CM1-1). Don't build any delegation behaviour now. When a pawn ascends, they move to the immortal default policy unless already assigned one. Their mortal overrides are kept but inactive.
- **External contributors.** A small public contract in `Contracts/` (for example `IGuCultivationAuthority`: evaluate operation + pawn → allow, or deny with reason). Contributors register in a list that is empty by default. Project GU must not reference Society Core: no assembly reference, no type lookups by name.
- **Migration** (from saves that have no policy schema). Create `Mortal default` and `Immortal default` with today's defaults. A pawn whose old flags and stone row match the default is assigned the default. A pawn that differs is assigned the default plus overrides for exactly the fields that differ, so no pawn's effective behaviour changes. Old Scribe keys stay readable. After migration the policy store is the only authority. Don't keep a second copy in the hediff flags that could drift.
- **Treasury reserve** stays one colony value. It is enforced in the rules service, so no policy or bulk change can bypass it.

### S2. Cultivation main tab (T1/T2)

- A native pawn table: `MainButtonDef` + `MainTabWindow_PawnTable` + `PawnTableDef` + `PawnColumnDef`s, following the Work, Assign and Schedule tabs (CM1-3). One row per colonist cultivator (mortal or immortal). Mortals and immortals are grouped or filterable.
- Columns: name; rank and stage; essence (bar); breakthrough readiness; current activity (the actual job or state, for example "Cultivating", "Absorbing stone", "Idle: no essence source"); policy (dropdown limited to the pawn's category); override marker with "reset to policy"; stone daily limit and today's use; Gu upkeep (hungry/total, worst state); permission toggles. Native header sorting on every data column.
- **Bulk management.** Assign a policy to the selected rows, the filtered rows or all rows. Clicking a toggle's column header applies it to the visible rows. Every row change goes through the rules service. Rows that are refused are skipped, and one message summarises the result ("Changed 7. Skipped 2: not eligible / blocked by treasury reserve"), with a tooltip naming the pawns. Bulk actions never create overrides implicitly: they either reassign policies or are explicitly labelled as setting overrides.
- **Policy editor** follows the native food and drug policy dialogs: mortal and immortal tabs, plus new, rename, duplicate and delete (deleting reassigns to the category default). The header always says it is a shared policy and how many cultivators it affects ("Editing shared policy 'Disciple': affects 6 cultivators"). Editing an individual's row always says it changes only that pawn (CM1-2).
- Treasury reserve is editable at the top of the tab, with current stock shown.
- **Performance.** Row data is computed from indexed registries and cached per tab refresh (about once a second while open). Nothing scans maps or all pawns every frame.

### S3. Alerts (T1)

- Native `Alert` subclasses. Each groups all affected pawns into one alert with a culprit list, and clicking it selects the pawn or opens the tab (CM1-3). Each alert is evaluated from a cache refreshed at most every 250 ticks. No letters and no repeated messages.
- Initial set: Gu going hungry or starving (critical only at starvation risk); breakthrough ready but not permitted by policy; cultivator idle in the Cultivate schedule because no essence source is available or stones are blocked by the treasury reserve or daily limit. Leave out any alert that can't name an action the player can take.

### S4. Routine Gu upkeep gaps (T2)

- **First** write down, with evidence (code path or test observation), every routine Gu upkeep action that still needs a manual order: feeding retained and placed Gu, provisioning, storing in and withdrawing from the aperture, re-feeding after reload. Put the list in `docs/agent/handoff/cm1.md`.
- Close only the gaps you have confirmed, and only with existing jobs and work givers, `IGuAccessPolicy` and the existing provisioning contract (CM1-4). No new WorkTypeDefs, refinement systems, duties or immortal endgame mechanics. If a gap can't be closed that way, report it rather than build infrastructure.

## Verification

Run each slice at its tier. Canonical environment: all five DLCs. Use disposable save copies only.

- **Managed:** policy resolution (default, override, reset); category switch on ascension; conjunction with a test-only stub contributor (deny wins, reason surfaced); migration table (every combination of the three old flags × a stone row present or absent → identical effective behaviour); bulk change respects eligibility and reserve; schema round-trip.
- **Native T3** (fresh-process save/load): a disposable copy of the accepted owner save `GU-OwnerTest-Ascension-corrdb668f2` and a fixture with mixed custom settings load with effective behaviour unchanged. Assign, override, save, reload: still identical. Autonomous behaviour: pawns allowed by policy cultivate and absorb within their daily limit, and denied pawns don't (observed jobs over 2+ in-game days). Conservation: stones consumed equal stock change, the treasury reserve is never breached, and the Gu census (identity, placement, allegiance) is unchanged across the run and reload.
- **Native T4 performance:** a representative larger colony (about 30 cultivators, mixed ranks, 2–3 immortals, 100+ Gu), TPS at 3× compared against baseline `main` ff666d8 on the same fixture, with the tab closed and with it open. Acceptance: no measurable regression with the tab closed (within run-to-run noise, reported with the spread). Report the cost with the tab open. Bounded job-giver cost (no per-tick scans of all pawns).
- **Rendered capture:** the tab (20+ rows, sorted), the policy editor (mortal and immortal), the bulk-result message, each alert, and the Aperture tab still consistent with the table.

## Visual acceptance criteria (S32)

- At 1920×1080 with 20+ rows, every column is readable without truncating essential values. Sorting is obvious.
- Mortal and immortal rows show only their relevant controls. Irrelevant cells are blank, not disabled noise.
- Shared policy versus individual override is unmistakable: override marker, editor header and tooltip wording.
- Every disabled toggle or refused change explains why when hovered (eligibility, policy, reserve, external authority).
- Alerts name an action and lead to it in one click. No alert reappears every few seconds.
- It looks like a native RimWorld management tab. No placeholder art.

## Workflow and limits

- Least expensive capable workflow: **one Codex implementation session** in this worktree or a dedicated one, slices in order. Claude reviews twice: the S1 rules and migration design before the UI is built, and the final evidence and visual review. No parallel workers and no dispatcher. Start the approval supervisor only if the Codex session needs routine approvals.
- Preserve existing Scribe keys and def names. Single authority for each setting. No Society Core dependency.
- Stop and ask the owner if: a policy control would need a new mechanic; MC6's separate minor and major breakthrough permissions turn out to need code beyond the current single flag; an upkeep gap needs new infrastructure; or performance can't meet the acceptance criterion.
- When finished: produce an owner-acceptance candidate through `scripts/verify-install.ps1 -PreparedPayload ... -NativeStagingPath ...` with the exact native-tested payload. No real Mods install, push or merge without owner authorization.
