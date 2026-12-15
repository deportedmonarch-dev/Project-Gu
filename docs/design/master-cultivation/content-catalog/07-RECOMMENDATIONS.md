# 07. Prioritized Implementation Recommendations

Gate C sequencing and architecture recommendations connecting the Chunk 8 catalog ([01](01-CHUNK8-REFINEMENT.md)) and broader Rank 1–5 catalog ([02](02-GU-CANDIDATES.md)–[05](05-FEEDING-ECONOMY-MATRIX.md)) to interfaces `I1`–`I18` ([20-SHARED-INTERFACES.md](../20-SHARED-INTERFACES.md)) and existing Project GU systems. **Planning only; no implementation authorized.**

---

## 1. Wave 0: Pre-Chunk 8 Foundations & Fixes (Unblockers)

| # | Recommendation | Interfaces & Systems | Why First (`S2`, `S16`, `20`) |
|---|---|---|---|
| **W0-1** | **Derive `GU_FeedingPillar` storage filter from `GuSpeciesDef.feeding`** (`S16` follow-up 1) | `Defs/ThingDefs/GU_FeedingFurniture.xml`, `Building_GuFeedingPillar` | Currently hardcodes 8 ThingDefs (`Meat_Pig`, `Beer`, `GU_MoonOrchidPetals`, 5 stone chunks). Every new Chunk 8 diet (`Green Bamboo Wine`, `4 Wines`, `Jade`, `Dried Ginseng`, `GU_SpiritGrass` — `Water/Fish` removed per `C6`) is blocked from Feeding Altar preservation until derived dynamically. |
| **W0-2** | **Stabilize Chunk 8 Parallel Gate contracts** (`20-SHARED-INTERFACES.md`) | **`I3`** (Requirement Schema), **`I15`** (Production Process), **`I16`** (Essence Converter), **`I17`** (Progression Store), plus Chunk 6's `I1`, `I4`, `I5` | Required gate before Refinement Workshop I starts alongside I-1 (`20`, `16.6`). Keeps refinement, containment, and activation cleanly separated (`MC8`) and reuses Chunk 6's `I4` durable process and `I17` store. |
| **W0-3** | **Confirm lean art scope & mobilize `vanilla-art` worker separately** | `Textures/ProjectGU/`, [06-ART-REQUIREMENTS](06-ART-REQUIREMENTS.md) | Reusing `StoneSkinGu` tints, `Moonblade` FX tints, `LiquorWorm` orbit tints, and `1` tintable `Digital Shade Gu` cuts new Chunk 8 art from ~26+ sprites to **~14–16 lean sprites** so code never stalls on art. |

---

## 2. Wave 1: Chunk 8 Core Refinement Loop (First Playable Slice)

Ship the minimum interconnected refinement mechanics together so players immediately get **choice, risk, vital-Gu protection, and existing-Gu payoffs**:

| # | Recommendation | Interfaces & Systems | Gameplay Payoff |
|---|---|---|---|
| **W1-1** | **Extend `GuRefinementRules` & `GuRefinementProcess` to Recipe Fusion** | `I1`, **`I3`**, `I4`, **`I5`**, `GuIndividualRegistry.Refinement.cs` | Separates allegiance will-enforcement (`[impl]`) from recipe creation/fusion (`PA-8`). Handles multi-Gu consumption (`GuRecord` retirement on success, independent injury/death rolls on failure), primeval stone consumption, optional catalysts (`+20%` Boar Tusk `[C·V 99]`), and **vital-Gu failure protection (`CR8`, `[C·V 106, 494]`)**. |
| **W1-2** | **Add Personal Fusion + Refinement Workbench (`PA-8`) + Environmental Modifiers** | `I3`, `I4`, **`I15`**, `GU_SpiritSpring` | Supports seated personal consciousness fusion (`[C·V 99]`), bill-based `Refinement Hearth / Workbench` (`[A]`), and outdoor night/moonlight (`Moonscar` `[C·V 156]`) or spring-water proximity bonuses. |
| **W1-3** | **Activate `I17` Recipe Knowledge + `Digital Shade Gu` + `PA-9` Proof** | **`I17`**, `I8`, `GU_AncestralMoonlightManual`, `PA-3`, `PA-9` | Implements recipe knowledge inside the `I17` progression store (distinct from proficiency/attainment `C6-D3`). `Digital Shade Gu` (`[C·V 156]`) provides physical, color-coded, borrowable recipe archives without custody transfer (`I5`). Serves as the ratified `PA-9` bounded T2 qualification-gating proof! |
| **W1-4** | **Ship First 6 Chunk 8 Gu (Moon Dual-Branch + Jade/White Jade Defense)** | `GU_MoonlightGu`, `GU_WhiteBoarGu`, `GU_StoneSkinGu`, `I3`, `I5` | **Moon line:** `Little Light Gu` + `Moonglow Gu` (3× burst) vs `Scar Rock Gu` + `Moonscar Gu` (20m sniper + night bonus). **Defense line:** `Jade Skin Gu` + `White Jade Gu` (`+20%` Boar King Tusk hunting loop; keeps Boar bodily strength while dropping pork upkeep `[C·V 100]`). |

---

## 3. Wave 2: Chunk 8 Economic, Medical, Investigative & Converter Depth

Rounds out the full 15-Gu Chunk 8 lineup so refinement impacts colony medicine, brewing, surgery, caravans, and recovery (`S27`):

| # | Recommendation | Interfaces & Systems | Gameplay Payoff |
|---|---|---|---|
| **W2-1** | **Ship `Four Flavors Liquor Worm` + Multi-Wine Economy** | **`I16`**, **`I15`**, `GU_LiquorWorm`, `C6-D2` Brewing | Exercises `I16` at Rank 2 (`4:1` conversion `[C·V 29, 121]`) and introduces **sequential vessel-immersion refinement** (`[C·V 121]`). Makes `Redberry`, `Golden Honey`, `White Grains`, and regionally scarce `Bitter Shell Wine` (`[C·V 105, 111]`) drive brewing and caravan trade. |
| **W2-2** | **Ship `Nine Leaf Vitality Grass` → `Vitality Leaf`** | **`I15`**, `I1`, RimWorld Medical/Trade | Adds the colony's first Rank 2 **essence-to-commodity production Gu** (`water + sunlight` upkeep; `20%` R2 essence → `50`-stone healing leaf `[C·V 106]`). **Initial acquisition comes only from scarce, justified sources** (clan vaults, rare trade/auctions, inheritance/quest rewards; self-replication & generic `Healroot → Vitality Leaf` crafting are `[A-deferred]`/`[R]`; C3). |
| **W2-3** | **Ship `Earth Communication Ear Grass` + `Ginseng`** | `I3`, `I5`, RimWorld Surgery/Hediffs, Underground Maps | Introduces **shelf-stable `Dried Ginseng`** (`[C·V 128]`), **surgical grafting** with pain/numbing preparation (`[C·V 128]`), and **300-pace subterranean/stealth recon** (`[C·V 129]`). |
| **W2-4** | **Ship `Tusita Flower`, `Revert Gu`, `Water Shield Gu`, `Sky Canopy Gu`** | `I3`, **`I5`**, `GuIndividualRegistry` | `Tusita Flower` solves expedition/stone haul weight (`[C·V 160, 163]`); `Revert Gu` implements **reverse refinement (`CR15`)** (`White Jade` → `White Boar + Jade Skin` `[C·V 113]`); `Water Shield + Sky Canopy` finishes the Rank 1→2→3 defense chain (`[C·V 155]`). |

---

## 4. Wave 3: Post-Chunk 8 Expansions & Immortal-Economy Bridges

| Priority | Target Chunk / Slice | Interfaces & Systems | Content to Pull From This Catalog |
|---|---|---|---|
| **P1** | **Chunk 9 (I-2 Living Blessed Land)** | `I10`, `I12`, **`I15`**, **`I18`**, `C6-H1` | Add **Thunder Strike Wood** (`[C·V 829]`) salvage after lightning tribulations (`CR54`); implement **`I18` Gu collection & population accounting** + **`Earth Treasury Flower Gu`** (`[C·V 63]`) / hibernation environments (`[C·V 671]`) for scaling toward `1M+` blessed-land Gu (`[C·V 409]`). |
| **P2** | **Chunk 10 (Combat Cultivators)** | `I2`, `I3`, `CR19`, `CR20` | Add **Blood Moon Gu** (`[C·V 157]`, wild-blood diet pivot), **Golden/Frost/Illusory Moon** (`[C·V 156]`), **Chainsaw Golden Centipede** (`[C·V 129]`), and the **All-Out Effort + Bitter Strength + Self-Reliance** beast-phantom Strength Path set (`[C·V 286, 307]`). |
| **P3** | **Chunk 11 (Clan Academy & Society Core)** | `I8`, `I17`, `PA-3`, `PA-5` | Activate **Swimword Gu** merit boards (`[C·V 127]`), **Poison Vow Gu** contracts (`[C·V 268]`), **Digital Shade Gu** institutional lending (`[C·V 156]`), and **elder stipends** (`100–300` stones/week `[C·V 155]`). |
| **P4** | **Chunk 12–15 (I-3/I-4 & Regional World)** | `I12`, `I15`, `I18`, `CR33`, `CR36`, `CR38` | **Heavenly Essence Treasure Lotus** (`50` stones/day vs spring destruction `[C·V 163, 273]`), **Hairy-Man Stone Nests** (`[C·V 707]` `I15` assembly lines), **Blessed-Land Food Chains** (`Pink Rabbits`, `Earth Skin Pigs`, `Star Fragment Grass ↔ Starlight Firefly` `[C·V 490]`), **Stargate / Moving Perspective Cup** (`[C·V 469]`), and **Regional Origin Rule** (`[C·V 469]`). |

---

## 5. Explicit Deferrals, Risks & Owner Decisions Needed

1. **Owner Content Policy Gate (`15 §15.1`):** `Man-Beast Life Burial Gu` (`[C·V 152]`) and `Blood Skull Gu` (`[C·V 197]`) involve cannibalism/kin-slaughter. Kept out of Chunk 8 until explicit owner content policy.
2. **`[A]` Recipes vs Canon Gaps:** `Little Light Gu`, `Scar Rock Gu`, `Jade Skin Gu`, `Nine Leaf Vitality Grass`, `Earth Communication Ear Grass`, `Tusita Flower`, `Water Shield Gu`, `Digital Shade Gu`, and `Revert Gu` have no ingredient lists in Chapters ≤ 838. Chunk 8 uses clearly marked `[A]` recipes (`01`) and never claims them as canon.
3. **Relic Gu Craftability (`C6-D7`):** Kept non-craftable in Chunk 8 so trader/opportunity scarcity holds (`15 §15.1`); revisit in Refinement II only if the owner wants high-tier Relic crafting.
4. **Reserved Topics (`26`):** Dream realms and Fate Gu are strictly excluded pending separate owner deliberation.
