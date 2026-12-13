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
| Ancestral Moonlight manual, closed, open and upright | 128 × 128 each, proposed | Single closed sprite. South, north and east for open and upright, with west mirrored. | Physical manual, reading and bookshelf. Core Novel graphics are temporary. |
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
