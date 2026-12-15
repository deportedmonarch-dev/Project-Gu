# 18. Initial immortal slice plan

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED for owner and ChatGPT review. Production implementation, native campaigns, worker mobilization, installation, push and merge remain unauthorized.** Estimates are speculative and are not commitments.

Inputs:
- the owner's decisions [IM1–IM9](../../DECISIONS.md#immortal-cultivation-initial-slice-ratification) (2026-12-14), which supersede conflicting parts of the [delivery plan](05-IMMORTAL-DELIVERY-PLAN.md);
- the accepted [feasibility gate](../../IMMORTAL-FEASIBILITY-GATE.md#results-track-b-phase-2) (S14);
- [RFC-0006](../../RFC-0006-PERSISTENT-IMMORTAL-ENVIRONMENTS.md);
- the Chunk 6 [plan](16-CHUNK-6-IMPLEMENTATION-PLAN.md).

Companion documents: the [content catalog](19-IMMORTAL-CONTENT-CATALOG.md) and the [shared interfaces](20-SHARED-INTERFACES.md).

## 18.1 What the initial slice must contain

Every item is ratified. None may be removed without an explicit owner decision.

| # | Requirement | Source |
|---|---|---|
| S1 | Ascension as a process: preparation (safely abandonable), mortal aperture destruction (point of no return), qi gathering, balancing, aperture formation; Rank 5 Peak prerequisite | IM1, IM2 |
| S2 | Human qi from personal foundation; heaven and earth qi from the site; balanced qi sets the grade (low, medium, high); capability-driven, observable, no reflex inputs, no token consumables | IM1 |
| S3 | Consequences: abandon safely before commitment; after it, injury, permanent cultivation loss or death by circumstance and stage; success may cost injuries, Gu or land damage; no terminal success roll | IM2 |
| S4 | Ascension calamity and tribulation: physically manifested, at least one combat-type and one environmental-type threat, allies can help, lasting consequences, state survives save and load | IM8 |
| S5 | Dao mark representation where marks are gained, with an initial consumer where practical | IM8 |
| S6 | Persistent, individually owned environment whose identity and ownership are independent of map loading; three representation states (loaded, persistent unloaded, abstract) distinguished | IM3, IM9 |
| S7 | Loaded-land allowance: configurable, default two; never caps the immortal population; warnings before commitment; never deletes | IM3 |
| S8 | Per-aperture time ratio; hybrid accounting; immortal essence generation and one physical production process accelerated with inputs accounted; no duplicate production; time benefit kept while the owner is outside | IM4 |
| S9 | Immortal essence: initial grant, renewable generation (grade, condition, internal time), at least one meaningful consumer | IM5 |
| S10 | One functional physical resource industry with harvesting, storage and transport | IM5 |
| S11 | Gu migration: held refined Gu keep identity, allegiance, vital relationships, feeding and nourishment state and properties; held, stored and ecological Gu distinguished; no duplication, reset or advancement | IM7 |
| S12 | Carried, entrance and placed states; remote viewing; opening and closing entrances; placement into the world; owner entry through placement; retraction of the whole environment; admission controls; native-style hauling; no instant absorption of hostiles; never inside and outside at once; safe return; interrupted-operation safety | IM9 |
| S13 | Dropped-land continuity: death inside or outside; everything preserved; ownership transition; external location; context-sensitive discovery; others can enter and leave | IM6 |

## 18.2 Reconciliation with the feasibility evidence

Evidence from the [gate results](../../IMMORTAL-FEASIBILITY-GATE.md#results-track-b-phase-2) (all five DLCs, fresh processes, disposable saves).

| Requirement | Evidence | Status |
|---|---|---|
| Owned persistent environment (S6) | Case 1 (association, duplicate refusal, seeded hash), cases 3 and 6 (preservation across fresh processes) | **Proven on the loaded path** |
| Identity independent of map loading (S6) | 5a ledger restore kept the record, address and seed, and Gu returned with their IDs; pawn-free only | **Partly proven** (pawn-free fixture) |
| Persistent unloaded state for a developed, inhabited land (S6) | L2 partial: inhabited and exact-identity restoration open; a plant tick without a map crashed (`IsPolluted`); compression recreated four Things | **Not proven.** Research R2, R3, R6. |
| Abstract environment (S6, S7) | Not built. Strategy B (generate from saved parameters) is supported by the seeded hash match. | **Unproven but low risk** for a never-visited land |
| Two loaded lands (S7) | L4: up to eight bare or furnished maps measured; mean tick within budget; no stable per-map slope | **Supported for bare and furnished lands.** Populated, producing lands not measured (R1). |
| Remote viewing (S12) | Not tested | Low risk for loaded maps; the abstract state needs a panel |
| Entrances, placement, owner entry (S12) | Case 2: channel entry and exit, refusals, injected failure returned the pawn; case 7: a fixed surface site linked to the same environment | **Mechanisms proven separately.** A living owner's placement and entry through a physical entrance are new combinations. |
| Retraction (S12) | Not tested. The map stays on its hidden address; the external site is withdrawn and the owner returns outside in one transaction (18.3.1). | Low to medium risk; pawns at the entrance need rules |
| Hauling through entrances (S10, S12) | Underground passage hauling (`GU_UndergroundHauling`) and case 8 (a companion carried 23 steel out) | **Pattern proven** for underground levels |
| Never inside and outside at once (S12) | Case 2 failure injection; case 4 caravan tracking while the owner was inside | **Proven for channel transfer** |
| Death inside and outside (S13) | Case 7: one fixed site in both branches; contents, corpse and Gu preserved; `DeceasedAperture` custody; case 8 discovery and visitor entry | **Proven on the loaded path** |
| Death of an unloaded or abstract land's owner (S13) | Not tested | Record-level; depends on S6 |
| Internal time accounting (S8) | Not implemented; the probe records `lastLoadedTick` (P6) | **Design only.** Accounting is in mod code, not native ticks. |
| Accelerated production with inputs (S8, S10) | `GuSpringResource` produces on loaded maps | **Pattern proven**; acceleration is new |
| Calamities and tribulations (S4) | Not probed. Native incidents reach loaded maps only (P0.6); the ascension happens on a loaded surface map. | Feasible with native incidents and conditions; event persistence is new |
| Gu migration (S11) | The probe kept the owner's aperture Gu in custody across entry, travel and death | **Partly proven.** A real mortal-to-immortal container change is new (RFC-0005 §8). |
| Mid-ascension save (S1, S4) | Not tested | New; durable process (interface I4) |

**Reading.** The loaded path proven in S14 carries ownership, entry, persistence, travel and death continuity. What is genuinely new falls into three groups:
- **new gameplay** on top of the proven path: ascension, calamities, time accounting, production and placement rules;
- **representations the evidence does not yet support:** unloading developed, inhabited lands, and exact identity after restoration;
- **measurement:** populated, producing lands.

## 18.3 Unresolved engineering problems

These are technical; the owner should not have to decide them. Each has an approach and a research link.

| # | Problem | Approach in the slice | Research |
|---|---|---|---|
| E1 | **Unloading a developed, inhabited land** without losing pawns, plants, map systems or identity (L2 partial) | Not required by the slice. Lands created beyond the allowance start **abstract** and materialize from their seed **plus their ledger** when a slot is free (18.3.2). A loaded, inhabited land is not unloaded in the slice, so occupied slots do not free themselves. | R2, R3, R6 |
| E2 | **Map-free time and production accounting** that never double-counts with native ticks | Accelerated processes are **mod-owned**, not native, and accrue `outside elapsed × ratio` against a per-process watermark, settled on events (entry, harvest, inspection, owner death) and by a bounded periodic pass. Native crops and pawns run at 1× and are a documented limitation. | R5 |
| E3 | **Single-location invariant** for every pawn across carried and placed states and open entrances | One transfer transaction per crossing, with an idempotent key (RFC-0006 §4.4). **The owner ordinarily stays outside a carried aperture**; owner entry requires placement, and retraction returns the owner outside (18.3.1, review R2). Other authorized pawns may cross an entrance opened on a carried aperture. A census assertion runs after every operation. | — |
| E4 | **Placement as a world object independent of the map.** The map stays on the hidden environment address layer; placement creates or removes an external site or entrance Thing that links to it. | Reuse the case 7 fixed-site mechanism for a living owner | — |
| E5 | **Durable multi-phase ascension** with calamity pawns and conditions on the map, saved mid-phase | The Chunk 6 durable session (I4) extended with phases; calamity state saved with the process; spawned threats tagged with the operation ID | — |
| E6 | **Gu custody across ascension:** mortal aperture → immortal aperture (held), plus stored and ecological Gu on the land | New container kind `ImmortalAperture` and environment containment (RFC-0006 §6); one coordinated, conserving operation; losses only through explicit events | — |
| E7 | **Hostile pawns and entrances:** no instant absorption | Entrances admit only by policy; hostiles enter only by physically passing an open entrance; downed captives are carried in by hauling, like prisoners | — |
| E8 | **The allowance never deletes.** A request beyond it is refused before commitment, with an explanation, or the land starts abstract (18.3.2). | Preview and warning in ascension preparation | R1 |
| E9 | **Performance of populated, producing lands** at the default of two | Measure before raising the default | R1 |
| E10 | **Abstract environments at scale** (off-map immortals, 100–1,000 records) | Records are event-scheduled with no per-tick work; a domain benchmark | R4 |
| E11 | **Exact identity after map save and load** (compression recreated four Things) | References use environment-level IDs and Gu records, not compressible Thing IDs | R6 |

### 18.3.1 Environment properties (review R2)

Five properties are **independent**. No one of them is derived from another:

| Property | Values | Changed by |
|---|---|---|
| Identity and ownership | One environment record, one owner (or none after death) | Ascension creates it; death transfers it |
| Placement | **Carried** (inside its owner) or **placed** (a world site) | Placement and retraction only |
| Entrance openness | Closed, or open at a stated location | Opening and closing; an entrance on a carried aperture opens at the owner's side for authorized transfers |
| Physical location of each pawn | Exactly one map or world position | Transfer transactions only |
| Representation | Loaded map, persistent unloaded, or abstract | The loading controller; never by gameplay state changes |

Rules:
- **Ordinary owner entry requires placement.** While the aperture is carried, the owner remains outside. An opened entrance lets authorized pawns and goods cross, but not the owner.
- **Retraction** is one conserving transaction. It ends placement, returns the owner and any pawns the owner chooses to bring to valid outside positions, closes every entrance, and keeps the whole environment: terrain, buildings, inhabitants, items, Gu, Dao marks and time state. Pawns left inside stay inside the environment. A pawn is never inside and outside at once.
- **Feasibility mechanisms** are reused (transfer transactions, failure injection, fixed sites, caravan tracking). The probe's gameplay semantics are not: it entered by channel from anywhere, and that rule is **not** adopted.

### 18.3.2 Loaded-land allowance and materialization (review R3)

- The allowance stays **two**, configurable and experimental. It never limits the number of immortals in the world.
- **An abstract environment** is a record: identity, owner, grade, ratio, ledger, development state (an inventory of resources and structures it has been credited with), Dao marks and the seed. It has no map.
- **Materializing** an abstract environment generates its map from the seed **and then applies its ledger and development state**, so accrued resources, production and anything credited to it appear on the map. Materializing never resets a ledger.
- **When every loaded slot is occupied,** an abstract environment stays abstract. Its owner can view it (panel), and its accounting continues (18.3.3). Entering it, placing it or hauling from it is refused with an explanation until a slot is free. The slice provides **no automatic way to free a slot**: unloading an inhabited land is unsolved (E1). A slot becomes free only when an environment that has never held pawns is unloaded (research R2), or when the player raises the experimental setting with a warning.
- **A developed environment is never deleted or regenerated** to enforce the allowance. If a materialization would conflict with an existing developed map, it is refused.
- The ascension preview warns before commitment when the new land would have to start abstract and what that means for entry.

### 18.3.3 Internal-time settlement (review R5)

Each accelerated process keeps a **watermark**: the outside game tick up to which it is settled, together with the accrued but not yet delivered output.

| Event | Rule |
|---|---|
| Time ratio changes (grade, condition, upgrade) | Settle up to the change at the **old** ratio, then continue at the new one. A ratio never applies to time before its change, so acceleration is never retroactive. |
| Production rate, inputs or condition change | Settle first, then apply the change. Inputs are consumed only for the settled period, in proportion. If inputs run out, output stops at that point and is not owed later. |
| Representation changes (loaded, unloaded, abstract) | Settle before the change. While loaded, a process produces **either** natively **or** by settlement, never both: each process declares which, and the other path is disabled for it. |
| Ownership changes (death, transfer) | Settle to the moment of death at the old owner's state; output accrues to the environment, not the dead owner. |
| Save and load | The watermark, accrued output and the ratio history since the last settlement are saved. An interrupted transition (crash between settle and apply) is resolved on load by the transfer journal: settle again idempotently, then apply once. |
| Long gaps | Settlement is closed-form or capped per update; a gap of years costs a bounded amount of work. |
| Output storage full | Output beyond storage is recorded as lost at settlement, explicitly, not accrued indefinitely. |

Settling twice at the same tick adds nothing. Every settlement is logged in the environment ledger.

## 18.4 Gameplay decisions still open

**Decided 2026-12-14 ([S30](../../DECISIONS.md#master-cultivation-consolidated-ratification)):** G1–G10 below are ratified as recorded in the decision register; the recommendations column is historical, and the register wins where they differ.

These are the owner's. Each has a recommendation; the plan proceeds with the recommendation until told otherwise.

| # | Question | Needed by | Recommendation |
|---|---|---|---|
| G1 | What separates low, medium and high-grade lands: size, time ratio, essence rate, resource richness? | I-1b | All four scale with grade. Time ratio and essence rate are the strongest levers; size within the map budget. |
| G2 | Which human qi contributors count **now**, when attainment, soul, luck and Wisdom do not exist yet? | I-1b | Aptitude %, cultivation proficiency (Chunk 6), essence quality, bodily cultivation (S0/S1), age and experience now; the others as provider hooks with zero contribution until their systems exist. |
| G3 | **Time ratios** per grade (canon unverified, CR) | I-1d | Provisional ratios with a setting; calibrate in the model |
| G4 | **Calamity content:** which beast calamity and which environmental tribulation | I-1c | A beast tide drawn by the qi (native animals, manhunter-style, scaled by qi) and a lightning tribulation (native lightning precedent), pending canon check CR52 |
| G5 | **Initial immortal essence consumer** that is canon-grounded and not a universal improvement ability | I-1d | Powering mortal Gu and abilities with immortal essence at high efficiency (MC8 quality rule) [C?, CR53]; a second consumer only if canon supports it |
| G6 | **Industry:** which production | I-1d | A blessed-land spirit spring producing primeval stones (reuses `GuSpringResource`; feeds the Chunk 6 stone economy). Moon Orchids and Moonlight Gu are **not** granted with it; they can be established later through the ratified ecology rules (founders, habitat, knowledge, establishment). |
| G7 | **Ownership after death:** ownerless sealed land, heir, or faction claim | I-1f | Ownerless and sealed; a colony heir may claim it when present (claiming rules stay in I-3) |
| G8 | **Dao mark first consumer** | I-1c | Path-aligned productive potential of the land's matching resource [C?]: marks gained from the tribulation matching the land's production path |
| G9 | **Discovery rules** for remote deaths | I-1f | Colony immortal or witnessed death reveals the site; otherwise a rumour or quest hook later (no location revealed) |
| G10 | **Permanent cultivation loss:** what the survivor becomes | I-1b | The aperture is destroyed, the pawn lives as a mortal without an aperture, and its Gu are lost or escape by event |

## 18.5 Implementation sequence

The slice is I-1, built in seven steps. Each step is playable or observable. Tiers follow [VERIFICATION-TIERS](../../VERIFICATION-TIERS.md).

| Step | Delivers | Depends on | Tier |
|---|---|---|---|
| **I-1a Environment foundation** | The `EnvironmentRecord` (identity, owner, grade, ratio, clock, ledger, Dao marks); the three representation states with a single authority (RFC-0006 §4.1); a separate environment address pool; the loaded-land allowance (default two); carried, entrance and placed states as record attributes independent of loading; remote viewing (map jump when loaded, panel when abstract) | Feasibility probe as oracle (reimplemented, not merged) | T3 |
| **I-1b Ascension** | Preparation with site survey (heaven and earth qi), human qi preview, risks and technical warnings; safe abandon; commitment (mortal aperture destroyed); capability-driven gathering and balancing; formation and grade; initial immortal essence; Gu migration; failure by stage (injury, cultivation loss, death) | Chunk 6 A and C (I1, I2, I4, I6, I7), I-1a | T3 |
| **I-1c Calamity and tribulation** | Beast calamity and environmental tribulation during ascension; allies; injuries, destroyed Gu and land damage; event state persisted; Dao mark representation and its first consumer | I-1b | T3 |
| **I-1d Time and economy** | Per-aperture time ratio; event-settled accounting; immortal essence generation (grade, condition, time); the industry with inputs, harvesting and storage; the essence consumer | I-1a, I-1b | T3 |
| **I-1e Entrances, placement and logistics** | Open and close entrances; placement into the world; owner entry by placement; retraction; admission controls; hauling through entrances; manual conveniences; return locations; interrupted-operation safety | I-1a | T3 |
| **I-1f Death continuity** | Death inside and outside, in every state; dropped site; ownership transition; context-sensitive discovery; visitor entry and exit; Dao marks and time properties kept | I-1a, I-1e | T3 |
| **I-1g Presentation** | Ascension visuals; the immortal essence gizmo; the land's aperture-sense panel; world icons; letters and warnings | Every step (built alongside) | T1 |

**Not in the slice:**
- recurring tribulations (a dedicated expansion tied to internal time, IM8);
- unloading developed lands (E1);
- land spirits (CR30);
- Immortal Gu and Treasure Yellow Heaven;
- grotto-heavens;
- claiming and inheritance trials (I-3);
- accelerating native crops, pawns and ecology (documented limitation, IM4).

**Can start before Chunk 6 is finished:** I-1a and I-1e depend only on the probe evidence and on interface I5. Everything touching ascension needs Chunk 6 deliverables A and C.

## 18.6 Verification requirements

Tests are reported as actual execution, static analysis, stub tests or owner reports. Every row is planned, not executed.

| Area | Tier | Requirement |
|---|---|---|
| **Fresh-process persistence** | T3 | Every state (carried, entrance open, placed, owner inside, owner outside, abstract) saved and loaded in a fresh process; census of record, address, seed, contents, Gu and owner location |
| **Mid-ascension saves** | T3 | A save in each phase (preparation, after commitment, mid-gathering, during each calamity wave, during balancing, at formation), then a fresh-process load. Exactly one outcome; abandon before commitment restores everything; spawned threats keep their tags. |
| **Interrupted transfers** | T3 | Entry, exit, placement, retraction and hauling interrupted by draft, damage, death, map loss and injected failure. The owner is never in two places; items are conserved; return goes to a valid location. |
| **Death continuity** | T3 | Death inside and outside, while carried, while placed, with an open entrance, and with the land abstract. One dropped site, everything preserved, ownership transitioned, discovery by context; a visitor enters and leaves; fresh-process load of each branch |
| **Internal-time accounting** | Stub and T3 | Settlement is idempotent (repeat settlement adds nothing); no duplicate between native and abstract production; inputs consumed in proportion; long gaps bounded per update; benefit preserved with the owner outside; owner death mid-period settles once |
| **Gu migration** | T3 | Every held Gu keeps identity, allegiance, vital link, feeding and nourishment state; held, stored and ecological Gu stay distinct; losses only through logged events; custody audit |
| **Resource conservation** | T3 | Immortal essence ledger (grant, generation, spending); industry inputs and outputs; stones hauled out equal stones removed from the land |
| **Allowance** | T2/T3 | A third ascension is warned before commitment; the land starts abstract or the request is refused, never deleting anything |
| **Calamities** | T2/T3 | Each threat type manifests physically; allies help; consequences apply; the native error check is clean |
| **Performance** | T4 | Colony baseline, then one and two populated, producing lands (pawns, animals, crops, production); tick time, TPS, memory, save size, load time, using the S14 method. Abstract record scaling at 100 and 1,000 (domain). |
| **Presentation** | T1 | Rendered ascension, calamity, land, entrances and panels for owner art review |
| **Acceptance** | — | Exact-payload install verification and receipt, all five DLCs canonical |

## 18.7 Bounded research assignments

None is authorized by this plan. Each has a time box and a stop rule.

**Prove the Floor (S26).** R1, R2, R4 and R5 are scalability hurdles of the kind the standing [Prove the Floor](21-PROVE-THE-FLOOR.md) methodology covers. When one of them is assigned, its brief should state:
- immutable acceptance criteria (identity, custody, conservation, continuity);
- ambitious per-unit targets;
- the reproducible benchmark fixture;
- the time box and stop rule;
- the measured floor beside the result;
- the default target of 100× unless the brief sets another, with frozen acceptance tests and workloads (owner protocol).

R3, R6 and R7 are investigations, not performance work, and keep their simple form.

| # | Question | Method | Box | Stop when |
|---|---|---|---|---|
| R1 | Cost of populated, producing loaded lands; is a default above two justified? | The S14 runner with furnished, inhabited and producing fixtures, at 0–4 lands | 2 days | A per-land cost with repeat variation below the effect, or a documented "cannot resolve" |
| R2 | Unloading inhabited lands: which pawn and animal state can move to world custody, and how needs and growth advance while absent | Probe extension of 5a and 5b with one resident and one animal | 3–4 days | A pass or fail per state category |
| R3 | Which native Thing types are safe in an unloaded holder | Catalogue ticks that need a map (the `IsPolluted` failure is one); a probe per type family | 2 days | A safe, needs-abstract-state or unsafe list |
| R4 | Abstract environment scheduling at 100 and 1,000 records | A domain benchmark of the scheduler and settlement | 1–2 days | Overhead per record per day measured |
| R5 | Independent map ticking or a per-map tick rate: viable or not? | Read-only engine research in the local decompiled reference (`C:\RimWorldRef`), then a minimal probe only if promising | 2–3 days | A go or no-go with evidence; no assumption that native acceleration is viable |
| R6 | Identity across map compression | Which Thing classes are recreated; a reference policy | 1–2 days | A rule for which references may point at Things |
| R7 | Canon (spoiler-safe, before about Chapter 838) | Human qi contributors, ascension stages and failure, calamity forms, grades and time ratios, immortal essence uses, death and rooting conditions (CR52–CR56) | 2 days | Cited answers or an "unverified" mark |
| R8 | **Batch feeding** for large Gu collections and populations (C6-H1): cost of feeding 10³–10⁶ Gu by species cohort instead of per Gu, keeping identity for refined Gu | Domain benchmark on the existing feeding and population records; event-scheduled cohorts | 2 days | Per-Gu feeding cost per day measured at each scale, and a cohort rule that keeps refined Gu individual |
| R9 | **Compact storage and population accounting**: save bytes and load time per stored or ecological Gu; promotion of an individual out of an aggregate and back without losing custody | Save and load benchmark of individual records against aggregate counts; custody audit | 2 days | Bytes and milliseconds per Gu at each scale; a promotion rule that passes the audit |
| R10 | **Representative physical presentation** of huge populations: how many Gu to show on the map for a given population | Rendering probe with a capped visible sample per population | 1–2 days | A sample rule with measured frame cost |

R8 and R9 are Prove the Floor candidates once scale becomes a substantial barrier. They come before blessed-land husbandry content, not before Chunk 6 or I-1.

## 18.8 Revised delivery forecast

> **Reassessed (2026-12-14, after C6-D1–C6-D8).** The [critical-path review](23-CRITICAL-PATH-REVIEW.md) supersedes the calendar below. It covers dependencies, contract-first parallel work, reuse, the effort breakdown, extra bounded workers, the December 31 foundation checkpoint and the assumptions behind the forecast. Chunk 6 is now 19–34 days (16.1). The table below is kept for the record.

**Effort** (speculative working days for one implementation agent, including verification):

| Work | Days |
|---|---:|
| Chunk 6 (deliverables A–F) | 15–27 (now 19–34) |
| I-1a Environment foundation | 4–6 |
| I-1b Ascension | 5–8 |
| I-1c Calamity and tribulation | 4–7 |
| I-1d Time and economy | 5–8 |
| I-1e Entrances, placement and logistics | 4–6 |
| I-1f Death continuity | 2–4 |
| I-1g Presentation | 2–3 |
| I-1 native campaign and acceptance package | 4–6 |
| **Total, serial** | **45–75** |

**Calendar.** Counting from an authorization around December 16:
- **One agent, serial:** completion around late February to mid-April 2027.
- **Two implementation agents:** Chunk 6 on one; I-1a, I-1e, research R1–R7 and content preparation on the other. The critical path becomes Chunk 6 A and C, then I-1b, I-1d and I-1e, I-1f and I-1g, and the campaign: about 29–47 working days, so **late January to late February 2027**.
- Holidays, review turnaround and native verification throughput are the main uncertainties.

**December 31.** The ratified initial immortal slice cannot be completed by December 31 by either path. Chunk 6 alone needs 15–27 working days. This is not a technical blocker; it is ratified scope against available throughput. Nothing has been removed to protect the date.

**Alternatives for the owner:**
1. **Move the date and run two tracks** (recommended). This needs authorization for a second implementation agent, which also settles Q2. Expected: late January to late February.
2. **Keep December 31 as a checkpoint, not the slice:**
   - the cultivation ladder playable (Chunk 6 A–C);
   - the immortal environment foundation (I-1a) demonstrable;
   - entrances and placement (I-1e) on the loaded path.

   The playable immortal slice follows on the forecast above.
3. **Owner-chosen deferrals**, only if the owner wants an earlier slice. Each removes ratified content and needs an explicit decision. Candidates, with their cost:
   - The abstract state for off-map immortals beyond the record itself (keeps S7's promise only by refusal).
   - The Dao mark consumer, keeping the representation.
   - Remote viewing of abstract lands.

   I recommend none of these.

The earlier fallback ladder in [05](05-IMMORTAL-DELIVERY-PLAN.md#fallback-if-the-date-is-at-risk) is withdrawn. Its steps would remove ratified mechanics: retraction, ongoing production and the death branch.
