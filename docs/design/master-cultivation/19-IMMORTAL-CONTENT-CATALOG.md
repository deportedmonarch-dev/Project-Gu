# 19. Initial immortal content catalog

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED for owner and ChatGPT review. Planning only.** Scope comes from [IM1–IM9](../../DECISIONS.md#immortal-cultivation-initial-slice-ratification); the build order is in the [slice plan](18-IMMORTAL-SLICE-PLAN.md).

**Labels:** [C] canon; [C?] unverified, with a research item; [I] interpretation; [A] gameplay adaptation. The owner reads to about Chapter 838; nothing here describes later material.

## 19.1 Ascension

| Element | Content | Basis | Artwork |
|---|---|---|---|
| **Site survey** | Heaven qi and earth qi read from the location: biome, terrain, elevation, weather, fertility, water, spirit springs and nearby resource points. A preview names each contributor. | IM1; contributors [A]; the three qi [C], weighting [C?, CR52] | None (panel) |
| **Human qi** | From the cultivator's foundation: aptitude %, cultivation proficiency, essence quality, bodily cultivation, age and experience now; attainment, soul, luck and Wisdom as hooks (G2) | IM1; [C?, CR52] | None |
| **Gathering and balancing** | Qi flows in over a channel of a few hours. The cultivator's capability sets how much can be held in balance; disruption (wounds, a broken channel) spends that margin. No inputs from the player beyond preparation and defence. | IM1, IM2 [A] | Qi motes in three tints (heaven, earth, human): one fleck sheet, colour by code |
| **Preparation aids** | Specialized Gu, preparation methods and assistance improve capacity or margin. Initial candidates: an ally's protection (physical), a prepared site (a spring, high qi), and existing aids that steady concentration (Chunk 6 preparation). Ascension-specific Gu are later content. | IM1 | None in the slice |
| **Formation and grade** | Balanced qi quantity sets low, medium or high grade (G1). Extreme physiques are reserved for an exceptional aperture kind (future). | IM1 | Land-grade badge icons (3) |
| **Failure by stage** | Before commitment, abandon and lose only time. After commitment: an early collapse brings severe injury and permanent cultivation loss (G10); a late collapse can kill. Calamity damage applies at any stage. | IM2 [A] | None (native injuries; a letter) |

## 19.2 Calamities and tribulations at ascension

Preferred initial candidates (IM8), subject to canon verification (CR54).

| Threat | Type | Manifestation | Consequences | Opportunity from real conditions | Artwork |
|---|---|---|---|---|---|
| **Beast tide** (earthly calamity) | Combat | Native animals from the region, drawn by the gathering qi, arriving in announced waves and scaled by qi drawn. Manhunter-style behaviour, but they leave when the qi disperses. | Injuries, deaths, broken channel, destroyed structures | The carcasses are real meat, leather and Gu food | None (native animals); a qi-drawn tint at most |
| **Lightning tribulation** (heavenly tribulation) | Environmental | A localized storm map condition with targeted native lightning strikes near the ascender, intensifying with qi drawn | Burns, fires, Gu destroyed by direct hits, structures damaged | Possible: struck ground or plants yielding a material, only if canon supports it (CR54); otherwise none | Storm overlay reuse; one strike-scar decal |
| **Backlash** | Internal | Imbalance at formation wounds the ascender | Injury, land condition reduced | — | None |

**Allies** defend the site, keep the beast tide off the ascender, put out fires and carry the wounded. A safe position matters: a fortified site makes the beast tide easier, and an exposed, high-qi site makes it richer and more dangerous.

**Lasting consequences** flow into the land record: condition (health) and damaged resource points. These feed essence generation and production.

**Dao marks.** Marks of a path are gained when the land forms, in proportion to the tribulation's nature (lightning → lightning or thunder path [C?]) and the cultivator's path history (Gu paths). The first consumer is the **productive potential** of the land's resource that matches the path (G8) [C?, CR55]. It is stored on the environment record and on the cultivator.

**Recurring tribulations** follow as a dedicated expansion tied to internal elapsed time (IM8). Not in the slice.

## 19.3 Immortal essence

| Element | Content | Basis |
|---|---|---|
| **Initial grant** | Produced by ascension, scaled by balanced qi | IM5; [C·R 609] |
| **Renewable generation** | A healthy aperture generates essence by internal elapsed time, scaled by grade and condition; settled on events (I-1d) | IM5; [C·R 750] |
| **Storage** | A discrete stock on the immortal's aperture (green grape immortal essence at Rank 6 [C]), shown by a second gizmo | IM5 |
| **Consumer (G5)** | Powering mortal Gu and abilities with immortal essence at very high efficiency, under the Chunk 6 quality-efficiency rule (MC8) [C?, CR53]. A second, land-related consumer only if canon supports one; no universal improvement ability. | IM5 |
| **Later** | Immortal Gu, immortal essence stones, Treasure Yellow Heaven | IM5 |

## 19.4 Resource industry

At least one physical industry with harvesting, storage and transport (IM5), accelerated by internal time with inputs accounted (IM4).

| Industry | Content | Reuse | Inputs | Artwork |
|---|---|---|---|---|
| **Blessed-land spirit spring** (recommended primary, G6) | A spring on the land that produces **primeval stones**, harvested by pawns, stored in stockpiles and hauled out through an entrance. It feeds the Chunk 6 stone economy, so a blessed land supports the colony's mortals. | `GuSpringResource`, spring jobs, stockpiles, underground hauling | The land's condition and qi; a share of produced stones left unharvested decays or caps (no free accumulation) | None (existing spring and stone art) |
| **Moon Orchid habitat** (optional, established by the player) | Not granted with the spring or the land. A player may establish Moon Orchids and managed Moonlight Gu on the land through the ratified 5B ecology rules: appropriate founders, habitat, knowledge and establishment (review R4) | Managed production, feeding, habitat | Founders, space, fertility, Gu feeding | None (existing) |
| **Later** | Wine crops for Liquor Worm, medicinal plants by path (RFC-0006 §8.3), beast pens, workshops | — | — | Later |

**Time acceleration in the slice** covers immortal essence generation and the spring's production. Native crops, pawns, aging, food, Gu feeding, ecology, deterioration and tribulation schedules run at 1× and are documented as temporary limitations (IM4).

## 19.5 The land, entrances and logistics

| Element | Content | Artwork |
|---|---|---|
| **Land map** | Generated from grade, the cultivator's path and the site's qi; small, mostly undeveloped, buildable; a resource point at the spring | Terrain from native Defs; a land-edge treatment (fog or void border) |
| **Entrance** | A physical gate that the owner opens and closes: beside the owner while the aperture is carried (for authorized transfers; the owner stays outside), or at the placed site (the owner may enter). Admission policy: owner only, colonists, allies, nobody. Hostiles pass only by physically getting through an open gate. | Gate sprite with open and closed states, both sides |
| **Placed land** | A world-map site at a tile, the same environment | World icon |
| **Dropped land** | A sealed world site after death | World icon (sealed variant) |
| **Aperture-sense panel** | Grade, condition, time ratio, essence, production, Dao marks, warnings; works for loaded and abstract lands | UI frame reusing the Aperture tab style |
| **Manual conveniences** | Haul-to-entrance and haul-out orders, and a "carry these in" command for the owner and permitted pawns; never an abstract inventory transfer | None |

## 19.6 Artwork summary

| Asset | Count | Notes |
|---|---:|---|
| Qi mote fleck sheet | 1 | Tinted by code |
| Land-grade badges | 3 | Low, medium, high |
| Entrance gate | 2 states × 2 sides | Native style |
| World icons (placed, dropped) | 2 | — |
| Strike-scar decal | 1 | Optional |
| Immortal aperture tab art (Rank 6, green grape essence) | 4 textures | Matches the Rank 1–5 set |
| Dao mark icons | 2–3 | Lightning and the first land paths |
| Land-edge treatment | 1 | Fog or void border |

Art production needs a separately authorized art worker using the vanilla-art skill V2.

## 19.7 Canon research added

The new items CR52–CR56 are in [canon research](07-CANON-RESEARCH.md):
- human qi contributors and the three-qi balance;
- immortal essence uses before Immortal Gu;
- calamity and tribulation forms at ascension;
- Dao marks from tribulations;
- grades and time ratios.
