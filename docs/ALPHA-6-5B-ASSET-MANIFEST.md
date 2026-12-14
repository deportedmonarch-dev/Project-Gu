# Alpha 6 Slice 5B asset manifest

Dimensions are in pixels. Pending artwork dimensions are proposed source sizes. Dedicated AI-assisted art requires owner approval before final integration.

## Owner artwork

| Texture | Dimensions | Rotations | Use |
|---|---:|---|---|
| Moon Orchid `ProjectGU/MoonOrchid/ColonyA` and `ColonyB` | 192 × 192 each | Two plant variants, one orientation per variant | Existing growing orchid artwork. Owner controls the redesign. |
| Moonlight Gu `ProjectGU/Gu/MoonlightGu/Dormant` | 64 × 64 | One orientation | Existing dormant sprite and source for the developing Gu presentation in Checkpoint 2. |

## AI-assisted artwork

| Texture | Dimensions | Rotations | Use |
|---|---:|---|---|
| Ancestral Moonlight manual, closed, open and upright | 64 × 64 each (native book canvas) | Single closed sprite. South, north and east for open and upright, with west mirrored. | Accepted and integrated; see [Accepted Ancestral Moonlight Manual](#accepted-ancestral-moonlight-manual). |
| Moon Orchid seeds `ProjectGU/Items/MoonOrchidSeeds` | 64 × 64 | One orientation | Existing seed item for sowing and scenario supplies. |
| Spirit spring, Gu Yue method, Gu storage and feeding research icons | 128 × 128 each, proposed | One orientation | Research interface. Uses the default research presentation pending approved art. |

## Accepted Pass 3 feeding furniture

Antigravity session 9 painted the accepted Pass 3 sprites programmatically in raster. No image generation was used. The owner accepted these exports on 2026-12-12. Source paths are relative to `%USERPROFILE%\.projectgu\art\5b-accepted\`. The copies retain the original PNG bytes. All three use one orientation.

| Source | Repository destination | Dimensions | Draw size | SHA-256 |
|---|---|---:|---|---|
| `SmallStorageBowlA_v3.png` | `Textures/ProjectGU/Buildings/GuFeeding/SmallStorageBowl.png` | 128 × 128 | (1.0, 1.0) | `88FFC3E2F4820F7F483C5D8C4DE97E98C943D33F9D30B3BF1605DFEE6AFD83E7` |
| `LargeStorageBowlA_v3.png` | `Textures/ProjectGU/Buildings/GuFeeding/LargeStorageBowl.png` | 256 × 256 | (1.9, 1.9) | `188ED785FCD4B81A8AF5BBDFF24586EFB8BC3B657A53581247E409B4DA443BC8` |
| `FeedingAltarA_v3.png` | `Textures/ProjectGU/Buildings/GuFeeding/FeedingAltar.png` | 128 × 128 | (1.05, 1.1) | `7A44439C2E02997D2A23C12FD2039BB9BE5A0215048E527208BB67A1FE1E4FFC` |

The feeding altar artwork is used by `GU_FeedingPillar`, which retains its in-game label **Gu feeding pillar**.

## Implementation

| Texture or effect | Dimensions | Rotations | Use |
|---|---:|---|---|
| `ProjectGU/SpiritSpringSeep` | 256 × 256 | One orientation | Existing spring surface. The spring also emits a native ambient glow. |
| Nourishment effect | Native dust-puff fleck | Native particle rotation | Cool, translucent pulse while a cultivator performs a spring bill. |
| Developing Gu | Existing 64 × 64 dormant sprite | One orientation | Checkpoint 2 growth-stage rendering on the host Orchid. |
| `World/WorldObjects/TribalSettlement` | Native Core texture | Native orientation | Temporary icon for the hidden underground level's entry in the native jump menu. |

## Accepted Ancestral Moonlight Manual

Antigravity session 10 painted these programmatically in raster with `art-source/moonlight-manual/paint-moonlight-manual.ps1`. No image generation was used. The owner accepted all seven on 2026-12-13 ([S23](DECISIONS.md#strategy-and-process)); `Open_east` was accepted with grade C after three corrections, recorded as a [case study](../.agents/skills/vanilla-art/examples/case-study-open-east-structural-shape.md). The repository copies are byte-identical to `art-source/moonlight-manual/export/` at `0927f6d`. All are 64 × 64. `GU_AncestralMoonlightManual` keeps its Def name and gameplay; only its graphics changed, with draw sizes matching native Core books.

| Texture `Textures/ProjectGU/Items/MoonlightManual/` | Use | Draw size | SHA-256 |
|---|---|---|---|
| `MoonlightManual.png` | Closed (`graphicData`, `Graphic_Single`) | 0.8 | `3EBC83AF4906A1130F18AF8AF03142B791725A195A2C778613076BE5E8A97883` |
| `MoonlightManual_Open_south.png` | Reading, south (`openGraphic`) | 0.7 | `8437A2484A033909C3B35547D8CD7138804BED78C18CA42F36351B9301DF7159` |
| `MoonlightManual_Open_north.png` | Reading, north | 0.7 | `7DABFEC668A2F7E54F0A2AAFE774E77646C318FEC640FF9653CCA44B664338CD` |
| `MoonlightManual_Open_east.png` | Reading, east (west mirrored) | 0.7 | `36E1C09AF285AEE8D2C28F4D68E3F353EDCF5D58B5FCF535BCDB3D28BB6F49B9` |
| `MoonlightManual_Vertical_south.png` | Bookshelf, south (`verticalGraphic`) | 1.0, top altitude bias | `CB17A2C0E139EDF6B4318835D4E9A3D735E558FE42580F1C51F2A6B96E8AE011` |
| `MoonlightManual_Vertical_north.png` | Bookshelf, north | 1.0, top altitude bias | `36E33C934A36434B2AC4893EDEB439FA264E0E75FC9A90AFD31FD7C2F69A423F` |
| `MoonlightManual_Vertical_east.png` | Bookshelf, east (west mirrored) | 1.0, top altitude bias | `504B702E7318889B150AE13FE1DA02EF00619EDD6A1DE9E5AAF282C832385903` |

Provenance and pass history: `art-source/moonlight-manual/PROVENANCE.md`.
