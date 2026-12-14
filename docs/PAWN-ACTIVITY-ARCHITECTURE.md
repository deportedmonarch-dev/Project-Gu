# Pawn activity and work-type policy

Status: **ratified with amendments by the owner on 2026-12-13** (decisions PA-1 to PA-9 in the [decision register](DECISIONS.md#pawn-activity-architecture)). The principles apply immediately to design and code review. **Nothing here is implemented.** Each implementation listed in [§0.3](#03-separate-implementation-decisions) needs its own assignment.

This was research and design for Assignment 2 of [S21](DECISIONS.md#strategy-and-process), specified by `ARCH-QA01-PLAN.md` Assignment A (A1–A5) and the owner brief of 2026-12-13. Claude prepared it on `research/pawn-activity-architecture`, from `main` @ `31f1006` (research checkpoint `a48c5e8`).

**How to read this document.**

- [§0](#0-owner-ratification-2026-12-13) records what the owner ratified and is authoritative.
- Sections 1–11 preserve the original research. Where the ratification changed a recommendation, the text is kept and an **Amended** note follows it.
- [§2](#2-verified-current-state) and [§6.1](#61-the-problem-precisely) are verified current state and engine behaviour. Everything else is design.
- [§12](#12-remaining-technical-uncertainties) lists what is still unverified.

---

## 0. Owner ratification (2026-12-13)

### 0.1 Decisions

| ID | Ratified | Effect |
|---|---|---|
| PA-1 | With amendment | Keep the three Project GU work types, with their identities and order. This is a **temporary stability policy, not a permanent cap**. New work types may be introduced when demonstrated gameplay needs independent player-controlled priorities. Any addition, removal or reorder needs owner approval and migration verification. *Qualification gates decide who **can** do an activity; work priorities decide what the player **wants** a pawn to prioritize.* Prefer native types where appropriate, but not at the cost of meaningful specialization. Future candidates (not approved): Gu Husbandry, Gu Refinement, Wisdom Path Deduction. Autonomous feeding starts in native Handling. |
| PA-2 | Yes | Six activity classes. One activity may have several legitimate execution modes. The register is a living design reference, not a list of implementation assignments. |
| PA-3 | With amendment | Six independent dimensions; narrow read-only predicates with understandable reasons; mutable qualifications never disable work types or erase priorities. Added principles: path attainment is **not** a generic experience bar raised by every job. Knowledge, literacy, teaching, inheritance comprehension and attainment progression each need their own gameplay deliberation. Rank requirements are set **per activity** from canon and gameplay; there is no universal rule against handling Gu above one's rank. Reuse native skills where suitable without collapsing cultivation concepts into them. Progression: Education stays a conceptual reference only (no dependency, no reuse). |
| PA-4 | Direction approved; implementation is a separate bounded assignment | Layout record plus one-shot, name-keyed restoration of **all** work types, with native serialization kept authoritative and no second priority system. Design corrections required before implementation: see [§6.5](#65-ratification-corrections-required-before-implementation). `VERIFICATION-TIERS.md` is amended narrowly for this one-shot repair only. A focused proposal and estimate come before mobilization. |
| PA-5 | Yes | Project GU decides physical possibility and capability. Society Core decides permission, authority, obligations and responsibilities, and owns the future duty framework. Native RimWorld selects, schedules, reserves, paths and executes. There are no competing high-priority selectors, and duties are never enforced by changing work priorities. Socially prohibited acts stay physically possible where appropriate. Project GU builds no competing institutional management system. |
| PA-6 | With amendment | Every **autonomous temporary** cross-map journey has an explicit completion or return policy, owned by the dispatching activity. Temporary visits are distinct from permanent relocation and established residence: a resident of a blessed land, grotto heaven or underground settlement is not returned just because an activity ends. Origin and destination are recorded where needed for active temporary journeys. There is no global sweeper. This applies to the spirit spring now. |
| PA-7 (U4) | Direction approved | A dedicated **Cultivate schedule assignment**, distinct from the Cultivate work priority, gives time for personal development. Native meditation scheduling is the reference. The schedule supplies time, not motivation. It is introduced together with meaningful cultivation gameplay, not as a placeholder. Persistence and missing-Def behaviour must be verified first. |
| PA-8 (U5) | Yes | Support both personal refinement actions and suitable bill-based refinement. Preserve existing individual interactions. Distinguish refining an existing Gu to establish allegiance from creating, advancing or combining Gu by recipe. Complex refinement may need other execution models. |
| PA-9 (U7) | Yes, bounded | One T2 native proof of qualification gating with player-facing reasons, **when a suitable gameplay consumer is introduced**. There is no standalone speculative framework. |

U1 is resolved by PA-1, U2 by PA-1 (native Handling first), U3 by PA-4 (all types), and U6 by PA-5 (Society Core owns duties).

### 0.2 Amendments to the original report

- §1 item 1, §5 and §9 PA-1: "freeze"/"permanent set" becomes a temporary stability policy. New types are possible when gameplay justifies them.
- §3.1: the rank example "a refinement rank ≤ own rank" is only an example; rank rules are set per activity. Training remains a side effect of doing; attainment is not.
- §4: row 6 (refinement) takes both execution modes (PA-8). Rows 9–11 need their own gameplay deliberation. Row 2 and the personal-pursuit note point to the Cultivate schedule (PA-7).
- §6.3: three design corrections ([§6.5](#65-ratification-corrections-required-before-implementation)). The scoped fallback is rejected.
- §8: rule 5 is rewritten for residence (PA-6).
- §9 and §10: replaced by the ratified rows and resolutions above. The original text stays for the record.

### 0.3 Separate implementation decisions

Ratification authorizes design and documentation only. Each of these needs its own owner-authorized assignment:

- general work-priority layout restoration (PA-4);
- the personal Cultivate schedule (PA-7);
- expanded refinement production (PA-8);
- persistent knowledge, training and attainment systems (PA-3, P2);
- Society Core institutional duties (PA-5).

New WorkTypeDefs are not authorized. Ordinary gameplay development continues meanwhile.

---

**Method and evidence classes.** Everything below is **static analysis**. There were no native runs, builds or tests.

- **Engine:** text search of the decompiled reference `C:\RimWorldRef\1.7.5028-rev893` (Assembly-CSharp SHA-256 `2C732907…6919`, per its `SOURCE.txt`). References give file and member only. No decompiled source is reproduced.
- **Project GU:** this branch's `Defs/` and `Source/`.
- **Society Core:** the installed copy, see [§2.2](#22-society-core-verified-on-disk).
- **Progression: Education:** principles only, from the plan's earlier static review. It has no licence, so nothing was reused (D4).

---

## 1. Summary of recommendations

1. **Work types: freeze at three.** Keep today's `GU_GuHunting`, `GU_Cultivation` and `GU_UndergroundHauling`, in their current order, and add no further Project GU WorkTypeDefs without an owner decision. New activities go into **native work types** (or the three existing ones). Eligibility comes from **qualification gates** on WorkGivers, never from new types. This is option (a) of [§5](#5-work-type-policy) with the gating discipline of option (c).
   > **Amended (PA-1):** a temporary stability policy, not a permanent cap. New types are allowed when demonstrated gameplay needs independent priorities, with owner approval and migration verification.
2. **Six activity classes.** Only *ordinary work* and *individual jobs* belong in the Work tab. *Personal pursuits*, *institutional duties*, *forced actions* and *exceptional events* use other native hosts: schedules and think-tree givers, lord jobs and rituals, ordered jobs, and incidents and conditions. See [§4](#4-activity-register).
3. **Qualifications: one read-only predicate per activity.** It reads six separate dimensions ([§3](#3-qualifications)). Never express a *mutable* qualification as a *disabled work type*, because native code zeroes the priority and it is lost ([§2.3](#23-native-facts-that-constrain-the-design)).
4. **Save compatibility: a work-type layout record.** One game-level list of `WorkTypeDef` names in index order, written on save. On load, each pawn's raw saved priority list is remapped **by name** when the recorded layout differs from the current one. This handles insertion, removal, reordering and DLC toggles together. It acts once per load and never overrides priorities continuously. It supersedes the 5B one-slot special case after one transitional save. It changes save shape, so it is **T3**, and it reverses the VERIFICATION-TIERS line "do not attempt a general priority serialization layer". That needs an owner decision. See [§6](#6-save-compatibility).
5. **Authority:** Project GU says *can*, Society Core says *may or must*, native RimWorld *chooses and executes*. There is exactly one job selector, native `JobGiver_Work` and the think tree. See [§7](#7-authority-boundaries).
6. **Cross-map work is a round trip.** It has an explicit return leg and return conditions, owned by whatever sent the pawn. See [§8](#8-lessons-from-spring-play).

---

## 2. Verified current state

### 2.1 Project GU activity hosts today

| Def / class | Work type | Kind | Notes |
|---|---|---|---|
| `GU_ScoutAndCapture` → `WorkGiver_GuHunter` (`Hunting/WorkGiver_GuHunter.cs`) | `GU_GuHunting` | Project GU type | Needs Moving and Manipulation |
| `GU_DoSpringBills` → `WorkGiver_GuNourishSpring : WorkGiver_DoBill` (`Springs/GuSpringCultivation.cs`) | `GU_Cultivation` | Project GU type | Bill on `GU_SpiritSpring`. Eligibility via `Bill_GuSpringNourishment.IsCultivatorColonist` |
| `GU_PassageHaul` → `WorkGiver_GuPassageHaul.NonScanJob` → `GuPassageHauling.Plan` | `GU_UndergroundHauling` | Project GU type | A cross-map round trip with a planned return (see [§8](#8-lessons-from-spring-play)) |
| `GU_DoBillsGuHunting` (`WorkGiver_DoBill`) | `Crafting` | native type | Hunting workbench bills |
| `GU_DeployLure` | `Hauling` | native type | |
| `GU_HarvestManagedGu` | `PlantCutting` | native type | Managed spring harvest |
| `GU_GatherSeeds` | `PlantCutting` | native type | |
| Feeding (`GuSustenance.TryOrderFeed`), mortal refinement (`GuApertureActions`, `GU_RefineMortalGu`), awakening, aperture nourishment and Moonlight retention | none | ordered jobs and comp gizmos | Player-ordered; not in the Work tab |

Load order puts the three Project GU types **after** Core and all DLC types and **before** types from later mods. Biotech's `Childcare` sits mid-list among the DLC types, so toggling Biotech shifts every later type, including ours.

### 2.2 Society Core (verified on disk)

- **Install checked:** `…\RimWorld\Mods\SocietyCore`, `packageId Society.Core`, supported version 1.7. Checked 2026-12-13.
- **How I checked:**
  1. Listed every XML file. There are five: `About/About.xml`, `LoadFolders.xml`, `Defs/Associations.xml`, `Defs/ReserveFixture.xml` and `Patches/ReserveJobSlot.xml`.
  2. Searched them for `WorkTypeDef` and `WorkGiverDef`: **no hits**.
  3. Byte-searched both assemblies for type-name strings:
     - `Society.Core.dll` (SHA-256 prefix `b5a174f4a0a77fce`) contains none.
     - `Society.RimWorld.dll` (`90c08f0c9dd93df1`) contains `WorkTypeDef`, `WorkTypeDefOf`, `WorkGiverDef`, `WorkGiver_Scanner` and `PawnDuty` once each. These are type *references* (the assembly consumes the native types). XML is the only way to declare a Def, and there are no such Defs.
- **Conclusion: Society Core defines no WorkTypeDefs or WorkGiverDefs.** Re-check on each Society Core update with the same three steps.
- **Its behaviour hooks:**
  - A single think-tree insertion: `Society.RimWorld.ReserveJobGiver`, appended into `Humanlike` at the `Humanlike_PostMain` subtree tag.
  - Job drivers `CleanRestSpotDriver`, `VisitOfferDriver` and `OfferHaulDriver`.
  - Groups and associations: `FormGroup`, `UpdateMemberships`, `HandleMissingAuthority` and the `Society_Meeting` GatheringDef.
- **What it lacks:** I found no role, office, duty or obligation *system* in the shipped strings, only membership and authority plumbing. Institutional duties therefore have **no Society Core host yet**. The register marks them "Society Core, future".

### 2.3 Native facts that constrain the design

| Fact | Engine reference | Consequence |
|---|---|---|
| Priorities are a positional `DefMap<WorkTypeDef,int>`. On load it only pads or trims the end. | `Verse/DefMap.ExposeData`, `RimWorld/Pawn_WorkSettings.priorities` | Any insertion, removal or reorder of a type shifts all later values. |
| On `PostLoadInit`, every type currently disabled for the pawn is set to 0, *at the already-shifted positions*. | `Pawn_WorkSettings.ExposeData` (PostLoadInit branch) → `Pawn.GetDisabledWorkTypes` → `Disable` → `SetPriority(w,0)` | This destroys a neighbour's real value before any mod hook can see the list. The original values survive only in the raw save XML ([S17](DECISIONS.md#strategy-and-process)). Appending types does not avoid it, because *other* mods and DLCs still insert before later types. |
| Whenever disabled types change at runtime, the same zeroing runs. | `Pawn_WorkSettings.Notify_DisabledWorkTypesChanged` | Making a type disabled from *mutable* state (rank, knowledge) silently erases the player's priority each time eligibility flickers. |
| Game components load **after** world and maps. | `Verse/Game.ExposeData` (`world`, `maps`, …, `components` last) | A game-level record is not yet loaded while pawns' work settings load. Raw lists must be captured first and remapped later (in `LoadedGame`), as the 5B code already does. |
| WorkGiver selection gates. | `JobGiver_Work.PawnCanUseWorkGiver`: `WorkTagIsDisabled`, `WorkTypeIsDisabled`, `ShouldSkip`, `MissingRequiredCapacity`, `canBeDoneByMechs`; then `HasJobOnThing`/`JobOnThing` per target | Per-pawn qualification can be enforced without new types (see [§3.2](#32-native-gating-hooks-a1)). |
| The Work tab flags a type as incapable only if **every** giver in it misses a `requiredCapacities` entry. | `PawnColumnWorker_WorkPriority.IsIncapableOfWholeWorkType`, `WidgetsWork.TipForPawnWorker` | Filtering by `ShouldSkip` or `HasJobOnThing` is **invisible** in the Work tab: "enabled but never does it". |

---

## 3. Qualifications

### 3.1 Six dimensions, kept separate (P1)

| Dimension | Meaning | Changes by | Current data | Typical gate |
|---|---|---|---|---|
| **Personal knowledge** | Knows *how*: a recipe, a refinement method, a deduction, a path text | Reading, teaching, deduction, inheritance | Not implemented (P2 deferred). Colony research exists (`RequireManualStudy`). | "May attempt" |
| **Practical training** | Has *done* it: proficiency built by repetition | Doing the activity and supervised practice | Not implemented | Success chance, speed, failure severity |
| **Path attainment** | Comprehension of a Dao path: the Great Dao and marks | Insight events, deductions, breakthroughs | Not implemented | Access to path-specific jobs and quality caps |
| **Cultivation rank** | Aperture rank and stage | Cultivation, breakthroughs, tribulations | `GuCultivatorRecord` (rank stage, aptitude) | Hard floors (e.g. a refinement rank ≤ own rank) |
| **Physical and Gu capability** | Body capacities; equipped or aperture Gu; essence available | Health, Gu custody, essence | Native capacities; aperture state | "Can physically do it now" |
| **Institutional authority** | Permission or obligation from clan, sect or academy | Society Core membership and authority | Society Core groups (no duties yet); C1, C2 | "May do it here" and "must do it" |

**Knowing how is not mastery.** Knowledge unlocks an *attempt*. Training sets *how well*. Attainment and rank set *ceilings*. Capability is checked *at execution*. Authority decides *whether it is allowed or expected*. A gate should name exactly one or two of these, never a blended "skill level".

> **Amended (PA-3):** rank requirements are defined per activity from canon and gameplay. The table's "refinement rank ≤ own rank" is an example, not a universal rule. Path attainment is not a generic experience bar raised by every completed job. Knowledge, literacy, teaching, inheritance comprehension and attainment progression each need their own gameplay deliberation. Native skills may be reused where suitable, without collapsing cultivation concepts into them.

**Data rule (for the future, when a consumer exists, per P2):** Project GU stores knowledge, training and attainment compactly on the cultivator record or a sidecar keyed by actor. Only non-default entries are stored, as defName → small int. Everything is read through one predicate per activity, `GuQualification.Check(pawn, activity, out reason)`, which returns a reason string for UI. This is the Education principle "attainment as pawn data read through one predicate", using our own substrate instead of traits.

### 3.2 Native gating hooks (A1)

| Hook | Engine member | Behaviour | Cost | Work-tab readability |
|---|---|---|---|---|
| Separate WorkTypeDef | `WorkTypeDef`, `Pawn.GetDisabledWorkTypes` | Own column and own priority | **Save-layout churn** for everyone. A disabled type is zeroed ([§2.3](#23-native-facts-that-constrain-the-design)). | Best: an explicit column with a tooltip reason. |
| `WorkGiverDef.requiredCapacities` | `WorkGiver.MissingRequiredCapacity` | Static body-capacity gate | Free | Visible only if *all* givers in the type fail (`IsIncapableOfWholeWorkType`). |
| `WorkGiver.ShouldSkip(pawn)` | `JobGiver_Work.PawnCanUseWorkGiver` | Per-pawn early out, called once per scan | Cheapest dynamic gate (one predicate per pawn per scan) | **Invisible**: enabled but never does it. |
| `HasJobOnThing` / `JobOnThing` + `JobFailReason.Is` | `WorkGiver_Scanner` | Per-target gate (e.g. Gu rank vs pawn rank) | Per target scanned. Keep the predicate O(1). | Invisible in the tab. The reason **shows in the right-click float menu** for forced jobs. |
| Bill restrictions | `Bill.PawnAllowedToStartAnew`: `pawnRestriction`, `allowedSkillRange`, `SlavesOnly`, `MechsOnly` | Player-set per bill | Free, native UI | Visible on the bill. Player-driven, not a qualification. |
| `RecipeDef.requiredGiverWorkType` | `WorkGiver_DoBill` (bill skipped unless the giver's type matches) | Routes one recipe to one work type on a shared bench | Free | Clear: the recipe belongs to a column. |
| Ritual roles | `RitualRole.AppliesToPawn(…, out reason)`, `LordJob_Ritual`, `Precept_Ritual` (Ideology) | Per-role eligibility with a reason in the assignment dialog | Ideology content. Lord-job state is saved while the ritual runs. | Excellent: an explicit role dialog. |
| Lord jobs (non-ritual) | `LordJob_VoluntarilyJoinable`, `LordJob_Joinable_Party` | Gathering or duty with its own toils, pre-empting work | Moderate. Saved while active. | Visible as a gathering or duty. |
| Think-tree giver | `ThinkNode_*` inserted by patch, like Society Core's `ReserveJobGiver` | Self-directed jobs outside the Work tab | Per think pass. **Must be cheap and rate-limited.** | Invisible unless surfaced. Suits personal pursuits. |

**Readability mitigation for gated givers.** Pick one and apply it consistently:

1. A **Work-tab tooltip addition**: a postfix on `WidgetsWork.TipForPawnWorker` appending "Not qualified for: refine rank 2 Gu (needs rank 2)". Read-only and cheap; it runs only on hover.
2. A "**Qualified for**" line in the aperture or inspect tab.
3. A `JobFailReason` for every rejection, so right-click explains it.

Avoid hooks that disable the work type.

---

## 4. Activity register

**Classes.**

- **ordinary work:** colony chores any suitable pawn may do; native priority scheduling.
- **individual job:** like ordinary work, but needs a personal qualification; gated inside a work type.
- **personal pursuit:** self-directed improvement driven by the pawn's own state; scheduled time, not the Work tab.
- **institutional duty:** an obligation assigned by an institution; Society Core decides who, and native executes.
- **forced action:** a player-ordered or system-imposed act that bypasses work priorities.
- **exceptional event:** an incident or condition that seizes pawns and the map.

**Columns.** Columns follow A2. *Save shape* is what a future implementation would add.

| # | Activity | Class | Who performs it | Eligibility source | Native host | Frequency and cost | Player observation and control | Save-shape implications |
|---|---|---|---|---|---|---|---|---|
| 1 | Mortal cultivation support (spring nourishment, essence practice) | individual job | Awakened cultivators | Rank (aperture present), capability (essence) | `GU_Cultivation` (exists), bill on the spring | Frequent; short bills | Cultivate column; spring bills | None new (exists) |
| 2 | Immortal cultivation | personal pursuit | Immortal-rank cultivators | Rank and attainment | Schedule block plus think-tree giver; blessed-land map | Rare, long | Assignment schedule; aperture tab progress | A progress value per cultivator (sparse) |
| 3 | Gu hunting and capture | individual job | Hunters with capture means | Capability (capture Gu, capacities); knowledge of species (future) | `GU_GuHunting` (exists); lures in Hauling | Periodic; travel cost | Hunting zone, Gu Hunting column | None new |
| 4 | Gu feeding | ordinary work (automatic) or forced action (manual) | Any colonist; furniture self-feeds | Capability; institutional custody (C1, C2 `IGuAccessPolicy`) | **Handling** (proposed) for automatic feeding; ordered job today | Frequent and cheap; must be event-driven, not scanned | Feeding furniture; Handling column | None beyond existing sustenance state |
| 5 | Gu propagation and spring stewardship (harvest, retention) | ordinary work | Any colonist | Capability | `PlantCutting` (harvest exists), Growing | Periodic | Spring gizmos; native columns | Existing spring state |
| 6 | Mortal refinement | individual job **or** forced action | Cultivators | Knowledge of the recipe, rank ≥ Gu rank, training sets the success rate | Today an ordered aperture action. Future: `Crafting` bill on a refinement station via `requiredGiverWorkType` and a `ShouldSkip`/`HasJobOnThing` gate | Occasional; consumes materials and Gu | Bills (pawn restriction), aperture actions | Training counters (sparse) |
| 7 | Immortal refinement | exceptional event (or forced action) | Immortals | Rank, attainment, knowledge | Lord job or ritual at a site; possibly a site-level operation | Rare; high stakes | Explicit start dialog | Operation record while active only |
| 8 | Wisdom Path deductions | individual job | Wisdom-path cultivators | Path attainment, knowledge inputs | **Research** (native) with a gated giver or a `ResearchProjectDef` prerequisite (as `RequireManualStudy` does) | Occasional; long | Research tab and Research column | Deduced knowledge entries (sparse) |
| 9 | Knowledge acquisition (study of texts and inheritances) | personal pursuit | Any literate pawn; cultivators for path texts | Knowledge prerequisites | Native reading (`readingPolicyDatabase`, 1.5+ books) or research; schedule-driven | Occasional | Reading policy; schedule | Knowledge entries |
| 10 | Practical training | personal pursuit (solo) or institutional duty (supervised) | Learners, mentors | Knowledge (must know how first) | Training happens *as a side effect of doing* rows 1, 3 and 6, plus supervised sessions via a lord job | Continuous, cheap if incremented on job completion | Aperture-tab proficiency | Training counters |
| 11 | Understanding the Great Dao; path attainment | personal pursuit / exceptional event (insight) | Cultivators | Attainment, rank | Meditation-like schedule block (think-tree giver); insight as an incident | Rare | Aperture tab; letters | Attainment per path (sparse) |
| 12 | Academy instruction and mentoring | institutional duty | Teachers and students designated by the institution | Authority (Society Core) plus the teacher's knowledge and training | `LordJob_VoluntarilyJoinable`-style class session (Education principle; no reuse); Biotech `Childcare` for children only | Scheduled, bounded group | Institution UI (Society Core) and schedule | Session record while active; outcomes go to training and knowledge |
| 13 | Clan and sect responsibilities (guard, patrol, tithe, service) | institutional duty | Members | Society Core authority and obligation | Society Core decides **who and when**; execution through native work types or lord jobs | Periodic | Society Core UI | Society Core's own data, none in Project GU |
| 14 | Desolate beast breeding and husbandry | ordinary work / individual job | Handlers; tamers of desolate beasts need a qualification | Capability and rank (a beast's rank vs the handler's) | **Handling** (native) with a `HasJobOnThing` rank gate | Periodic | Handling column; animal tab | Native animal data; beast records per ecology design |
| 15 | Spiritual vegetation and resources | ordinary work | Growers and cutters | Capability; knowledge for rare plants | Growing / PlantCutting (as the plant framework does now) | Frequent | Native zones | None new |
| 16 | Blessed lands | (location) ordinary work + personal pursuit | Owner and residents | Rank (immortal), authority | Its own map: native work types run there; cultivation per row 2 | Varies; map-level simulation cost (S11, S14) | Map; site gizmos | Site state (existing feasibility design) |
| 17 | Grotto heavens | (location) as blessed lands | Immortals and dependants | Rank, authority | As 16 | As 16 | As 16 | As 16 |
| 18 | Ascension and tribulation | exceptional event + forced action | The ascending cultivator and helpers | Rank, attainment | Incident/`GameCondition` plus a lord job for helpers | Rare, high stakes | Letter and a start choice | Active-event record only |
| 19 | Recovery (backlash, injuries, essence exhaustion) | forced action (native need) | Affected pawn | Health | Native bed rest and medical work; hediffs | As needed | Native health tab | Hediffs (native) |
| 20 | Independent-map travel and transport | ordinary work (round trip) | Haulers | Capability; passage access | `GU_UndergroundHauling` (exists); native caravans and transporters for world travel | Periodic | Passage gizmos | Existing passage-haul state |
| 21 | Commerce | ordinary work / forced action | Traders | Social skill; institutional authority | Native trade (`Pawn_TraderTracker`, comms console, caravans) | Occasional | Native trade dialog | None new |
| 22 | Institutional management (offices, stores, ledgers) | institutional duty | Office holders | Society Core authority | Society Core; execution via native work (hauling, research, warden) | Periodic | Society Core UI | Society Core data |

**Register observations.**

- Only rows 1, 3, 4, 5, 6, 8, 14, 15, 20 and 21 enter the Work tab. Each fits an existing Project GU type or a native type (Handling, Crafting, Research, Growing, PlantCutting, Hauling). **No row requires a fourth Project GU work type.**
- Every personal-pursuit row needs *time*, not a priority. The native schedule already expresses time. A "Cultivation" schedule block (a `TimeAssignmentDef`) is the natural future host. Unlike work priorities, schedules are saved as 24 Def references by name (`Pawn_TimetableTracker.ExposeData`, `times`), so adding a block does not shift saves. Removal behaviour is still to be checked (U4).
- Training (row 10) is best as a side effect of completing jobs: event-driven, with no scanning.

> **Amended (PA-2, PA-7, PA-8):** the register is a living design reference, not a set of implementation assignments, and an activity may have several execution modes. Row 6 supports both personal refinement and bill-based refinement; allegiance refinement differs from creating, advancing or combining Gu. The personal-pursuit host is a dedicated Cultivate schedule assignment, distinct from the Cultivate work priority, introduced only with meaningful cultivation gameplay. Rows 9–11 require their own gameplay deliberation.

---

## 5. Work-type policy

| Criterion | (a) Retain the three current types | (b) Small fixed set of broader cultivation types (e.g. Cultivate, Gu Husbandry, Hunting) | (c) Native types only, with qualification gating |
|---|---|---|---|
| Player readability | Good. Three self-explanatory columns. Gated jobs in native columns need the tooltip mitigation. | Good, with one more GU column. "Gu Husbandry" is clearer than feeding under Handling. | Weakest. Cultivation hides in native columns, and "enabled but never does it" is widespread. |
| Micromanagement | Low | Low | Lowest column count, but more surprise |
| Save churn | **None now.** Future churn only if the owner later approves a change. | **One more layout change** (adds Gu Husbandry; possibly a rename or retirement of `GU_UndergroundHauling`). Needs migration and T3. | **Removes three types**: the largest churn. Every later type shifts, and current Cultivate and Hunting choices must be mapped onto native types. |
| Society Core coexistence | Neutral (Society Core has no types) | Neutral | Neutral |
| Third-party work-tab mods | Unchanged | One more column to handle | Fewer columns |
| Cost | None | Migration code plus T3 | Migration plus gating plus UI |
| Fit to register | All Work-tab rows fit | All fit; feeding gets its own home | All fit, but Cultivate (row 1) loses its identity |

**Recommendation: (a) with the qualification discipline of (c).**

- Treat the three types as the *permanent* Project GU set, order included.
- Route new Work-tab activities to native types plus gates (feeding → Handling, deductions → Research, refinement → Crafting via `requiredGiverWorkType`).
- Revisit only if playtests show Handling-hosted feeding is unreadable. That would be the trigger for (b)'s Gu Husbandry, and the layout record ([§6](#6-save-compatibility)) would make it safe.
- `GU_UndergroundHauling` is the weakest of the three, since it is arguably native Hauling. Removing it is still churn with no player benefit, so keep it.

> **Amended (PA-1):** "permanent" is replaced by "temporary stability policy". Do not sacrifice meaningful specialization merely to minimize Work-tab columns. Gu Husbandry, Gu Refinement and Wisdom Path Deduction are candidates for future deliberation, not approved types.

**Design rule for gating (all options).** Use `ShouldSkip` for pawn-level qualification and `HasJobOnThing` for target-level comparisons such as rank. Give a `JobFailReason` on every rejection. **Never** make a work type disabled from mutable attainment, because `Notify_DisabledWorkTypesChanged` zeroes the player's priority. Reserve `GetDisabledWorkTypes` for permanent facts, like a native backstory.

---

## 6. Save compatibility

### 6.1 The problem, precisely

A save stores each pawn's priorities as a list indexed by the *saving* session's WorkTypeDef order. On load:

1. `DefMap.ExposeData` reads the list against the *current* order, padding or trimming the end.
2. `PostLoadInit` disables (zeroes) currently disabled types at those misaligned positions.
3. Only after that can a mod's `LoadedGame` run.

Two consequences follow:

- Repairs cannot work from the in-memory list. Information is already lost, which is the S17 lesson. They must work from the **raw XML list captured during `LoadingVars`**, which the 5B `DetectMissingSlot` prefix already does.
- Without knowing the *saving* layout, a shift is ambiguous. One missing entry might be our insertion, a DLC removal plus a mod addition, or a reorder. That is why the 5B code supports exactly one case and declares simultaneous changes unsupported.

### 6.2 Candidates

| Candidate | What it records | Coverage | Ambiguity | Risk and cost |
|---|---|---|---|---|
| **S. Status quo** (5B one-slot fix plus documentation) | Nothing | Only the known `GU_Cultivation` insertion | Count heuristics; misfires if another mod also changed | Zero. Each future GU type change needs bespoke code. |
| **L1. Name-keyed per-pawn ledger** (plan A4.1) | Per pawn, defName → value (non-default only) | Any change after the first ledger save | Ledger vs positional disagreement | One dictionary per colonist per save (~25 strings each); duplicates data native already saves. Could **fight work-tab mods** if applied continuously. |
| **L2. Scoped ledger** (GU types only) plus a shift detector that warns | Per pawn, GU types only | Our three types; others only warned | Detection only | Leaves *other* mods' types shifted, and our insertion caused those shifts |
| **R. Layout record** (recommended) | **One** game-level ordered list of WorkTypeDef names at save time | Any insertion, removal, reorder or DLC toggle, all simultaneously, for every type | None, as long as a record exists in the save | One list per save (~25 to 60 strings). Transient raw-list capture per pawn at load. |

### 6.3 Recommendation: R, the layout record with a one-shot by-name remap

**Save side.**

- A Project GU game component writes `guWorkTypeLayout`, a list of `WorkTypeDef.defName` in `index` order, every save. This is a new Scribe key; the name is proposed.
- Nothing is written per pawn. The positional list native already saves *is* the per-pawn data. The record makes it interpretable.

**Load side.**

1. **Capture.** Generalize the existing `Pawn_WorkSettings.ExposeData` prefix: during `LoadingVars`, copy every initialized pawn's raw `priorities/vals/li` integers into a transient map. This costs a few hundred ints per colony and nothing after load. The game-level record is not loaded yet (components load last, [§2.3](#23-native-facts-that-constrain-the-design)), so capture is unconditional and cheap.
2. **Decide**, in `LoadedGame`:
   - No record (a legacy save): hand over to the existing 5B one-slot migration unchanged. This is the transitional path.
   - Record equal to the current layout: discard the captures. This is the common case and costs nothing.
   - Otherwise, a layout change: proceed to remapping.
3. **Remap**, once per pawn. For each current type whose defName appears in the record, set its priority to the raw value at the recorded index. Types absent from the record keep native's value (0, or what native initialization chose for a new type). Recorded types absent now are dropped. Then reapply `Disable` for currently disabled types. This repeats native's `PostLoadInit` rule on correct positions.
4. **Clear** the captures (as `GuCultivationWorkLoad.End` does), and write the new record on the next save. A second load is then a no-op, so nothing shifts twice.

**Scope.**

- *Detection* is global: the layout record is game-wide.
- *Repair* restores every type **by the identity the player saved**. This is deliberate. A Project GU insertion shifts *other* mods' values, so a GU-only repair (L2) would leave damage we caused.
- Repair writes only values the player had and only on a detected layout change. It does not touch types the record does not know, and it never runs again in that session.
- A **scoped fallback** for owner choice: repair GU types plus types positioned after the first GU type (the ones our insertion can shift), and warn for the rest. *(Rejected by PA-4: repair all types.)*

**Ambiguity detection and warnings.**

- A legacy save whose raw count differs from `DefCount` by anything other than the 5B case: one `Log.Warning` listing the count delta, plus a one-line in-game message suggesting the player check the Work tab. No repair.
- A record containing duplicate or unknown names (a corrupted record): warn and skip the remap. *(Corrected by PA-4: unknown names are expected after a legitimate mod or DLC removal; see §6.5.)*
- Each warning appears once per load, not per pawn.

**Work-tab and work-priority mods.**

- This design avoids conflict because it (i) does not replace serialization and (ii) runs once at `LoadedGame`, never continuously.
- Mods that keep their own priority store, such as hour-based work-tab mods, typically key by Def reference or patch `Get`/`SetPriority`. Our one-shot `SetPriority` writes go through the native setter. Whether a given mod then re-reads correctly is **unverified**; none is installed or inspected here. That belongs in QA-01's observational tier, not as a guarantee.
- A mod that itself repairs by name would compute the same values; the remap is idempotent.

**Simultaneous mod-list changes.**

- With a record present, these are handled: DLC toggles, removals and later-mod additions in the same upgrade.
- They remain unsupported only for saves *without* a record, i.e. the transitional first load of a pre-record save. After one save on the new build, the limitation disappears.
- If Project GU itself is removed and the game saved, the record is lost with our component. Re-adding GU then behaves like a legacy save, so warn.

**Why not L1.** It provides the same coverage with per-pawn storage, and it creates a second source of truth that can disagree with native data and with work-tab mods. R needs one list and has one source of truth: native's own list plus how to read it.

**Policy conflict to resolve.** `docs/VERIFICATION-TIERS.md` currently says "do not attempt a general priority serialization layer". R is *not* a serialization layer: native serialization is untouched, and it adds one sidecar list and a one-shot remap. It is still more general than "correct a known insertion inside the one-time migration only". Adopting R requires the owner to amend that line (proposed row PA-4).

### 6.4 T3 verification design (for when R is implemented)

All runs use disposable copies, the canonical five-DLC list plus Society Core unless stated, and **fresh-process reload** for every "reload".

| # | Case | Setup | Pass criteria |
|---|---|---|---|
| V1 | Generated upgrade, no record | A fixture save from the previous build. Later types, including the test mod's `GU_FixtureLaterModWork`, get distinctive values (1–4 and disabled). | Identical to the 5B migration result; one save writes the record; reload is unchanged. |
| V2 | Genuine previous-build save | A real save written by `31f1006` under the canonical list | As V1, plus priorities checked per pawn for every type |
| V3 | DLC toggle | Save with record; disable Biotech (removes `Childcare` mid-list); load; save; re-enable; load | Every surviving type keeps its value through both transitions; `Childcare` returns at native default; no double shift on reload |
| V4 | Later-mod stand-in insertion and removal | Add or remove the fixture mod's work type before GU and after GU | Values follow names in all four positions |
| V5 | Simultaneous change | DLC toggle plus later-mod addition plus a GU type insertion (a test-only def) in one upgrade | All values follow names |
| V6 | Disabled-type safety | A pawn with backstory-disabled types adjacent to shifted positions (the S17 scenario) | The neighbour's value is preserved; disabled types are 0 |
| V7 | No-change fast path | Save and load with an identical layout | No remap, no warnings; load-time cost measured (capture overhead with ~50 colonists and the world-pawn count logged) |
| V8 | Legacy ambiguous | A legacy save with a two-type shift | Single warning; no repair; no exception |
| V9 | Checkbox mode | `useWorkPriorities` off before save, on after load | Backing values are preserved (as `GuPassageHauling.InitializeSavedWorkPriorities` already respects) |

Evidence to keep: per-pawn before and after priority dumps by defName (a debug action), the engine log, and save SHA-256s, all outside Git.

> **Amended (PA-4):** keep V1–V9, extended by V10–V14 in §6.5. Add representative third-party priority-mod observations.

### 6.5 Ratification corrections required before implementation

1. **Removed versus invalid names.** A recorded name with no current Def is normal after a legitimate mod or DLC removal. It is dropped silently, or with a single informational log line, and does not invalidate the layout. Only a structurally unreliable record skips the remap with a warning: duplicates, empty or malformed entries, or a count that disagrees with the captured raw list.
2. **New-type initialization.** A type absent from the record is genuinely new to this save. Native positional loading may already have given it an unrelated historical value, so do not keep that value. Initialize it deterministically. The candidate policy is to repeat native's new-pawn default for that type: `WorkTypeDef.alwaysStartActive`, or the default priority from `Pawn_WorkSettings.EnableAndInitialize`, subject to disabled types. That candidate must be confirmed against the engine before implementation.
3. **Legacy migration.** The 5B one-slot migration stays for its supported scenario. A save written after migration carries the record, so the record's presence is the "already migrated" marker, and a second migration is impossible. Saves without a record and without the supported 5B pattern get a concise warning only. Never guess a historical layout.
4. **Compatibility.** Investigate load ordering relative to third-party work-tab and priority mods, and record observations; do not claim universal compatibility. Repair runs only on a detected layout change and never continuously.
5. **Scope.** This is a bounded assignment. Prepare a focused proposal with an estimate before mobilization. It is not a foundation campaign.

| # | Added case | Pass criteria |
|---|---|---|
| V10 | Mod or DLC removed with the record present | Surviving types keep their values; the removed name is dropped without invalidating the layout |
| V11 | Malformed record (duplicate or empty entries, count mismatch) | Single warning; no remap; no exception |
| V12 | Genuinely new type inserted mid-list | It receives the deterministic initial value, not a neighbour's historical value |
| V13 | Legacy save migrated by 5B, saved, reloaded twice | Migration runs exactly once; later loads are no-ops |
| V14 | Representative third-party priority mod (observational) | Before and after priorities recorded by Def identity; behaviour noted, not guaranteed |

---

## 7. Authority boundaries

| Owner | Owns | Does **not** |
|---|---|---|
| **Project GU** | Cultivation mechanics. Physical and Gu capability: aperture, rank, essence, Gu custody (C1). Knowledge, training and attainment data (P1). Qualification predicates and their reason strings. Gu-specific WorkGivers and JobDrivers inside native types. | Choose jobs for pawns outside native selection. Decide social permission or obligation. Add think-tree overrides that pre-empt work for non-emergency reasons. |
| **Society Core** | Social authority, membership, obligations and institutions. Who *may* use a clan Gu (through the C2 `IGuAccessPolicy` seam). Who is *obliged* to a duty and when. Institutional UI. | Define capability. Run its own job selector for ordinary work. (Its `ReserveJobGiver` at `Humanlike_PostMain` runs only after main work, which is compatible.) |
| **Native RimWorld** | Job selection (`JobGiver_Work`, think tree, schedules), reservations, pathing and execution, the Work tab, bills, rituals and lord jobs. | n/a |

**Rules that prevent fights over behaviour.**

1. **One selector.** All recurring work enters through native `JobGiver_Work` via WorkGivers. Duties enter through lord jobs or schedules. Neither Project GU nor Society Core adds a competing high-priority think node for ordinary activity.
2. **Gates compose by AND, read-only.** A gated giver asks Project GU "can?" and Society Core "may?". Neither writes the other's state in the check.
3. **Duty is expressed as time or a lord, not priority overrides.** An obligation that must happen uses a lord job or schedule block, never `SetPriority` from code.
4. **Permission is not possibility** (C1). Unauthorized acts remain physically possible when the player orders them, with social consequences handled by Society Core.

---

## 8. Lessons from spring play

**Observation (owner).** Pawns travel underground for spring work but do not return to the surface on their own. The cause is being investigated in Assignment 1 on `trackA/spring-completion`. This note does not diagnose it.

**What the code structure implies (static).**

- Native `JobGiver_Work` and `WorkGiver_Scanner` work on `pawn.Map`. A pawn on the underground map sees only that map's work. Nothing native says "my home is elsewhere".
- Passage hauling (`GuPassageHauling.Plan` and `PlanAt`) works because it is a **planned round trip**: travel, pack and store on the surface are separate jobs owned by one planner with a bound worker and cooldowns. Spring nourishment is an ordinary bill on the spring's map with no equivalent return leg.

**Generalized rules for cross-map activities** (blessed lands, grotto heavens, independent sites, future world travel).

1. **Whoever sends a pawn owns the return.** Every activity that moves a pawn to another map declares a return leg at dispatch, as passage hauling does. Player-ordered trips are exempt: the player owns those.
2. **Return conditions are explicit**, checked cheaply and event-driven where possible:
   - the activity is complete or no longer has work;
   - a *need* threshold that the destination map cannot satisfy (food, rest, recreation, medical);
   - the schedule leaves the block that justified the trip;
   - danger;
   - a duty ends.
3. **Duty versus need.**
   - A **need** (eat, sleep, medical) always outranks a work-driven stay. If the destination can satisfy it, the pawn may stay; if not, return.
   - A **duty** (institutional, lord-job) may hold a pawn across needs only within the lord job's own toils and limits, as native lords do. It must have an end condition.
4. **Home is data, not inference.** A cross-map activity records the pawn's origin map or site at dispatch. It is transient, saved only while the trip is active, and it gives the return leg a definite target.
5. **No standing residence by accident.** A pawn left on a non-home map with no active activity, duty or player order should be returned by the dispatching system's idle check, not by a global sweeper.

> **Amended (PA-6):** return rules apply to **autonomous temporary journeys** only. Each journey records its origin and destination where needed, while it is active. Residents and permanent relocations are not returned when an activity ends. That covers a pawn living in a blessed land, grotto heaven or underground settlement, and a player-directed stay. Return conditions also cover medical needs, emergencies, route availability and player intervention.
>
> **Spring outcome (Assignment 1, unratified implementation, 2026-12-13):** the cause was confirmed. Native think-tree and work selection consider only the pawn's current map. `trackA/spring-completion` adds dispatch work givers and a return fallback after local needs and work. Its owner-authorized final corrections replace native-node class replacement with a non-intrusive fallback and restrict return to temporary visits.

These rules belong to rows 2, 16, 17 and 20 of the register. Assignment 1's findings should confirm or correct rule 1 before any blessed-land work.

---

## 9. Originally proposed DECISIONS rows (superseded by §0.1)

| ID | Status | Decision |
|---|---|---|
| PA-1 | PROPOSED (ratified, see §0.1) | Project GU's work types are frozen at `GU_GuHunting`, `GU_Cultivation` and `GU_UndergroundHauling`, in their current order. Any addition, removal or reorder needs an owner decision and T3. New Work-tab activities go to native types (Handling, Crafting, Research, Growing, PlantCutting, Hauling) behind qualification gates. |
| PA-2 | PROPOSED (ratified, see §0.1) | Activities are classified as ordinary work, individual job, personal pursuit, institutional duty, forced action or exceptional event. Only the first two use the Work tab. The register in `docs/PAWN-ACTIVITY-ARCHITECTURE.md` is checked at the start of each gameplay assignment. |
| PA-3 | PROPOSED (ratified, see §0.1) | Qualifications are six separate dimensions (knowledge, training, attainment, rank, capability, authority), read through one predicate per activity with a reason string. Mutable qualifications never disable a work type. Gated givers must surface their reason (tooltip or `JobFailReason`). Data is added only with a consumer (P2 unchanged). |
| PA-4 | PROPOSED (ratified, see §0.1) | Adopt a game-level work-type layout record plus a one-shot by-name remap of raw saved priorities on detected layout change. It is T3 and supersedes the 5B one-slot migration after a transitional save. Amend the VERIFICATION-TIERS "no general priority layer" line accordingly. Implementation is a separate assignment. |
| PA-5 | PROPOSED (ratified, see §0.1) | Authority split: Project GU *can*, Society Core *may or must*, native *chooses and executes*. There is one job selector. Duties are expressed through lord jobs or schedules, never through code-set priorities. |
| PA-6 | PROPOSED (ratified, see §0.1) | Cross-map activities are round trips. The dispatcher records the origin and owns the return leg, with explicit completion, need, schedule, danger and duty-end conditions. |

---

## 10. Originally unresolved owner decisions (resolved in §0.1)

- **U1. Work-type policy:** confirm (a)+gating (PA-1), or choose (b) now, adding Gu Husbandry while the layout record makes it safe.
- **U2. Feeding host:** native Handling (recommended) or a future Gu Husbandry column.
- **U3. Save remap scope:** repair all types by name (recommended), or GU types plus later types with warnings for the rest.
- **U4. Schedule host for personal pursuits:** a Project GU `TimeAssignmentDef` ("Cultivate" block) is the cleanest host. Schedules are saved per hour as Def references by name (`Pawn_TimetableTracker.ExposeData`), so insertion is safe. What happens to those hours when the mod is removed (a null Def) has not been traced. Approve the block as a host, or keep personal pursuits gizmo-driven.
- **U5. Mortal refinement:** keep it as an ordered aperture action (forced action), or also offer a bill-hosted individual job.
- **U6. Institutional duties:** wait for Society Core to provide a duty or obligation model (none exists today), or prototype a Project GU-side duty only when a concrete gameplay consumer exists.
- **U7. Optional proof:** whether to authorize one small native proof of a `ShouldSkip` gate plus the tooltip mitigation (T2), after Assignment 1.

## 11. Limitations of this pass

- Static analysis only. No hook behaviour was executed.
- Work-tab and work-priority mods were not installed or inspected. Compatibility claims about them are reasoning, not evidence.
- Schedule persistence was checked only to the point of name-keyed storage. Mod-removal behaviour was not traced (U4).
- The spring return cause is left to Assignment 1.
- Society Core was inspected by file listing and byte search, not by decompiling its assemblies. That suffices for "defines no WorkTypeDefs" but does not exhaustively describe its behaviour.

## 12. Remaining technical uncertainties

| Area | Uncertainty | Resolve by |
|---|---|---|
| PA-4 new-type initialization | The exact native default for a type new to an existing pawn (`alwaysStartActive`, `EnableAndInitialize`, disabled handling) | Engine text search plus V12, in the PA-4 proposal |
| PA-4 load ordering | Whether third-party priority mods read or write priorities before `LoadedGame` | Observational V14 with one or two representative mods |
| PA-4 legacy marker | That every 5B-migrated save written on the new build carries the record (none written before the record existed) | Code review plus V13 |
| PA-7 schedule persistence | Behaviour of saved schedule hours when the Cultivate `TimeAssignmentDef` is missing (mod removed) | Engine trace plus a fresh-process load without Project GU, before implementation |
| PA-7 reference | How native meditation scheduling (Royalty) selects jobs during its block | Engine text search when the schedule is designed |
| PA-9 readability | Which reason surface (tooltip, inspect line, `JobFailReason`) players notice | The T2 proof, when a consumer exists |
| PA-6 residence | A reliable, explainable criterion for "resident" versus "temporary visitor" on independent maps | Spring final corrections (first instance); later blessed-land design |
| Society Core | Its future duty and obligation model; current inspection was file listing and byte search only | Society Core releases; re-check with the §2.2 method |
| Work-tab mods | Not installed or inspected | QA-01 observational tier |
