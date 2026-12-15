# 04. Gu Advancement Families and Alternative Refinement Methods

Gate C planning reference for **Gu rank-up lineages** and **refinement execution models** (`PA-8`, `CR14–CR16`, `CR43`), strictly verified against Chapters ≤ 838.

**Labels:** `[impl]` already in Project GU; `[C·V n]` verified in Chapter *n* (≤ 838, URLs in [SOURCES.md](SOURCES.md)); `[C?]` reported, not chapter-verified; `[I]` interpretation; `[A]` gameplay adaptation; `[R]` research needed.

---

## 1. Gu Advancement Families (Rank-Up & Branching Lines)

Canon advancement is **never a linear XP bar**: fusing lower-rank Gu into a higher-rank Gu usually **keeps and amplifies one primary ability while discarding secondary ones** (`[C·V 105]`, e.g. `White Jade Gu` keeps defense and drops `White Boar Gu`'s strength activation `[C·V 100, 105]`, though prior permanent bodily gains stay on the body `[C·V 100]`). Many families diverge at Ranks 2–3 into incompatible specializations or dead ends.

### 1.1 Moonlight Gu Family (`[impl]`, `[C·V 106, 156, 157]`)
- **Origin:** Created by First Gen Gu Yue via reverse fusion (`[C·V 157]`).

| Rank | Species | Canon Recipe / Branch | Key Effect Shift & Tradeoff |
|---|---|---|---|
| **1** | `GU_MoonlightGu` `[impl]` | Root species | Crescent moonblade (`10m` `[C·V 106]`); `4` petals/day `[impl]` |
| **2** | **Moonglow Gu** | `Moonlight Gu (1)` + `2× Little Light Gu (1)` `[C·V 106]` | `3×` damage (`10m`); higher petal demand `[C·V 106, 156]` |
| **2** | **Moonscar Gu** | `Moonlight Gu (1)` + `Scar Rock Gu (1)` (`+ Jade` or `night moonlight` bonus) `[C·V 106, 156]` | Same damage as R1, **2× range (`20m`)** `[C·V 106, 156]` |
| **2** | **Moonwhirl Gu** | `Moonlight Gu (1)` + `Whirlwind Gu (1)` `[C·V 106]` | Green **curved-trajectory** moonblade `[C·V 106]` |
| **2** | **Moon Raiment Gu** | `Moonlight Gu (1)` + `Jade Skin Gu (1)` `[C·V 106]` | Rare defensive/Moon line reaching Rank 5 `[C·V 106]` |
| **3** | **Blood Moon Gu** | `Moonglow Gu (2)` + `Blood Essence Gu` `[C·V 157]` | Continuous bleeding; **switches diet from petals to wild blood** (`1/3` power during monthly bleed `[C·V 157]`) |
| **3** | **Golden Moon Gu** | `Moonglow Gu (2)` + `[R]` `[C·V 156]` | Classic heavy golden moonblade burst; high petal cost `[C·V 156]` |
| **3** | **Frost Moon Gu** | `Moonglow Gu (2)` + `[R]` `[C·V 156]` | Chilling/slowing icy moonblade; high petal cost `[C·V 156]` |
| **3** | **Illusory Moon Gu** | `Moonglow Gu (2)` + `[R]` `[C·V 156]` | Creates shadow decoy clone; feeds into Rank 4 `Moonshadow` `[C·V 156]` |
| **4** | **Moonshadow Gu** | `Illusory Moon Gu (3)` + `[R]` `[C·V 156]` | Suppresses enemy aperture essence (`60%` R3 / `30%` R4 / `15%` R5 `[C·V 156]`) |
| **5** | **Moonlight Treasure King Gu** | From `Moon Raiment Gu (2)` lineage + `[R]` `[C·V 106]` | Rank 5 apex of the rare `Moon Raiment` line `[C·V 106]` |

### 1.2 Liquor Worm Family (`[impl]`, `[C·V 105, 121, 326]`)
- **Rule (`[C·V 44, 326]`):** Each tier refines **only its matching rank's primeval essence quality** upward by one minor stage (`4:1` at R1 `[C·V 29]`; **consumers** determine potency, and Rank 2–4 conversion ratios and Rank 2+ potency multipliers are **`[A-provisional]` / `[R]`**; `C5`). **No Rank 5 exists** because its creator died prematurely (`[C·V 326]`).

| Rank | Species | Canon Recipe / Branch | Notes & Trap Branches |
|---|---|---|---|
| **1** | `GU_LiquorWorm` `[impl]` | Root species | Refines Rank 1 Green Copper essence `[C·V 29, 44]` |
| **2** | **Four Flavors Liquor Worm** | `2× Liquor Worm (1)` + `Redberry, Golden Honey, Bitter Shell, White Grains` wines `[C·V 121, 326]` | Refines Rank 2 Red Steel essence `[C·V 121, 326]` |
| **3** | **Seven Fragrances Liquor Worm** | `2× Four Flavors (2)` + `7 types of spices` `[C·V 326]` | Refines Rank 3 White Silver essence `[C·V 105, 326]` |
| **4** | **Nine Eyes Liquor Worm** | `2× Seven Fragrances (3)` + `9 distinct hundred-beast-king eyeballs` `[C·V 326]` | Refines Rank 4 Yellow Gold essence (`~200,000` stones total `[C·V 326]`) |
| **2→3** | *Moon Harbinger Gu (2) → Seven Fragrances (3)* | Gu Yue clan recipe (`[C·V 105]`, ingredients `[R]`) | Alternative clan path to Rank 3 Seven Fragrances `[C·V 105]` |
| **2→3** | *White Chrysalis (2) → Mist Perspiring Butterfly (3)* | Common trap route (`[C·V 105]`, ingredients `[R]`) | White Chrysalis has **no ability**; Butterfly **loses essence refinement** and **degenerates back to Liquor Worm** if underfed `[C·V 105]` |

### 1.3 Boar & Skin Defense / Strength Families (`[impl]`, `[C·V 62, 64, 99, 100, 155]`)
- **Skin Gu Series (Rank 1 peers, `[C·V 62]`):** `Beast Skin Gu` (cheapest, broadest evolutions) · `Stone Skin Gu` `[impl]` · `Iron Skin Gu` · `Bronze Skin Gu` · `Jade Skin Gu` (rarest, lowest essence drain `[C·V 62, 63]`). *(Proposed `[A]` bridge in Chunk 8: `Stone Skin Gu + 15 Jade` → `Jade Skin Gu`.)*
- **White Boar + Jade Skin Defense Line:**
  - `GU_WhiteBoarGu (1)` + `Jade Skin Gu (1)` *(+ optional `Wild Boar King Tusk` for `+20%` success `[C·V 99]`)* → **`White Jade Gu (2)`** (`[C·V 99, 100]`; drops pork diet for Jade, keeps prior Boar strength).
  - `White Jade Gu (2)` + `Water Shield Gu (2)` → **`Sky Canopy Gu (3)`** (`[C·V 155]`).
  - `White Jade Gu (2)` → **`Heavenly Mugwort Gu (3)`** (`[C·V 64]`, co-ingredients `[R]`, anti-moonblade armor).
- **Black Boar Hair-Armor Line:**
  - `GU_BlackBoarGu (1)` + `Green Silk Gu (1)` → **`Black Mane Gu (2)`** → **`Steel Mane Gu (3)`** (`[C·V 64]`, co-ingredients `[R]`).

### 1.4 Other Verified Advancement Families (≤ Ch. 838)

| Family | Chain & Canon Basis | Key Progression Mechanic |
|---|---|---|
| **Heavenly Essence Treasure Lotus** | `Treasure Lotus (3)` `[1 natural spring]` → `Monarch Lotus (4)` `[+7 springs]` → `King Lotus (5)` `[+9 springs]` → `Imperial Lotus (6)` `[+11 springs]` (`[C·V 163, 308]`) | Each rank **consumes the lower-rank Lotus** (`[C·V 308]`) and sacrifices multiple active natural spirit springs (`[C·V 163]`)! |
| **Bone Spear** | `Bone Spear Gu (1)` → `Spiral Bone Spear Gu (2)` (`[C·V 268]`) | Standard commercial Bone Path attack upgrade line |
| **Stealth** | `Stealth Rock Gu (1)` + `Fish Scale Gu (1)` → `Stealth Scales Gu (2)` (`[C·V 121, 127]`) | Upgrades body-only invisibility into full body + gear concealment (`[C·V 121]`) |
| **Recording** | `Digital Shade Gu (2)` → `Photo-Audio Gu (3)` (`[C·V 156]`) | Upgrades visual-only projection to audio + visual recording (`[C·V 156]`) |
| **Fire Gaze** | `Fire Eye Gu (3)` + `Sight Blow Gu` → `Fire Pupil Gu (4)` (`[C·V 548]`) | Converts single-use investigative eye Gu into permanent gaze attack Gu (`[C·V 548]`) |
| **Relic Gu Series** | `Green Copper (1)`, `Red Steel (2)`, `White Silver (3)`, `Yellow Gold (4)`, `Purple Crystal (5)` (`[C·V 111, 469]`) | Parallel mortal-tier consumables; not fused from each other (`[C·V 469]`) |

---

## 2. Refinement & Acquisition Methods (`PA-8`)

| Method Category | Canon / Adaptation Status | How It Works | Gameplay Niche & Best Fit |
|---|---|---|---|
| **1. Single-Gu Will Enforcement** | `[impl]`, `[C·V 20, 129, 162, 197]` | Pour primeval essence into a wild or captured Gu to erase its wild/prior-owner will (`1.75×` harder if owned `[impl]`). Higher-rank aura (e.g., Rank 6 Spring Autumn Cicada) suppresses lower-rank Gu instantly (`[C·V 20, 162]`). | Taming wild captures (`GU_CaptureWildGu` (JobDef)), claiming looted/traded Gu (`GU_DormantGu`). |
| **2. Borrowing Without Refinement** | `[C·V 156, 157]` | Owner's will concedes temporary activation/projection access to an authorized user via `IGuAccessPolicy` (`I8`) **without changing `GuRecord` ownership, custody, or allegiance** (`Digital Shade Gu` in Secret Hall `[C·V 156, 157]`; `C7`). Transcribed recipes enter borrower `I17` store (`PA-3`). | Clan libraries, shared institutional tools (`Society Core` / `Chunk 11`). |
| **3. Personal Consciousness Fusion** | `[C·V 99, 106, 121, 155]` | Cultivator meditates, merges ingredient Gu wills into a light sphere, and feeds primeval stones (which dissolve to powder `[C·V 99]`). Success scales with multitasking, species familiarity, and catalysts (`[C·V 99]`). | Core Chunk 8 personal fusions (`Moonglow`, `Moonscar`, `White Jade`, `Sky Canopy`). |
| **4. Sequential Vessel-Immersion** | `[C·V 121]` | Ingredient Gu fuse inside liquid-filled containers; materials/wines are poured sequentially as stones shrink the sphere (`Four Flavors Liquor Worm` `[C·V 121]`). | Multi-liquid/alchemical recipes (`Four Flavors Liquor Worm`, potions/brews `[A]`). |
| **5. Elemental Technique Refinement** | `[C·V 829, 830, 831]` | Refiner uses specialized medium/path techniques: **Fire**, **Smoke**, **Ice** (ice snakes), **Water**, **Water-Fire contrast**, **Starlight**, and **Soul-fire** (`consecutive toss` `[C·V 831]`). | **Workshop / Station (`I15`)** & proficiency (`I17`): matching or contrasting methods raise yield/speed (`[C·V 829, 830]`). |
| **6. Station / Assembly-Line Stone Nest** | `[C·V 707, 830]` (Future Immortal) + `[A]` Workbench | **Stone Nest:** multi-floor sinkhole + pillar where dozens/hundreds of hairy men execute `1` step each (`Airsac Gu` >12 steps `[C·V 707]`), fed by centralized qi currents. Prevents recipe theft and lowers per-worker skill needed (`[C·V 707]`). | Chunk 8: **Refinement Workbench (`[A]`)** for mortal bills (`PA-8`). Immortal era: Stone Nest mass factories (`I12`, `I15`). |
| **7. Environmental & Sacrificial Refinement** | `[C·V 152, 156, 163, 404, 469]` | Uses ambient conditions or major sacrifices: **abundant moonlight** (`Moonscar` `[C·V 156]`), **spirit spring sacrifice** (`Treasure Lotus` `[C·V 163]`), **beast + human sacrifice** (`Man-Beast` `[C·V 152]`), **enemy killer move** (`Fixed Immortal Travel` `[C·V 404]`). Also **region-of-refinement determines regional origin** (`[C·V 469]`). | Outdoor night bonuses (`Moonscar`), spring-proximity workshops, high-risk dark/immortal rituals, future regional walls (`CR38`). |
| **8. Reverse Refinement & Salvage** | `[C·V 105, 113, 157, 671, 831]` | Four distinct forms:<br>• **Decompose Gu** (`Revert Gu` retires 1 fused Rank 2 `GuRecord` and restores/mints 2 Rank 1 `GuRecord`s owned by operator — or unowned dormant items if unaligned — while `Revert Gu` keeps its custody `[C·V 113]`, `C7`);<br>• **Create lower species** (1st Gen `Moonlight Gu` `[C·V 157]`);<br>• **Reverse-engineer recipe** (`5,000` copies at Grandmaster `[C·V 671]`);<br>• **Batch-split salvage** (splitting 1 failed item out of 10 mid-craft `[C·V 831]`). | Chunk 8 ships `Revert Gu` (`CR15`); recipe reverse-engineering waits for Refinement II (`CR13`); degeneration handles unfed transformations (`[C·V 105]`). |

---

## 3. Method-Dependent Refinement Failure Outcomes & Protections (`CR8`, `CR16`, `Q9`, `Q20`, `C4`)

Refinement failures do **not** obey a single universal penalty (`Q20`, `C4`); lost materials, surviving ingredients, and Gu outcomes depend on the execution method below:

| Method | Material & Stone Outcome on Failure (`Q20`, `C4`) | Gu & Cultivator Outcome (`[C·V 99, 106, 121, 155, 831]`) |
|---|---|---|
| **1. Single-Gu Will Enforcement** (`[impl]`) | Incremental `essenceSpent` / work ticks on `GuRefinementProcess` are non-refunded (`[impl]`); zero consumable reagents lost. | Target Gu survives unharmed (`[impl]`); rank-mismatched forced suppression triggers mental/essence backlash (`[C·V 19, 162]`). |
| **3. Personal Consciousness Fusion** (`[C·V 99, 106, 155]`) | Active primeval stones (reduced to powder `[C·V 99]`) and catalytic fusion inputs (`Boar King Tusk` `[C·V 99]`, `Jade` `[C·V 156]`) are consumed (`[C·V 106]`). | Non-vital ingredient Gu roll independently to survive injured (`~3` days recovery `[C·V 106]`) or die permanently (`Little Light Gu` `[C·V 106]`, `Water Shield Gu` `[C·V 155]`). **Vital Gu follows `Q9` below.** |
| **4. Sequential Vessel-Immersion** (`[C·V 121]`) | Consumes active stones spent so far and **liquids/wines poured up to the failed stage** (`[C·V 121]`); unpoured later-stage jars stay intact (`[A]`). | Contained ingredient Gu suffer severe `3d` injury or permanent loss (`Four Flavors` attempt `[C·V 121]`), subject to `Q9` vital-Gu survival. |
| **5–6. Station Workbench & Batch Craft** (`[C·V 829, 831]`) | Only the failed unit's active cauldron/hearth charge is consumed (`batch-split salvage` preserves intact units `[C·V 831]`); queued unstarted bills and reusable stations stay intact (`[A]`). | Any non-vital Gu component in the active charge rolls injury/loss (`Q9` if vital); purely material station recipes lose only the active batch (`[A]`). |
| **7. Environmental & Sacrificial** (`[C·V 152, 156, 163]`) | Environmental modifiers (`night moonlight`, `spring proximity`) never consume/damage world terrain or springs on failure (`[A]`); explicit sacrificial rites (`Treasure Lotus` `[C·V 163]`, `Man-Beast` `[C·V 152]`) consume committed sacrifices. | Minor environmental failures cost only essence/reagents; failed high-tier sacrificial rituals inflict heavy internal backlash (`[C·V 152]`, `C6-D8`). |
| **8. Reverse Refinement (`Revert Gu`)** (`[C·V 113]`) | Spent primeval stones are lost; **`Revert Gu` is NOT consumed** (`[A]`). | Target Rank 2 Gu stays intact or suffers `3d` dormancy injury rather than half-splitting (`conservation`; `C4`, `C7`). |

1. **Vital Gu Protection (`[C·V 106, 494]`, `CR8`, `Q9`, `C4`):** During a **failed applicable refinement attempt**, a living cultivator's **vital Gu never dies** — it retains persistent `GuRecord` identity and suffers injury/dormancy recovery (`~3` in-game days `[C·V 106]`; retrying while injured sharply lowers success odds `[C·V 106]`) plus meaningful essence/backlash cost. *Boundary (`Q9`):* this protection covers applicable refinement backlash only, NOT unrelated lethal destruction, cultivator death, or deliberate self-destruction (`[C·V 494]`).
2. **Safeguard Gu (`[C·V 286, 469]`):** Special Refinement Path Gu (`Green Mountain Remains Gu` protects a non-vital core Gu `[C·V 286]`; `Immediate Success Gu` boosts odds `[C·V 469]`; `Undefeated Hundred Battles Gu` guarantees 100% success `[C·V 286]`).
3. **Soul / Mental Fatigue (`[C·V 121, 831]`):** Complex multitasking (`[C·V 121]`) and soul-path refinement (`[C·V 831]`) exhaust mental/soul stamina on repeated attempts (`[A]` temporary fatigue/strain hediff).
