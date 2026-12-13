# Alpha 6 Slice 5B Furniture Artwork — Provenance

## Owner-accepted production candidates (Pass 3 Family A)

| Asset | Def (`Defs/ThingDefs/GU_FeedingFurniture.xml`) | Source PNG (`pass3/export/`) | Dimensions | Proposed `drawSize` | SHA-256 |
| --- | --- | --- | --- | --- | --- |
| Small Gu storage bowl | `GU_SmallStorageBowl` | `SmallStorageBowlA_v3.png` | `128 × 128` | `(1.0, 1.0)` | `88FFC3E2F4820F7F483C5D8C4DE97E98C943D33F9D30B3BF1605DFEE6AFD83E7` |
| Large Gu storage bowl | `GU_LargeStorageBowl` | `LargeStorageBowlA_v3.png` | `256 × 256` | `(1.9, 1.9)` | `188ED785FCD4B81A8AF5BBDFF24586EFB8BC3B657A53581247E409B4DA443BC8` |
| Gu feeding pillar (offering altar) | `GU_FeedingPillar` | `FeedingAltarA_v3.png` | `128 × 128` | `(1.05, 1.1)` | `7A44439C2E02997D2A23C12FD2039BB9BE5A0215048E527208BB67A1FE1E4FFC` |

- **Accepted**: 2026-12-12 by the project owner after Pass 3 visual comparison review (simulated `28 px/cell` gameplay-scale and `72 px/cell` close-up previews).
- **Stage 5 native integration**: Assigned to Codex (session 8) for production `Textures/` placement, presentation-only Def adjustments, and live RimWorld verification.
- **No image generation used**: Standalone AI image generation (such as Nano Banana) was **not** used in any pass. Every sprite in Passes 1–3 was authored reproducibly in code.

## Archived alternatives and campaign history

- **Pass 1 (`pass1/`)**: Hand-authored editable SVG masters (`pass1/masters/*.svg`) rasterized via WPF (`pass1/export-5b.ps1`). Validated Family A conceptual direction; rejected artistically for front-heavy perspective, nested vector contours, cabinet panels, and terminal/birdbath altar forms.
- **Pass 2 (`pass2/`)**: Switched to a 2× supersampled PowerShell/C# raster SDF painter (`pass2/paint-5b-pass2.ps1`) with RimWorld ~70–75° overhead projection, broad directional shading, muted mineral jade, and zero internal wireframe strokes.
- **Pass 3 (`pass3/`)**: Narrow correction pass (`pass3/paint-5b-pass3.ps1`) replacing soft radial stone domes with flatter directional granite planes, slight chamfer/rim asymmetry, and a broader flat offering tray on `FeedingAltarA_v3`. `LargeStorageBowlB_v3` corrected the rounded-square tub into a shallower oval dish and is archived here alongside all B alternatives (`pass1/export/*B.png`, `pass2/export/*B_v2.png`, `pass3/export/LargeStorageBowlB_v3.png`) rather than deleted.

## Local proprietary references & sheet regeneration

Proprietary RimWorld textures and third-party Kodoku Studio concept panels are intentionally kept **out of Git**. Their durable local home on the developer machine is:

- `%USERPROFILE%\.projectgu\art-library\5b-furniture\` (`native-extracted/`, `kodoku-references/`, `sheets/`)

To regenerate the native-comparison sheets locally from a RimWorld install and these sources, run `.agents/skills/vanilla-art/tools/Rebuild-LocalComparisonSheets.ps1`.
