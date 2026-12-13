# Books and Small Handheld Items Guide

Grounded in RimWorld Core (`Novel`, `Textbook`, `Schematic`, `Bookcase`, `BookcaseSmall`), Anomaly (`Tome`), Odyssey (`Map`), `BookBase` (`BookDefs.xml`), `Verse.Book`, and `RimWorld.Building_Bookcase`.

## 1. Canvas, material path & Def graphics
- **Canvas size**: All five native RimWorld book sets (`Novel`, `Textbook`, `Schematic`, `Tome`, `Map`) use **`64 × 64`** PNGs. Follow the native `64 × 64` canvas size even when earlier manifests propose `128 × 128`, unless an explicit Def scale override requires otherwise.
- **Material & shader path**: Native books have no `<stuffCategories>`, no `ShaderTypeDef` (`CutoutComplex`), and no `_m` mask files. **Bake material colors directly into the PNGs.**
- **Three required graphic slots**:
  - Closed `<graphicData>`: `Graphic_Single`, `<drawSize>0.8</drawSize>` (also used as `<uiIconPath>`).
  - `<openGraphic>`: `Graphic_Multi` (`_Open_south`, `_Open_north`, `_Open_east`; west auto-mirrored by `Graphic_Multi`), `<drawSize>0.7</drawSize>`, drawn while `Book.IsOpen == true` during `JobDriver_Reading`.
  - `<verticalGraphic>`: `Graphic_Multi` (`_Vertical_south`, `_Vertical_north`, `_Vertical_east`; west auto-mirrored), `<addTopAltitudeBias>true</addTopAltitudeBias>`, default `drawSize = (1, 1)`, drawn upright by `Building_Bookcase.DrawAt`.

## 2. Orientation & perspective rules
- **Closed (`Single`)**: Upright front cover tilted slightly toward the camera with the spine on the left and ~12–15% bottom page-block edge exposed under the front cover lip; crisp `~1.5–1.8 px` charcoal outer contour (`64 × 64`).
- **`_Open_south`**: Seen from behind a south-facing reader—two broad outer covers sloping toward a central spine crease with curved open page-tops arching above the upper cover edge.
- **`_Open_north`**: Seen from above/front—two open cream pages separated by a soft central gutter shadow inside a thin outer cover rim and curved bottom spine edge.
- **`_Open_east` (critical partial-opening anatomy — west is auto-mirrored)**:
  - **Do NOT** draw `_Open_east` as a flat closed book rectangle with a symmetric tab of paper sticking out of the top.
  - Study `Novel_Open_east` and `Textbook_Open_east`:
    1. **Perspective & cover-to-spine relationship**: The viewer-facing cover tilts diagonally down-left with the **spine running along the bottom-right edge** (joining the top-right and bottom-right corners), not along the upper-left.
    2. **Asymmetric V-notch & diagonal gutter fold**: Two distinct page halves separate at an asymmetric V-notch near the upper-middle and converge along a soft diagonal **gutter fold shadow** running down-right directly into the top-right spine junction.
    3. **Curvature of the page block**: The left/front page forms a low, gentle convex arch emerging behind the cover's top-right edge; the right/back page forms a taller, fuller curved wing sweeping up-right with soft cylindrical page shading.
    4. **Back cover relationship**: A slim back-cover rim (`~2 px` at `64 × 64`) hugs the outer top-right and right curve of the taller right page wing and wraps continuously into the bottom-right spine—never bridging straight across the V-valley.
- **`_Vertical_*` (bookshelf sprites)**:
  - **Omit the dark outer outline** (`darkPx = 0` on all native `_Vertical_*` sprites) so up to 5 packed books (`0.155` N/S or `0.16` E/W cell spacing) read as separate volumes inside `Bookcase` / `BookcaseSmall` rather than fusing into black bars.
  - `_Vertical_north` (shown on south-facing bookcases): `~10 × 46 px` spine facing forward with curved cream page-top peeking at top.
  - `_Vertical_south` (shown on north-facing bookcases): `~10 × 46 px` cream fore-edge flanked by thin cover boards and rounded top arch.
  - `_Vertical_east` (shown on east/west bookcases): `~22 × 36 px` flat-topped side cover with horizontal cream page-edge across the top and rounded spine on the right.

## 3. Validation notes
- Validate `Open_east` both standalone against `Novel_Open_east` / `Textbook_Open_east` and in reading context (east-facing and **mirrored west-facing** colonist poses at `28 px/cell` and `72 px/cell`).
- `Test-ExportPng.ps1 -CheckCoolFringe` flags translucent edge pixels where `B > R`: expect `0` on charcoal-outlined closed/open views; cool-colored, intentionally outline-free `_Vertical_*` spines may report edge `B > R` pixels without having a gray halo—verify them visually against dark rough stone and inside `BookcaseSmall`.
