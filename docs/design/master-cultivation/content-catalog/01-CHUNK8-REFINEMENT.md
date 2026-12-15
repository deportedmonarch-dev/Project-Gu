# 01. Chunk 8 (Refinement Workshop I) Content Specification

Gate C planning document for Project GU Chunk 8 (Refinement Workshop I). **Research and planning only; no code, Defs, or implementation authorized.**

**Labels used throughout:**
- **[C·V *n*]:** verified directly in Reverend Insanity Chapter *n* (all chapters *n* ≤ 838; URLs recorded in [SOURCES.md](SOURCES.md)).
- **[C?]:** reported in secondary sources or earlier design docs, not yet chapter-verified.
- **[I]:** reasonable interpretation from verified canon.
- **[A]:** gameplay adaptation for RimWorld 1.7 / Project GU.
- **[R]:** unresolved; further canon research needed.
- **[impl]:** already implemented in Project GU (`Defs/`, `Source/ProjectGu/`).

---

## 1. Selection Strategy and Reuse of Existing Systems

Rather than inventing an isolated crafting tier, Chunk 8's initial 15-Gu lineup turns Project GU's existing **five playable Rank 1 Gu** (`GU_MoonlightGu`, `GU_LiquorWorm`, `GU_StoneSkinGu`, `GU_BlackBoarGu`, `GU_WhiteBoarGu`) and **three core systems** (feeding, managed springs/botany, hunting/lures) into an interconnected refinement economy:

1. **Dual-branch Rank 2–3 Moon Path progression:** `GU_MoonlightGu` `[impl]` branches into either high-damage **Moonglow Gu** (via **Little Light Gu**) or long-range **Moonscar Gu** (via **Scar Rock Gu** + optional environmental moonlight/jade catalyst).
2. **Essence-quality converter progression (`I16`):** `GU_LiquorWorm` `[impl]` (Rank 1 only `[C·V 43, 44]`) advances via **vessel-immersion refinement** with four distinct wines into **Four Flavors Liquor Worm** (Rank 2 converter `[C·V 121, 326]`), expanding `C6-D2` alcohol brewing and trade.
3. **Defense & Strength-to-Defense bridge (Rank 1 → 2 → 3):** **Jade Skin Gu** fuses with `GU_WhiteBoarGu` `[impl]` into **White Jade Gu** (Rank 2, optionally boosted by a wild boar king tusk `[C·V 99]`), which then fuses with **Water Shield Gu** into **Sky Canopy Gu** (Rank 3 `[C·V 155]`). Converting `White Boar Gu` trades pork upkeep for jade upkeep while preserving bodily strength (`[C·V 100]`).
4. **Economic, Medical, Investigative, Logistical & Knowledge roles (S27):**
   - **Nine Leaf Vitality Grass → Vitality Leaf:** low-upkeep water/sunlight production Gu converting Rank 2 essence into 50-stone healing consumables (`[C·V 106, 112]`).
   - **Earth Communication Ear Grass:** long-shelf-life ginseng-fed reconnaissance Gu requiring surgical ear-grafting (`[C·V 128, 129]`).
   - **Tusita Flower:** portable storage Gu for expedition/caravan rations, primeval stones, and perishable goods (`[C·V 160, 163]`).
   - **Digital Shade Gu:** recipe-recording and borrowable Information Path Gu serving `I17` recipe knowledge (`[C·V 156, 157]`).
   - **Revert Gu:** reverse-refinement Gu decomposing Rank 2 Gu back into Rank 1 components (`[C·V 113]`, CR15).

**Note on Chunk 6 Relic Gu (`C6-D7`):** Green Copper (1), Red Steel (2), White Silver (3), Yellow Gold (4), and Purple Crystal (5) Relic Gu are verified across Ranks 1–5 `[C·V 111, 469]`. Canon gives no mortal crafting recipe for them (`[C·V 469]` notes they form naturally and are restricted/traded). To preserve Chunk 6's scarcity balance (`C6-D7`), **Relic Gu remain non-craftable in Chunk 8** (`[A]`, `[R]` if any natural-formation mechanic is later desired).

---

## 2. Refinement Mechanics & Failure Outcomes Baseline

### Existing Implementation (`[impl]`)
- `GuRefinementRules.TryQuote` (`Source/ProjectGu/Domain/GuRefinementRules.cs`) currently handles **allegiance will-enforcement** only: `rankResistance = 1 + 0.5*(rank-1)`, `allegianceResistance = 1.75` if previously owned, `capability = clamp(aptitude/40 * (1 + (rank-1)*0.2), 0.5, 2)`.
- `GuRefinementProcess` stores `processId`, `cultivatorId`, `previousOwnerId`, `totalWorkTicks`, `completedWorkTicks`, `totalEssenceCost`, `essenceSpent` — non-refunded incremental progress (`[impl]`).

### Chunk 8 Expansion (`I3`, `I4`, `I15`, `I17`)
1. **Four Execution Modes in Chunk 8 (`PA-8`):**
   - **Personal Consciousness Fusion (`[C·V 99, 106]`):** Cultivator sits with ingredient Gu and primeval stones; stones dissolve into powder to feed the light ball. Interrupted sessions follow `I4` durability rules (`[A]`).
   - **Station / Workbench Refinement (`[A]`, grounded in `[C·V 829, 831]`):** Uses a dedicated **Refinement Hearth / Workbench** (`[A]`) for multi-material, vessel, or temperature-controlled recipes (`Four Flavors Liquor Worm`, batch `Vitality Leaf` / `Little Light` / `Water Light` styles, non-vital auxiliary preparation). Allows higher success rate, temperature/medium control, or auxiliary material prep (`[A]`).
   - **Environmental Modifier (`[C·V 156]`):** Outdoor night/moonlight exposure (`Moonscar Gu`), spirit-spring qi proximity (`[I]`), or terrain/water proximity (`Water Shield Gu` `[A]`). Modifies success rate or reduces stone cost (`[A]`).
   - **Reverse Refinement (`[C·V 113]`):** Using `Revert Gu` to split a Rank 2 fused Gu back into its Rank 1 ingredient Gu (`[C·V 113]`).
2. **Method-Dependent Failure Outcomes & Vital-Gu Protection (`[C·V 106, 121, 155, 494, 831]`, `CR8`, `CR16`, `Q9`, `Q20`, `C4`):** Outcomes depend on the **refinement method** (full breakdown in `04 §3`), replacing any single universal failure rule (`C4`):
   - **Primeval stones, catalysts & method reagents:** In **Personal Consciousness Fusion** (`[C·V 99, 106, 155]`), active primeval stones and consumable reagents are lost; in **Sequential Vessel-Immersion** (`[C·V 121]`), only stones and liquids **poured up to the failed stage** are lost (`unpoured subsequent jars stay intact [A]`); in **Station / Batch bills** (`[C·V 831]`), only the active hearth charge / failed unit is lost (`batch-split salvage [C·V 831]` / queued batches preserved `[A]`); in **Single-Gu Will Enforcement** (`[impl]`), only incremental `essenceSpent` / work is wasted (`[impl]`); in **Reverse Refinement (`Revert Gu`)**, spent stones are lost while `Revert Gu` and the target Rank 2 Gu survive without partial splitting (`[A]`).
   - **Vital Gu (`[C·V 106, 494]`, `Q9`):** Protected during **failed applicable refinement** with persistent `GuRecord` identity and meaningful backlash: while the cultivator lives, an applicable refinement failure leaves the vital Gu **injured / dormant** (~3-day recovery `[C·V 106]`; retrying while injured sharply lowers success rate `[C·V 106]`), rather than blanket immunity outside refinement or deliberate self-destruction (`[C·V 494]`).
   - **Non-vital Gu ingredients (`[C·V 106, 121, 155]`):** On fusion/immersion failure, each non-vital Gu ingredient rolls independently to either **survive injured** (~3-day recovery `[C·V 106]`) or **dissipate/die permanently** (e.g., one `Little Light Gu` died while the other and `Moonlight Gu` survived injured in `[C·V 106]`; `Water Shield Gu` died in `[C·V 155]`).
   - **Essence & Mental/Soul Backlash (`[C·V 99, 121, 831]`):** Wastes session essence/work; high-strain or toxic/soul failures inflict temporary exhaustion or mental-fatigue hediff (`[A]`, grounded in `[C·V 121, 831]`).
3. **Success Modifiers (`[C·V 99, 156, 829, 831]`):**
   - **Refinement Proficiency & Attainment (`I17`):** Scales base success and multitasking capacity (`[C·V 99, 831]`).
   - **Species Familiarity (`[C·V 99]`):** Longer use/ownership of an ingredient Gu raises fusion success (`[C·V 99]`).
   - **Catalysts & Upgraded Materials (`[C·V 99, 156, 829]`):** Optional additives (e.g., Wild Boar King Tusk +20% on `White Jade Gu` `[C·V 99]`, Jade on `Moonscar Gu` `[C·V 156]`) raise odds or yield.
   - **Rank-Gap Rules (`MC8`):** No universal ban on refining above one's rank (`[I]`/`MC8`), but higher-rank recipes demand greater primeval essence/stones, higher will-resistance checks, and higher proficiency (`I3`, `[A]`).

---

## 3. Master Summary Table (Chunk 8 — 15 Gu)

| # | Name | Rank | Path | Canon | Primary Role | Refinement Method | Vital-Gu Eligible? |
|---|---|---|---|---|---|---|---|
| 1 | **Little Light Gu** | 1 | Light | `[C·V 62, 63, 106]` | Combat amplifier & fusion component | Station / Personal `[A]` | Yes (poor long-term choice `[I]`) |
| 2 | **Moonglow Gu** | 2 | Moon | `[C·V 106, 156]` | High-damage Rank 2 Moon offense | Personal Fusion `[C·V 106]` | Yes (via `Moonlight Gu` `[C·V 106]`) |
| 3 | **Moonscar Gu** | 2 | Moon | `[C·V 106, 156]` | Long-range (20m) Moon offense | Personal + Environmental `[C·V 156]` | Yes (via `Moonlight Gu` `[C·V 106]`) |
| 4 | **Scar Rock Gu** | 1 | Earth | `[C·V 106, 156]` | Minor rock defense & Moonscar component | Station / Personal `[A]` | Yes (low value `[I]`) |
| 5 | **Jade Skin Gu** | 1 | Earth | `[C·V 62, 63, 100]` | Top Rank 1 defense & dual fusion base | Station / Upgrade `[A]` | Yes `[I]` |
| 6 | **White Jade Gu** | 2 | Earth / Strength | `[C·V 64, 99, 100]` | Premier Rank 2 defense | Personal Fusion + Tusk catalyst `[C·V 99]` | Yes `[I]` |
| 7 | **Four Flavors Liquor Worm** | 2 | Food | `[C·V 105, 121, 326]` | Rank 2 essence-quality converter (`I16`) | Vessel-Immersion Sequential `[C·V 121]` | Yes (via `Liquor Worm` `[I]`) |
| 8 | **Nine Leaf Vitality Grass** | 2 | Wood | `[C·V 106, 112]` | Medical & economic leaf producer | Scarce vault / rare trade / inheritance (`[C·V 106]`; workshop self-replication `[A-deferred]`/`[R]`, was: Rare acquisition / Botanical `[A]`; C3) | Yes `[I]` |
| 9 | **Vitality Leaf** | 1 | Wood | `[C·V 106, 112]` | Expendable healing Gu & trade good | Produced by #8 (`[C·V 106]`; generic Station fallback `[A-deferred]`/`[R]`, was: Produced by #8 / Station `[A]`; C3) | No (expendable `[C·V 494]`) |
| 10 | **Earth Communication Ear Grass** | 2 | Earth / Info | `[C·V 128, 129]` | 300-pace underground/surface scout | Rare / Botanical `[A]` + Bodily Graft `[C·V 128]` | Yes `[I]` |
| 11 | **Tusita Flower** | 3 | Wood / Space `[I]` | `[C·V 160, 163]` | Portable caravan & item storage | Station / Botanical `[A]` | Yes `[I]` |
| 12 | **Water Shield Gu** | 2 | Water | `[C·V 155]` | Water-barrier defense & Sky Canopy input | Station / Spring-side `[A]` | Yes `[I]` |
| 13 | **Sky Canopy Gu** | 3 | Water / Earth | `[C·V 155, 162]` | Rank 3 heavy crystal armor | Personal Fusion `[C·V 155]` | Yes `[I]` |
| 14 | **Digital Shade Gu** | 2 | Information | `[C·V 156, 157]` | Recipe archive & borrowable knowledge (`I17`) | Station / Jade-plate `[A]` | Poor (clan archive tool `[C·V 156]`) |
| 15 | **Revert Gu** | 2 | Refinement | `[C·V 113]` | Reverse refinement (Rank 2 → Rank 1s) | Station / Rare `[A]` | Poor (utility tool `[I]`) |

### 3.1 Unified Moon Gu Feeding Schedule (`C1`)

Identical across `01`, `03`, and `05`: Moon Path petal consumption rises monotonically by Rank (`4/d` → `5–6/d` → `9/d`), grounding `[C·V 156]` ("larger amounts") until **Blood Moon Gu** exits the petal economy (`[C·V 157]`).

| Gu Species (Rank) | Meal & Interval | Daily Rate | Starvation Thresholds | Dietary Trade-Off & Economic Note |
|---|---|---|---|---|
| **Moonlight Gu** (R1) `[impl]` | `2× GU_MoonOrchidPetals` / `0.5` d (`[impl]`, `[C·V 4]`) | `4` petals/d | `maxDays: 2`, `impair: 1d`, `term: 4d` `[impl]` | Low baseline draw; `0.5d` interval; petals wilt in days `[C·V 156]` (slowed in `GU_FeedingPillar` `[impl]`). |
| **Moonscar Gu** (R2) | `5× GU_MoonOrchidPetals` / `1.0` d (`[A]`, `[C·V 156]`) | `5` petals/d *(was: 3/d; C1)* | `maxDays: 4`, `impair: 3d`, `term: 12d` `[A]` | `1.25×` R1 daily draw (`5/d`); lighter than `Moonglow` while trading `3×` burst for `20m` range (`[C·V 106, 156]`). |
| **Moonglow Gu** (R2) | `6× GU_MoonOrchidPetals` / `1.0` d (`[A]`, `[C·V 156]`) | `6` petals/d *(was: 4/d; C1)* | `maxDays: 4`, `impair: 3d`, `term: 12d` `[A]` | `1.5×` R1 daily draw (`6/d`, matches `[C·V 156]` "larger amounts"); rapid petal spoilage favors `GU_FeedingPillar` or advancing to `Blood Moon`. |
| **Golden / Frost / Illusory Moon Gu** (R3) | `9× GU_MoonOrchidPetals` / `1.0` d (`[A]`, `[C·V 156]`) | `9` petals/d | `maxDays: 5`, `impair: 3d`, `term: 15d` `[A]` | `2.25×` R1 draw; heavy petal sink requiring scaled `GU_CultivatedMoonOrchidSpring` gardens (`[C·V 156]`). |
| **Blood Moon Gu** (R3) | Wild beast blood (`1` meal / `7` d `[A]`, `[C·V 157]`) | `0` petals/d | Wild blood / butcher feed `[C·V 157]` | **Dietary pivot:** Drops Moon Orchid petals & `B4` founding lock; trades for wild blood + periodic bleed (`1/3` power `[C·V 157]`). |

---

## 4. Full Gu Specifications (`11 §7` + `S27` Fields)

### 4.1 Little Light Gu (`GU_LittleLightGu`)
- **Rank, Path & Canon:** Rank 1, Light Path (`[C·V 62, 63, 106]`).
- **Diet & Feeding:** `[R]` Diet not stated in Chapters 62–106. `[A]` Luminous/botanical feed using existing Core/mod items: `1× GU_MoonOrchidPetals` or `1× Jade` every `3` days (`[A]`; was: `1× Glowpod / RawFungus` or `0.1 primeval stone dust`; `C6`) so colonies without Moon Orchids can still keep spares for Moonglow attempts.
- **Abilities & Users:** Passive/linked combat support (`[C·V 63, 106]`): while held in the same aperture alongside `GU_MoonlightGu`, doubles `GU_Moonblade` damage (`+100%` `[C·V 63, 106]`); multiple Little Light Gu do **not** stack (`[C·V 106]`). Used by Rank 1–2 Moon Path combatants and apprentices (`[C·V 62, 63]`).
- **Refinement Recipe & Method:**
  - *Canon status:* `[R]` No ingredient list given in Ch. 62–106.
  - *Proposed `[A]` Recipe (Station / Light-focus):* `10× Steel + 2× Jade + 2× GU_MoonOrchidPetals + 25 Primeval Stones` (`[A]`, Work `4000`, planned Chunk 8 `Refinement Workbench` `[A]`; was: `10× Glowstone / Steel`; `C6`).
  - *Failure outcome (`C4` Station method):* Consumes active cauldron batch (`Steel`/`Jade`/petals/stones in progress) and inflicts minor essence exhaustion `[A]`; unstarted queued bills stay intact (`[A]`, `C4`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible (`[I]`), though weak standalone; Rank 1 aperture can activate freely (`[C·V 62]`); Rank 2+ activates at reduced essence cost (`MC8`).
- **Wild Sources & Habitat:** `[A]` Rare wild presence at Moon Orchid caverns (`GU_AuthoredMoonOrchidSpring` minor cohort `[A]`) or light-exposed rock outcrops `[A]`; canonically stocked in clan Gu storage rooms (`[C·V 62]`) and caravan shops (`[C·V 106]`).
- **Managed Production:** `[A]` Refined in batches at the workshop once recipe is unlocked, or purchased from traders (`[C·V 106]`).
- **Trade Value:** `[I]` Moderate Rank 1 price (~`150–250` primeval stones `[A]`; readily buyable in clan shops `[C·V 106]`).
- **Art Needs:** New dormant sprite (small five-pointed milky-white star `[C·V 62, 106]`), wild sprite (optional `[A]`), ability/passive buff icon (`1` UI icon `[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Cheap immediate 2× power spike for early `Moonlight Gu` users (`[C·V 63, 106]`) AND required 2-of-a-kind consumable input for `Moonglow Gu` (`[C·V 106]`).
  - *Advantages:* Lets a Rank 1 cultivator punch above their weight without advancing ranks, then converts cleanly into Rank 2 `Moonglow Gu`.
  - *Costs:* Non-stacking (`[C·V 106]`); extra feeding slot; high risk of ingredient death during `Moonglow Gu` fusion failure (`[C·V 106]`), requiring backup stock or trader cash.
  - *Connections:* `GU_MoonlightGu` `[impl]`, `Moonglow Gu`, `GU_MoonOrchidPetals`, traders, `I3`, `I17`.

---

### 4.2 Moonglow Gu (`GU_MoonglowGu`)
- **Rank, Path & Canon:** Rank 2, Moon Path (`[C·V 106, 156, 157]`).
- **Diet & Feeding:** `[C·V 156]` Moon Orchid petals (`GU_MoonOrchidPetals`), in **larger amounts** than Rank 1 (`[C·V 156]`). `[A]` **`6× GU_MoonOrchidPetals` per meal every `1.0` day (`6/day`**, `maxDays: 4`, `impairAfterStarvingDays: 3`, `terminalAfterStarvingDays: 12` `[A]`, matching §3.1; was: `4/day`; C1; note `[C·V 156]` confirms petals wilt within a few days, making feeding pillars or steady orchid harvests essential!).
- **Abilities & Users:** Fires a water-blue crescent moonblade with **3× the attack power** of `GU_MoonlightGu` at `10 m` range (`[C·V 106]`). Used by Rank 2–3 Moon Path fighters and clan elders (`[C·V 106, 157]`).
- **Refinement Recipe & Method:**
  - *Canon Recipe (`[C·V 106]`):* **`1× GU_MoonlightGu` + `2× GU_LittleLightGu` + Primeval Stones** (`~60–100` stones `[A]`).
  - *Method:* Personal Consciousness Fusion (`[C·V 106]`).
  - *Failure outcome (`[C·V 106]`, `C4` Personal Fusion / `Q9`):* Active stones consumed; **if `Moonlight Gu` is the vital Gu, it survives injured** (`Q9` applicable refinement protection, `3`-day recovery `[C·V 106]`); each non-vital Gu (`Little Light Gu`, or non-vital `Moonlight Gu`) independently risks injury (`3`-day recovery) or permanent death/dissipation (`[C·V 106]`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible if evolved from a vital `Moonlight Gu` (`[C·V 106]`). Rank 1 cultivator faces heavy essence cost + will-resistance check (`[A]`, `MC8`); Rank 2 activates normally; Rank 3 activates cheaply (`MC8`).
- **Wild Sources & Habitat:** `[I]` Artificial fusion species (`[C·V 157]` notes the Moonlight line is a clan-engineered lineage); not wild-spawning (`[I]`).
- **Managed Production:** `[A]` Refined by cultivators from `Moonlight Gu` (produced via `5B` Moon Orchid habitats) + `Little Light Gu`.
- **Trade Value:** `[I]` High Rank 2 combat Gu (~`800–1,200` primeval stones `[A]`; reflects 3× Rank 1 Gu + fusion risk).
- **Art Needs:** New dormant sprite (2× larger translucent water-blue crescent `[C·V 106]`), recoloured/enlarged Moonblade launch/projectile/impact FX (`Textures/ProjectGU/Effects/Moonblade/` tinted intense water-blue `[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Flagship Rank 2 combat power (`3×` Rank 1 damage `[C·V 106]`) and prerequisite base for Rank 3 Moon variants (`Blood Moon`, `Golden Moon`, `Frost Moon`, `Illusory Moon` `[C·V 156, 157]`).
  - *Advantages:* Decisive lethal threat against Rank 2 foes, stone monkeys, and wolf packs (`[C·V 106, 162]`).
  - *Costs:* High Moon Orchid petal consumption + rapid petal spoilage (`[C·V 156]`), forcing players to build `GU_FeedingPillar` preservation and expand managed Moon Orchid springs (`GU_CultivatedMoonOrchidSpring`); fusion failures burn `Little Light Gu` stock (`[C·V 106]`).
  - *Connections:* `GU_MoonlightGu`, `Little Light Gu`, `GU_MoonOrchid`, `GU_FeedingPillar`, `Blood Moon Gu` (and Rank 3 Moon family), `I1`, `I3`, `I4`.

---

### 4.3 Moonscar Gu (`GU_MoonscarGu`)
- **Rank, Path & Canon:** Rank 2, Moon Path (`[C·V 106, 156]`; note Ch. 106 calls the ingredient *Stone Scar Gu* and Ch. 156 calls it *Scar Rock Gu*, producing *Moon Scar / Moonscar Gu*).
- **Diet & Feeding:** `[I]` Moon Orchid petals (`GU_MoonOrchidPetals`, `[C·V 156]` notes Moon Path variants consume petals in larger amounts at Rank 2). `[A]` **`5× GU_MoonOrchidPetals` every `1.0` day (`5/day`**, `maxDays: 4`, `impairAfterStarvingDays: 3`, `terminalAfterStarvingDays: 12` `[A]`, matching §3.1 — lighter than `Moonglow Gu` `[A]`; was: `3/day`; C1).
- **Abilities & Users:** Fires a moonblade with **equal power to `GU_MoonlightGu`**, but **doubles the range to `20 m`** (`[C·V 106, 156]`). Preferred by Rank 2 skirmishers, hunters, and defensive wall shooters (`[I]`).
- **Refinement Recipe & Method:**
  - *Canon Recipe (`[C·V 106, 156]`):* **`1× GU_MoonlightGu` + `1× Scar Rock Gu`** + Primeval Stones (`~50–80` stones `[A]`).
  - *Optional Catalysts / Environmental Method (`[C·V 156]`):* Adding **`Jade` (`jade rock`)** OR refining outdoors **at night under moonlight** raises success rate (`[C·V 156]` explicitly states both!).
  - *Failure outcome:* Consumes stones and optional jade; vital Gu survives injured (`3` days `[C·V 106]`); non-vital Gu may injure or die (`[C·V 106]`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible via `Moonlight Gu` (`[I]`). Same Rank 2 `MC8` profile as `Moonglow Gu`.
- **Wild Sources & Habitat:** `[I]` Artificial clan recipe (`[C·V 156]`); not wild.
- **Managed Production:** Refined by player/clan cultivators (`[C·V 156]`).
- **Trade Value:** `[I]` ~`650–900` primeval stones (`[A]`; lower damage than Moonglow, higher tactical range).
- **Art Needs:** New dormant sprite (pale stone-veined crescent `[A]`), recoloured Moonblade FX (silver-grey crescent `[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Gives `Moonlight Gu` a real **branching build choice** (20m sniper vs 10m 3× burst `Moonglow` `[C·V 106, 156]`) and showcases **environmental refinement** (nighttime moonlight bonus `[C·V 156]`).
  - *Advantages:* Outranges Rank 1–2 foes and wolves (`[I]`), cheaper to fuse than needing two `Little Light Gu`.
  - *Costs:* Lower raw burst damage (`[C·V 156]`); still ties colony to perishable Moon Orchid petals; requires timing outdoor refinement at night or spending Jade (`[C·V 156]`).
  - *Connections:* `GU_MoonlightGu`, `Scar Rock Gu`, Jade mining/trade, RimWorld day/night weather check, `I3`, `I4`.

---

### 4.4 Scar Rock Gu (`GU_ScarRockGu` / Stone Scar Gu)
- **Rank, Path & Canon:** Rank 1, Earth Path (`[C·V 106, 156]`).
- **Diet & Feeding:** `[A]` Natural stone chunks (`1× ChunkSandstone/Granite/Limestone/Slate/Marble` every `5` days, matching `GU_StoneSkinGu` `[impl]`).
- **Abilities & Users:** `[A]` Minor Earth/Moon support: hardens scarred tissue or reduces cut/bleed severity slightly (`[A]`, grounded in name/Moonscar pairing; canon only states it as the Moonscar Gu ingredient `[C·V 106, 156]`).
- **Refinement Recipe & Method:**
  - *Canon status:* `[R]` Ingredients not stated in Ch. 106 or 156.
  - *Proposed `[A]` Recipe (Station):* `2× Stone Chunks + 1× GU_MoonOrchidPetals + 20 Primeval Stones` (`[A]`, planned `Refinement Workbench`).
  - *Failure outcome (`C4` Station method):* Active cauldron charge lost (`queued bills intact`; `C4`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible (`[I]`); Rank 1 standard (`MC8`).
- **Wild Sources & Habitat:** `[A]` Rocky terrain (`GU_SurfaceRocky` alongside `GU_StoneSkinGu` `[impl]`) and rock seeps (`GU_NaturalStoneSpring`).
- **Managed Production:** `[A]` Wild capture/hunting on rocky maps or workshop refinement.
- **Trade Value:** `[A]` `150–220` primeval stones (similar tier to `GU_StoneSkinGu` `[impl]`).
- **Art Needs:** New dormant sprite (scarred grey pebble-beetle `[A]`); wild sprite can recolour `Textures/ProjectGU/Gu/StoneSkinGu/Wild_*` (`[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Essential ingredient unlocking the `Moonscar Gu` branch (`[C·V 106, 156]`) and gives rocky surface maps (`GU_SurfaceRocky`) a second hunting/ecology target.
  - *Advantages:* Easy stone-chunk feeding (`[A]`), turns common stone + Moonlight Gu into 20m range projection.
  - *Costs:* Weak standalone combat utility; competes for `Moonlight Gu` base against `Moonglow Gu`.
  - *Connections:* `Moonscar Gu`, `GU_SurfaceRocky`, `GU_NaturalStoneSpring`, `GU_StoneSkinGu`.

---

### 4.5 Jade Skin Gu (`GU_JadeSkinGu`)
- **Rank, Path & Canon:** Rank 1, Earth Path (`[C·V 62, 63, 99, 100, 106]`).
- **Diet & Feeding:** `[C·V 100]` Consumes **`2 liang` of jade rocks every `10` days**. `[A]` `2× Jade` (native RimWorld `Jade`) every `10` days (`maxDays: 10`, `requireFullMealSpace: true` `[A]`).
- **Abilities & Users:** Surrounds the cultivator's body with a **jade-green defensive glow**; significantly stronger and **more essence-efficient** than `Bronze Skin Gu` and `Stone Skin Gu` (`[C·V 63]`), capable of withstanding up to ~16 simultaneous stone-monkey attacks (`[C·V 100]`). Continuous essence drain scales with incoming attack intensity (`[C·V 100]`).
- **Refinement Recipe & Method:**
  - *Canon status:* `[R]` Canon shows it as a rare natural/traded Rank 1 species (`[C·V 62, 63]`), without a stated Rank 1 recipe.
  - *Proposed `[A]` Recipe (Station / Upgrade):* **`1× GU_StoneSkinGu` + `15× Jade` + `40 Primeval Stones`** (`[A]`, planned `Refinement Workbench` — gives `GU_StoneSkinGu` `[impl]` a direct upgrade path!).
  - *Failure outcome (`C4` Station method):* Active cauldron stones and Jade lost (`queued bills intact`; `C4`); `GU_StoneSkinGu` injured (`3` days) or destroyed if non-vital (`Q9` if vital; `[A]`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible (`[I]`). Rank 1 activates natively; Rank 2+ activates cheaper (`MC8`).
- **Wild Sources & Habitat:** `[I]` Very rare in rocky/jade-veined hills (`GU_SurfaceRocky` rare encounter `[A]`; absent from ordinary clan storage rooms `[C·V 62]`).
- **Managed Production:** `[A]` Refined from `GU_StoneSkinGu` + `Jade` or bought from elite caravans/clan elders (`[C·V 62, 63]`).
- **Trade Value:** `[C·V 62]` **"Most rare Gu in the Skin Gu series; market value second only to the Liquor Worm, sometimes rivalling it"** (~`450–550` primeval stones `[I]`, compared to `600` for Boar Gu `[C·V 62]` and `200` for Stone Skin `[impl]`).
- **Art Needs:** Recolour `Textures/ProjectGU/Gu/StoneSkinGu/` (`Dormant`, `Wild_*`, `Protection`) to translucent jade-green (`[A]`; Ch. 62 confirms Skin Gu series share the flat oval bedbug silhouette!).
- **S27 Functional Significance:**
  - *Why valued:* Best Rank 1 defensive Gu (`[C·V 62, 63]`) AND a **dual-path fusion hub**: fuses with `White Boar Gu` → **White Jade Gu** (`[C·V 99]`) or with `Moonlight Gu` → **Moon Raiment Gu** (`[C·V 106]`).
  - *Advantages:* Lower essence cost per hit than Stone/Bronze Skin (`[C·V 63]`); turns RimWorld `Jade` from a mere beauty/building mineral into a strategic cultivation commodity.
  - *Costs:* Requires `Jade` both to feed (`2/10d`) and to craft (`[A]`), creating mining/caravan pressure; rare on the open market (`[C·V 62]`).
  - *Connections:* `GU_StoneSkinGu`, `GU_WhiteBoarGu`, `White Jade Gu`, `GU_MoonlightGu` (`Moon Raiment` later), RimWorld `Jade` mining/trading.

---

### 4.6 White Jade Gu (`GU_WhiteJadeGu`)
- **Rank, Path & Canon:** Rank 2, Earth / Strength Path (`[C·V 64, 99, 100, 105, 155]`).
- **Diet & Feeding:** `[C·V 100]` Consumes **`8 liang` of jade rocks every `20` days** (**`4×` per meal** vs `Jade Skin Gu`'s `2 liang`, but **`2×` per day** — `8/20d = 0.4/d` vs `2/10d = 0.2/d` — under `[C·V 100]`'s cited intervals, while **eliminating pork feeding completely** `[C·V 100]`; was: `4×` the 10-day Jade rate; C2). `[A]` `8× Jade` every `20` days (`maxDays: 20` `[A]`).
- **Abilities & Users:** Emits a thinner but **>2× stronger white-jade protective light** (`[C·V 100]`), withstanding >30 stone monkeys simultaneously (`[C·V 100]`) and nullifying bare-fist Rank 2 strikes (`[C·V 100]`). Continuous essence drain scales with incoming hit intensity (`[C·V 100]`). Used by Rank 2–3 front-line fighters (`[C·V 100]`).
- **Refinement Recipe & Method:**
  - *Canon Recipe (`[C·V 99]`):* **`1× GU_WhiteBoarGu` + `1× Jade Skin Gu` + Primeval Stones** (`~80–120` stones `[A]`).
  - *Optional Canon Catalyst (`[C·V 99]`):* **`1× Wild Boar King's Tusk`** (`+20%` fusion success rate `[C·V 99]`)!
  - *Method:* Personal Consciousness Fusion (`[C·V 99]`).
  - *Failure outcome:* Stones and tusk consumed; vital Gu survives injured (`3` days), non-vital ingredient (`White Boar` or `Jade Skin`) risks injury or permanent death (`[C·V 99, 106]`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible (`[I]`); Rank 2 standard (`[C·V 100]`). Note: fusing consumes `GU_WhiteBoarGu`, **preserving** all bodily strength already tempered onto the cultivator (`[C·V 100, 105]`), though no further White Boar pulses can be gained afterward.
- **Wild Sources & Habitat:** `[I]` Artificial fusion species (`[C·V 99]`).
- **Managed Production:** Refined by cultivators (`[C·V 99]`); reversible via `Revert Gu` (`[C·V 113]`).
- **Trade Value:** `[I]` ~`1,200–1,600` primeval stones (`[A]`; combines two ~`500–600`-stone Rank 1 Gu + fusion risk).
- **Art Needs:** New dormant sprite (moist white oval jade pebble `[C·V 99]`); recolour `Protection` overlay to lustrous white-jade (`[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Signature Rank 2 tank Gu (`[C·V 100]`), solves `White Boar Gu`'s burdensome 100-pork/boar-corpse feeding treadmill once bodily strength is finished (`[C·V 100]`), and is the stepping stone to Rank 3 **Sky Canopy Gu** (`[C·V 155]`).
  - *Advantages:* >2× defense (`[C·V 100]`); keeps prior White Boar strength (`[C·V 100]`); long 20-day feeding interval ideal for caravans (`[C·V 100]`); wild boar hunting directly yields the `+20%` tusk catalyst (`[C·V 99]`)!
  - *Costs:* Loses future White Boar bodily cultivation if used before finishing; raises Jade upkeep to **`4×` per meal (`8` vs `2 liang`) and `2×` per day (`0.4/d` vs `0.2/d`)** relative to `Jade Skin Gu` (`[C·V 100]`; was: quadruples Jade consumption; C2).
  - *Connections:* `GU_WhiteBoarGu`, `Jade Skin Gu`, `Sky Canopy Gu`, `Revert Gu`, hunting/wild boar tusks, `Jade` economy.

---

### 4.7 Four Flavors Liquor Worm (`GU_FourFlavorsLiquorWorm`)
- **Rank, Path & Canon:** Rank 2, Food Path (`[C·V 105, 121, 326]`).
- **Diet & Feeding:** `[I]` Four-flavor wines / fine wines (`[C·V 121]`). `[A]` `1× Fine Wine` (`Redberry/Honey/Bitter/White` `[C·V 121]`) or `2× Green Bamboo Wine` every `8` days (or `4× Beer` poor substitute `[A]`, following `[C·V 100]` longer-interval rule for Rank 2).
- **Abilities & Users:** **Systemic Rank 2 essence-quality converter (`I16`):** refines **Rank 2 Red Steel primeval essence** upward by one minor **quality** stage only (`[C·V 121, 326]`); **consumers** (aperture-wall nourishment, Rank 2 Gu abilities) determine the resulting potency gain (canon reports refined essence at least twice as efficient at Rank 1 `[C·V 34]`), while higher-rank Rank 2+ conversion ratios (`4:1` extrapolated from Rank 1 `[C·V 29]`) and Rank 2+ potency multipliers (`e.g., 2×`) are **`[A-provisional]` / `[R]`** (was: canon `4:1` volume giving `2×` wall-nourishment potency; C5). Useless at Rank 1 or Rank 3+ (`[I]`, `[C·V 44, 326]`). Used by ambitious Rank 2 cultivators (`[C·V 121]`).
- **Refinement Recipe & Method:**
  - *Canon Recipe (`[C·V 105, 121, 326]`):* **`2× GU_LiquorWorm` + `4× Distinct Wines` (`Redberry Wine` [sour], `Golden Honey Wine` [sweet], `Bitter Shell Wine` [bitter], `White Grains Liquid` [spicy]) + `~400+` Primeval Stones** (`[C·V 121]`).
  - *Method (`[C·V 121]`):* **Sequential Vessel-Immersion Refinement** — the two Liquor Worms fuse inside the first wine jar; as ~100 stones shrink the light ball, each subsequent wine is poured in to swell and sustain the reaction until all four wines are consumed (`[C·V 121]`). Needs a **Refinement Station / Vat** (`[A]`) or dedicated jars.
  - *Failure outcome (`[C·V 121]`, `C4` Sequential Vessel-Immersion method):* Stones spent so far and **wines poured up to the failed stage** are lost (`unpoured subsequent wine jars remain intact` `[A]`, `C4`); the non-vital `Liquor Worm` ingredients roll injury (`3d`) or permanent loss (`[C·V 121]`), while a **vital `Liquor Worm`** is protected per `Q9` (`survives injured/dormant`, `[C·V 106, 121]`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible (`[I]`). Only operates on Rank 2 primeval essence (`[C·V 121, 326]`).
- **Wild Sources & Habitat:** `[I]` Artificial fusion (`[C·V 121]`); not wild.
- **Managed Production:** Refined via recipe (`[C·V 121]`); itself is the ingredient (`×2`) for Rank 3 **Seven Fragrances Liquor Worm** (`[C·V 326]`).
- **Trade Value:** `[I]` Very high Rank 2 value (~`1,800–2,500` primeval stones `[A]`; two rare Liquor Worms + exotic bitter wine + 400 stones).
- **Art Needs:** New dormant sprite (plump silkworm flickering four neon-like colors: red, blue, green, yellow `[C·V 121]`); recoloured `GU_Fx_LiquorWormOrbit` (`Textures/ProjectGU/Effects/LiquorWorm/Manifest.png` tinted/cycled in four colors `[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Extends Chunk 6's `Liquor Worm` converter economy into Rank 2 (`C6-D1`, `I16`, candidate partial answer to `CR50`!), turning wealthy stone reserves into Rank 2 speed and stronger Rank 2 abilities (`[C·V 121]`).
  - *Advantages:* Upgrades Rank 2 essence **quality** one minor stage (`[C·V 121]`), allowing consumer systems (walls/abilities) to realize stronger nourishment and combat output (`Rank 2+ potency multipliers [A-provisional] / [R]`; was: Doubles effective Rank 2 combat/nourishment efficiency; C5).
  - *Costs:* Brutally expensive — consumes **two** precious Liquor Worms, `~400` stones, and **four regionally scarce wines** (especially bitter wine `[C·V 105, 111]`), creating huge incentives for colony brewing diversity and caravan trade!
  - *Connections:* `GU_LiquorWorm` `[impl]`, `I16` converter contract, `C6-D2` brewing, caravan trade (`Bitter Shell Wine`!), Rank 3 `Seven Fragrances Liquor Worm`.

---

### 4.8 Nine Leaf Vitality Grass (`GU_NineLeafVitalityGrass`)
- **Rank, Path & Canon:** Rank 2, Wood Path (`[C·V 106, 112]`).
- **Diet & Feeding:** `[C·V 106]` **Only water and sunlight** — **virtually zero primeval stone upkeep** (`[C·V 106]`). `[A]` Exempt from stockpile food consumption when pawn has daylight/natural moisture (`unroofed` daylight / rainfall or river/`GU_SpiritSpring` cell proximity `[A]`), or `1× RawBerries / MedicineHerbal` (`Healroot`) botanical fallback if sealed indoors (`[A]`; was: `1× Clean Water / RawPlant`; `C6`).
- **Abilities & Users:** Stored as a green grass tattoo on the palm (`[C·V 106]`). By channeling Rank 2 primeval essence (`20%` per leaf; `~4` stones/half-day for 9 leaves `[C·V 106, 112]`), regrows up to **9× `Vitality Leaf` (Rank 1)** which are plucked (`minor pain moodlet/scratch` `[C·V 106, A]`). Used by clan economic/medical specialists (`5` clan-owned grasses in Gu Yue village `[C·V 106]`) and self-reliant cultivators (`[C·V 112]`).
- **Refinement Recipe & Method:**
  - *Canon status:* `[R]` No mortal ingredient recipe given in Ch. 106/112; inherited or clan-held (`[C·V 106]`).
  - *Initial Chunk 8 Acquisition (`C3`):* Enters play **only from scarce, justified sources** — clan vaults (`[C·V 106]`), rare high-value trade/auctions, or inheritance/quest rewards; self-replication from its own leaves is **disabled initially** (`C3`).
  - *Deferred Self-Replicating Recipe (`[A-deferred]` / `[R]`; was: Proposed `[A]` Recipe; C3):* `3× Vitality Leaf + 10× Healroot + 5× Moon Orchid Petals + 120 Primeval Stones` (`[A-deferred]`, requires Wood/Botanical research & sunlight `[A]`; kept as deferred design reference only).
  - *Failure outcome:* Consumes materials and stones if the deferred recipe is ever enabled; `Healroot`/`Vitality Leaves` lost `[A-deferred]`.
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible (`[I]`). Rank 2 essence required for efficient leaf regrowth (`[C·V 106]`); Rank 1 cannot efficiently regrow leaves (`[A]`, `MC8`).
- **Wild Sources & Habitat:** `[I]` Rare wild/inherited botanical Gu (`[C·V 106]`).
- **Managed Production:** Its core purpose IS **managed industrial production of `Vitality Leaf`** (`[C·V 106]`)!
- **Trade Value:** `[I]` Strategic clan asset ("tantamount to owning a gold mine" `[C·V 106]`); `~2,000–3,500` primeval stones (`[A]`; pays for itself in ~5–8 harvests of 400 net stones `[C·V 106]`).
- **Art Needs:** New dormant/palm-insignia icon & plant-like jade-green nine-leaf sprite (`[C·V 106]`), production ability UI icon (`1` `[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Economic backbone & medical factory (`[C·V 106, 112]`): turns spare Rank 2 essence + half a day of work into **450 stones of healing leaves (`~400` net)** at near-zero feeding cost (`[C·V 106]`).
  - *Advantages:* Sustains colony medical supply during crises/wolf tides (`[C·V 112]`) and funds costly Gu fusions (`[C·V 106, 112]`).
  - *Costs:* Takes half a day of pawn labor per 9-leaf harvest (`[C·V 112]`), heavy essence sink (`180%` Rank 2 essence for 9 leaves `[C·V 106]`), and attracts political/faction envy or extortion (`[C·V 106, 112]`).
  - *Connections:* `Vitality Leaf`, RimWorld medical tending, caravan trade, `I15` production contract, `PA-2` specialist jobs.

---

### 4.9 Vitality Leaf (`GU_VitalityLeaf`)
- **Rank, Path & Canon:** Rank 1, Wood Path (`[C·V 106, 112]`).
- **Diet & Feeding:** `[I]` Expendable/consumable leaf Gu harvested from `Nine Leaf Vitality Grass` (`[C·V 106]`). `[A]` Shelf-stable for ~`30` days (`[A]`, or indefinite in `GU_FeedingPillar` / dry storage), no active feeding needed while stockpiled as a consumable (`[A]`).
- **Abilities & Users:** Single-use healing Gu (`[C·V 106, 112]`) usable by any Rank 1+ cultivator (or applied by a medic `[A]`) to rapidly seal wounds and restore blood loss (`[I]`, equivalent to high-potency herbal/industrial heal `[A]`).
- **Refinement Recipe & Method:**
  - *Canon Production (`[C·V 106]`):* Harvested exclusively from `Nine Leaf Vitality Grass` (`20%` Rank 2 essence + ~1.3h work per leaf `[C·V 106, 112]`).
  - *Deferred Fallback Recipe (`[A-deferred]` / `[R]`; was: Optional `[A]` Fallback Recipe; C3):* `3× Healroot + 25 Primeval Stones` at planned `Refinement Workbench` (`[A-deferred]`, kept as a deferred note only — disabled initially so `Nine Leaf Vitality Grass` retains exclusive `Vitality Leaf` supply `[C·V 106]`, `C3`).
  - *Failure outcome (`C4` Station method):* Active cauldron charge wasted if ever enabled (`[A-deferred]`).
- **Vital-Gu & Rank-Gap (`MC8`):** **Not** vital-Gu eligible (expendable single-use Gu `[C·V 494]`). Usable by Rank 1+ with minimal essence (`[I]`).
- **Wild Sources & Habitat:** Produced by `Nine Leaf Vitality Grass` (`[C·V 106]`), not wild-spawning independently.
- **Managed Production:** Harvested directly from `Nine Leaf Vitality Grass` (`[C·V 106]`).
- **Trade Value:** `[C·V 106]` **~50 primeval stones per leaf** (`9` leaves = `450` stones `[C·V 106]`), rising sharply during wolf tides/wars (`[C·V 112]`).
- **Art Needs:** New item/dormant sprite (round dark-green jade leaf `[C·V 106]`).
- **S27 Functional Significance:**
  - *Why valued:* Standard mortal-world currency-grade consumable medicine (`[C·V 106, 112]`).
  - *Advantages:* Instant combat/crisis wound stabilization (`[I]`); high-margin export commodity (`[C·V 106]`).
  - *Costs:* Consumed on use (`[C·V 106]`); requires `Nine Leaf Vitality Grass` owner's essence & time (`[C·V 106, 112]`).
  - *Connections:* `Nine Leaf Vitality Grass`, RimWorld medical tending, caravan trade, `Blood Moon Gu` bleeding counter (`[C·V 157]`).

---

### 4.10 Earth Communication Ear Grass (`GU_EarthCommunicationEarGrass`)
- **Rank, Path & Canon:** Rank 2, Earth / Information Path (`[C·V 128, 129]`).
- **Diet & Feeding:** `[C·V 128]` **Ginseng roots** (easily dried and stored long-term at room temperature in Southern Border forests `[C·V 128]`). `[A]` `2× Dried Ginseng` (`GU_GinsengRoot` `[A]`) every `14` days (`maxDays: 20` `[A]`).
- **Abilities & Users:** Must first be **surgically grafted onto the cultivator's severed ear** (`[C·V 128]`; excruciating pain unless paired with numbing/anesthetic Gu or medical herbs `[C·V 128]`, adapts over 1 day `[C·V 129]`). Once grafted, channeling essence extends sensing roots into earth/stone walls to **hear all movement, heartbeats, and underground/stealthed threats within `300 paces`** (`[C·V 129]`), rivaling Rank 3 recon Gu (`[C·V 128]`).
- **Refinement Recipe & Method:**
  - *Canon status:* `[R]` Found preserved in an `Earth Treasury Flower Gu` in Ch. 128; no ingredient recipe given.
  - *Proposed `[A]` Recipe (Station + Botanical):* `1× GU_SpiritGrass + 6× Dried Ginseng + 60 Primeval Stones` (`[A]`; was: `1× Earth Treasury / Spirit Grass`; `C6`, plus mandatory surgical graft bill/action to activate `[C·V 128]`).
  - *Failure outcome (`C4` Station / Graft):* Active cauldron batch (`Dried Ginseng` / `GU_SpiritGrass` / stones) is consumed on refinement failure (`queued stock untouched`, `C4`); **grafting failure** (or unanesthetized graft) inflicts severe pain/bleed hediff (`[C·V 128, A]`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible (`[I]`), though locked to one cultivator once grafted (`[C·V 128]`). Rank 2 standard (`[C·V 129]`).
- **Wild Sources & Habitat:** `[I]` Rare wild/inheritance botanical Gu (`[C·V 128]`).
- **Managed Production:** `[A]` Refined via rare botanical recipe + **Ginseng farming/foraging** (`GU_Ginseng` `[A]`, forest biomes & herbalists `[C·V 128]`).
- **Trade Value:** `[I]` ~`900–1,400` primeval stones (`[A]`; Rank 3-grade scouting at Rank 2 `[C·V 128]`).
- **Art Needs:** New dormant sprite (yellow-brown shriveled ear with ginseng-like roots `[C·V 128]`), grafted ear overlay/hediff icon (`[A]`), recon pulse FX (`[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Best Rank 2 investigative/scouting Gu (`300 paces` `[C·V 129]`); detects subterranean dangers (centipede/spring caverns `[C·V 129]`), ambushes, and stealth users (`[C·V 127]`).
  - *Advantages:* **Dried ginseng never spoils quickly** unlike Moon Orchid petals (`[C·V 128]`), making it ideal for long wilderness expeditions!
  - *Costs:* Permanent bodily mutilation & agonizing grafting surgery (`[C·V 128]`), requiring medicine/numbing preparation in RimWorld!
  - *Connections:* Ginseng plant/foraging (`03-RESOURCES-PRODUCTION.md`), RimWorld surgery/anesthesia/pain moodlets, underground caverns & raids, stealth counterplay.

---

### 4.11 Tusita Flower (`GU_TusitaFlower`)
- **Rank, Path & Canon:** Rank 3, Wood / Space `[I]` Storage Gu (`[C·V 160, 163]`).
- **Diet & Feeding:** `[R]` Diet not explicitly stated in Ch. 160/163. `[A]` `2× GU_MoonOrchidPetals` or `2× Dried Ginseng / MedicineHerbal` (`Healroot`) every `20` days (`[A]`, Rank 3 long-interval feeding `[C·V 100]`; was: `RawPlant`; `C6`).
- **Abilities & Users:** Shaped like a red lantern with three thick green leaves (`[C·V 160]`). Stores **non-living items** (food rations, dried meat, spare clothing, healing salves, primeval stones, wine jars, loot `[C·V 160, 163]`), eliminating physical carry weight and keeping travel supplies compact (`[C·V 163]`). Used by Rank 2–4 expedition leaders, merchants, and lone cultivators (`[C·V 160, 163]`). **Identity & Custody (`C7`):** `Tusita Flower` itself remains a single `GuRecord` owned by its refiner; stored non-living goods and dormant Gu (`GU_DormantGu`) live inside an isolated `ThingOwner` container keyed to the flower's `GuRecord` ID (`I5` containment boundary `[A]`). **Placing a dormant Gu or item inside `Tusita Flower` NEVER transfers `GuRecord` ownership or allegiance** (`IM7`: containment/residence never grants allegiance) and preserves each contained individual's `GuRecord` identity and state (`C7`).
- **Refinement Recipe & Method:**
  - *Canon status:* `[R]` Chosen from Gu Yue clan vault in Ch. 160; no ingredient recipe given.
  - *Proposed `[A]` Recipe (Station):* `1× GU_SpiritGrass + 10× Jade + 10× Cloth + 120 Primeval Stones` (`[A]`, requires Rank 3 essence or high Rank 2 + stones `[A]`; was: `1× Earth Treasury Flower / Spirit Grass + 10× Steel/Cloth`; `C6`).
  - *Failure outcome (`C4` Station method):* Consumes active cauldron charge (`GU_SpiritGrass`/Jade/Cloth/stones); queued stock untouched (`C4`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible (`[I]`), though usually held as a utility tool. **Rank 2 cultivators CAN hold and activate it** (`[C·V 160, 163]` — Fang Yuan uses it immediately at Rank 3 initial/later Rank 2-3 logistics) at slightly higher essence cost (`MC8`).
- **Wild Sources & Habitat:** `[I]` Vault/inheritance/rare caravan item (`[C·V 160]`).
- **Managed Production:** `[A]` Workshop refinement once recipe unlocked.
- **Trade Value:** `[I]` High utility value (~`1,500–2,500` primeval stones `[A]`; Rank 3 storage Gu).
- **Art Needs:** New dormant sprite (red-lantern flower with three symmetric thick green leaves `[C·V 160]`), UI storage gizmo/tab icon (`[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Solves RimWorld **caravan weight and expedition logistics**: a single cultivator can haul hundreds of primeval stones, wine jars, and rations without pack animals (`[C·V 163]`).
  - *Advantages:* Enables multi-day cavern delves, distant trade runs, and rapid loot extraction (`[C·V 160, 163]`).
  - *Costs:* Rank 3 essence cost per open/close (`MC8`), feeding upkeep, high acquisition price; cannot store living creatures (`[C?]`/`[I]`).
  - *Connections:* Caravan & underground hauling (`PA-6`), primeval stone transport, wine/food logistics, `I3`, `I5` containment boundary.

---

### 4.12 Water Shield Gu (`GU_WaterShieldGu`)
- **Rank, Path & Canon:** Rank 2, Water Path (`[C·V 155]`, also noted as an *aqua defense Gu* in Ch. 155).
- **Diet & Feeding:** `[R]` Not stated in Ch. 155. `[A]` `2× Beer` or `2× RawRice / GU_SpiritGrass` (or natural river / `GU_SpiritSpring` proximity `[A]`) every `14` days (`[A]`; was: `2× Clean Water / Fish`; `C6`).
- **Abilities & Users:** Projects a Rank 2 water-barrier shield against incoming physical and elemental hits (`[I]`). Crucially serves as the **required second Rank 2 ingredient** for **Sky Canopy Gu** (`[C·V 155]`).
- **Refinement Recipe & Method:**
  - *Canon status:* `[R]` Exchanged via clan battle merits in Ch. 155; no ingredient recipe given.
  - *Proposed `[A]` Recipe (Station / Water-side):* `1× GU_StoneSkinGu + 5× Jade + 60 Primeval Stones` (`[A]`, bonus success near river or `GU_SpiritSpring` water `[A]`; was: `(or Beast Skin Gu) + 4× Fish/Water`; `C6`).
  - *Failure outcome (`C4` Station + Environmental):* Active cauldron stones and Jade consumed; terrain/spring anchor is unaffected (`C4`); `GU_StoneSkinGu` rolls `3d` injury or permanent loss (`Q9` protected if vital Gu `[A]`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible (`[I]`); Rank 2 standard (`MC8`).
- **Wild Sources & Habitat:** `[A]` Riverbank / spring water habitats (`GU_NaturalSpringBank` rare aquatic cohort `[A]`) and clan merit exchanges (`[C·V 155]`).
- **Managed Production:** `[A]` Refined at workshop or bought from clan/caravan traders.
- **Trade Value:** `[I]` ~`600–900` primeval stones (`[A]`).
- **Art Needs:** New dormant sprite (blue water-droplet beetle `[A]`), recoloured shield/protection overlay (translucent blue `[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Accessible Rank 2 defensive option AND the bottleneck ingredient for advancing `White Jade Gu` into Rank 3 `Sky Canopy Gu` (`[C·V 155]`).
  - *Advantages:* Fire-resistant water shield (`[I]`) + unlocks Rank 3 defensive tier (`[C·V 155]`).
  - *Costs:* High risk of dying as the non-vital ingredient during `Sky Canopy Gu` fusion failure (explicitly happened to Fang Yuan on his first attempt in Ch. 155 `[C·V 155]`!).
  - *Connections:* `White Jade Gu`, `Sky Canopy Gu`, `GU_NaturalSpringBank`, clan merit/trade economy.

---

### 4.13 Sky Canopy Gu (`GU_SkyCanopyGu`)
- **Rank, Path & Canon:** Rank 3, Water / Earth Defense (`[C·V 155, 162]`).
- **Diet & Feeding:** `[R]` Not stated in Ch. 155/162. `[A]` `10× Jade + 2× GU_SpiritGrass` (plus optional water/spring proximity `[A]`) every `25` days (`[A]`, following `[C·V 100]` Rank 3 ~monthly interval; was: `2× Clean Water/Fish`; `C6`).
- **Abilities & Users:** Manifests a thick **milky-white crystal light armor** enveloping the cultivator's full body (`[C·V 155, 162]`). Completely blocks swarms of venomous insects/centipedes and absorbs massive melee/beast-king blows (`[C·V 162]`), draining primeval essence continuously under heavy attack (`[C·V 162]`). Capstone Rank 3 defense for elders and expedition bosses (`[C·V 155, 162]`).
- **Refinement Recipe & Method:**
  - *Canon Recipe (`[C·V 155]`):* **`1× White Jade Gu` + `1× Water Shield Gu` (or Aqua Defense Gu) + Primeval Stones** (`~200–300` stones `[A]`).
  - *Method:* Personal Consciousness Fusion (`[C·V 155]`).
  - *Failure outcome (`[C·V 155]`):* Stones consumed; non-vital ingredient (`Water Shield Gu` in Ch. 155) **can die outright** (`[C·V 155]`), while surviving Gu are injured (`3` days `[C·V 106]`).
- **Vital-Gu & Rank-Gap (`MC8`):** Vital-Gu eligible (`[I]`). Rank 3 optimal; Rank 2 can activate briefly at crushing essence drain (`[C·V 129, 162]`, `MC8`).
- **Wild Sources & Habitat:** `[I]` Artificial Rank 3 fusion (`[C·V 155]`).
- **Managed Production:** Refined from `White Jade Gu` + `Water Shield Gu` (`[C·V 155]`).
- **Trade Value:** `[I]` ~`2,500–4,000` primeval stones (`[A]`; Rank 3 premier armor).
- **Art Needs:** New dormant sprite (fist-sized semicircular milky-white spotted ladybug `[C·V 155]`), full-body milky-white crystal armor overlay (`[C·V 162]`).
- **S27 Functional Significance:**
  - *Why valued:* Complete **Rank 1 → Rank 2 → Rank 3 defensive craft chain** starting from existing `GU_StoneSkinGu` and `GU_WhiteBoarGu`! Turns a colony's early hunting/mining investments into endgame mortal survivability against beast kings and Rank 3 combat (`[C·V 162]`).
  - *Advantages:* Swarm immunity & Rank 3 boss tanking (`[C·V 162]`).
  - *Costs:* Steep essence burn under sustained attack (`[C·V 162]`), `Jade` feeding burden, and high failure loss risk (`Water Shield Gu` death `[C·V 155]`).
  - *Connections:* `White Jade Gu`, `Water Shield Gu`, `GU_WhiteBoarGu`, `Jade Skin Gu`, Chunk 6 essence capacity, underground cavern boss encounters.

---

### 4.14 Digital Shade Gu (`GU_DigitalShadeGu`)
- **Rank, Path & Canon:** Rank 2, Information Path (`[C·V 156, 157]`).
- **Diet & Feeding:** `[C·V 156]` Explicitly fed by the **clan** while owned by the Secret Hall elder (`[C·V 156]`); low-cost maintenance (`[C·V 156]` notes it is "easier to refine and had a low cost"). `[A]` `1× GU_MoonOrchidPetals` or `1× Cloth / WoodLog` every `14` days (`[A]`; was: `1× Ink/Wood/Paper`; `C6`).
- **Abilities & Users:** Fist-sized silkworm with colourful glass-like compound eyes (`[C·V 156]`), color-coded by stored recipe rank (green=Rank 1, red-black=Rank 2, white=Rank 3, orange/yellow=Rank 4, purple=Rank 5 `[C·V 156, 157]`). Injecting primeval essence projects stored recipes onto white jade plates (`[C·V 156]`). **Identity & Custody (`C7`):** `Digital Shade Gu` remains a single `GuRecord` owned exclusively by its refiner or clan elder/institution (`[C·V 156]`); **borrowing (`[C·V 156, 157]`) grants temporary read/projection activation permission via `IGuAccessPolicy` (`I8`) without transferring `GuRecord` ownership or changing will/allegiance** (`owner retains full custody & recall rights` `[C·V 156, 157]`), while transcribed recipes copy into the borrower's `I17` personal recipe store (`PA-3`). Directly implements Chunk 8 **recipe knowledge storage & transcription (`I17`, `CR12`)** alongside books like `GU_AncestralMoonlightManual`.
- **Refinement Recipe & Method:**
  - *Canon status:* `[R]` Noted as easy/low-cost to refine (`[C·V 156]`), exact ingredients unstated.
  - *Proposed `[A]` Recipe (Station):* `5× Cloth + 5× Jade + 40 Primeval Stones` (`[A]`, planned `Refinement Workbench`; was: `2× Glowpod/Insect`; `C6`).
  - *Failure outcome (`C4` Station method):* Consumes active cauldron charge (`Cloth`/Jade/stones); queued materials and existing clan reference plates stay intact (`C4`).
- **Vital-Gu & Rank-Gap (`MC8`):** Poor vital-Gu choice (non-combat archive tool `[I]`). Rank 1–5 can project recipes if permitted (`[C·V 156]` shows rank-gated access by authority/will, not aperture rank!).
- **Wild Sources & Habitat:** `[I]` Refined clan/sect tool (`[C·V 156]`).
- **Managed Production:** Refined at workshop to transcribe and safeguard clan recipes (`[C·V 156]`).
- **Trade Value:** `[I]` Blank: ~`300–500` stones (`[A]`); loaded with Rank 2–3 recipes: `2,000–10,000+` stones (`[I]`, analogous to White Bone recipe selling for `600,000` at Rank 3–4 scale `[C·V 268]`).
- **Art Needs:** New dormant sprite (fist-sized silkworm with golden-luster shell and glass compound eyes `[C·V 156]`, code-tinted green/red-black/white/orange/purple by stored rank `[C·V 156]`!), white jade reading-plate prop or UI recipe-projection icon (`[A]`).
- **S27 Functional Significance:**
  - *Why valued:* Canon's native **anti-leak recipe vault** (`[C·V 156]`) — solves CR12 (`how recipes are recorded and transmitted`) and gives `I17` (personal recipe knowledge) an authentic, stealable, borrowable, rank-gated physical vessel!
  - *Advantages:* Enables clan elders to grant time-limited/rank-gated recipe access without surrendering ownership (`[C·V 156, 157]`).
  - *Costs:* Requires feeding upkeep (`[C·V 156]`) and physical security (secret room/vault) against espionage or aura suppression (`[C·V 157]`).
  - *Connections:* `I17` progression/knowledge store, `GU_AncestralMoonlightManual`, Society Core authority/clan halls (`Chunk 11`), `I8` permissions.

---

### 4.15 Revert Gu (`GU_RevertGu`)
- **Rank, Path & Canon:** Rank 2, Refinement Path (`[C·V 113]`).
- **Diet & Feeding:** `[R]` Not stated in Ch. 113. `[A]` `2× Natural Stone Chunks` (`ChunkSandstone`..`Marble`) or `1× GU_PrimevalStone` every `14` days (`[A]`, matches stone-like appearance `[C·V 113]`; was: `Primeval Stone Dust`; `C6`).
- **Abilities & Users:** Palm-sized flat black oval stone with a blinking white-lined eye pattern (`[C·V 113]`). Executes **reverse-refinement (`CR15`)**: decomposes a fused **Rank 2 Gu** back into its **Rank 1 ingredient Gu** (e.g., `White Jade Gu` → `White Boar Gu` + `Jade Skin Gu` `[C·V 113]`). Used by refinement specialists, salvage workshops, and cultivators pivoting paths (`[I]`). **Identity & Custody (`C7`):** On successful reverse refinement, the **1 Rank 2 parent `GuRecord` ID is cleanly retired** in `GuIndividualRegistry` (preventing ghost claims), **2 distinct Rank 1 `GuRecord`s** are restored from provenance or minted cleanly (`[A]`) and **owned by the `Revert Gu` operator** (or spawned as unowned dormant items if run as unaligned disassembly `[A]`), while `Revert Gu` itself retains its unchanged `GuRecord` ID and owner custody (`C7`).
- **Refinement Recipe & Method:**
  - *Canon status:* `[R]` Sold by Jia Fu's caravan in Ch. 113; no ingredient recipe given.
  - *Proposed `[A]` Recipe (Station):* `5× ChunkGranite / ChunkMarble + 1× Scar Rock Gu + 100 Primeval Stones` (`[A]`, planned `Refinement Workbench`).
  - *Failure outcome (`C4` Station & Reverse Refinement):* When **crafting `Revert Gu`** at a Station, active stones and chunks are lost while `Scar Rock Gu` rolls non-vital injury/loss (`Q9` if vital); when **operating `Revert Gu` in reverse refinement**, `Revert Gu` is NOT consumed (`retains identity`), spent activation stones are lost, and the target Rank 2 Gu remains intact/injured rather than half-decomposed (`conservation`; `C4`, `C7`).
- **Vital-Gu & Rank-Gap (`MC8`):** Poor vital-Gu choice (utility tool `[I]`). Rank 2+ activates normally; Rank 1 pays rank-gap essence surcharge (`MC8`).
- **Wild Sources & Habitat:** `[I]` Rare caravan trade item (`[C·V 113]`) or Refinement Path workshop product (`[A]`).
- **Managed Production:** `[A]` Refined at workshop once unlocked.
- **Trade Value:** `[C·V 113]` Less contested than Relic Gu, but specialized high value (`~1,000–1,800` primeval stones `[A]`).
- **Art Needs:** New dormant sprite (flat black oval stone with blinking white-lined eye `[C·V 113]`).
- **S27 Functional Significance:**
  - *Why valued:* Implements **reverse refinement (`CR15`)**, making fusion mistakes or shifting clan needs recoverable! Lets a player reclaim `White Boar Gu` (to train bodily strength on another colonist) or `Moonlight Gu` (to re-found a locally extinct Moon Orchid habitat `B4`!) from an existing Rank 2 Gu (`[I]`).
  - *Advantages:* Protects against dead-end choices and enables Gu recycling across generations of colonists.
  - *Costs:* Loses the primeval stones and catalysts spent on the original Rank 2 fusion (`[I]`); costly to acquire (`[C·V 113]`).
  - *Connections:* `White Jade Gu`, `Moonglow Gu`, `Moonscar Gu`, `5B` Moonlight founding (`B4`), `I3`, `I5` custody transitions (1 Rank 2 ID → 2 Rank 1 IDs).

---

## 5. System Dependency Summary for Chunk 8

| Chunk 8 Content / Feature | Interfaces (`File 20`) | Existing Systems Reused |
|---|---|---|
| Fusion recipes consuming existing Gu (`Moonglow`, `Moonscar`, `White Jade`, `Four Flavors`, `Sky Canopy`) | `I1`, `I3`, `I4`, `I5` | `GuIndividualRegistry`, `GuRefinementProcess` (extended from will-only to recipe fusion) |
| Reverse refinement (`Revert Gu`) | `I3`, `I5` | `GuIndividualRegistry` (retire Rank 2 parent ID cleanly; mint/restore 2 Rank 1 IDs owned by operator; `Revert Gu` keeps custody; `C7`) |
| Vessel-immersion (`Four Flavors Liquor Worm`) & rank-2 conversion | `I1`, `I15`, `I16` | `GU_LiquorWorm`, `C6-D2` alcohol brewing, `GuFeeding` |
| Environmental modifiers (`Moonscar` night moonlight / jade; `Water Shield` spring water) | `I3`, `I4` | `Building_GuSpiritSpring`, RimWorld sky/glow & terrain queries |
| Recipe knowledge & borrowing (`Digital Shade Gu`) | `I8`, `I17` | `GU_AncestralMoonlightManual`, `IGuAccessPolicy` (`read-only projection, zero ownership transfer`; `C7`), `Pawn Activity Architecture` (`PA-3`, `PA-9`) |
| `Nine Leaf Vitality Grass` → `Vitality Leaf` production | `I1`, `I15` | RimWorld medicine/tending, caravan trade, `Building_GuFeedingPillar` |
| `Earth Communication Ear Grass` grafting & scouting | `I3`, `I5` | RimWorld surgery/hediffs, underground caverns, `GU_StealthScales` counterplay `[C·V 127]` |
| `Tusita Flower` portable storage | `I5` | Caravan hauling, isolated `ThingOwner` keyed to flower's `GuRecord` (`no custody/allegiance change on stored Gu`; `C7`) |
