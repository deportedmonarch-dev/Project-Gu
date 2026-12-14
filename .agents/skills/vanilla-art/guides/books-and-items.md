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
  - **Shape first, numbers second.** The top silhouette must follow the native structural rule: one compact folded-paper silhouette; a broader, rounder **left** wing flowing from the cover shoulder; a sharp asymmetric **V-notch** at top centre; a taller, narrower **right** wing; no extra lobes, petals or separate sheets. Treat the page-area figures below as an acceptance range (`~14–16%`), not a target. A version that matched them at 15.0% was still rejected; see the [case study](../examples/case-study-open-east-structural-shape.md).
  - **Do NOT** draw `_Open_east` as a closed rectangle with a large white wedge protruding above it (keep exposed pages compact — **`~14–15%` of total book area** vs. **`~85–86%` cover**, matching `Novel_Open_east` `14.0%` and `Textbook_Open_east` `14.1%`; `>25%` reads as paper protruding from a closed book).
  - Study `Novel_Open_east` and `Textbook_Open_east` alongside your closed cover:
    1. **Consistent spine & cover orientation**: Rotate the closed cover ~34–38° clockwise so the **spine stays on the upper-left edge** (matching the closed sprite's left spine, stitches, title slip, and cover emblem positions), while the fore-edge opens at the **upper-right**. Never relocate the spine/binding to the opposite bottom-right edge.
    2. **Compact upper-right V-cleft & diagonal fold**: Only the upper-right corner opens into a tight V-cleft (`~14–15%` page area). A crisp V-notch separates a subtle left-page sliver (`~2–3 px` peek) from a compact right-page curl across a soft diagonal **gutter fold shadow** running down-right to the upper-right fore-edge corner.
    3. **Curvature & slim back-cover rim**: The right page curves smoothly with soft cylindrical gutter-to-edge shading, backed by a slim `~1.5 px` (`64 × 64`) back-cover rim flush with the upper-right fore-edge corner—not protruding out past the cover width as a separate ear.
    4. **Simple shading & outline**: Broad `top-left` directional cover lighting with subtle bottom-right fore-edge falloff, uniform `~1.6 px` outer charcoal contour, and zero internal dark wireframe lines.
- **`_Vertical_*` (bookshelf sprites)**:
  - **Omit the dark outer outline** (`darkPx = 0` on all native `_Vertical_*` sprites) so up to 5 packed books (`0.155` N/S or `0.16` E/W cell spacing) read as separate volumes inside `Bookcase` / `BookcaseSmall` rather than fusing into black bars.
  - `_Vertical_north` (shown on south-facing bookcases): `~10 × 46 px` spine facing forward with curved cream page-top peeking at top.
  - `_Vertical_south` (shown on north-facing bookcases): `~10 × 46 px` cream fore-edge flanked by thin cover boards and rounded top arch.
  - `_Vertical_east` (shown on east/west bookcases): `~22 × 36 px` flat-topped side cover with horizontal cream page-edge across the top and rounded spine on the right.

## 3. Validation notes
- Validate `Open_east` both standalone against `Novel_Open_east` / `Textbook_Open_east` and in reading context (east-facing and **mirrored west-facing** colonist poses at `28 px/cell` and `72 px/cell`).
- `Test-ExportPng.ps1 -CheckCoolFringe` flags translucent edge pixels where `B > R`: expect `0` on charcoal-outlined closed/open views; cool-colored, intentionally outline-free `_Vertical_*` spines may report edge `B > R` pixels without having a gray halo—verify them visually against dark rough stone and inside `BookcaseSmall`.
