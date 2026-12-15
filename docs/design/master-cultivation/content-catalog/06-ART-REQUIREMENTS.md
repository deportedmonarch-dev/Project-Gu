# 06. Artwork Requirements and Reusable Asset Opportunities

Gate C art inventory checked directly against `Textures/ProjectGU/` in this worktree, cross-referenced with Chunk 6 ([15 §15.3](15-CHUNK-6-CONTENT-CATALOG.md#153-presentation-observable-gameplay)) and Immortal Slice ([19 §19.6](19-IMMORTAL-CONTENT-CATALOG.md#196-artwork-summary)). **Planning only; no images generated.** Production uses the accepted `vanilla-art` skill V2 pipeline (`S18`, `S23`) when separately authorized.

---

## 1. Existing Asset Inventory (`Textures/ProjectGU/`)

| Folder | Existing Files (`[impl]`) | Reuse Potential |
|---|---|---|
| `Textures/ProjectGU/` | `MoonOrchidHabitat.png`, `PrimevalStone.png`, `SlateFissureEntrance.png`, `SpiritSpring.png`, `SpiritSpringSeep.png`, `SpringPitEntrance.png`, `StonePassage.png` | `PrimevalStone.png` serves all stone UI/item needs; `SpiritSpring*` reuses directly in blessed lands (`19 §19.4`). |
| `Buildings/GuFeeding/` | `FeedingAltar.png`, `LargeStorageBowl.png`, `SmallStorageBowl.png` | Already covers mortal & blessed-land storage bowls and altars. |
| `Buildings/GuHuntingWorkbench/` | `WorkbenchA_{east,north,south,west}.png`, `WorkbenchB_{east,north,south,west}.png` | Variant B or tinted wooden bench can prototype early Refinement Workbench, though a dedicated hearth/cauldron sprite is cleaner for Chunk 8. |
| `Effects/LiquorWorm/` | `Manifest.png` (4×1) | **Direct code-tint/cycle reuse** for `Four Flavors Liquor Worm` (4-color neon cycling `[C·V 121]`), `Seven Fragrances`, and `Nine Eyes`! |
| `Effects/Moonblade/` | `Launch.png` (4×1), `Projectile.png`, `Trail.png` (4×1), `Impact.png` (4×2) | **Direct code-tint & scale reuse** for `Moonglow Gu` (intense water-blue, larger `drawSize`), `Moonscar` (silver-grey), `Golden Moon` (gold), `Frost Moon` (icy white), `Blood Moon` (blood red)! |
| `Effects/WillEnforcement/` | `Currents.png` (4×1), `SuppressionField.png` | **Direct reuse** for personal consciousness fusion & vessel-immersion refinement effects (tinted by Rank/Path in code). |
| `Effects/HopeSpirit.png` | `HopeSpirit.png` | Reusable as generic floating mote/qi fleck base if tinted (`19 §19.1` qi motes). |
| `Gu/BlackBoarGu/` | `Wild_{east,north,south,west}.png` | Shares silhouette pattern with `WhiteBoarGu` (`Dormant.png` in `WhiteBoarGu` can be tinted dark charcoal for Black Boar if needed). |
| `Gu/LiquorWorm/` | `Dormant.png`, `Wild_{east,north,south}.png` | **Direct tint reuse** for `Four Flavors Liquor Worm` (quad-color tint/shader `[C·V 121]`) until custom 4-color dormant art is drawn. |
| `Gu/MoonlightGu/` | `Dormant.png`, `Wild_{east,north,south}.png` | **Direct tint/scale reuse** for `Moonglow Gu` (2× larger crescent, water-blue `[C·V 106]`) and `Blood Moon Gu` (crimson). |
| `Gu/StoneSkinGu/` | `Dormant.png`, `Protection.png`, `Wild_{n,s,e,w}.png`, `Dessicated_{n,s,e}.png` | **High-value series reuse!** Canon Ch. 62 confirms `Iron Skin`, `Bronze Skin`, `Stone Skin`, `Beast Skin`, and `Jade Skin` share the same flat oval bedbug form (`[C·V 62]`)! Recolouring `Dormant`, `Wild`, and `Protection` covers **all Skin Gu**, plus `Water Shield` (`blue` Protection) and `White Jade` (`moist white` Protection) placeholders! |
| `Items/MoonlightManual/` | `MoonlightManual.png`, `_Open_{e,n,s}.png`, `_Vertical_{e,n,s}.png` | **Recolour/variant reuse** for any future path manuals (`BookBase`) with cover-color tinting. |
| `Items/AlcoholSoakedLure/` | `LureA.png`, `LureB.png` | Reusable for future scent lures (`meat/blood lure` tinted red `[A]`). |
| `MoonOrchid/`, `SpiritGrass/`, `SpiritGrassBank/`, `Items/` | `MoonOrchid/Colony{A,B}`, `MoonOrchidPetals`, `MoonOrchidSeeds`, `SpiritGrass/*`, `SpiritGrassBank/*`, `Terrain/PrimevalQiRichSoil` | Covers all `5B` botanical & cavern terrain needs. |
| `UI/Abilities/` | `BlackBoarCultivation.png`, `LiquorWormRefinement.png`, `Moonblade.png`, `WhiteBoarCultivation.png` | `Moonblade.png` recolours for `Moonglow`/`Moonscar`/`Blood Moon`; `LiquorWormRefinement.png` recolours for `Four Flavors`. |
| `UI/Aperture/` | `Cracks.png`, `GuFallback.png`, `Rank1_{Base,Highlights,SeaMask,WallMask}.png`, `RefinementCurrents.png` | `GuFallback.png` cleanly covers un-sprited prototype Gu in tabs; `Cracks.png` and `RefinementCurrents.png` already exist! |

---

## 2. Chunk 8 Art Requirements (Minimal New Set vs. Ideal Set)

To unblock Chunk 8 engineering quickly without waiting on dozens of sprites, art splits into **Zero-Cost Code Reuse** (10+ assets covered immediately) and **New Hand-Crafted Sprites** (only where silhouettes differ genuinely from existing `Textures/ProjectGU/`).

### 2.1 Zero-Cost Code Reuse / Recolouring for Chunk 8
| Content | Reused Asset | Adjustment |
|---|---|---|
| `Jade Skin Gu` (Dormant, Wild, Protection) | `Gu/StoneSkinGu/*` (`[C·V 62]` same series shape) | Tint translucent jade-green |
| `Scar Rock Gu` (Wild, Protection) | `Gu/StoneSkinGu/*` | Tint scarred dark slate |
| `Moonglow Gu` FX & Ability Icon | `Effects/Moonblade/*`, `UI/Abilities/Moonblade.png` | Scale `1.35×`, tint deep water-blue (`[C·V 106]`) |
| `Moonscar Gu` FX & Ability Icon | `Effects/Moonblade/*`, `UI/Abilities/Moonblade.png` | Tint pale silver-stone (`[C·V 106]`) |
| `Four Flavors Liquor Worm` FX & Ability Icon | `Effects/LiquorWorm/Manifest.png`, `UI/Abilities/LiquorWormRefinement.png` | Multi-hue / warm amber-prism tint (`[C·V 121]`) |
| `White Jade Gu` Protection Overlay | `Gu/StoneSkinGu/Protection.png` | Tint luminous white-jade (`[C·V 100]`) |
| `Water Shield Gu` Protection Overlay | `Gu/StoneSkinGu/Protection.png` | Tint translucent aqua-blue (`[C·V 155]`) |
| Personal & Vessel Fusion Aura | `Effects/WillEnforcement/*` | Tint by recipe path (`Moon`, `Food`, `Earth`) |

### 2.2 New Art Needed for Chunk 8 (18 New Assets — or 11 in Lean Tier)

| Asset | Priority | Canon Visual Reference | Notes |
|---|---|---|---|
| **1. `Little Light Gu` Dormant** | **High** (Chunk 8) | Five-pointed milky-white star (`[C·V 62, 106]`) | Distinct silhouette; used as icon + item |
| **2. `Moonglow Gu` Dormant** | **Medium** (can reuse tinted `MoonlightGu` initially) | 2× larger translucent water-blue crescent (`[C·V 106]`) | Distinctly richer crystal look than R1 |
| **3. `Moonscar Gu` Dormant** | **Medium** (can fallback to `GuFallback` / tinted R1) | Stone-veined silver crescent (`[C·V 106]`) | Differentiates range vs burst branch visually |
| **4. `Scar Rock Gu` Dormant** | **Low** (can tint `StoneSkinGu/Dormant`) | Scarred grey pebble-bug | Optional polish |
| **5. `White Jade Gu` Dormant** | **High** (Chunk 8) | Moist white oval pebble with jade luster (`[C·V 99]`) | Completely different from flat bedbug Skin Gu |
| **6. `Four Flavors Liquor Worm` Dormant** | **High** (Chunk 8) | Plump silkworm with 4 color bands/glow (`[C·V 121]`) | Iconic Rank 2 centerpiece |
| **7. `Nine Leaf Vitality Grass` Dormant + Ability Icon** | **High** (Chunk 8, 2 assets) | Jade-green transparent stem with 9 round dark-green leaves (`[C·V 106]`) | Distinct plant-Gu + leaf-harvest icon |
| **8. `Vitality Leaf` Item / Dormant** | **High** (Chunk 8) | Single round dark-green jade leaf (`[C·V 106]`) | High-visibility medical/trade stack item |
| **9. `Earth Communication Ear Grass` Dormant + Grafted Icon** | **High** (Chunk 8, 2 assets) | Yellow-brown shriveled small ear with ginseng roots (`[C·V 128]`) | Signature investigative & surgical visual |
| **10. `Tusita Flower` Dormant + Gizmo Icon** | **High** (Chunk 8, 2 assets) | Red-lantern flower with 3 symmetric thick green leaves (`[C·V 160]`) | Distinct storage Gu + button icon |
| **11. `Water Shield Gu` Dormant** | **Medium** (can tint `StoneSkinGu` initially) | Droplet-shaped aqua beetle (`[A]`) | Optional polish |
| **12. `Sky Canopy Gu` Dormant + Armor Overlay** | **High** (Chunk 8, 2 assets) | Fist-sized milky-white spotted ladybug (`[C·V 155]`); crystal armor glow (`[C·V 162]`) | Capstone Rank 3 defense |
| **13. `Digital Shade Gu` Dormant (tintable)** | **High** (Chunk 8) | Fist-sized silkworm with golden shell & glass compound eyes (`[C·V 156]`) | Draw greyscale/mask so code tints green/red-black/white/orange/purple by rank (`[C·V 156]`)! |
| **14. `Revert Gu` Dormant** | **High** (Chunk 8) | Flat black oval stone with white-lined blinking eye (`[C·V 113]`) | Iconic reverse-refinement tool |
| **15. `Refinement Hearth / Workbench` (4 dirs)** | **High** (Chunk 8, 4 directional sprites) | Stone/wood refinement table with cauldron & vessel slots (`[A]`) | Can prototype with `WorkbenchB` while art is drawn |
| **16. `Green Bamboo Wine` & `4 Wines` Items** | **High** (Chunk 8, 2–5 sprites) | Bamboo-wrapped jar (`Green Bamboo Wine`), generic tintable bottle (`4 Wines`) | `1` jar sprite + `1` tintable wine bottle covers all 5 wines! |
| **17. `Ginseng` Plant & `Dried Ginseng` Item** | **High** (Chunk 8, 2 sprites) | Wild ginseng plant + bundled dried root (`[C·V 128]`) | Feeds `Earth Communication Ear Grass` |
| **18. `Boar King Tusk` Item** | **Medium** (Chunk 8, 1 sprite) | Snow-white curved boar tusk (`[C·V 99]`) | Could reuse RimWorld `ElephantTusk` scaled down as prototype |

**Lean Chunk 8 Art Count:** By reusing `StoneSkinGu` tints for `Jade Skin / Scar Rock / Water Shield`, `Moonblade` tints for `Moonglow / Moonscar`, `WorkbenchB` temporarily, and `1` tintable wine bottle + `1` tintable `Digital Shade Gu`, **Chunk 8 launches cleanly with ~14–16 new core sprites** (plus the `16` Rank 2–5 aperture masks already budgeted in Chunk 6 `15 §15.3`).

---

## 3. Cross-Reference: Chunk 6 & Immortal Slice Art (Already Planned)

For completeness, Chunk 6 (`15 §15.3`) and I-1 (`19 §19.6`) already require:
- **Chunk 6:** `16` Aperture tab masks (Ranks 2–5 × 4 layers), `2–3` integrity/scar overlays (`Cracks.png` already exists!), `1` tintable Relic Gu dormant sprite (covers all 5 ranks `C6-D7`), `1` Green Bamboo Wine jar (`C6-D2`).
- **Immortal I-1:** `1` qi mote fleck (`HopeSpirit.png` reusable), `3` land-grade badges, `4` entrance gate sprites (`2 states × 2 sides`), `2` world icons (`placed`, `dropped`), `4` Rank 6 Green Grape aperture textures, `2–3` Dao mark icons, `1` land-edge fog/void border.

---

## 4. Future Content Art Needs (Chunks 10–14 & Beyond)

- **Moonlight Lineage (R3–R5):** `Golden/Frost/Illusory/Blood Moon` can recolour `Moonglow` dormant + `Moonblade` FX; `Moon Raiment` / `Moonshadow` need `2` new sprites.
- **Strength / Bone Path:** `All-Out Effort Gu` (dark-brown metallic rhinoceros beetle `[C·V 286]`), `Bitter Strength`, `Self-Reliance`, `Bone Spear` projectile, and **beast-phantom glow silhouettes** (boar/bear/crocodile/horse/bull/turtle `[C·V 307]`).
- **Logistics & Information:** `Primeval Elder Gu` (crystal sphere with cloud old man `[C·V 268]`), `East Window Gu` (square-carapace ladybug `[C·V 490]`), `Poison Vow Gu`, `Paper Crane Gu`, `Stargate Gu`, `Moving Perspective Cup`.
- **Blessed-Land Ecology & Industry:** `Iron Shell Flower`, `Star Fragment Grass`, `Pink Rabbit`, `Earth Skin Pig`, `Guts Gu` / `Airsac Gu`, `Hairy-Man Stone Nest` structure (`[C·V 707]`), `Gu Tower` (`[C·V 548]`).
