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
