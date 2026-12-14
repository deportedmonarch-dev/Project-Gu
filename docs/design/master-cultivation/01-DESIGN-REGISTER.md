# 1. Master cultivation design register

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED for owner and ChatGPT review. Nothing here authorizes implementation.**

## How to read this register

Each system entry separates three kinds of claim:

| Label | Meaning |
|---|---|
| **[C]** | Established canon I am confident of, introduced well before Chapter 838. |
| **[C?]** | Probably canon, but the detail, numbers or introduction point need checking. Listed in [canon research](07-CANON-RESEARCH.md). |
| **[I]** | Reasonable interpretation where canon is silent or vague. |
| **[A]** | Deliberate gameplay adaptation to fit RimWorld, performance or fun. |

Each entry then records:
- **Reuse:** existing code or native systems.
- **Missing:** what has to be built.
- **Data:** who owns it and how it persists.
- **Depends:** other systems in this register.
- **Native:** RimWorld or DLC integration.
- **Compat:** compatibility notes.
- **Perf:** performance risk.
- **Tier:** [verification tier](../../VERIFICATION-TIERS.md) for the first implementation.
- **Consumer:** the concrete gameplay that justifies building it (S2, P2).

Decision labels follow the [decision register](../../DECISIONS.md): APPROVED, PROVISIONAL, PROPOSED, OPEN, DEFERRED. "Q" numbers refer to the [owner questionnaire](08-OWNER-QUESTIONNAIRE.md).

**Spoiler policy.** I keep to concepts that appear well before roughly Chapter 838. Dream realms and Fate are named in the assignment, so I acknowledge them. I describe none of their later mechanics. Where I'm unsure whether a detail comes before or after the owner's reading point, I leave it out and list a neutral research question instead.

---

## I. Fundamental cultivation

### I.1 Mortal ranks and stages
- **Canon [C]:** Ranks 1–5 are mortal Gu Master realms. Each has Initial, Middle, Upper and Peak stages. Primeval essence colour marks the rank: green copper, red steel, white silver, yellow gold, purple crystal. Within a rank, essence quality rises with the stage. Advancing a stage means nourishing the aperture walls with essence. A major-realm breakthrough is harder and can fail [C?].
- **Design [A]:** Generalize the accepted Rank 1 model ([RANK-1-CULTIVATION](../../RANK-1-CULTIVATION.md)) to 5 ranks × 4 stages, which gives 20 essence qualities. Stage advancement keeps today's paid wall nourishment and explicit advance command. A **major breakthrough** (Peak to next Initial) becomes a distinct, observable event, with preparation, a short channel, visible effects and a result. Requirements grow with each rank. Aptitude never hard-caps progression ([APTITUDE-SPEC](../../APTITUDE-SPEC-0.1.1.md)).
- **Reuse:** `Hediff_Aperture` rank, stage, essence stock and wall nourishment; `GuApertureRankDef` already names all five ranks and their colours; the Aperture tab.
- **Missing:** a `RankStage` generalization of `RankOneStage`; per-rank wall requirements; a breakthrough process; essence handling across a breakthrough (Q4); rank-scaled recovery.
- **Data:** aperture Hediff (existing keys `guRank`, `guRankOneStage`, `guEssence*`). Migration: read the Rank 1 keys once and write a generalized stock. T3 because it changes save shape.
- **Depends:** I.3 essence; I.4 breakthroughs.
- **Native:** hediff stages and the Health tab; psyfocus-style essence gizmo (B31).
- **Perf:** none beyond today. Recovery is already lazily settled.
- **Tier:** T3.
- **Consumer:** Chunk 6, and the precondition for Rank 6 ascension.

### I.2 Aptitude and extreme physiques
- **Canon [C]:** Aptitude grade (A–D) is the share of the aperture the primeval sea fills. It governs capacity and recovery. There are ten extreme physiques with a full sea. They are rare, powerful and doomed to an early death unless the problem is resolved [C?]. Northern Dark Ice Soul is an early example.
- **Design:** Keep the accepted grades (D 20–39 % up to A 80–99 %) and recovery 2/4/6/8 per hour [A, PROVISIONAL]. Extreme physiques become a later content chunk with a **visible doom clock** (a hediff with a stage), special passive cultivation and countermeasures [I]. Keep generation off until that chunk (aptitude spec).
- **Reuse:** `guExtremePhysiqueId` is already saved; latent aptitude is on the cultivator record.
- **Missing:** physique Defs, the doom mechanic, the countermeasures.
- **Data:** cultivator record and aperture. Already present.
- **Tier:** T2, or T3 once the doom mechanic saves state.
- **Consumer:** a rare awakening outcome; a story pressure that pushes toward ascension. **Not needed by 12-31.**

### I.3 Apertures, essence, regeneration and quality
- **Canon [C]:** The aperture holds the primeval sea. Essence regenerates naturally at a rate set by aptitude. Gu Masters absorb **primeval stones** to replenish essence, and stones are also the Gu world's currency. Higher-quality essence is more potent. Gu live in the aperture.
- **Design:**
  - Extend the four-quality stock to rank-qualified quality [A].
  - Add **primeval stone absorption** as a short native job that converts stones to essence at the current stage's quality. This gives the stones the springs already produce a real cultivation consumer, and it lets wealthy low-aptitude pawns keep up (aptitude spec constraint).
  - Mortal aperture **Gu capacity** today is 2. Replace it with a rank-and-upkeep policy (Q6).
- **Reuse:** essence stock in integer billionths; `TrySpendEssence`, `TryUpgradeEssence`; spring stone production and hauling.
- **Missing:** stone absorption job and its rate (Q5); a capacity policy; rank-qualified quality.
- **Data:** aperture Hediff.
- **Native:** ingestible-like job on a stack; B31 gizmo.
- **Perf:** low.
- **Tier:** T3 for the stock change; T2 for absorption.
- **Consumer:** Chunk 6.

### I.4 Breakthroughs and cultivation methods
- **Canon:** Breakthroughs need accumulated essence and wall pressure [C]. Aids exist: Relic Gu raise one minor stage [C?]; the Liquor Worm refines essence quality [C]. Clans own cultivation methods and techniques of varying quality [C?].
- **Design:** A major breakthrough is a `GuProcess`-style timed process with three inputs:
  - **readiness:** a full Peak wall;
  - **preparation:** spare essence, stones, a quiet location, an optional aid Gu;
  - **risk:** from preparation, aptitude and the rank being entered.

  Outcomes are success, failure with a setback, or (owner choice, Q3) injury. **Cultivation methods** are knowledge entries that modify wall nourishment efficiency or recovery. They are physical manuals plus personal study, reusing the B21 pattern. They are not needed in Chunk 6 [A].
- **Reuse:** Rank 1 advance command; channel jobs; durable refinement process pattern; Moonlight manual book comp.
- **Missing:** a breakthrough process with save and resume; failure outcomes; Relic Gu species (optional content).
- **Tier:** T3 (an interrupted breakthrough must save and resume).
- **Consumer:** Chunk 6.

### I.5 Heaven, earth and human qi
- **Canon:** Heaven qi and earth qi are natural forces. Ascension to Rank 6 gathers heaven qi and earth qi, and human qi has a role [C?]. Their balance shapes the immortal aperture [C?].
- **Design [I/A]:** Do not simulate qi as a map field. Model it as **site and tile properties**, derived from biome, terrain features, spring presence and rare world conditions. Read them only at ascension and blessed-land generation. Human qi derives from the cultivator's own recorded history (bonded Gu, deeds, relationships, clan) [I, needs canon research].
- **Missing:** a qi profile derivation; ascension consumption.
- **Data:** derived, not saved, except the ascension result saved on the environment record.
- **Perf:** none if computed on demand.
- **Tier:** T2.
- **Consumer:** Rank 6 ascension (I-1). **Genuine dependency of 12-31, in minimal form.**

### I.6 Vital Gu
- **Canon [C?]:** A Gu Master's first or chosen bonded Gu is their vital Gu. Losing it harms the master.
- **Design:** A one-field designation on the cultivator record, chosen at the first refinement or by command. Death of the vital Gu applies a backlash hediff [I]. Later, a vital Gu can carry growth (Q9).
- **Reuse:** refinement allegiance; terminal outcome events.
- **Missing:** designation, backlash.
- **Data:** cultivator record (one Gu ID).
- **Tier:** T3 (reference to a Gu ID across custody).
- **Consumer:** none urgent. Recommend Chunk 8 alongside refinement.

---

## II. Knowledge and personal progression

The six qualification dimensions are ratified (PA-3). This domain designs four of them: knowledge, training, attainment and institutional knowledge. **Rank, attainment, proficiency and colony research stay separate (P1).** None of them reduces to one experience bar.

### II.1 Personal recipe and technique knowledge
- **Canon [C]:** Gu recipes and techniques are valuable secrets. They are recorded, traded, inherited and stolen.
- **Design (R3, APPROVED in principle):** A sparse set of known entries per cultivator: recipes, refinement methods, cultivation methods, killer-move techniques. An entry is learned by studying a physical carrier, by teaching, by deduction or from an inheritance. Knowledge allows an **attempt**. It never sets quality (PA-3).
- **Reuse:** B21 personal manual study; native `CompProperties_Book` and reading outcomes (`GuMoonlightManualProperties`); `IGuEducationProvider` seam (unexpanded, P2).
- **Missing:** a knowledge store; knowledge Defs; acquisition paths.
- **Data:** cultivator record sidecar, keyed by defName, with defaults not stored (PA-3 data rule). The Def name is the save key.
- **Native:** books, reading policy, research prerequisites.
- **Compat:** a missing Def must load as an inert, unresolved entry and not be dropped silently.
- **Perf:** O(1) lookup; tiny.
- **Tier:** T3.
- **Consumer:** recipe refinement (Chunk 8). **Not a 12-31 dependency.**

### II.2 Institutional research
- **Canon [I]:** Clans hold collective techniques and facilities.
- **Design:** Native colony research remains the institutional layer. It covers facilities, generic methods, workshops and production lines (B21). Personal knowledge covers specific recipes.
- **Reuse:** the five existing `ResearchProjectDef`s; native research.
- **Missing:** a cultivation research tree beyond the current five; a Gu research tab category.
- **Data:** native.
- **Tier:** T2.
- **Consumer:** each chunk adds the research its content needs.

### II.3 Practical proficiency and experience
- **Design [A] (R3, mechanics OPEN Q21):** A small integer counter per activity family, such as "refine Moon-path Gu" or "breed Gu". It rises on completing the activity, event-driven with no scanning (PA register row 10). It improves success, speed and failure severity. It decays slowly or never (Q21). Native skills (Crafting, Intellectual, Animals) may contribute a base. They never replace it (PA-3).
- **Data:** cultivator record sidecar, sparse.
- **Tier:** T3.
- **Consumer:** refinement success (Chunk 8).

### II.4 Path attainment and comprehension
- **Canon [C?]:** Attainment in a path (Refinement Path, Strength Path and others) has named levels such as master and grandmaster. Attainment governs what a cultivator can deduce, refine and combine. It is distinct from rank and from Dao marks.
- **Design:** Per-path attainment level, sparse. It is raised by **insight events**: deduction success, a breakthrough, comprehension at special sites, a major refinement success or inheritance study. It is not raised by every job (PA-3 amendment). It gates access and ceilings. The mechanics are OPEN (Q22). P2 holds: implement only with a consumer.
- **Data:** cultivator record sidecar.
- **Tier:** T3.
- **Consumer:** Refinement Path attainment gating advanced recipes (Chunk 8 at earliest). Insight events need an observable hook such as a letter or mote (B32).

### II.5 Attainment disciplines such as flying
- **Canon [C?]:** Flight in canon comes from Gu, for example wing-type or cloud-type Gu. I am not confident that flying is a canon attainment discipline before Chapter 838 (canon research).
- **Design [A]:** Treat movement such as flight as a **Gu capability** first, using native pathing and the Odyssey/Royalty jump and flight precedents. Add an attainment dimension only if canon confirms it.
- **Tier:** T2.
- **Consumer:** movement Gu content (Chunk 10+).

### II.6 Teaching, education, transcription and knowledge preservation
- **Canon [C?]:** Clan academies teach the young. Knowledge is copied, guarded and lost.
- **Design:**
  - **Teaching** is a bounded session, lord-job style (PA register row 12). A teacher with the knowledge transfers it to students over time.
  - **Transcription** is a bill at a writing desk. It needs the knowledge and paper or bamboo, and produces a physical manual.
  - Manuals stay persistent possessions (B3 intent, B21).
  - Secrecy and ownership are Society Core policy (C1).
- **Reuse:** native books; Society Core groups.
- **Missing:** a teaching session; a transcription recipe; copy provenance.
- **Native:** books; Biotech learning for children (optional).
- **Compat:** Progression: Education as an optional provider through `IGuEducationProvider` (D4). Never required.
- **Tier:** T2 for transcription; T3 for teaching state.
- **Consumer:** academy play (Chunk 11).

### II.7 Experimentation and deduction
- **Canon [C]:** Cultivators improve and invent recipes by deduction. Wisdom Path greatly accelerates it.
- **Design:**
  - **Deduction** is a long individual job at a research-type station (PA register row 8). It needs base knowledge and attainment.
  - Outcomes: a new recipe variant, an improved method, or failure that yields partial insight.
  - **Experimentation** is refinement attempts without full knowledge. They carry a high failure rate. Success can reveal the recipe.
- **Tier:** T3.
- **Consumer:** Refinement II (after Chunk 8).

### II.8 Optional education-mod integration
- **Decision D4 (APPROVED):** optional only. The `IGuEducationProvider` seam stays unexpanded until the academy chunk (P2).

---

## III. Spiritual and mental cultivation

### III.1 Souls and soul foundation
- **Canon [C]:** Souls have a foundation measured as hundred-man, thousand-man and ten-thousand-man souls, and upward. Soul Path cultivation strengthens it. Some sites and trials temper souls. A strong soul resists soul attacks and supports demanding paths.
- **Design [I/A]:** A soul-foundation level on the cultivator record. It is a ceiling and resistance stat: it limits concurrent active Gu and killer-move complexity, and resists soul damage. It rises through Soul Path Gu, special sites and trials. Use native psychic sensitivity only as a modifier, never as the store.
- **Tier:** T3.
- **Consumer:** Soul Path content and a soul-trial site (Chunk 16). **Not 12-31.**

### III.2 Thoughts, wills and emotions
- **Canon [C?]:** Will matters in refinement. Wills and thoughts can exist as separate entities in later paths.
- **Design:** Will already enters refinement (`GuRefinementRules` seam). Pawn mood and mental state come from native needs, thoughts and mental breaks. Gu effects act through native ThoughtDefs and hediffs, so emotions stay native. Independent will entities are deferred to Wisdom and Soul content.
- **Reuse:** native mood; the refinement seam.
- **Tier:** T2.
- **Consumer:** refinement modifiers (Chunk 8).

### III.3 Wisdom Path and deduction
- **Canon [C]:** Wisdom Path accelerates thinking and deduction. Wisdom Path Gu are rare and valuable.
- **Design:** Wisdom Path is a multiplier on deduction (II.7) and an attainment track. "Wisdom Path Deduction" stays a candidate work type, not approved (PA-1).
- **Tier:** T3.
- **Consumer:** deduction (Refinement II, Chunk 16).

### III.4 Luck and Luck Path
- **Canon [C]:** Luck is real in the Gu world and can be observed and manipulated by Luck Path Gu.
- **Design [A]:** A hidden per-pawn luck modifier that biases a **small, named set of rolls**: breakthrough risk, refinement failure, encounter rarity and loot. It is invisible unless observed by a luck-viewing Gu. That makes Luck Path observable gameplay (B32), not an invisible number. No global luck simulation.
- **Data:** cultivator record, one small value plus its sources.
- **Tier:** T2.
- **Consumer:** a Luck Path content chunk; it can arrive after refinement and breakthroughs exist.

### III.5 Dream realms and alternative attainment opportunities
- **Status: RESERVED.** Owner-listed. Per the spoiler policy, this specification only reserves an extension point: attainment can come from **exceptional sites** (inheritance trials, special environments) as well as practice. Details wait for spoiler-controlled deliberation.

### III.6 Lifespan, aging and longevity
- **Canon [C]:** Lifespan is finite and precious. Longevity Gu add lifespan, and their scarcity drives conflict. Immortals live much longer but are not truly immortal [C?].
- **Design [A] (OPEN, Q30):** A remaining-lifespan budget on the cultivator record, separate from native biological age. When it is exhausted, an old-age death process begins. Longevity Gu add to the budget. Rank raises the base. Native ageing and Biotech or Ideology age reversal stay cosmetic and medical, not lifespan.
- **Alternatives:** use native biological age plus age-related death; or no lifespan system at all.
- **Tier:** T3.
- **Consumer:** Longevity Gu shortage events (owner direction); immortal motivation. **Not 12-31.**

### III.7 Life, death and alternative states of existence
- **Canon [C?]:** Souls can persist; forms of existence beyond ordinary life exist.
- **Design:** Keep death authoritative and native. Approved host-death and Gu-recovery rules apply ([RFC-0005 §6](../../RFC-0005-CULTIVATORS-REFINEMENT-APERTURES.md#6-host-loss-and-inheritance)). Alternative existences (soul-only states, rebirth such as the Spring Autumn Cicada) are deferred. Spring Autumn Cicada has its own owner concept ([FUTURE-CONCEPTS](../../agent/FUTURE-CONCEPTS.md)).

---

## IV. Gu cultivation

### IV.1 Individual identity and custody
- **Status: IMPLEMENTED and accepted.** Schema V2 records, one authoritative placement, lifecycle outcomes, custody revisions, `WorldSite` and deceased-aperture custody ([ARCHITECTURE](../../../ARCHITECTURE.md)).
- **Missing for this design:**
  - an `ImmortalAperture` / `EnvironmentRegion` container (RFC-0006 §6);
  - a `Formation` container (V.3);
  - consumption of Gu as recipe ingredients through the terminal transaction (IV.3);
  - an immortal Gu uniqueness index (IV.7).
- **Tier:** T3 for every new container.

### IV.2 Allegiance and will refinement
- **Status: IMPLEMENTED** for mortal Gu: timed, essence-consuming will-enforcement with interruption and resumption. PA-8 keeps allegiance refinement distinct from recipe refinement.
- **Missing:** contested refinement against a living refiner (RFC-0005 `Contested`); will modifiers; failure backlash (Q20).
- **Tier:** T3.
- **Consumer:** capturing an enemy cultivator's Gu (combat chunk).

### IV.3 Creation, fusion, advancement and reverse refinement
- **Canon [C]:**
  - **Creation** turns materials, sometimes with other Gu, into a new Gu.
  - **Fusion** combines Gu into a higher-rank Gu.
  - **Advancement** raises a Gu, often by feeding or refining. The Four Flavors Liquor Worm is a canonical early example [C?].
  - **Reverse refinement** recovers ingredients from a Gu [C?].
- **Design (R1, R2 APPROVED):**
  - A `GuRecipeDef` names the product species and rank and lists one or more `GuRefinementMethodDef`s. Each method has its own ingredients (Things and Gu species roles), essence, time, requirements (knowledge, rank, attainment, facility, environment), success model and failure outcomes.
  - Gu ingredients are consumed through the **existing terminal transaction**, with one event key per individual.
  - The product is created through the **registry permit path**, with origin `Refined` and provenance listing the consumed ingredient IDs.
  - Conservation is exact: an interrupted refinement resumes or refunds; it never duplicates.
- **Reuse:** the Slice 0 transaction foundation (durable receipts, exact rollback); the refinement process; native `RecipeDef` and bills for the bill method (PA-8); the `Consumed` outcome.
- **Missing:** the Defs; a personal-method process; a bill-method worker that selects Gu individuals as ingredients; product creation from a recipe.
- **Data:** the process record while active (existing pattern); the product's origin on its Gu record.
- **Native:** `WorkGiver_DoBill` ingredient search works on dormant Gu Things. A filter by species and condition is needed.
- **Compat:** recipes referencing missing species must disable themselves cleanly.
- **Perf:** bill ingredient search over many dormant Gu. Use the native region-based search; never iterate the registry.
- **Tier:** T3.
- **Consumer:** Chunk 8.

### IV.4 Multiple recipes and methods
- **R2 APPROVED.** One species may have several recipes. Each recipe may have personal, facility and environmental methods.
- **Design:** The method is chosen at start. The UI shows each method's success estimate, cost and missing requirements, with reasons (PA-9 player-facing reasons).

### IV.5 Success, failure, interruption and backlash
- **Design [A] (OPEN, Q20):** The outcome is rolled **once at commitment**, never per tick, from a quoted success chance. Inputs: proficiency, attainment, facility, rank difference, essence quality, luck (later) and method.
  - Failure outcomes come from a declared per-method list: ingredients lost, partial refund, a degraded or mutated product [I], a backlash hediff on the refiner, or rarely the death of an ingredient Gu.
  - Interruption keeps spent costs spent and unspent costs unspent (RFC-0005 §5.1).
- **Tier:** T3.

### IV.6 Feeding, propagation and preservation
- **Status: IMPLEMENTED** for five species: feeding, starvation, altars and bowls, Moonlight managed propagation (B4/B5/B24/B25), feed conservation (B27). B14 reserves true biological dormancy and preservation for specialized Gu.
- **Missing:**
  - species-diet derivation in pillar filters (S16 follow-up);
  - data-driven managed capacity (S16);
  - Gu that require essence instead of food [C?];
  - the off-map hunger pause stays (B35);
  - caravan and blessed-land feeding (B35 future).
- **Consumer:** each content chunk adds species with feeding Defs.

### IV.7 Immortal Gu uniqueness
- **Canon [C]:** Each immortal Gu (Rank 6 and above) exists only once in the world at a time. When it is destroyed, its recipe can make another. Immortal Gu need immortal essence to use.
- **Design:**
  - A world-level **uniqueness index** keyed by species, holding at most one living record ID, rebuilt from records on load.
  - Creation of an immortal Gu checks the index under the registry transaction.
  - The index also drives rumours and Treasure Yellow Heaven listings.
  - `individualPreservationMinRank = 6` already exists on species Defs.
- **Data:** derived index; records authoritative.
- **Tier:** T3.
- **Consumer:** the first immortal Gu (I-2).

### IV.8 Personal refinement and industrial production
- **R1 APPROVED:** Personal refinement needs no furniture. Facilities and environments give method-dependent advantages. Industrial scale is an explicit requirement.
- **Design:**
  - **Personal:** an ordered job or think-tree pursuit at any location.
  - **Workshop:** bills on refinement stations, with native bill repeat counts, ingredient search and stockpiles. Stations give success and cost modifiers and unlock methods.
  - **Industrial:** many stations, mortal assistants preparing intermediates (VI.4), and managed Gu supply from springs and breeding. Industrial scale is **bills plus supply chains**, not a new simulator.
  - Immortal-scale production happens later in blessed lands.
- **Tier:** T2 for stations; T3 for Gu ingredient custody.
- **Consumer:** Chunk 8, then Refinement II.

---

## V. Application of cultivation power

### V.1 Individual Gu abilities
- **Status: IMPLEMENTED** for Moonblade (projectile), Liquor Worm (channel), Stone Skin (sustained toggle) and Boar (bodily cultivation). The cast service, channel contract and sustained hediffs are reusable.
- **Missing:** NPC use of Gu abilities. This is a large gap: hostile cultivators cannot fight with Gu yet.
- **Native:** verb and projectile system; ability-like gizmos.
- **Perf:** cast authorization is per cast, which is fine.
- **Tier:** T2.
- **Consumer:** combat chunk (Chunk 10).

### V.2 Killer moves and combinations
- **Canon [C]:** A killer move uses several Gu together with a learned technique. It is stronger than the sum of its parts. Mortal and immortal killer moves exist.
- **Design:** A `KillerMoveDef` lists required Gu by species or role, the technique knowledge (II.1), an essence cost and a native effect (verb, hediff or area). Activation authorizes **every** participating Gu through the existing per-Gu authorization in one transaction. That reuses "an ability can involve one or many existing Gu" (vision). Soul foundation may limit complexity (III.1).
- **Tier:** T2 (T3 if killer moves carry saved sessions).
- **Consumer:** combat chunk.

### V.3 Formations
- **Canon [C]:** Formation Path arranges Gu, often many, into defensive, concealing or offensive arrays. Clans protect their villages with formations.
- **Design [A]:** A formation is a **native building group**: a core plus anchors, with Gu installed in a new `Formation` custody container. It gives an area effect, such as a shield, concealment, alarm or slow, and pays stone or essence upkeep. The effect uses a cell-set computed once and cached, refreshed on change, never per tick.
- **Reuse:** facility links (feeding altar); custody containers; native shields (Royalty/Biotech precedent).
- **Missing:** the container kind; formation Defs; upkeep.
- **Perf:** area effects must be event-driven, with no per-tick radius scans.
- **Tier:** T3.
- **Consumer:** clan defense (Chunk 13).

### V.4 Combat, movement, flight, healing and investigation
- **Design:** Each is a set of Gu capability tags on species (`capabilityTags` exists), realized through native systems:
  - **Combat:** verbs and projectiles.
  - **Movement and flight:** jump and flight precedents.
  - **Healing:** hediff tending, native medical work.
  - **Investigation:** reveal fog, detect concealed or hidden Gu, inspect a cultivator's rank.
- **Consumer:** content chunks. Investigation pairs with concealment (V.5).

### V.5 Concealment, suppression and defences
- **Canon [C]:** Concealing cultivation and aura, suppressing others, and defensive Gu such as Stone Skin and jade skin types.
- **Design:** Concealment hides a pawn's rank and Gu from inspection. It is shown as "unknown" in the Aperture tab for non-colony pawns. Investigation reveals it. Suppression lowers a target's essence recovery or Gu use. Defences extend the Stone Skin pattern.
- **Tier:** T2.

### V.6 Strength Path and beast phantoms
- **Status:** permanent bodily strength is implemented for Black and White Boar. Beast phantoms are designed in the [roadmap](../../ROADMAP.md#beast-strength-and-phantom-framework) but not built.
- **Design:** Phantoms are a visible combat manifestation: a mote or overlay plus a damage multiplier, gated by accumulated beast strength. Next species: All-Out Effort Gu (owner-named), plus further beast strengths.
- **Tier:** T2.
- **Consumer:** combat chunk.

### V.7 Path compatibility and conflicting Dao marks
- **Canon [C]:** Dao marks carved on immortals amplify Gu and moves of the same path and interfere with others. Path specialization matters. Mortals carry no Dao marks.
- **Design:** Dao marks are **immortal-only** (I-2+). They live on the environment and cultivator records, not map state (feasibility P6). A path-affinity tag already exists on species (`pathTags`). For mortals, model path compatibility as attainment synergy only [A].
- **Tier:** T3.
- **Consumer:** immortal killer moves and land development.

### V.8 Information Path, communication and supernatural agreements
- **Canon [C]:** Oath and contract Gu bind agreements. Communication Gu transmit messages. Information Path handles knowledge and secrets [C?].
- **Design:** Project GU provides the **supernatural enforcement**: an agreement Gu bound to an agreement ID and a consequence on breach. Society Core owns the agreement itself (C1, PA-5).
- **Depends:** Society Core contracts.
- **Tier:** T3.
- **Consumer:** diplomacy and recruitment (Chunk 11+).

---

## VI. Resources and production

### VI.1 Spiritual plants, crops and trees
- **Status:** implemented for Moon Orchid and Spirit Grass, with the plant framework, seed gating, spreading and blight immunity (B23).
- **Design:** Each new Gu species brings its diet and habitat plants. Rare plants carry environmental requirements: biome, qi-rich soil, spring proximity or blessed-land Dao (RFC-0006 §10.1).
- **Reuse:** [plant framework](../../PLANT-FRAMEWORK.md).
- **Tier:** T2.

### VI.2 Minerals and refinement ingredients
- **Canon [C]:** Primeval stones, jade, special ores and many material ingredients.
- **Design:** Native ThingDefs with a `GuIngredient` category and tags (path, grade). Mineral deposits use native mineable rock and the deep-drill precedent.
- **Tier:** T2.

### VI.3 Beast-derived resources
- **Canon [C]:** Beast parts, blood and bones are ingredients, and beasts host Gu.
- **Design:** Native butcher products extended by `GuIngredient` tags. Gu–host relationships per [FUTURE-BEAST-ECOLOGY](../../FUTURE-BEAST-ECOLOGY.md). The corpse feeding contract exists (`GuCorpseFeeding`).
- **Tier:** T2.

### VI.4 Processed ingredients and intermediates
- **Design [A]:** Intermediates such as refined jade powder, distilled wine grades and processed orchid essence are made by native bills at ordinary benches by mortals. This is where **mortals matter economically** (VIII.1). Wine grades feed Liquor Worm advancement (IV.3).
- **Tier:** T1/T2.

### VI.5 Resource points and environmental requirements
- **Canon [C]:** Resource points, such as springs, groves and beast lairs, are the economic foundation of clans and are fought over.
- **Design:** A resource point is a site-level claim with a profile (springs today; groves, mines and lairs later), reusing Slice 4 durable site claims and spring profiles.
- **Tier:** T3 for new claim kinds.

### VI.6 Natural and artificial habitats
- **Status:** natural spring habitats and the managed Moonlight habitat are implemented. The milk spring and Blood Path methods are standing follow-ups.
- **Design:** New managed species reuse habitat custody (B24 three-species slots).

### VI.7 Specialized farming and breeding
- Extend managed propagation species by species. Beast breeding uses native Handling with rank gates (PA register row 14).

### VI.8 Refinement workshops and industrial supply chains
- See IV.8. Supply chains are visible native hauling between benches, stockpiles and stations. No abstract production simulator on the loaded map (B32).

### VI.9 Distribution, preservation, rarity and quality
- **Design:**
  - Distribution and access: Society Core (C1/C2).
  - Preservation: native rot and B27 shelf life.
  - Rarity: regional ecology and trade stock events (owner direction).
  - Quality: native `CompQuality` for crafted ingredients and stations. **Gu quality** is a species and individual property only where canon supports it [C?].

---

## VII. Immortal cultivation

The [immortal delivery plan](05-IMMORTAL-DELIVERY-PLAN.md) covers the delivery sequence. This section is the register.

| System | Canon | Proposed design | First phase |
|---|---|---|---|
| Rank 6 ascension | [C] Rank 5 Peak ascends by gathering heaven and earth qi (human qi [C?]). Outcome quality varies. Failure is possible. | Observable ascension event: preparation, a qi gathering visible on the map, a result. Produces the immortal aperture and environment. | I-1 |
| Higher progression (Ranks 7–9) | [C] Exists. Details after early immortal era are out of scope. | Reserve rank values. No content. | — |
| Tribulations | [C] Blessed lands face periodic earthly calamities and larger heavenly tribulations. Surviving them grows the land; failure damages or destroys it. | Scheduled native incidents on the **loaded** land (feasibility P6). An abstract resolution when unloaded (later). Announced in advance, so they are observable. | I-2 |
| Immortal essence | [C] Green grape immortal essence at Rank 6 [C?: later grades]. Not naturally regenerated; obtained from the land and immortal essence stones [C?]. | A second essence resource on the aperture record with its own gizmo (B31). Spent by immortal Gu and land operations. | I-1 |
| Dao marks | [C] See V.7. | Saved counts per path on the cultivator and environment. First consumer: land development affinity. | I-2 |
| Immortal apertures and blessed lands | [C] The immortal aperture *is* the blessed land: an internal world with its own time flow and a land spirit. | `ApertureRecord` tier Immortal plus `EnvironmentRecord` (RFC-0005 §8, RFC-0006 §4). Strategy A while owned (S11 experimental). | I-1 |
| Internal time and development | [C] Blessed lands run faster than the outside [C?: ratios]. | Owner direction: native rate while visited; acceleration applied as catch-up on exit, by bounded scheduled settlement (RFC-0006 §8.1, option 2). | I-2 |
| Land spirits | [C] Each blessed land has a land spirit that manages it. | A non-combat resident pawn or building presence: status, warnings, production reports. Observable (B32). | I-2 |
| Grotto-heavens | [C?] A rarer, greater kind of immortal aperture. | Same record with a different kind. Later. | I-5 |
| Immortal resource economy | [C] Immortals sell land produce for immortal essence stones. | Land production feeds trade (I-4). Initial production is one resource (I-1). | I-1, I-4 |
| Death, dropped apertures and inheritance | [C] A dead immortal's aperture falls into the world and may be found and claimed. | L3 proven in the probe. Production follows RFC-0006 §9. | I-3 |
| Treasure Yellow Heaven | [C] A trading realm accessible to immortals. | Dynamic listings and relevant participants (owner direction), not a global market. | I-4 |
| Loaded and unloaded simulation | — | L1 path now; L2 production later (S14). | I-1, I-5 |

---

## VIII. Cultivation society

| System | Canon | Design and boundary | Owner / tier |
|---|---|---|---|
| Mortal populations | [C] Mortals are most of the population and do the labour. | Mortals farm, process intermediates, haul and store dormant Gu (B11), and serve. Refugees and servants (owner direction). | Project GU content plus Society Core; T2 |
| Autonomous ambitions | [I] Cultivators seek strength, resources and status. | Cultivate schedule (PA-7) first. Ambition-driven choices (resource requests, breakthrough timing, leaving) later. | Project GU decides *can*; Society Core *may* (PA-5) |
| Clans, sects and hierarchy | [C] Clan elders, disciples, mortal servants; sect structures. | Clan role hediffs exist (elder, disciple, mortal worker). Society Core owns offices and authority. | Society Core |
| Education and specialization | [C] Academies train the young; specialists such as refiners and healers exist. | II.6 plus Society Core duties (PA-5). | Both |
| Property, permissions, access | — | C1/C2 approved: `IGuAccessPolicy` default-allow seam, Society Core policy. | Society Core |
| Knowledge ownership and secrecy | [C] | Society Core owns who may read or copy. Project GU owns the physical carrier and personal knowledge. | Both |
| Trade, contracts, diplomacy | [C] Auctions, caravans, clan diplomacy. | Native trade; auction events (owner direction); V.8 for agreements. | Both |
| Righteous and demonic paths | [C] A major social axis. | **Omission in the register.** Faction alignment and reputation consequences for killing, theft and refinement of human-derived ingredients. Ideology optional. Q29. | Society Core and Project GU |

**Society Core responsibility boundary (ratified C1, PA-5).** Project GU decides physical possibility and custody. Society Core decides permission, authority, obligations and duties. Native RimWorld selects and executes. Project GU builds no institutional management system.

---

## IX. World simulation

| System | Canon | Design | Phase |
|---|---|---|---|
| Regional ecology | [C] The five regions differ sharply. | Slice 2 regional ecology exists. Extend profiles per region. Region walls and travel restrictions follow owner direction. | Ongoing |
| Beasts, beast kings, desolate beasts | [C] Hundred-, thousand- and ten-thousand-beast kings lead groups. Desolate beasts are immortal-tier. | Native animals; a king is a hediff plus a herd lord job; dens and tides are regional incident sources; desolate beasts are rare world sites. Enslavement Path Gu allow control [C]. | Chunk 14 |
| Variant humans | [C] Hairy men (gifted refiners), rockmen, snow men, feather men and others. | Biotech xenotypes when Biotech is present (D2 candidate), otherwise a Project GU fallback (Q31). Hairy men give a canonical refinement specialist. | Chunk 14 |
| Inheritances and exceptional environments | [C] Inheritances left by dead masters test and reward heirs. | Reuse independent levels and site custody (L3). Built from real identity and Gu (vision). | Chunk 12 |
| Regional resources and migration | [C] | Slice 2 donors and migration exist. Trade shortages as events. | Ongoing |
| Time and space mechanics | [C] Space Path travel, Time Path effects. | Gu capabilities; Spring Autumn Cicada per its owner concept. | Later |
| Off-map cultivators and factions | [C] | Sparse, event-driven leaders and known individuals (owner direction). Persistent departing heroes. | Chunk 14+ |
| Global immortal Gu circulation | [C] | IV.7 uniqueness index plus abstract holders. | I-4 |
| Fate and heavenly mechanisms | — | **RESERVED** for spoiler-controlled deliberation. Owner direction already wants Heaven's Will to act, possibly as a storyteller. | — |

---

## X. Omissions in the assignment's register

These matter, and the assignment's list does not name them.

1. **NPC cultivators who use Gu in combat.** Without them, ranks, killer moves and defences have no opponents. This is the largest functional gap after the ladder.
2. **Primeval stone economy.** Stones are both cultivation fuel and currency [C]. Their price, flow and scarcity tie the springs to cultivation and trade.
3. **Contribution or merit systems** inside clans [C?]. These are the canonical way disciples earn Gu and resources. They belong to Society Core, with Project GU goods.
4. **Righteous and demonic path alignment** (VIII), with reputation and ideological consequences.
5. **Gu integrity and physical damage** (B15 deferred). Combat destruction of Gu is required once combat deepens.
6. **Aperture damage and medical states:** backlash, cracked walls and recovery (PA register row 19).
7. **Children and awakening age** [C]: awakening at adolescence; Biotech growth stages as an optional carrier.
8. **Concealment versus inspection** of rank and Gu, an information asymmetry that drives social play.
9. **Gu codex and encyclopedia UI.** With dozens of species and recipes, the player needs a native-style reference. The Aperture tab's technique page is a start.
10. **Difficulty and pace settings:** cultivation speed, breakthrough lethality and tribulation severity as mod settings, not code forks.
11. **Storyteller integration:** Heaven's Will (owner direction) and where Gu-world incidents enter the native storyteller.
12. **Save-size and history compaction** for long campaigns, already a principle that every new record type must respect.
13. **Localization keys** for every player-facing reason string (PA-9).
