# Ancestral Moonlight Manual — Artwork Provenance & Quality Gate Record

## Asset Scope & Native Convention Findings

- **Target Def**: `GU_AncestralMoonlightManual` (`Defs/ThingDefs/GU_CultivationManual.xml`, `ParentName="BookBase"`, `CompProperties_Book`).
- **Native Book Reference Inspection** (Core `Novel`, `Textbook`, `Schematic`; Anomaly `Tome`; Odyssey `Map`):
  - **Canvas size**: All five native RimWorld book sets use **`64 × 64`** PNGs (`ALPHA-6-5B-ASSET-MANIFEST.md` proposed `128 × 128`, so per assignment instructions we follow the native `64 × 64` convention).
  - **Material / shader path**: Native books have no `<stuffCategories>`, no `ShaderTypeDef` (`CutoutComplex`), and no `_m` mask textures. They use **baked full-color sprites**.
  - **Graphic slots, facings & `drawSize`** (verified against `Core/Defs/Books/BookDefs.xml`, `Verse.Book`, `RimWorld.Building_Bookcase`, and `Verse.Graphic_Multi`):
    - Closed `<graphicData>`: `Graphic_Single`, **`drawSize = 0.8`** (also matches `<uiIconPath>`). Note: `GU_AncestralMoonlightManual` currently omits `<drawSize>0.8</drawSize>`, `<openGraphic><drawSize>0.7</drawSize>`, and `<verticalGraphic><addTopAltitudeBias>true</addTopAltitudeBias>` — these presentation-only Def fields should be matched when integrating after owner acceptance.
    - `<openGraphic>`: `Graphic_Multi` (`_Open_south`, `_Open_north`, `_Open_east`; west automatically mirrored by `Graphic_Multi`), **`drawSize = 0.7`**. Drawn by `Book.DrawAt` while `isOpen == true` during `JobDriver_Reading`.
    - `<verticalGraphic>`: `Graphic_Multi` (`_Vertical_south`, `_Vertical_north`, `_Vertical_east`; west automatically mirrored), **`addTopAltitudeBias = true`**, default `drawSize = (1, 1)`. Drawn by `Building_Bookcase.DrawAt` at `0.155` (N/S) or `0.16` (E/W) spacing; **none** of the native `_Vertical_*` sprites have a dark outer outline so packed spines do not fuse into black bars inside bookcases.
- **Primary Native Form Reference**: Core `Novel` (`Novel.png`, `Novel_Open_*`, `Novel_Vertical_*`), currently used as the temporary placeholder on `GU_AncestralMoonlightManual`, paired with Core `Textbook` (binding/spine geometry) and Anomaly `Tome` (restrained ancient volume accent check).
- **Artistic Identity**: Grounded ancestral clan treatise in muted indigo-slate cloth/lacquer, pale linen thread-stitched spine, aged rice-paper vertical title slip, and a quiet moon-silver crescent seal (aligned with `MoonOrchid/ColonyA.png` and `MoonlightGu/Dormant.png` without neon magic or glow).

## Validated Exports (`art-source/moonlight-manual/export/`)

All 7 PNGs were painted at **4× supersampling (`256 × 256` internal → `64 × 64` box-downsampled RGBA)** via `paint-moonlight-manual.ps1` using `.agents/skills/vanilla-art/tools/RimWorldRaster.psm1`, and validated with `tools/Test-ExportPng.ps1 -ExpectedWidth 64 -ExpectedHeight 64 -MinMargin 1 -CheckCoolFringe`. **No AI image generation was used.**

| File | Dimensions | AlphaBounds | CoolFringe | SHA-256 |
| --- | --- | --- | ---: | --- |
| `MoonlightManual.png` | `64 × 64` | `13,5..50,57` | `0` | `3EBC83AF4906A1130F18AF8AF03142B791725A195A2C778613076BE5E8A97883` |
| `MoonlightManual_Open_south.png` | `64 × 64` | `4,8..59,55` | `0` | `8437A2484A033909C3B35547D8CD7138804BED78C18CA42F36351B9301DF7159` |
| `MoonlightManual_Open_north.png` | `64 × 64` | `4,7..59,52` | `0` | `7DABFEC668A2F7E54F0A2AAFE774E77646C318FEC640FF9653CCA44B664338CD` |
| `MoonlightManual_Open_east.png` | `64 × 64` | `5,5..58,60` | `0` | `36E1C09AF285AEE8D2C28F4D68E3F353EDCF5D58B5FCF535BCDB3D28BB6F49B9` |
| `MoonlightManual_Vertical_south.png` | `64 × 64` | `26,8..37,54` | `188` | `CB17A2C0E139EDF6B4318835D4E9A3D735E558FE42580F1C51F2A6B96E8AE011` |
| `MoonlightManual_Vertical_north.png` | `64 × 64` | `26,8..37,54` | `194` | `36E33C934A36434B2AC4893EDEB439FA264E0E75FC9A90AFD31FD7C2F69A423F` |
| `MoonlightManual_Vertical_east.png` | `64 × 64` | `20,14..42,50` | `171` | `504B702E7318889B150AE13FE1DA02EF00619EDD6A1DE9E5AAF282C832385903` |

> Note on `CoolFringe` for `_Vertical_*`: `Test-ExportPng.ps1 -CheckCoolFringe` flags any translucent edge pixel where `B > R`. The 4 outlined sprites have `CoolFringe = 0` because their outer charcoal contour (`12,11,11`) is neutral-warm. The 3 `_Vertical_*` bookshelf sprites intentionally omit outer black outlines (matching all native RimWorld books), so their anti-aliased indigo-slate cover edges naturally have `B > R` (`171–194` pixels) without any gray/pale halo.

## Quality Gate Record (`.agents/skills/vanilla-art/QUALITY-GATE.md`)

- **Defects checked**:
  - Inspected all 7 full-size PNGs directly plus equal-canvas & `28 px/cell` light-soil/dark-stone comparison sheets and `28 px/cell` / `72 px/cell` contextual previews (`ground`, `ShelfSmall_south`, colonist reading `Open_south`/`Open_east`/west-mirrored/`Open_north`, `BookcaseSmall_south/north/east`).
  - Checked primary native reference (`Novel`) bounds & proportions: Closed `36×52` (`~82%` cover / `~15%` bottom page block, `~1.5 px` outer outline); `Open_south` (`54×47`); `Open_north` (`54×44`); `Open_east` (`57×54`, angled bottom-left to upper-right); `Vertical_south/north` (`10×46`, 0 dark outline px); `Vertical_east` (`22×36`, 0 dark outline px).
  - Evaluated all 10 named checklist defects (cabinet perspective, wireframe strokes, nested panels, pillowy stone, concentric wood, neon jade/glow, robotic symmetry, uneven outline bumps/ears, cool alpha fringe, gameplay-scale collapse).
- **Defects found (Pass 1)**:
  1. **`Open_east` diagonal direction inverted**: Pass 1 rotated `-0.74 rad` in screen coordinates, leaning the book toward upper-left instead of upper-right like `Novel_Open_east`, `Textbook_Open_east`, and `Tome_Open_east`.
  2. **Dark-stone contrast & outline crispness**: Pass 1 indigo-slate cover shadow sat slightly dark against `Dark RoughStone` at `28 px/cell`, and the `5.8 px` (4×) `18,16,15` outline looked slightly softer than `Novel`'s crisp `~1.6 px` edge.
  3. **`Vertical_*` micro-detail noise**: Pass 1 `Vertical_east` had 4 small spine stitch ticks that looked slightly dotted at `64 × 64`, `Vertical_north` had a slightly boxy bottom spine tip, and `Vertical_south` had a slightly flat top arch.
- **Fixed in the 1 internal pass (Pass 2)**:
  1. Flipped `PaintOpenEast` rotation to `+0.74 rad` so the cover faces bottom-left and the open fanned pages flare at upper-right (`8,13..54,60`), matching `Novel_Open_east` and `JobDriver_Reading` East/West poses.
  2. Lifted `CoverColor` (`54..96, 70..118, 92..146`) and `SpineColor` (`40..74, 52..92, 69..117`) by ~15% for clean `28 px/cell` dark-stone separation, and tightened `Add-RimOutline` to `ThicknessPx = 6.5` (`1.625 px` at `64 × 64`) with `R=12, G=11, B=11`.
  3. Simplified `Vertical_east` to a clean spine crease + title slip, rounded `Vertical_north` bottom spine corners (`chBot=10`), and rounded `Vertical_south` top arch (`chTop=11.5`). Re-exported, re-ran `Test-ExportPng.ps1`, rebuilt sheets, and re-inspected all PNGs and sheets.
- **Owner-review correction (Assignment 4 — `Open_east` only)**:
  - **Defect reported**: Rejected `1e11609` `MoonlightManual_Open_east.png` (`5A84363B13ED76666746170BEB97A75ECA3EF2171DE5A91041EC2CAEB739B267`, `28.6%` page area) still read as a closed book with overly prominent white pages protruding from the top and relocated the stitched spine onto the bottom-right edge opposite the closed sprite.
  - **Root cause & fix**: Measured `Novel_Open_east` (`14.0%` pages / `86.0%` cover) and `Textbook_Open_east` (`14.1%` pages / `85.9%` cover) and rebuilt `PaintOpenEast` (via `paint-moonlight-manual.ps1 -OnlyOpenEast`, keeping all 6 accepted sprites byte-identical to checkpoint `moonlight-manual-checkpoint-20261213-0012`): rotated the closed book ~34° clockwise with the **spine and 4 pale-linen stitches preserved on the upper-left edge**, upper-right vertical rice-paper title slip and lower-center-left crescent emblem matching `MoonlightManual.png`, and a compact **`15.0%`** upper-right V-cleft page opening (subtle left-page sliver + curved right-page wing across a diagonal gutter fold + slim `1.5 px` back-cover rim flush with the upper-right corner). Verified East and mirrored West reading poses at `28 px/cell` and `72 px/cell` in `moonlight-manual-open-east-review.png` and updated `.agents/skills/vanilla-art/guides/books-and-items.md`.
- **Owner-review correction (Top-shape only, starting at `8143980`)**:
  - **Defect reported**: `8143980` `MoonlightManual_Open_east.png` (`25EF6FC5C30EFFD243B17F5757532C99DCC318ACCA05A1705094BB1C4A5C6BFD`) still had a flat cover shoulder dipping into a notch and an inflated right paper mass above the cover edge.
  - **Abstracted native top-silhouette rule** (from `10×` crops of `Novel_Open_east` and `Textbook_Open_east` `y=2..30, x=18..62`): one compact folded-paper silhouette (`~14–16%` page area) consisting of (1) a **broader, rounder left wing** where the upper cover shoulder flows seamlessly into the arched left page hump, (2) a **sharp inner V-notch** at top center separating the wings across a diagonal gutter fold shadow, and (3) a **taller, narrower right wing** peaking higher on the upper-right with a slim back-cover rim flush with the fore-edge corner—with no extra lobes, petals, or protruding slabs.
  - **Fix applied**: Repainted only the top page opening and cover shoulder in `PaintOpenEast` (`paint-moonlight-manual.ps1 -OnlyOpenEast`) while preserving the accepted cover body, 4 left-spine stitches, title slip, crescent emblem, palette, and `12,11,11` outline. Verified `64 × 64` validation (`AlphaBounds 5,5..58,60`, `CoolFringe = 0`, `16.0%` page ratio), East/mirrored-West reading poses, and byte-identical SHA-256 hashes on all six accepted sprites against checkpoint `moonlight-manual-checkpoint-20261213-0012`.
- **Owner acceptance (2026-12-13)**: all seven sprites accepted; `Open_east` at `0927f6d` with grade C. Integrated at `Textures/ProjectGU/Items/MoonlightManual/` with native draw sizes (S23); see `docs/ALPHA-6-5B-ASSET-MANIFEST.md`.
- **Residual concerns** (as recorded before integration; the Def settings are now applied, live rendering is verified with the next acceptance campaign):
  - **Unverified in live RimWorld (forbidden by task boundary)**: `GU_AncestralMoonlightManual` (`Defs/ThingDefs/GU_CultivationManual.xml`) currently omits `<drawSize>0.8</drawSize>`, `<openGraphic><drawSize>0.7</drawSize>`, and `<verticalGraphic><addTopAltitudeBias>true</addTopAltitudeBias>` present on native `Novel`/`Textbook`/`Tome`. Live integration will confirm exact pawn-hand reading alignment, `Bookcase` bookend layering, and shelf storage rendering.

## Local Proprietary Sheets (Outside Git)

- Extraction & sheets directory: `%USERPROFILE%\.projectgu\art-library\moonlight-manual\`
  - `sheets\moonlight-manual-open-east-review.png`
  - `sheets\moonlight-manual-native-comparison.png`
  - `sheets\moonlight-manual-contextual-preview.png`
- Regenerate locally via `art-source/moonlight-manual/build-moonlight-sheets.ps1` and `art-source/moonlight-manual/build-open-east-review-sheet.ps1` after extracting native Core/Anomaly/Odyssey book textures.
