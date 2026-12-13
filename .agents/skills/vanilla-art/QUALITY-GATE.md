# Pre-Delivery Artistic Quality Gate

Run this gate **after** exporting PNGs and generating comparison sheets, and **before** presenting work to the owner. Technical checks (`Test-ExportPng.ps1`) alone are necessary but not sufficient.

## 1. Visual inspection requirements (mandatory)
1. **Open every exported PNG** directly with an image viewer (`read_file` or local viewer) at full size.
2. **Open the comparison sheet** showing:
   - Your candidates beside the **most relevant native sprites** (tinted appropriately if the native sprite is a stuff mask).
   - **Accepted Project GU artwork** and relevant **rejected examples** (see [examples/README.md](examples/README.md) and `%USERPROFILE%\.projectgu\art-library\`).
   - **Gameplay scale (`28 px/cell`)** on both **light soil** and **dark rough stone**, plus close-up (`72 px/cell`) edge inspection.
   - **Contextual arrangement** (adjacent rows, multi-tile spacing, neighboring vanilla furniture).

## 2. Named-defect checklist & concrete fixes

| Defect | How to spot it | Concrete fix |
| --- | --- | --- |
| **Front-heavy cabinet / kiosk perspective** | Front face takes ~45–60% of height; top surface looks squashed compared to the primary native reference. | Measure the top-surface vs. front-face row split of your chosen **primary** native reference (e.g., via alpha-bounds / vertical pixel scan) and match that ratio. Worked example (5B bowls & `SmallAltar`): `~68–80%` functional top surface / `~18–30%` front reveal. |
| **Wireframe / vector-diagram look** | Thin dark strokes wrap every inner panel, lip, bevel, or groove. | Remove internal dark strokes; separate planes and recesses with soft value shifts and edge shadow only. |
| **Cabinet panels & nested bevels** | Repeated rectangular insets or twin drawer-like boxes on bases/dais fronts. | Replace with a single broad stone face and at most one simple masonry course step. |
| **Pillowy stone** | Radial dome gradients on flat stone tops; overly rounded soft corners. | Flatten top into a crisp directional stone plane (`top-left` lit) with tighter chamfer bevels and a firm front lip. |
| **Machined concentric wood rings** | Mathematically spaced oval/circle rings inside wooden bowls. | Replace with broad radial depth shading and subtle horizontal timber grain drift. |
| **Tech / neon jade** | Saturated green borders, corner studs, or status-bar strips on altars. | Lower saturation to earthy celadon-jade (`#425E35`–`#72925E`); use only as restrained mineral collar/inlay. |
| **Robotic CAD symmetry** | Left/right corners and rim walls are mathematically identical mirror twins. | Add subtle 1–2 px corner chamfer asymmetry, mild FBM edge wobble, and ~0.5–1 px rim offset. |
| **Uneven silhouette bumps / ears** | Outer black contour thickens in corners or pokes out behind tapered slopes. | Use morphological distance-field outlining (`Add-RimOutline`) or exact-match contour backing. |
| **Cool / gray alpha fringe** | Pale or cool halo around transparent terrain edges on warm soil. | Audit low-alpha pixels (`Test-ExportPng.ps1 -CheckCoolFringe`), narrow translucent shoulders, match dark soil RGB. |
| **Gameplay-scale collapse** | At `28 px/cell`, bowl interior vanishes or stone merges into dark rough stone. | Lift lit stone top values (~12–15% above dark stone background) and broaden usable basin/tray openings. |

## 3. Bounded correction rule
- If you spot any defect above, run **at most one focused internal correction pass** to fix the identified issues, re-export, and re-inspect.
- Do **not** enter an endless autonomous redesign loop. If any uncertainty or native-shader question remains after one internal fix, report it honestly in the owner review notes.

## 4. Required gate record (include in every owner delivery)
Every Stage 4 delivery (and validation test run) must include a concise written gate record listing:
- **Defects checked**: checklist rows evaluated (plus primary native reference ratios measured).
- **Defects found**: specific issues observed in the first internal visual inspection.
- **Fixed in the 1 internal pass**: exact adjustments made and re-verified.
- **Residual concerns**: any remaining uncertainties, trade-offs, or items needing live native verification.
