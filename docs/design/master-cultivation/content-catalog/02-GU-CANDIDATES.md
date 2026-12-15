# 02. Named Rank 1–5 Gu Candidate Catalog

Gate C planning catalog of **85 named mortal Gu (Ranks 1–5)** across cultivation, combat, defense, economic, medical, logistical, investigative, communication, refinement, and governance roles (`S27`).

**Labels:** `[impl]` already in Project GU; `[C·V n]` verified in Chapter *n* (≤ 838, URLs in [SOURCES.md](SOURCES.md)); `[C?]` reported in secondary/prior docs, not chapter-verified; `[I]` interpretation; `[A]` gameplay adaptation; `[R]` research needed.

**Strict scope:** All entries are Rank 1–5 mortal Gu (Rank 6+ Immortal Gu belong to future immortal expansions, except where noted as a lineage endpoint like `Heavenly Essence Treasure Imperial Lotus`). No content introduced after Chapter 838, and no dream-realm or Fate Gu material is included.

---

## 1. Existing Implemented Baseline (`[impl]`, 6 Gu)

| # | Name | Rank | Path | Canon | Role | Why Valued (`S27`) | Dependencies |
|---|---|---|---|---|---|---|---|
| 1 | **Hope Gu** (`GU_HopeGu`) | 1 | Human | `[impl]`, `[C·V 4]` | Awakening | Opens a mortal's aperture; quantity scales awakening pressure/aptitude test | `GU_SpiritSpring`, awakening ceremony |
| 2 | **Moonlight Gu** (`GU_MoonlightGu`) | 1 | Moon | `[impl]`, `[C·V 19, 106]` | Attack | Signature clan ranged combat Gu; root of 4+ Rank 2 Moon branches | `GU_MoonOrchidPetals`, `GU_MoonOrchid` (`5B`), Chunk 8 recipes |
| 3 | **Liquor Worm** (`GU_LiquorWorm`) | 1 | Food | `[impl]`, `[C·V 14, 29, 34, 44]` | Cultivation support | Refines Rank 1 essence **quality** up 1 minor stage (`4:1` `[C·V 29]`); **consumers** determine potency; canon reports refined essence at least twice as efficient (`[C·V 34]`; was: for `2×` potency; C5); higher-rank coefficients provisional; advances to Four Flavors | `GU_SpiritSpring`, `Beer` / Green Bamboo Wine (`C6-D1`, `C6-D2`), `I16` |
| 4 | **Black Boar Gu** (`GU_BlackBoarGu`) | 1 | Strength | `[impl]`, `[C·V 62, 64, 111]` | Bodily strength | Permanently adds 1 boar's strength; stacks with White Boar Gu (`[C·V 111]`) | `Meat_Pig` / boar corpses, `GU_SurfaceForest`, `Black Mane Gu` |
| 5 | **White Boar Gu** (`GU_WhiteBoarGu`) | 1 | Strength | `[impl]`, `[C·V 62, 63, 100]` | Bodily strength | Permanently adds 1 boar's strength; fuses with `Jade Skin Gu` → `White Jade Gu` | `Meat_Pig` / boar corpses, `GU_SurfaceForest`, `White Jade Gu` |
| 6 | **Stone Skin Gu** (`GU_StoneSkinGu`) | 1 | Earth | `[impl]`, `[C·V 62]` | Defense | Cheap, stone-chunk-fed Rank 1 armor; colony early-game defense | Stone chunks, `GU_SurfaceRocky`, `Jade Skin Gu` `[A]` |

---

## 2. Chunk 8 Initial Refinement Lineup (15 Gu — Full Specs in [01](01-CHUNK8-REFINEMENT.md))

| # | Name | Rank | Path | Canon | Role | Why Valued (`S27`) | Dependencies |
|---|---|---|---|---|---|---|---|
| 7 | **Little Light Gu** | 1 | Light | `[C·V 62, 63, 106]` | Combat support / Material | +100% `Moonlight Gu` damage; `×2` consumed to fuse `Moonglow Gu` | `Moonlight Gu`, `Moonglow Gu`, traders |
| 8 | **Scar Rock Gu** | 1 | Earth | `[C·V 106, 156]` | Defense / Material | Fuses with `Moonlight Gu` → `Moonscar Gu` (20m range) | Stone chunks, `Moonscar Gu`, `GU_SurfaceRocky` `[A]` |
| 9 | **Jade Skin Gu** | 1 | Earth | `[C·V 62, 63, 99, 100]` | Defense / Dual hub | Top Rank 1 defense (`2 liang` jade/10d); fuses into `White Jade` or `Moon Raiment` | RimWorld `Jade`, `White Boar Gu`, `Moonlight Gu` |
| 10 | **Vitality Leaf** | 1 | Wood | `[C·V 106, 112]` | Medical / Trade | Consumable healing Gu worth ~50 primeval stones; stabilizes war wounds | `Nine Leaf Vitality Grass`, RimWorld tending |
| 11 | **Moonglow Gu** | 2 | Moon | `[C·V 106, 156]` | Attack | 3× `Moonlight Gu` damage; prerequisite for Rank 3 Moon variants | `Moonlight Gu`, `2× Little Light Gu`, `GU_MoonOrchidPetals` |
| 12 | **Moonscar Gu** | 2 | Moon | `[C·V 106, 156]` | Long-range attack | 20m sniper moonblade; environmental moonlight/jade fusion bonus | `Moonlight Gu`, `Scar Rock Gu`, `GU_MoonOrchidPetals` |
| 13 | **Four Flavors Liquor Worm** | 2 | Food | `[C·V 105, 121, 326]` | Cultivation support | Rank 2 essence-**quality** converter (`I16`); consumers determine potency (`R2 ratio/potency [A-provisional]/[R]`; was: turns stones + 4 wines into Rank 2 speed/power; C5) | `2× Liquor Worm`, 4 wines (sour/sweet/bitter/spicy), `I16` |
| 14 | **White Jade Gu** | 2 | Earth / Strength | `[C·V 64, 99, 100]` | Defense | >2× `Jade Skin` defense; drops pork diet for Jade (`8 liang/20d`); keeps Boar strength | `White Boar Gu`, `Jade Skin Gu`, Boar Tusk (`+20%`), `Jade` |
| 15 | **Nine Leaf Vitality Grass** | 2 | Wood | `[C·V 106, 112]` | Production / Economic | Eats only water + sunlight; turns Rank 2 essence into 9× `Vitality Leaf` (~400 net stones) | `Vitality Leaf`, sunlight/water, `I15`, clinic/trade |
| 16 | **Earth Communication Ear Grass** | 2 | Earth / Info | `[C·V 128, 129]` | Investigative / Scout | 300-pace ground-hearing scout; non-perishable ginseng diet; surgical ear-graft | Dried ginseng, RimWorld surgery/anesthesia, caverns |
| 17 | **Water Shield Gu** | 2 | Water | `[C·V 155]` | Defense / Material | Water-barrier shield; required input to fuse Rank 3 `Sky Canopy Gu` | Water/spring proximity `[A]`, `White Jade Gu`, `Sky Canopy Gu` |
| 18 | **Digital Shade Gu** | 2 | Information | `[C·V 156, 157]` | Knowledge / Archive | Color-coded recipe archive; borrowable without transferring ownership | `I17`, jade plates, clan vault/authority |
| 19 | **Revert Gu** | 2 | Refinement | `[C·V 113]` | Reverse refinement | Splits Rank 2 fused Gu back into Rank 1 ingredients (`CR15`) | `I3`, `I5` custody, stone/mineral diet `[A]` |
| 20 | **Tusita Flower** | 3 | Wood / Space `[I]` | `[C·V 160, 163]` | Storage / Logistics | Portable storage for stones, rations, gear, wine; cuts caravan/expedition weight | Caravans (`PA-6`), `I5`, `GU_PrimevalStone` |
| 21 | **Sky Canopy Gu** | 3 | Water / Earth | `[C·V 155, 162]` | Heavy defense | Thick milky-white crystal armor; blocks swarms & Rank 3 strikes | `White Jade Gu`, `Water Shield Gu`, `Jade` `[A]` |

---

## 3. Moon & Light Path Candidates (8 Gu)

| # | Name | Rank | Path | Canon | Role | Why Valued (`S27`) | Dependencies |
|---|---|---|---|---|---|---|---|
| 22 | **Moonwhirl Gu** | 2 | Moon | `[C·V 106]` | Curved attack | Green curved moonblade bypasses frontal shields/cover (`Moonlight + Whirlwind` `[C·V 106]`) | `Moonlight Gu`, `Whirlwind Gu`, `GU_MoonOrchidPetals` |
| 23 | **Moon Raiment Gu** | 2 | Moon / Earth | `[C·V 106]` | Rare Moon branch | Fuses `Moonlight + Jade Skin` `[C·V 106]`; rare lineage scaling all the way to Rank 5 | `Moonlight Gu`, `Jade Skin Gu`, Rank 5 line |
| 24 | **Golden Moon Gu** | 3 | Moon | `[C·V 156]` | Heavy attack | Classic Rank 3 `Moonglow` upgrade: half-man-tall golden moonblade, high burst | `Moonglow Gu`, heavy `GU_MoonOrchidPetals` upkeep `[C·V 156]` |
| 25 | **Frost Moon Gu** | 3 | Moon / Ice | `[C·V 156]` | Crowd-control attack | Eerie white icy moonblade chills and slows struck foes (`[C·V 156]`) | `Moonglow Gu`, `GU_MoonOrchidPetals` `[C·V 156]` |
| 26 | **Illusory Moon Gu** | 3 | Moon / Phantom | `[C·V 156]` | Decoy / Utility | Summons a shadow clone to draw fire and confuse enemies; feeds into `Moonshadow Gu` | `Moonglow Gu`, `GU_MoonOrchidPetals`, `Moonshadow Gu` |
| 27 | **Blood Moon Gu** | 3 | Moon / Blood | `[C·V 157, 160]` | Attrition / Easy upkeep | Inflicts continuous bleeding; **feeds on any wild beast blood** instead of wilting petals (`[C·V 157]`), though oozes blood periodically (`1/3` power) | `Moonglow Gu`, `Blood Essence Gu`, beast/butcher blood |
| 28 | **Moonshadow Gu** | 4 | Moon | `[C·V 156, 163]` | Suppression / Debuff | Implants in enemy aperture to suppress **60% (R3), 30% (R4), or 15% (R5)** essence (`[C·V 156]`) | `Illusory Moon Gu` (`[C·V 156]`), Rank 4 boss combat |
| 29 | **Moonlight Treasure King Gu** | 5 | Moon | `[C·V 106]` | Apex Moon | Pinnacle Rank 5 evolution of the `Moon Raiment` line (`[C·V 106]`) | `Moon Raiment Gu` lineage |

---

## 4. Food, Economy, Production & Cultivation Aids (14 Gu)

| # | Name | Rank | Path | Canon | Role | Why Valued (`S27`) | Dependencies |
|---|---|---|---|---|---|---|---|
| 30 | **Wine Sack Flower Gu** | 1 | Food / Wood | `[C·V 14]` | Beverage production | Produces flower nectar wine from primeval essence (`[C·V 14]`); feeds Liquor Worms | Primeval essence, `GU_LiquorWorm` |
| 31 | **Rice Pouch Grass Gu** | 1 | Food / Wood | `[C·V 14]` | Food production | Produces fragrant rice from primeval essence (`[C·V 14]`); colony emergency rations | Primeval essence, RimWorld cooking |
| 32 | **Green Copper Relic Gu** | 1 | Human / Rule `[I]` | `C6-D7` (Chunk 6 planned, was: `[impl]` (Chunk 6); C8), `[C·V 111, 469]` | Advancement aid | Instant +1 minor stage at Rank 1 (`C6-D7`); high early-game trader value | `C6-D7`, scarce trader/event stock |
| 33 | **Cleansing Water Gu** | 1–2 (`[I]`) | Water | `[C·V 111, 152, 155]` | Aperture purification | Removes foreign essence aura (senior transfer) and Man-Beast pollution (`[C·V 111, 152]`); `~630–650` stones | `Man-Beast Life Burial Gu`, essence transfer, traders |
| 34 | **Moon Harbinger Gu** | 2 | Food / Moon `[I]` | `[C·V 105]` | Intermediate converter `[R]` | Gu Yue clan bridge from `Liquor Worm` to `Seven Fragrances Liquor Worm` (`[C·V 105]`) | `Liquor Worm`, clan recipes |
| 35 | **White Chrysalis** | 2 | Wood / Transformation `[I]` | `[C·V 105]` | Intermediate chrysalis | Common dead-end step from `Liquor Worm` → `Mist Perspiring Butterfly`; has **no ability** (`[C·V 105]`) | `Liquor Worm`, `Mist Perspiring Butterfly` |
| 36 | **Eating Wind Gu** | 2 | Food / Wind | `[C·V 308]` | Sustenance / Travel | Lets cultivator consume wind to fill their stomach (`[C·V 308]`); cuts expedition rations | Caravans, Ju clan trade (`[C·V 308]`) |
| 37 | **Red Steel Relic Gu** | 2 | Human / Rule `[I]` | `C6-D7` (Chunk 6 planned, was: `[impl]` (Chunk 6); C8), `[C·V 111, 469]` | Advancement aid | Instant +1 minor stage at Rank 2 (`C6-D7`); sells for `5,000–8,000` stones (`[C·V 111]`) | `C6-D7`, auctions/caravans |
| 38 | **Seven Fragrances Liquor Worm** | 3 | Food | `[C·V 105, 326]` | Essence converter (`I16`) | Refines Rank 3 White Silver essence **quality** up 1 stage (`2× Four Flavors + 7 spices` `[C·V 326]`; consumers set potency, `R3 ratio/potency [A-provisional]/[R]`; C5) | `Four Flavors Liquor Worm`, 7 spices, `I16` |
| 39 | **Heavenly Essence Treasure Lotus** | 3 | Wood | `[C·V 162, 163, 273]` | Stone / Essence producer | Portable spirit spring yielding **50 primeval stones/day** (`[C·V 273]`); **refining destroys a natural spring** (`[C·V 163]`) | Active `GU_SpiritSpring` sacrifice, `GU_PrimevalStone` |
| 40 | **White Silver Relic Gu** | 3 | Human / Rule `[I]` | `C6-D7` (Chunk 6 planned, was: `[impl]` (Chunk 6); C8), `[C·V 111, 469]` | Advancement aid | Instant +1 minor stage at Rank 3 (`C6-D7`); sells for `30,000–50,000` stones (`[C·V 111]`) | `C6-D7`, elder competition |
| 41 | **Nine Eyes Liquor Worm** | 4 | Food | `[C·V 326]` | Essence converter (`I16`) | Refines Rank 4 Yellow Gold essence **quality** up 1 stage (`2× Seven Fragrances + 9 hundred-beast-king eyes` `[C·V 326]`; consumers set potency, `R4 ratio/potency [A-provisional]/[R]`; C5) | `Seven Fragrances`, beast-king hunting (`9` species) |
| 42 | **Yellow Gold Relic Gu** | 4 | Human / Rule `[I]` | `C6-D7` (Chunk 6 planned, was: `[impl]` (Chunk 6); C8), `[C·V 111, 469]` | Advancement aid | Instant +1 minor stage at Rank 4; clan-restricted (`[C·V 469]`); Immortal Gu refinement catalyst | `C6-D7`, high-tier trade/ascension prep |
| 43 | **Purple Crystal Relic Gu** | 5 | Human / Rule `[I]` | `C6-D7` (Chunk 6 planned, was: `[impl]` (Chunk 6); C8), `[C·V 469]` | Advancement aid | Instant +1 minor stage at Rank 5 (`[C·V 469]`); accelerates Rank 5 Peak ascension prep; Immortal Gu catalyst | `C6-D7`, `I-1` ascension prep |

---

## 5. Strength, Body & Bone Path Candidates (13 Gu)

| # | Name | Rank | Path | Canon | Role | Why Valued (`S27`) | Dependencies |
|---|---|---|---|---|---|---|---|
| 44 | **Flower Boar Gu** | 1 | Strength | `[C·V 62]` | Temporary burst | Grants 1 boar's strength for 10 breaths; cheap & abundant (`half Brute Force price` `[C·V 62]`) | Pork/carcasses, common market |
| 45 | **Pink Boar Gu** | 1 | Strength | `[C·V 62]` | Body constitution | Permanently increases body fat/mass (`[C·V 62]`); niche insulation/bulk trait `[A]` | Pork, low-value storage stock |
| 46 | **Brute Force Longhorn Beetle Gu** | 1 | Strength | `[C·V 62]` | Temporary burst | Grants 1 bull's strength for 5 breaths (`10–20%` essence), but **tears muscles** on weak bodies (`[C·V 62]`) | Timber/plant diet `[A]`, healing support |
| 47 | **Yellow Camel Longhorn Beetle Gu** | 1 | Strength | `[C·V 62]` | Stamina / Labor | Greatly reduces stamina drain for 15 minutes with **no side effects** (`[C·V 62]`); prized for labor/marches | Plant/wood `[A]`, caravan & mining colonists |
| 48 | **Bone Spear Gu** | 1 | Bone | `[C·V 268]` | Attack / Mass-export | Fires bone spears; standard Rank 1 Bone Path attack commodity (`[C·V 268]`) | Bones/skeletons (`[I]`), Shang-style markets |
| 49 | **Black Mane Gu** | 2 | Strength | `[C·V 64]` | Offense / Defense | Tough hair armor/whips (`Black Boar Gu + Green Silk Gu` `[C·V 64]`); advances to `Steel Mane Gu` | `GU_BlackBoarGu`, `Green Silk Gu` `[C·V 64]` |
| 50 | **Spiral Bone Spear Gu** | 2 | Bone | `[C·V 268]` | Armor-piercing attack | Upgraded Bone Spear with high penetration (`[C·V 268]`) | `Bone Spear Gu` lineage (`[C·V 268]`) |
| 51 | **Brown Bear Innate Strength Gu** | 1–2 (`[I]`) | Strength | `[C·V 121]` | Permanent strength | Grants strength of a bear (`[C·V 121]`); beats raw untrained strength in duels | Bear meat/hunting (`[A]`), Chunk 10 NPC rivals |
| 52 | **Steel Mane Gu** | 3 | Strength / Metal | `[C·V 64]` | Offense / Defense | Steel-hardened hair for both attack and defense (`from Black Mane Gu` `[C·V 64]`) | `Black Mane Gu` (`[C·V 64]`) |
| 53 | **Heavenly Mugwort Gu** | 3 | Earth / Wood `[I]` | `[C·V 64]` | Anti-moonblade armor | White-jade skin + reduces moonblade-type damage (`from White Jade Gu` `[C·V 64]`) | `White Jade Gu` (`[C·V 64]`), Jade |
| 54 | **All-Out Effort Gu** | 3 (`→4`) | Strength | `[C·V 285, 286, 494]` | Core combat summon | **100% chance** to summon accumulated beast phantoms (`boar, bear, crocodile, horse, bull, turtle` `[C·V 307]`); core of Strength Path (`[C·V 286, 494]`) | Permanent beast-strength Gu (`Black/White Boar`, `Bear`, etc.), Chunk 10 |
| 55 | **Self-Reliance Gu** | 3 | Strength | `[C·V 286]` | Strength-based healing | Converts physical strength into rapid self-healing (`[C·V 286]` / `[C?]`); removes separate medic reliance | `All-Out Effort Gu` set (`[C·V 286]`) |
| 56 | **Bitter Strength Gu** | 4 | Strength | `[C·V 286, 307, 308]` | Berserker amplifier | Scales attack power with user's injuries/pain; low essence demand lets Rank 3 barely activate (`[C·V 307]`) | `All-Out Effort Gu` set, `Self-Reliance Gu` |

---

## 6. Earth, Defense, Blood & Dark/Deadly Arts (10 Gu)

| # | Name | Rank | Path | Canon | Role | Why Valued (`S27`) | Dependencies |
|---|---|---|---|---|---|---|---|
| 57 | **Beast Skin Gu** | 1 | Earth / Transformation | `[C·V 62]` | Common defense / Hub | Cheapest Skin Gu; **widest evolutionary branching** (`[C·V 62]`) | Pelts/leather `[A]`, Skin Gu family |
| 58 | **Bronze Skin Gu** | 1 | Metal / Earth | `[C·V 62, 63]` | Common defense | Standard academy close-combat yellow defense; weaker/costlier than `Jade Skin` (`[C·V 63]`) | `Steel` + `Gold` `[A]` (was: `Bronze/metal ore`; `C6`), academy stock |
| 59 | **Iron Skin Gu** | 1 | Metal / Earth | `[C·V 62]` | Common defense | Basic black-iron defense (`[C·V 62]`) | `Steel` `[A]` (was: `Steel/iron ore`; `C6`) |
| 60 | **Blood Essence Gu** | 2–3 (`[I]`) | Blood | `[C·V 157]` | Medical / Fusion input | Rapidly replenishes lost blood; offsets zombie backlash (`[C·V 157]`); fuses with `Moonglow` → `Blood Moon` | Beast/human blood, `Blood Moon Gu` (`[C·V 157]`) |
| 61 | **Man-Beast Life Burial Gu** | 3 | Blood / Transformation `[I]` | `[C·V 152, 273]`, `09 §9.8` | Forced breakthrough | Forces Rank 2→3 breakthrough (`[C·V 152]`), but **permanently lowers aptitude & pollutes walls** (`[C·V 152]`) | Virgin Gu Master, Beast Enslavement Gu, `Charcoal Gu`, `3× Kerosene Gu`, Rank 2 Poison Gu, ~1,000 stones (`[C·V 152]`), owner content policy (`15`) |
| 62 | **Bone Flesh Unity Gu** | 3 | Blood / Bone | `[C·V 273, 326]`, `15` | Paired cultivation aid | Transfers partner's primeval essence into cultivator (`+6h` Rank 2→3 breakthrough `[C·V 273]`) | Twin/paired special refinement (`[C?]`), `Flesh-Bone Gu` (`[C·V 273]`), `I6` |
| 63 | **Blood Skull Gu** | 4 | Blood | `[C·V 197, 273, 419]` | Aptitude raising | Absorbs bloodline kin's blood to raise aptitude % (`[C·V 197, 273]` / `[I]`); extreme righteous-path taboo | `I6` aptitude modification, owner content policy |
| 64 | **Yin Yang Rotation Gu** | 4 | Yin-Yang / Transformation | `[C·V 197, 273]` | Extreme physique / Sex swap | Restores life/rotates Yin-Yang to counter Ten Extreme Physique detonation (`[C·V 197, 273]`) | Paired Yin/Yang Gu (`[C·V 273]`), future CR9 |
| 65 | **Fox Skin Gu** | 5 | Earth / Transformation | `[C·V 409]` | Specialized defense | Rank 5 defense strong against Wind & Water Path (`[C·V 409]`) | Blessed land fox husbandry (`[C·V 409]`) |
| 66 | **Blood Curtain Skyflower Gu** | 5 | Blood | `[C·V 197]` | Siege / Area barrier | Consumable one-way impenetrable blood barrier (`exit only, cannot enter` `[C·V 197]`) | Large blood sacrifice `[R]`, Chunk 13 formations |

---

## 7. Investigative, Stealth, Communication, Transport & Logistics (16 Gu)

| # | Name | Rank | Path | Canon | Role | Why Valued (`S27`) | Dependencies |
|---|---|---|---|---|---|---|---|
| 67 | **Stealth Rock Gu** | 1 | Rule / Earth `[I]` | `[C·V 121]` | Partial stealth | Turns skin invisible, **leaving clothes/gear visible** (`[C·V 121]`); material for `Stealth Scales` | Wild stone monkey kings (`[C·V 121]`), `Fish Scale Gu` |
| 68 | **Swimword Gu** | 1 | Information | `[C·V 127]` | Public display / UI | Renders and animates text on clan merit boards (`[C·V 127]`) | Clan administration / merit boards (`Chunk 11`) |
| 69 | **Earth Treasury Flower Gu** | 1–2 (`[I]`) | Earth / Food | `[C·V 63, 128]` | Gu preservation | Eats only earth energy; seals 1 Gu in golden hibernation nectar to **stop starvation** (`[C·V 63]`) | Soil planting (`[C·V 63]`), `C6-H1` preservation |
| 70 | **Stealth Scales Gu** | 2 | Water / Rule `[I]` | `[C·V 121, 127]` | Full invisibility | Conceals body **and clothing** (`Stealth Rock + Fish Scale` `[C·V 121, 127]`), though countered by scent & `Lightning Eye` (`[C·V 127]`) | `Stealth Rock Gu`, `Fish Scale Gu`, `Earth Comm. Ear` counter |
| 71 | **Primeval Elder Gu** | 3 | Space `[I]` | `[C·V 268, 273, 286]` | Stone treasury | Crystal ball holding up to **1,000,000 primeval stones** (`[C·V 268]`); cloud elder smiles/frowns by fill level (`[C·V 268]`) | `GU_PrimevalStone`, clan treasuries & caravans |
| 72 | **Poison Vow Gu** | 3 | Poison / Info | `[C·V 268, 308]` | Contract enforcement | Consumable blood-oath Gu; turns violator into puddle of blood (`[C·V 268]`; `CR22`) | Trade contracts, alliances (`Chunk 11`) |
| 73 | **Photo-Audio Gu** | 3 | Information | `[C·V 156]` | Inheritance recording | Advances `Digital Shade Gu` to record both visuals and voice (`[C·V 156]`) | `Digital Shade Gu`, inheritance sites (`Chunk 12`) |
| 74 | **Lightning Symbol Paper Crane Gu** | 3 | Lightning / Info | `[C·V 418, 419]` | Fast messaging | Sends rapid long-range letters; pierces minor blessed-land loopholes (`[C·V 418, 419]`) | Faction diplomacy (`Chunk 11/14`) |
| 75 | **Flying Sword Letter Gu** | 3 | Sword / Info | `[C·V 418]` | Fast messaging | Sword-shaped rapid message Gu (`[C·V 418]`) | Faction diplomacy |
| 76 | **Black Skin Fat Beetle** | 2–3 (`[I]`) | Earth / Storage | `[C·V 494]` | Caravan pack-beast Gu | Slow-moving living pack-Gu carrying bulk tribal trade goods across plains (`[C·V 494]`) | Caravan logistics, Northern Plains style (`[C·V 494]`) |
| 77 | **East Window Gu** | 4 | Information | `[C·V 490, 548, 671]` | Secure knowledge | Square window-ladybug storing recipes/intel; owner can remote self-destruct (`[C·V 490]`) | `I17`, Immortal/master recipe trade (`[C·V 671]`) |
| 78 | **Location Swap Gu** | 4 | Space | `[C·V 548]` | Tactical teleport | Swaps positions between targets; combos with `Sight Blow Gu` (`[C·V 548]`) | High-tier tactical combat (`Chunk 10+`) |
| 79 | **Breath Concealment Gu** | 5 | Qi / Wind `[I]` | `[C·V 273, 469]` | Aura masking | Conceals cultivator/Gu aura from detection (`[C·V 273, 469]`) | Undercover raids, Immortal hiding (`[C·V 469]`) |
| 80 | **Letter Sending Green Bird Gu** | 5 | Wood / Info | `[C·V 418]` | Immortal messaging | Rank 5 long-distance messaging (`[C·V 418]`) | Inter-sect / Immortal diplomacy |
| 81 | **Stargate Gu** | 5 | Space / Star | `[C·V 469, 490, 494]` | Cross-region portal | Opens temporary portal between distant regions/blessed lands; **consumes `Starlight Firefly Gu`** (`[C·V 490]`) | `Starlight Firefly Gu`, `Star Fragment Grass` (`[C·V 490]`) |
| 82 | **Moving Perspective Cup Gu** | 5 | Space | `[C·V 469]` | Item transfer | Paired cups teleporting letters and mortal Gu across regions/blessed lands (`[C·V 469]`) | Remote colony/blessed-land logistics (`I-2+`) |

---

## 8. Elemental, Fire/Soul, Movement, Refinement & Rule Candidates (14+ Gu — completing 85+ total)

| # | Name | Rank | Path | Canon | Role | Why Valued (`S27`) | Dependencies |
|---|---|---|---|---|---|---|---|
| 83 | **Single Aperture Charcoal Gu** | 1 | Fire | `[C·V 152]` | Industrial heat / Ritual | Sustained internal/furnace fire (`[C·V 152]`); refinement heating & `Man-Beast` ingredient | Fire-refinement workshops (`[C·V 829]`) |
| 84 | **Kerosene Gu** | 1 | Fire | `[C·V 152]` | Consumable fuel | Explodes into fuel to intensify fire (`[C·V 152]`); refinement heat bursts & traps | `Charcoal Gu`, fire-refinement |
| 85 | **Water Light Gu** | 1 | Water | `[C·V 829, 830]` | Standard mass-craft | Benchmark Rank 1 Refinement Convention Gu (`100+` crafted in 30 min `[C·V 829]`) | Water/fire refinement drills (`I17`) |
| 86 | **Dragonpill Cricket Gu** | 1 | Strength / Movement `[I]` | `[C·V 62, 63]` | Evasion | Increases dodging agility (`[C·V 62, 63]`); counter-play vs slow heavy melee | Academy Gu room, wild night meadows (`[C·V 14]`) |
| 87 | **Guts Gu** | 1 | Soul | `[C·V 418, 419, 707]` | Soul strengthening | Consumable from **Dang Hun Mountain**; **10× more efficient** at strengthening souls than ordinary methods (`[C·V 707]`); requires `Airsac Gu` to leave mountain | Soul beasts/captives, `Airsac Gu`, `Human Qi` (`CR52`) |
| 88 | **Airsac Gu** | 1 | Qi | `[C·V 707]` | Guts Gu packaging | Mass-produced in hairy-man **Stone Nests** (`>12` pipeline steps `[C·V 707]`); 1 Airsac holds 1 `Guts Gu` for trade | `Strength Qi` (`[C·V 707]`), Stone Nest workshops |
| 89 | **Starlight Firefly Gu** | 1–2 (`[I]`) | Star / Light | `[C·V 469, 490, 548]` | Fuel / Illumination | Illuminates dark areas and **fuels `Stargate Gu`** (`[C·V 490]`); feeds on `Star Fragment Grass` & helps it grow (`[C·V 490]`) | `Star Fragment Grass`, `Stargate Gu`, Gu towers (`[C·V 548]`) |
| 90 | **Ghost Fire Gu** | 2 | Fire / Soul | `[C·V 831]` | Combat / Convention | Fire+Soul projectile; batch-refined (`10` at once) from `Fire Pellet Gu + Soul Ball Gu` + souls (`[C·V 831]`) | `Fire Pellet Gu`, `Soul Ball Gu`, souls, `consecutive toss` |
| 91 | **Clearing Heat Gu** | 2 | Water / Healing | `[C·V 273]` | Poison cure | Jade-pendant beetle curing heat/poison debuffs (`[C·V 273]`) | Medical clinics, poison counterplay |
| 92 | **Love Separation Gu** | 2 | Poison | `[C·V 160]` | High-tier poison | Ranked #1 Rank 2 Poison Gu; wounds resist even Rank 3 healing Gu (`[C·V 160]`) | Vault treasures, assassin/duel threats |
| 93 | **Chainsaw Golden Centipede** | 3 | Metal / Strength `[I]` | `[C·V 129, 162, 197]` | Melee shredder | 1m wild insect king with rotating sawteeth; eats meat/blood/bones (`[C·V 129]`); shreds Rank 2 defense | Cave/insect-king hunting, meat/bone upkeep |
| 94 | **Thunderwings Gu** | 3 | Lightning | `[C·V 155]` | Flight / Mobility | Materializes lightning wings for burst flight (`[C·V 155]`); bridges flying attainment (`CR11`) | Lightning wolf spoils (`[C·V 155]`), `CR11` |
| 95 | **Thousand Li Earthwolf Spider** | 3 | Earth | `[C·V 162, 163]` | Excavation | Digs deep underground tunnels rapidly (`[C·V 162, 163]`) | Subterranean base building / spring access |
| 96 | **Tornado Gu** | 3 | Wind | `[C·V 308]` | Area / Ranged | Wind-path combat Gu (`[C·V 308]`) | Ju Feng mountain trade, Wind Path NPCs |
| 97 | **Green Shine Gu** | 4 | Wood / Healing | `[C·V 829, 830]` | Specialized cure | Rank 4 healing Gu specializing in relieving **heat toxins** (`[C·V 829]`) | Refinement Path Convention prizes, high-tier medics |
| 98 | **Chasing Wind Gu** | 4 | Wind | `[C·V 307]` | High-speed travel | Grants wind-chasing speed (`~180,000–440,000` stones `[C·V 307]`) | Wind Path cultivators, auctions |
| 99 | **Fire Pupil Gu** | 4 | Fire | `[C·V 548]` | Gaze attack | Ignites anything in line of sight (`Fire Eye Gu + Sight Blow Gu` `[C·V 548]`); damages user's eyes over time without healing support | `Fire Eye Gu`, `Sight Blow Gu`, eye-healing Gu |
| 100 | **Atmosphere Gu** | 4 | Rule / Qi `[I]` | `[C·V 308]` | Colony / Beast control | Natural Gu (`no recipe` `[C·V 308]`); shifts habits of whole clans/beast packs (`stop brewing`, `work harder`, `weaken foes` `[C·V 308]`) | Society Core governance, beast management |
| 101 | **Green Mountain Remains Gu** | 4 | Refinement | `[C·V 286]` | Refinement safeguard | Protects core non-vital Gu from destruction when fusion fails (`[C·V 286]`) | High-rank fusion (`All-Out Effort` R3→4), `I3` |
| 102 | **Undefeated Hundred Battles Gu** | 5 | Refinement | `[C·V 286, 494]` | 100% Refinement | Guarantees **100% refinement success rate** (`[C·V 286]`); near-extinct treasure | Three Kings Inheritance, Immortal Gu prep |

*(Note: Total cataloged here is 102 entries including the 6 `[impl]` + 15 Chunk 8 Gu = 81 additional Rank 1–5 candidates across 16+ paths, sitting cleanly inside the target range of ~60–100 new candidates.)*
