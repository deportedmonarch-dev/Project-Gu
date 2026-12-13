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
| Small storage bowl | 128 × 128, proposed | One orientation for the symmetric 1 × 1 footprint | Dormant Gu storage. Temporarily uses the Core plant pot. |
| Large storage bowl | 256 × 256, proposed | One orientation for the symmetric 2 × 2 footprint | Dormant Gu storage. Temporarily uses the Core plant pot at a larger scale. |
| Feeding pillar | 128 × 128, proposed | One orientation for a symmetric pillar | Linked feed store. Temporarily uses the Core column. |
| Spirit spring, Gu Yue method, Gu storage and feeding research icons | 128 × 128 each, proposed | One orientation | Research interface. Uses the default research presentation pending approved art. |

## Implementation

| Texture or effect | Dimensions | Rotations | Use |
|---|---:|---|---|
| `ProjectGU/SpiritSpringSeep` | 256 × 256 | One orientation | Existing spring surface. The spring also emits a native ambient glow. |
| Nourishment effect | Native dust-puff fleck | Native particle rotation | Cool, translucent pulse while a cultivator performs a spring bill. |
| Developing Gu | Existing 64 × 64 dormant sprite | One orientation | Checkpoint 2 growth-stage rendering on the host Orchid. |
| `World/WorldObjects/TribalSettlement` | Native Core texture | Native orientation | Temporary icon for the hidden underground level's entry in the native jump menu. |
