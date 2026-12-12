# Immortal Environment Feasibility Gate

**Status:** EXECUTED and ACCEPTED 2026-12-12 ([S14](DECISIONS.md#strategy-and-process)) as a successful feasibility investigation: L1 and L3 passed, L2 and L4 partial. See [Results](#results-track-b-phase-2). The always-loaded path is an **experimental limitation, not the scalable production architecture** (S11). The probe stays development-only in the test mod; all evidence, including failed experiments, is preserved under `tests/obj/Priority0-*/ImmortalGate*` in the probe session worktree and summarized in Results. Owner direction: [S3, S4, S9](DECISIONS.md#strategy-and-process).
**Track:** B. Worktree `Project-Gu-trackB`, branch `research/immortal-feasibility`, from consolidated `main`. See [tracks](agent/CONSOLIDATION-AND-TRACKS.md#3-parallel-tracks).
**Agents:**
- **Claude** designs the probe, reviews engine evidence and writes up results.
- **Codex** implements the probe and runs the native campaign.

One worker per role. No nested delegation.

## Question

Can RimWorld 1.7 and Project GU's existing architecture support persistent environments associated with individual cultivators? These include immortal apertures and blessed lands, dropped blessed lands after death, and discoverable inheritances.

Keep three questions separate:
- **Platform feasibility:** can it work at all?
- **Scalability:** how many environments, at what cost?
- **Production readiness:** what player-facing guarantees can we give?

A passing prototype proves only the first.

## Read first (do not repeat this research)

- [RFC-0006](RFC-0006-PERSISTENT-IMMORTAL-ENVIRONMENTS.md), especially §2 engine facts, §4 environment model and §5 materialization strategies.
- [Engine investigation](ENGINE-1.7-GU-V2-INVESTIGATION.md) F3, F4, F7 and F9.
- [Underground independent levels](UNDERGROUND-INDEPENDENT-LEVELS.md): lifecycle matrix, 0.2.5 Phase A colony reset.
- The registry's `WorldSite` container and preservation policy (V2 Phase 2, [journal](IMPLEMENTATION-V2.md#phase-2--lifecycle-outcomes-recovery-and-hauling)).

## Proven vs. unverified (from existing records)

| Capability | Status | Evidence |
|---|---|---|
| Native map address on a hidden planet layer | **Proven** | RFC-0006 §2; underground provider |
| Engine-owned `MapParent` per level; route graph; lifecycle guards; emergency return | **Proven**, Core plus Ideology and Odyssey, fresh-process reload | Underground lifecycle |
| Environment survives removal of its surface colony (Ideology reset) | **Proven** for the underground cavern | 0.2.5 Phase A |
| Gu identity retained at abstract world locations (`WorldSite` container) | **Proven** | V2 Phase 2 |
| All maps share one clock; there is no per-map time rate | **Engine fact.** Internal time must be scheduled or lazily settled, not faster ticks. | F7 |
| Map removal discards contents; world-pawn GC ignores mod references | **Engine fact.** Removing a map is not a safe unload. | F3, F4 |
| Loaded maps are costly; the current provider caps at 8 levels | **Fact.** It limits environments that are always loaded. | RFC-0006 §2 |
| Association with a **travelling** cultivator (no physical surface passage) | **Unverified** | — |
| Pawn entry and exit by ability rather than by passage | **Unverified** in Project GU (native cross-map spawn is a known pattern) | — |
| Unload and exact restore of player-built content | **Unproven, high risk** (strategy C) | F9 (Odyssey precedent only) |
| Transfer to a fixed world site on the owner's death | **Unverified** | — |
| Discovery and entry by another pawn | **Unverified** (site discovery exists for springs) | — |

## Native experiment (smallest useful)

A development-only probe built from **new files**, gated behind Development Mode. It reuses:
- the independent level provider;
- `GuPocketProbeComponent` site, level and route records, without editing them during FR-01b;
- `WorldSite` custody.

It uses strategy A (always loaded while owned) unless a case says otherwise.

1. **Associate.** A debug action creates an environment record bound to one pawn's cultivator ID and generates its level.
2. **Enter and exit.** A gizmo on that pawn moves them in and back with no surface passage. Test drafted and undrafted, carried items, and an interrupted transfer.
3. **Preserve.** Build a wall, plant a crop, drop a stack and leave a second pawn inside. Leave and return.
4. **Travel.** The owner forms a caravan and travels to another tile. The association holds, and entry and exit work from the new location (or the refusal is principled).
5. **Unload and restore.**
   - **5a.** Snapshot metadata, remove the map through the guarded path, and regenerate it from the layout seed plus a structure and stock ledger (strategy B). Measure fidelity loss.
   - **5b (time-boxed, about 1 day).** A strategy C probe of native snapshot and restore. A failure here is an acceptable, informative result.
6. **Persist.** Save and reload in a fresh process after each of steps 2–5.
7. **Death transfer.** Kill the owner, inside and outside the environment. It becomes a fixed world site with its contents, pawns and Gu (via `WorldSite` and site custody) intact. No loss or duplication.
8. **Discovery.** A different pawn discovers and enters the dropped environment.
9. **Integrity.** Across all steps: no duplicated or lost pawns, Things or Gu records; no quarantine; invalid transitions are refused with reasons. Use the existing registry conservation checks.

**Measure:**
- tick cost per loaded environment (0, 1, 4, 8);
- save-size growth;
- generation time.

Use the TPS harness from `feature/m0-tps-harness` if it is forward-ported cheaply; otherwise record the runner's engine tick statistics.

**Verification:** T3 and T4 per [tiers](VERIFICATION-TIERS.md). This is a probe: no installation and no owner payload.

**Deliverable:** a results section appended here. For each of the 9 cases, give pass, fail or partial, with evidence. Report against the four separate outcome levels below, add a scalability table, and finish with a go / reduce / no-go recommendation for the first playable immortal slice.

### Outcome levels (owner direction 2026-12-12, [S11](DECISIONS.md#strategy-and-process))

An always-loaded blessed land is acceptable **only as an experimental limitation**. It is not the final, scalable architecture. Report each level separately; passing one never implies the next.

| Level | Covers cases | Question |
|---|---|---|
| **L1. Functional persistence** | 1–4, 6, 9 | With the environment kept loaded, do association, entry and exit, preservation, travel and fresh-process reload work without loss or duplication? |
| **L2. Unload and restore** | 5a, 5b, 6 | Can an environment leave the loaded set and return with acceptable fidelity, by regeneration (strategy B) or by snapshot (strategy C)? |
| **L3. Dropped-land continuity** | 7, 8, 6 | Does an environment survive its owner's death as a fixed world site that another pawn can discover and enter? |
| **L4. Multi-environment scalability** | measurements | What do tick cost, save growth and generation time look like at 0, 1, 4 and 8 environments? What is the practical ceiling under strategy A, and what does L2 change? |

A first playable slice may ship on L1 alone if it is clearly labelled experimental. The production architecture needs L2 or a documented alternative, plus L3, before immortal gameplay is promised at scale.

**Seamless Pockets:** if the owner supplies the link, Claude reviews its pocket persistence, entry and exit, and unload approach for engineering lessons (licence permitting, read-only). Do this before step 5. Its identity is currently unverified.

## Effort estimate and the December 31 target [inference]

- **Gate:** about 3–4 working days, assuming the native runner and fixtures behave as in recent slices.
- **Overall assessment:** the eight December objectives (S3) cannot all reach Alpha 6 gameplay depth by 2026-12-31 alongside FR-01b and Slice 5B. The binding constraints are calendar time and native verification throughput, not the engine. The main *technical* blocker for later scale is unproven map unloading. It does **not** block a first slice that uses a few always-loaded environments.

**Owner correction (2026-12-12, [S10](DECISIONS.md#strategy-and-process)):** the approved 5B scope, **including spring nourishment**, is preserved. Scope cuts happen only when measured development throughput calls for them. Feeding pillars may be reconsidered separately. The reduction below therefore applies only to the immortal objectives.

**Candidate reduction for 12-31, if throughput requires it:**
- FR-01b.
- Slice 5B at its approved scope.
- This gate.
- A **development-gated immortal vertical slice**, consisting of:
  - Ranks 2–5 as compressed progression (advancement and breakthrough only, no new per-rank content);
  - Rank 6 ascension as a simple ritual job, with no tribulation;
  - immortal essence as a second resource on the aperture;
  - one always-loaded blessed land per immortal (strategy A, an **experimental limitation**; see the outcome levels), generated from a spring-style profile;
  - ability-based entry and exit;
  - one produced resource through the existing `GuSpringResource` pattern;
  - fresh-process persistence.

Dropped lands, internal time, Dao marks, tribulations and economies follow in January, based on the gate's results.

## Probe design (Track B, 2026-12-12)

**Status:** DESIGN ONLY. Implementing the probe and running it natively is a later phase that needs its own authorization. The 9 cases and levels L1–L4 above are unchanged. This section says how to test them.
**Evidence labels:**
- **[code]** Project GU at `79fb7f8`.
- **[source]** text search of the 1.7.5028 rev893 decompiled reference.
- **[inference]** reasoning that has not been verified.

Nothing here has run natively.

### P0. New facts that shape the probe

These come from this review. They are not repeated from RFC-0006 or F3/F4/F7/F9.

1. **The underground parent cannot be reused directly [code].**
   - `GuUndergroundLevelParent` is `sealed`.
   - The lifecycle guards, emergency recovery and the recovery gizmo all test `is GuUndergroundLevelParent`.
   - `TryGenerateIndependent` is private, is bound to a site, and lives in a frozen file (`GuPocketProbeComponent.Independent.cs`).

   The probe therefore needs its own `MapParent` subclass, its own guard prefixes and its own generation call.

   These pieces can be reused **without edits**:
   - `GuUndergroundAddressLayer.Resolve` and `AvailableAddress`;
   - `JobDriver_GuPocketProbeTravel.CanLand`, `TryMove`, `TryRestorePawn` and `CanRestoreUnheld`;
   - registry `WorldSite` teardown custody, `WorldSiteRecordsAt` and `TryRecoverFromWorldSite`;
   - `GuLocation.IsAt`.
2. **Budgets are separate today [code].**
   - The eight-level cap counts only underground parents.
   - The 32-address pool is shared with underground levels.
   - The engine refuses a 128th map (`Game.AddMap`, `maps.Count > 127`) [source].

   The probe must enforce a combined budget itself.
3. **Regeneration is deterministic only at the same address [source].**
   - `MapGenerator` seeds generation with `HashCombineInt(world seed, parent.Tile)`.
   - A parent that stays spawned without a map keeps its address, because `AvailableAddress` skips occupied tiles.
   - It also keeps `GuLocation.IsAt` matches, which compare layer, tile and parent ID.

   Strategy B must therefore keep the parent and remove only the map.
4. **There is no single-map save path [source].** Only `Game.ExposeData` serializes maps. Odyssey's `Gravship` is a `WorldObject` that does three things:
   - calls `DeSpawn(DestroyMode.WillReplace)` on Things and Pawns;
   - deep-saves those Things and Pawns in its own dictionaries;
   - stores terrain, roofs and other grid data as value dictionaries (`GravshipUtility.GenerateGravship`, `Gravship.ExposeData`).

   This makes a Core-reproducible "lift into a world object" the realistic strategy C candidate for 5b, rather than custom map serialization.
5. **Caravans [source].**
   - `Caravan.RemovePawn` only removes the Pawn from the list. No automatic destruction of an empty caravan was found, so verify this natively.
   - `CaravanExitMapUtility.ExitMapAndCreateCaravan` searches for a passable **surface** tile from `exitFromTile`. An environment map's tile is on the hidden layer, so exits must pass a recorded surface tile, never `map.Tile`.
   - `CaravanEnterMapUtility.Enter(caravan, map, spawnCellGetter)` accepts any map.
6. **Incidents [source].** `Storyteller.AllIncidentTargets` includes every loaded map. Environment maps are therefore incident targets, filtered by their target tags, as spring caverns were.
7. **Internal access [code].** The live verification mod compiles as the assembly `ProjectGu.Verification`, which `InternalsVisibleTo` already names. A probe hosted there can call internal Project GU APIs without changing production code.

### P1. Location, gating and files

**Location: new files in the existing live verification test mod**
- C#: `tests/ProjectGu.LiveVerification/Immortal/`
- Defs: `tests/ProjectGu.LiveVerification/Defs/ImmortalProbe.xml`

**Why not `Source/ProjectGu/Immortal/`.** That folder would ship a `WorldObjectDef`, a generator and Scribe keys in the owner payload. That creates save-compatibility obligations before the environment design is approved, and it adds Harmony patches to owner builds. If the owner prefers the production folder, the same files move with a namespace change. Nothing else in this design differs.

**Gating:**
- The probe is inert unless the process has `-guimmortal=<stage>` **and** `Prefs.DevMode` is on.
- Harmony patches use the ID `projectgu.verification.immortal`. They are installed only when the switch is present.
- Probe saves contain test-mod classes and load only with the test mod. This is acceptable because every save is disposable.

**Frozen files:**
- No edit to `GuRecord.cs`, `GuIndividualRegistry*.cs`, `Sustenance/*` or `GuPocketProbeComponent*.cs`.
- The probe only **calls** internal members.
- The only shared-file edit is the profile block in `scripts/verify-priority0-live.ps1`.

| New file | Contents |
|---|---|
| `ImmortalProbeComponent.cs` | `GameComponent`, saved as `guImmortalProbeV1`. Holds environment records, the operation lock, the combined map and address budget, the owner-death watch (every 250 ticks plus a `Pawn.Kill` postfix) and a bounded event log. |
| `ImmortalProbeRecord.cs` | `IExposable` with these fields: `envId`; `ownerCultivatorId` (authoritative); `parent` reference; mode (`Loaded`, `Unloaded`, `Lifted`, `Dropped`); surface **anchor** (tile, map load ID, cell, or caravan reference); 5a ledger; dropped-site reference; generation-time terrain hash; `lastLoadedTick`; `revision`. |
| `ImmortalEnvironmentParent.cs` | `MapParent` subclass with `envId`. `ShouldRemoveMapNow` returns false. No caravan float menu. Implements `IThingHolder` with a `ThingOwner` and position data, for 5b only. |
| `ImmortalDroppedSite.cs` | Surface `WorldObject` marker for cases 7 and 8. Has a `discovered` flag. `GetFloatMenuOptions(Caravan)` returns **Enter** once discovered. |
| `ImmortalTransfer.cs` | Map→environment, caravan→environment, environment→anchor map and environment→caravan transfers. Built on `TryMove` with a channel job and a fault-injection hook. |
| `ImmortalGuards.cs` | Prefixes on the same native methods the underground guards patch: `Game.DeinitAndRemoveMap`, `MapParent.Abandon`, `CheckRemoveMapNow`, `WorldObject.Destroy`, `WorldObjectsHolder.Remove` and `WorldGrid.RemovePlanetLayer`. They are keyed to `ImmortalEnvironmentParent`. A scoped token admits only the probe's own unload. Also adds `Pawn.GetGizmos` and `Caravan.GetGizmos` postfixes. |
| `ImmortalGenStep.cs` and Defs | `GU_ImmortalProbeEnvironment` (`WorldObjectDef`, not selectable, `canBePlayerHome` false), `GU_ImmortalProbeDroppedSite` and `GU_ImmortalProbeLand`, a `MapGeneratorDef` with one deterministic gen step: soil, rock outcrops and a few plants. The spring cavern generator is **not** reused, because it stages state through the frozen `GuPocketProbeComponent`. |
| `ImmortalLedger.cs` | 5a capture and regeneration. |
| `ImmortalLift.cs` | 5b lift and restore. |
| `ImmortalCensus.cs` | Integrity census (P2). |
| `ImmortalMeasure.cs` | L4 timing (P5). |
| `LiveImmortalGate.cs` | Scripted stages (P4). Writes the census and state as JSON under `tests/obj`. |

### P2. Fixture and integrity census (case 9, run after every step and every load)

**Fixture.** Use the existing `-guclanstart` colony. The owner is the founder, with a `GuCultivatorRecord` from `GuWorldComponent.GetOrCreate`. Add a second colonist as the resident and a third, non-owner colonist as the discoverer. Spawn one dormant Gu and one active Gu with the existing development spawn path. Place them on the environment map in step 3.

**Census.** Compare against the previous stage's JSON:
- **Pawns.** Every fixture Pawn by `thingIDNumber` appears exactly once across these locations:
  - spawned on any map;
  - a caravan;
  - world pawns;
  - a `ThingOwner` (including the 5b holder);
  - a corpse.

  There must be no extra copy, `Discarded` must be false, and the faction must be unchanged.
- **Things.** Tracked fixture Things (wall, crop, a stack with a known count, inventory and equipment) by ID and count, each in exactly one location. In 5a, identity is expected to change, so compare by `(def, stuff, count, quality, cell)` and report the change explicitly.
- **Gu.** Use the existing registry checks the harness already applies through `GuV2TestView`:
  - each record has exactly one placement;
  - no new quarantined or unresolved records;
  - the custody revision chain is monotonic.
- **Log.** Zero errors in a stage, except for errors the stage deliberately injects and expects.
- **Refusals.** Every invalid request returns false with a reason and leaves the census unchanged.

### P3. Priority questions

Each question lists the code and APIs to use, the probe steps, the assertions, and what pass, partial and fail mean. Case 6 (fresh-process reload) applies to each question through the runner stages in P4.

#### Q1. Persistent environment ownership (case 1)

**Use:**
- `GuUndergroundAddressLayer.Resolve(grid, create: true).AvailableAddress()`;
- `WorldObjectMaker.MakeWorldObject(GU_ImmortalProbeEnvironment)` and `Find.WorldObjects.Add`;
- `MapGenerator.GenerateMap(size, parent, GU_ImmortalProbeLand, …)`, called only when `LongEventHandler.AnyEventNowOrWaiting` is false (the lesson recorded for the underground provider);
- the owner's cultivator ID.

**Steps:**
1. Run the debug action **Create immortal environment** on the owner.
2. Store the hash of the generated terrain grid.
3. Try a second creation for the same owner.
4. Try a creation with the budget artificially set to full.
5. Save and reload in a fresh process.

**Assertions:**
- One record, one parent and one map.
- `layer.Owns(parent.Tile)` is true, and the address is distinct from any underground level.
- `ownerCultivatorId` resolves to the same Pawn after reload.
- The duplicate request and the over-budget request are refused with reasons.
- After reload, the map's parent is the same object (`GetUniqueLoadID`).

**Outcomes:**
- **Pass:** all assertions hold.
- **Partial:** the association works only through a Pawn reference rather than the cultivator ID, or the address pool conflicts with underground levels and needs separate pools (an RFC-0006 §3 gap, recorded).
- **Fail:** the map or parent is lost or duplicated on reload.

#### Q2. Entry and exit (case 2)

**Use:**
- `TryMove(pawn, target, cell, validateRoute, out reason)`, which already rolls back on failure;
- `CanLand` with a radial search;
- a 60-tick channel job started by the gizmo, so interruption can be tested.

The arrival cell is the record's entry cell. The exit target is the anchor map and cell. If the anchor map is gone, the exit falls back to a caravan at the anchor tile (Q3 APIs).

**Steps (a matrix):**
1. An undrafted owner enters and exits.
2. A drafted owner enters and exits.
3. The owner enters carrying a stack, with inventory and equipment.
4. The channel is interrupted by drafting and by damage.
5. An injected failure: `validateRoute` returns false after the despawn.
6. A downed or non-owner Pawn requests entry and is refused.
7. The anchor settlement is abandoned while the owner is inside, then the owner exits.

**Assertions:**
- The census is unchanged.
- Carried and inventory stacks keep their ID and count.
- The draft state after arrival is recorded. The probe re-applies it if the engine clears it.
- An interrupted or injected transfer leaves the Pawn on the source map.
- Each exit lands on a valid cell or in a caravan, never in limbo.
- No Pawn is ever a world pawn without a caravan.

**Outcomes:**
- **Pass:** all assertions hold.
- **Partial:** a secondary state (draft or job queue) needs a documented workaround.
- **Fail:** any loss or duplication, or a Pawn left unrecoverable.

#### Q3. Owner travel (case 4)

**Use:**
- **Forming the caravan:** `CaravanExitMapUtility.ExitMapAndCreateCaravan(pawns, faction, map.Tile, dir, destination)`.
- **Entering from a caravan:** `caravan.RemovePawn(owner)` followed by `GenSpawn.Spawn` on the environment map. After removal the owner has no holder, which satisfies `CanRestoreUnheld`.
- **Exiting to a caravan:**
  - `caravan.AddPawn(owner, true)` if the anchor caravan still exists;
  - otherwise `CaravanMaker.MakeCaravan(new[] { owner }, Faction.OfPlayer, anchorTile, true)`, as `RecoverToCaravan` does.
- **The anchor:** it follows the caravan, so an exit uses `caravan.Tile` at exit time.

**Steps:**
1. Form a caravan with the owner and one colonist.
2. Travel to a tile at least 5 tiles away and tick until arrival.
3. The owner enters from the caravan. The caravan then moves one more tile.
4. Save inside the environment and reload.
5. The owner exits to the moved caravan.
6. **Sole-member variant:** the owner is the caravan's only member and enters. The probe either destroys the empty caravan after moving its cargo into the owner's inventory, or refuses with a reason when the cargo does not fit. Then exit.
7. The companion settles a new colony. The owner enters and exits from that map.
8. Force `Find.WorldPawns.gc.RunGC()` at each stage.
9. **All-five-DLC run only, optional:** repeat steps 3–5 from a landed gravship map.

**Assertions:**
- The environment record, parent, map and hidden-layer address are identical at every owner location.
- The anchor tile matches the caravan's current tile.
- Caravan members and cargo are conserved.
- No empty caravan remains.
- The GC pass removes nothing tracked.

**Outcomes:**
- **Pass:** all steps work.
- **Partial:** a principled refusal exists, such as sole-member entry with cargo or gravship entry.
- **Fail:** the association breaks when the owner's tile changes, or a caravan or Pawn is lost.

#### Q3b. Preservation (case 3), supporting L1

**Steps:** build a wall, sow a crop, drop a stack, place both fixture Gu and leave the resident inside. Exit, tick for 2 in-game days, re-enter, then save and reload.

**Assertions:**
- Every tracked Thing is unchanged.
- Crop growth has increased, because the map stays loaded under strategy A and ticks at the shared rate (F7).
- Gu records are unchanged.
- The resident is alive and spawned.
- Any incident that fired on the environment map is logged (P0.6).

**Outcomes:**
- **Pass:** all assertions hold.
- **Partial:** a native incident targets the environment and needs a guard, as spring caverns did.
- **Fail:** any loss.

#### Q4. Unloading and restoration (cases 5a and 5b)

**Common precondition:** unloading is refused while any Pawn is on the map. This is a probe policy; a pawn lift is the 5b stretch goal. Gu are exempt from this rule.

**5a. Regenerate from a ledger (strategy B).**

*Use:*
- **Capture:**
  - every building, plant and item as `(def, stuff, cell, rotation, hit points, stack count, quality, plant growth, faction)`;
  - the terrain grid and roof grid as run-length lists;
  - Gu are excluded from the ledger. The existing teardown custody moves manifested Gu to `WorldSite` with `MapParentId` set to the parent.
- **Unload:** `Game.DeinitAndRemoveMap(map, false)` inside the guard token. The parent stays spawned without a map, and the mode becomes `Unloaded`.
- **Restore:**
  - `MapGenerator.GenerateMap` on the same parent, then compare the terrain hash with the stored generation hash;
  - clear the generated Things, then apply terrain, roofs and the ledger with `ThingMaker.MakeThing` and `GenSpawn.Spawn`;
  - recover each Gu with `WorldSiteRecordsAt(map)` and `TryRecoverFromWorldSite(id, revision, map, cell)`.

*Assertions:*
- The generation hash matches.
- Ledger entries match the restored map by category, cell and count.
- Each Gu returns with the same ID and the next custody revision.
- No other map can be removed while the token is active. This is a negative test on a second, unrelated environment.
- Census conservation holds, except for the declared change of Thing identity.

*Fidelity report.* For each category, report lost state: Thing IDs, art and tales, comp state (fuel, power net), bills, zones and storage settings, areas, frames and blueprints, filth, snow, pollution and temperature. Also report unload time, restore time, ledger bytes and live-map bytes in the save.

*Outcomes:*
- **Pass:** buildings, plants, items, terrain and Gu are exact apart from listed secondary state.
- **Partial:** losses exceed secondary state but are bounded and listed.
- **Fail:** non-deterministic regeneration, item or Gu loss or duplication, or a guard leak.

**5b. Lift into the parent (strategy C, Gravship pattern), time-boxed.**

*Use:*
- `DeSpawn(DestroyMode.WillReplace)` for every Thing into the parent's `ThingOwner`, with cell and rotation data;
- terrain and roof dictionaries;
- removal of the emptied map with `DeinitAndRemoveMap`;
- for restore, regenerate the base map at the same seed, apply the stored grids, and call `GenSpawn.Spawn` for each held Thing at its cell.

*Steps:*
1. Lift the map.
2. Save and reload in a fresh process. The Things are deep-saved inside the world object.
3. Restore the map.
4. Save and reload again.
5. Stretch goal: lift a resident Pawn, as `Gravship.pawns` does.

*Assertions:*
- The same `thingIDNumber`, stack count, quality, fuel and plant growth for every held Thing.
- What the registry does with a held Gu manifestation is recorded as observed. Registry files are frozen, so a quarantine is a **finding**, not something to fix.
- Load completes with zero errors.

*Time box:*
- **Duration:** one working day of implementation and native attempts, counted from the first 5b commit.
- **Stop early if:**
  - fixing a failure would need an engine patch beyond the prefixes listed in P1;
  - fixing it would need an edit to a frozen file;
  - a save fails to load twice for different causes.
- **On stopping:** record the furthest stage reached and the blocking error.

A 5b failure is an acceptable result and still informs L2.

*Outcomes:*
- **Pass:** exact identity round trip with Gu intact.
- **Partial:** structures and items succeed, but Gu or Pawns fail, which matches strategy D.
- **Fail:** the stage is not reached within the box, or identity is lost.

#### Q5. Dropped-land continuity (cases 7 and 8)

**Use:**
- **Death detection:** the death watch (P1) treats the owner Pawn as dead when `Dead` is true and it is not discarded (F11).
- **Drop tile:**
  - the death tile when the owner dies on a surface map or in a caravan;
  - the record's anchor tile when the owner dies inside the environment;
  - either tile is normalized with `GenWorldClosest.TryFindClosestPassableTile`.
- **Dropped site:** create one `ImmortalDroppedSite` at the drop tile. Set the mode to `Dropped`, keep the former owner's ID in history, and leave the environment parent on the hidden layer as the content authority.
- **Discovery entry:**
  - a caravan travels to the site;
  - **Enter** calls `CaravanEnterMapUtility.Enter(caravan, envMap, spawnCellGetter)`;
  - if the environment is unloaded, restore it first with the 5a path.
- **Leaving:** `ExitMapAndCreateCaravan(pawns, faction, siteTile, siteTile, PlanetTile.Invalid)`.

**Steps:**
- **7a. Death inside.** Kill the owner inside the environment, with the resident present. The resident exits through the site.
- **7b. Death outside.** Starting from the case 3 save, kill the owner in a caravan.
- **8. Discovery.**
  1. Before discovery, assert the site cannot be entered.
  2. Mark the site discovered with a debug action, or by a caravan arriving at the tile.
  3. The discoverer's caravan enters, picks up the stack, and leaves.
  4. Save and reload after the drop and again after the discovery.

**Assertions:**
- Exactly one dropped site exists.
- The environment's IDs are unchanged.
- The owner's aperture Gu stay in deceased-host custody with the corpse, and the corpse's location is recorded.
- Gu on the environment map are unchanged.
- The census is intact, with the stack moving to the discoverer's caravan.
- A GC pass keeps the corpse and every tracked Pawn.
- Entry by the former owner's ID is no longer required.

**Outcomes:**
- **Pass:** 7a, 7b and 8 all pass.
- **Partial:** only one death location works, or discovery requires the environment to stay loaded.
- **Fail:** the environment, its contents or its Gu are lost, or a second site appears.

#### Q6. Eventual scalability (L4)

See P5.

### P4. Runner profiles

**Profile `ImmortalGate`.** Add it to the `ValidateSet` and add one unit block in `scripts/verify-priority0-live.ps1`. Every stage runs in a fresh process, loads the previous stage's save, and writes a census JSON file. Every launch goes through `%USERPROFILE%\.projectgu\Invoke-NativeLocked.ps1`.

| Stage (`-guimmortal=`) | Cases | Ends by saving |
|---|---|---|
| `associate` | 1, 2 matrix | owner outside |
| `preserve` | 3 setup | resident inside |
| `preserve-reload` | 3, 6; travel out (4) | owner in caravan, en route |
| `travel-reload` | 4, enter from caravan | owner inside |
| `inside-reload` | 4 exit, 6; 5a unload | environment unloaded |
| `unloaded-reload` | 5a restore, 6 | restored |
| `lift` | 5b lift | lifted |
| `lifted-reload` | 5b restore, 6 | restored |
| `death-inside` | 7a | dropped |
| `dropped-reload` | 8, 6 | discovered and entered |
| `final-reload` | 9 | — |
| `death-outside` (branches from the `preserve` save) | 7b, 6 | dropped |

**DLC sets:**
- Iterate on Core.
- Gate evidence uses the canonical environment: `-Expansions royalty,ideology,biotech,anomaly,odyssey`.
- Headless mode is enough for the scripted stages.
- Optional: one rendered pass of entry, exit and discovery through ordinary right-click menus and gizmos, to show the interface is usable. This is evidence, not acceptance.

A failing stage stops its chain. `lift` and `lifted-reload` are allowed to fail without blocking `death-inside`, which then starts from the `unloaded-reload` save.

**Profile `ImmortalGatePerf`.** See P5. Verification tiers are T3 for `ImmortalGate` and T4 for `ImmortalGatePerf`. There is no installation and no owner payload.

### P5. L4 measurement plan

**Harness decision.**
- The M0 harness (`feature/m0-tps-harness`, 742 lines including 181 runner lines) has never run natively and is not on main, so the gate does **not** forward-port it.
- `ImmortalMeasure.cs` uses M0's uncapped method:
  - pause native pacing;
  - call `TickManager.DoSingleTick` in batches of up to 50 ms;
  - wait out a 2,500-tick warmup;
  - time each tick across 5 windows of 2,500 ticks.
- `StageTiming` marks time generation and loading.
- If M0 reaches main first, the per-N saves can also be fed to `-Profile Tps -TpsSourceSave` for comparable numbers.

**Matrix:**
- **Environment counts:** N ∈ {0, 1, 4, 8}.
- **Content tiers:**
  - **Bare:** the map as generated.
  - **Furnished:** 60 buildings, 200 plants and 20 stacks, with no Pawns. Resident Pawns cost what they would in a colony.
- **Map size:** one size, 75×75.
- **One L2 row:** N = 8 with 7 environments unloaded by 5a, plus the same row for 5b if 5b passed.

**Fixture builds.** A `prepare` stage builds each N save once from the same colony.

**Repeats.** Each cell runs in 3 fresh processes, in alternating order, alone on the machine under the native mutex.

**Recorded per process:**
- simulation TPS and the mean, p50, p95, p99 and maximum tick time;
- managed heap and working set;
- `Find.Maps.Count` and address-pool usage;
- save file bytes, with the share taken by environment maps or ledgers estimated by diffing N against N−1;
- generation time per environment (a `Stopwatch` around `GenerateMap` plus the first tick);
- load time;
- 5a and 5b unload and restore times.

**Derived results:**
- Per-environment tick cost Δ, from a linear fit over N, for each tier.
- The **practical ceiling under strategy A**: floor((B − T0) / Δ), where T0 is the N = 0 mean tick time and B is the tick budget, reported for two targets:
  - B = 1000/360 ms (Superfast, the owner's target);
  - B = 1000/180 ms.
- The result is capped by the hard limits: 127 maps in total, and 32 addresses shared with underground levels.
- **What L2 changes:** the tick cost of an unloaded environment, which should be about 0, versus its save cost. Report this as a scalability table.

### P6. Consequences for later systems (design constraints only, not designs)

- **Tribulations.**
  - Native incidents can target an environment only while it is loaded, because the storyteller sees every loaded map (P0.6).
  - An unloaded environment needs tribulations resolved abstractly, or materialized first.
  - The probe records which incidents fired on environment maps.
- **Dao marks.**
  - Dao marks must live in the environment record or ledger, not only in map state, to survive 5a.
  - Any dao-driven terrain must be a saved generator parameter, because 5a regenerates from the seed.
- **Inheritance sites.**
  - These depend on the L3 dropped site and on discovery.
  - Inheritance is an ownership change on the record, by cultivator ID. The environment parent stays the authority and its map does not move.
- **Internal time.**
  - A loaded environment runs at the shared rate (F7).
  - The probe records `lastLoadedTick` and the ticks spent unloaded, so time can later be settled lazily on restore. It implements no time flow.
- **Resource production.**
  - Under strategy A, map-native production works (the `GuSpringResource` pattern).
  - Under B or C, production must be computed at restore from ledger state and elapsed ticks, so the ledger must carry producer state.

### P7. Seamless Pockets (identity unverified)

If the owner supplies a link, review it read-only. Copy no code, and use it only if the licence permits. Examine the following before step 5:

1. **Identity:**
   - author, Workshop ID or repository, licence;
   - supported game versions;
   - whether a 1.7 build exists and what it depends on.
2. **Map type:**
   - a `PocketMapUtility` pocket map (no world tile, F12), or a `MapParent` on a planet layer;
   - how map count and addresses are bounded.
3. **Unload:**
   - whether pockets ever leave the loaded set;
   - if they do, the mechanism: whole-map serialization, a Gravship-style lift, or regeneration;
   - how cross-references to Pawns, factions and world objects survive.
4. **Entry and exit:**
   - building, item or ability;
   - behaviour from caravans and gravships;
   - behaviour when the entrance or source map is lost.
5. **Lifecycle protection:**
   - which native removal paths it patches;
   - world-pawn GC handling (F4);
   - what happens when the mod is removed from a save.
6. **Performance:** measured costs or caps it states, and whether the pockets tick.
7. **Harmony patch list:** for conflicts with the Project GU underground guards and the patches listed in P1.

### P8. Stop point

This design is complete when this section is committed. Implementation, native runs and the results section are a separate, authorized phase.

## Results (Track B phase 2)

The development probe ran on RimWorld 1.7.5028 rev893. Core runs were used for iteration. Gate findings use Royalty, Ideology, Biotech, Anomaly and Odyssey together, with disposable saves and a fresh game process for each stage. The runner writes the case census, stage result, native output and save timings to the local `tests/obj/Priority0-<run>/ImmortalGate` directory. Saves and native output are excluded from Git.

### Cases

| Case | Outcome | Native evidence |
|---|---|---|
| 1. Associate | Pass | `associate` in run `d7512db415674e6bb85d7439b5f5c7ef` created one hidden map parent for the clan elder's cultivator ID and refused a duplicate and a simulated exhausted address pool. Its ID, address and seeded terrain hash matched on the first reload. |
| 2. Enter and exit | Pass | `travel` in the same run executed the 60-tick channel while drafted and undrafted. The exact carried Thing, packed stack and equipment survived. Draft changes and damage interrupted the channel, a downed pawn and non-owner were refused, and an injected post-despawn failure returned the pawn and cargo to the source. |
| 3. Preserve | Pass | `preserve` and `preserve-reload` in run `9b5a69ac82d447d28f455e97ba9069df` retained the wall, steel stack of 23, resident, dormant and wild Gu, and the owner's aperture Gu. Rice grew from 0.070 to 0.307 across 120,000 loaded ticks. The fresh-process census retained the saved placements and values. |
| 4. Travel | Pass | `travel` and `travel-reload` followed a native caravan at least five traversable tiles from home and tracked its companion caravan one tile onward while the owner was inside. `inside-reload` in run `e7c9f65539844c51a7805588a43d78a5` rejoined the moved caravan, and `death-inside` loaded that save with both members. The fixture also proved entry and exit from a new settlement, missing-anchor fallback to a surface caravan, and sole-member refusal before mutation. |
| 5. Unload and restore | Partial | 5a passed for the ledger fixture. 5b preserved the native holder and its contents through a fresh load and immediate restoration. It failed the strict exact-identity criterion after the restored map was saved and reloaded, when native compression recreated four Things. See the per-category results below. |
| 6. Persist | Pass | Separate native processes loaded the save after map entry, entry from a travelling caravan, rejoining the moved caravan, and both death branches. The census independently checked the saved unloaded ledger and native holder, then checked the restored map against the documented compression rule. |
| 7. Death transfer | Pass | `death-inside` and `final-reload` in run `05c0f6b19e0c4c2f98a69147aa196339`, and `death-outside` and `outside-reload` in run `f7838f0e05db43a891245753cd272ba0`, produced exactly one fixed site at the surface tile in separate branches from the same live-owner save. The original environment, contents, owner corpse, and all three Gu records survived. The owner's aperture Gu was in `DeceasedAperture` custody, and the resident successfully exited the inside-death branch to the surface tile. |
| 8. Discovery | Pass | `dropped-reload` refused premature entry, used the caravan discovery option, admitted the companion and returned them to the surface with the original 23-steel stack. `final-reload` found the stack in the same companion's inventory. |
| 9. Integrity | Pass | Checkpoints and explicit world-pawn GC conserved the fixture pawns, tracked Things and three Gu records without introducing quarantine or unresolved custody. The census distinguishes a caravan's physical custody from the world-pawn index that deep-saves its members. It rejected an earlier re-entry implementation that saved a caravan member's reference without that member's native record. Ledger reconstruction and native compression changed the specific Thing IDs described below. |

### Unload and retention fidelity

**5a passed for the fixture.** `unload` and `unloaded-reload` in run `f7838f0e05db43a891245753cd272ba0` proved occupied-map refusal, protection of a second environment under a map-specific removal guard, and restoration from 912 Thing rows and 515 terrain and roof runs. The seeded terrain hash matched. Both environment Gu passed through `WorldSite` and returned with their original individual IDs and one further custody revision each. Unload took 56.2 ms and restore took 327.6 ms. The ledger save was 6,366,909 bytes and the restored save was 6,416,769 bytes.

**5b failed the exact-identity criterion and demonstrated a bounded native-holder path.** In runs `1c92f3ad3b654a0cae0196f75cfebc07` and `d245828689224e9f9a55987a3b3fd7d9`, all 914 held Things retained ID, Def, cell, rotation, stack count, quality, growth and fuel through a fresh-process holder reload and immediate respawn. The campfire retained 7 fuel, the revolver remained Excellent, and the rice retained growth 0.3074855. The subsequent ordinary map save and load recreated four compressible Things in their original cells. No plant growth changed in that pass. Unload took 101.6 ms and restore took 427.1 ms. The holder save was 6,455,538 bytes and the restored save was 6,420,056 bytes. The mechanism uses the native Thing hold and respawn pattern inspired by Odyssey. No gravship launch is required for this probe.

The normal 5b path used `WorldSite` for the two environment Gu. A separate diagnostic directly held one dormant Gu in the parent. It retained the same native ID and custody revision across a fresh process, with observed form and custody both `OtherHolder`, no unresolved cause and no quarantine. The diagnostic ended while that Gu was held. It did not test direct-holder restoration, active wild Gu in the holder, or pawn retention.

The timed holder variant uncovered a separate blocker. In all-DLC run `55bf5d62b5c5473596b8a65cc9705cc1`, `perf-lifted-8-1` reached `WorldObject.DoTick` → `ThingOwner.DoTick` → `Plant.TickLong` → `GridsUtility.IsPolluted`. The plant lacked a map, and the native pollution query threw. The holder row was stopped and its timings were excluded. The runner retains this negative reproduction as an opt-in through `PROJECTGU_IMMORTAL_PERF_LIFT=1`.

| State | 5a ledger regeneration | 5b native holder and ledger grids |
|---|---|---|
| Terrain and roof | Regenerated terrain matched the initial hash. The stored current surface terrain and roof were reapplied cell by cell. Terrain layers, snow, pollution, fog and filth are outside the ledger. | Used the same regeneration and grid path. Retaining Things alone does not preserve these grids or layers. |
| Inhabitants | The loaded path retained a resident. The unload refused ordinary pawns, including animals under the same precondition. The fixture resident was moved to the surface before unload. | The same precondition applied. No resident pawn or animal was lifted, and population health, needs and reproduction were not simulated while unloaded. |
| Crops and plants | Def, cell, hit points and growth were carried forward. The loaded rice growth measurement is separate. | Native plants retained identity and their sampled growth through the brief lift. A timed run exposed a native plant tick that requires a map. Holders with ordinary plant ticking enabled cannot serve as dormant storage as tested. |
| Ecology and Gu | The ledger stored ordinary plants and resource Things. The two environment Gu held stable individual IDs through `WorldSite`, with new native projections after recovery. Ecological regeneration, population dynamics and habitat continuity remain unmeasured. | Ordinary ecological Things used the holder. The verified Gu round trip used `WorldSite`. Direct retention of one dormant Gu was separately demonstrated through the holder save and reload. |
| Structures and items | Def, stuff, position, rotation, hit points, quantity, quality and faction were restored under new Thing IDs. Art, tales, bills, power networks, arbitrary component state and stockpile settings are outside the ledger. Fuel was recorded for comparison and was not restored from ledger rows. | Native Thing fields survived the holder and immediate respawn. The later map reload changed the IDs of four compressible Things. Power networks and other map-level relationships require separate reconstruction. |
| Environment state | Environment ID, owner history, hidden world parent, address and seed survived. The map was a new native instance. Areas, zones, temperature history, unfinished work and map-component state were not captured. | The holder preserved native Thing data with the same persistent environment record. Map-level systems, cross-Thing links and external references require their own coverage. |

### Outcome levels

| Level | Outcome | Scope |
|---|---|---|
| L1. Functional persistence | Pass | Association, channel transfer, time spent away, caravan access and fresh-process custody passed on a loaded environment. |
| L2. Unload and restore | Partial | Guarded unloading, a scoped ledger restore and native Thing retention work for pawn-free fixtures. Full inhabited or exact-identity map restoration remains open. |
| L3. Dropped-land continuity | Pass | Both death branches and discovery, entry and exit by another pawn passed with fresh-process continuity. |
| L4. Multi-environment scalability | Partial | The 27 bare, furnished and ledger samples quantify tested costs at up to eight environments. The tick data do not establish a stable per-map slope or a practical ceiling. The native-holder stress row failed. |

### Scaling measurements

All five DLCs were enabled. The 75×75 map matrix used three fresh processes per cell, alternating the order. After 2,500 warmup ticks each process timed 12,500 ticks in five windows. These uncapped rates describe tick work in the headless fixture. The table uses the average of the three process means for mean tick time and derived TPS, the median of the three process values for percentiles, memory and load time, and the largest observed tick for max. Generation is the median of the generations through each count, with the first native tick included. Save sizes are from the prepared saves.

The nine valid samples from `55bf5d62b5c5473596b8a65cc9705cc1` were combined with the 18 from `2a8836fed264471da2907dbe9ca4b2a3`. SHA-256 matched all nine prepared saves between campaigns. Raw `immortal-perf-*.json` and `timing-*.json` are under the respective local `tests/obj/Priority0-<run>/ImmortalGatePerf` directories. The runner could not independently validate system sleep events. Each row passed the native error check, except for the separately excluded holder stress row.

| Fixture | Environments | Maps / addresses | TPS | Mean ms | p50 / p95 / p99 ms | Max ms | Heap / working set MiB | Save MiB | Load s | Generate ms |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Bare | 0 | 1 / 0 | 1,421 | 0.704 | 0.439 / 1.788 / 2.929 | 74.386 | 610 / 1,137 | 9.32 | 5.48 | — |
| Bare | 1 | 2 / 1 | 1,499 | 0.667 | 0.425 / 1.763 / 2.843 | 35.101 | 616 / 1,152 | 9.36 | 5.72 | 601.4 |
| Bare | 4 | 5 / 4 | 1,381 | 0.724 | 0.475 / 1.863 / 2.991 | 38.990 | 663 / 1,219 | 9.43 | 5.93 | 175.2 |
| Bare | 8 | 9 / 8 | 1,644 | 0.608 | 0.413 / 1.558 / 2.500 | 102.802 | 715 / 1,311 | 9.53 | 5.94 | 113.8 |
| Furnished | 0 | 1 / 0 | 1,523 | 0.657 | 0.501 / 1.748 / 2.720 | 29.067 | 605 / 1,135 | 9.03 | 5.21 | — |
| Furnished | 1 | 2 / 1 | 1,559 | 0.641 | 0.378 / 1.722 / 2.841 | 40.730 | 613 / 1,154 | 9.16 | 5.24 | 576.7 |
| Furnished | 4 | 5 / 4 | 1,389 | 0.720 | 0.444 / 1.927 / 3.066 | 59.327 | 665 / 1,226 | 9.50 | 5.59 | 208.9 |
| Furnished | 8 | 9 / 8 | 1,515 | 0.660 | 0.430 / 1.820 / 2.684 | 57.648 | 710 / 1,311 | 9.95 | 5.72 | 145.4 |
| Ledger, 1 loaded | 8 | 2 / 8 | 1,447 | 0.691 | 0.435 / 1.855 / 3.313 | 30.077 | 621 / 1,163 | 10.04 | 5.88 | 145.4 |

- **Tick cost and ceiling.** The fitted mean slopes were −0.00916 ms per bare environment and +0.00255 ms per furnished environment. The observed repeat variation exceeded the fitted effect. The bare slope yields no positive estimate. For furnished maps, the unconstrained formula gives 833 at 360 TPS and 1,924 at 180 TPS. Both clip to 32 at the hard limits of 127 maps and 32 addresses in the otherwise empty shared pool. Neither target has a defensible empirical ceiling from this matrix. Every tested mean fit within both budgets, with individual ticks above each budget.
- **Cost of keeping an idle map loaded.** Eight bare maps used 105 MiB more managed heap and 174 MiB more process working set than the zero-map addition baseline. Save growth across counts fitted about 27,355 bytes per bare map and 120,112 bytes per furnished map. The furnished baseline came from reloading the same initial colony and writing a fresh save, so save increments are compared within each tier.
- **Effect of unloading.** Seven furnished maps moved into the ledger lowered the median managed heap by 89 MiB and the working set by 148 MiB against eight furnished maps loaded. The ledger used 89,184 more save bytes overall, or about 12.4 KiB per converted map. Unloading the seven fixture maps took 6.1–38.9 ms each in prepare. The ledger row ran 15,000 ticks per repeat without a native error. The tick data did not resolve a savings estimate for an unloaded map.

### Demonstrated platform feasibility

- Cultivator identity can bind an independent native map. Location changes on the surface need not change the land or invalidate its access route.
- A fixed surface site can preserve access to the same loaded environment after the owner's death and admit a new visitor.
- A pawn-free environment can leave the loaded map set while its persistent parent and census remain available. Gu can be abstracted as individual `WorldSite` records and rematerialized with the same IDs.

### Experimental limitations

- The headless fixtures used a controlled climate and disabled ordinary storyteller incidents. They establish custody and simulation in the exercised paths. They leave UI, raids, quests and broader climate behavior open.
- A reset to a normal native map save applies RimWorld's own compression rules after lift. Arbitrary map components, network state and inhabitant lifecycles need dedicated preservation.
- The ledger and holder round trips crossed process boundaries with zero elapsed unloaded ticks. They provide no longitudinal measurement of ecology or crop progression while unloaded.

### Scalable production architecture

- Keeping an idle map loaded retains native map behavior and exact fixture continuity. Its measured bare-map cost is the baseline for a loaded-dormant candidate. An idle fixture still runs native map ticks. Selective tick omission and its correctness were outside the probe.
- Native holders retain rich object state through a save but need grid and map-state reconstruction. The plant tick failure means native retention also needs a verified dormancy rule per held type. Normal map compression limits lasting native identity for some Things.
- A hybrid of authoritative abstract records and materialized maps has evidence for the environment record, terrain and roof, a bounded contents ledger and Gu custody. It still needs explicit authority and progression rules for inhabitants, plant growth, ecology and environment-specific systems across materialization boundaries.

### Unresolved engineering questions

- Which resident pawns and animals must stay native, and which world custody and progression contracts can safely cover them while the map is absent?
- Which construction, power, storage, zone, incident and resource states require full fidelity, and which can be reconstructed from an authoritative ledger?
- How should persistent references distinguish ordinary compressible Things from objects whose identity remains significant after save and reload?
- What native types can stay in an unloaded holder safely, and which need abstract state because their ticks require a live map?
- How should populated dormant lands advance needs, crop growth and ecological resources, and what should happen when a simulation or restoration fails partway?

**Recommendation.** Go for a bounded first playable slice on the verified loaded path, labelled experimental. Keep the scope to the proved ownership, access and continuity behaviors while production unload and scaling are evaluated.
