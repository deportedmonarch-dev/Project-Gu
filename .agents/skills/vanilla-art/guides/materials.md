# Material Rendering Guide

Read your target `ThingDef` first: if it has `<stuffCategories>`, RimWorld multiplies a **neutral grayscale** base texture by `stuffProps.color`. If it has a fixed `<costList>` with **no** `<stuffCategories>` and no `<color>` (like `IncenseShrine`, `GuHuntingWorkbench`, and the 5B `GU_FeedingFurniture`), **bake the material colors directly into the PNG**.

## 1. Carved Stone (Granite / Slate / Limestone)
- **Native references**: `Altar1x1_south` (flat top plane `#EFEFEF`–`#D8D8D8` before Granite `(105,95,97)` tint), `Column`, `Brazier`.
- **How to render**:
  - Use **flat directional stone planes** (upper-left subtly brighter than lower-right) with a crisp 1–2 px front lip highlight, **not** radial dome gradients (which look like pillowy plastic/concrete).
  - Add only subtle low-frequency mineral drift (`±3–4` RGB) and slight corner chamfer asymmetry; separate stacked courses with a soft value step and narrow shadow seam, never black wireframe grooves.
  - Keep lit stone top values bright enough (`~#A29899`–`#B5ABAC` baked Granite) so pedestals remain legible against darkened cavern `RoughStone` at `28 px/cell`.

## 2. Timber / Wood
- **Native references**: `IncenseShrine` (`#6D4119`–`#3B230F`), `GuHuntingWorkbench` (`#75563D`), `RusticTable2x2`.
- **How to render**:
  - Use warm matte chestnut/walnut tones (`#8E6743` rim → `#6B4A2E` wall → `#3E2716` shallow dish shadow).
  - Convey wood with **subtle horizontal grain streaks** or broad plank tone shifts (`±3%`), **never** concentric machined ellipse rings or glossy specular highlights.
  - Keep wooden vessel interiors wide and gently shadowed under the upper-back lip so stored items read cleanly on top.

## 3. Ceramic / Plaster Vessels
- **Native references**: `PlantPot` (`64×64`), `Urn` (`64×64`), `BonsaiTreePot`.
- **How to render**: Smooth horizontal cylindrical shading (brightest center-left highlight fading smoothly toward outer silhouette edges) with a crisp single-stepped circular rim and compact foot.

## 4. Jade & Mineral Accents
- **Native reference**: Core `Jade` `stuffProps.color` `(85, 118, 69)` (`#557645`).
- **How to render**:
  - Keep jade **muted, earthy, and mineral** (`#425E35` shadow → `#5A7D48` body → `#72925E` subtle highlight).
  - Use jade strictly as restrained inlaid stone collars, thin vessel rings, or natural mineral fittings flush with stone—**never** bright saturated green borders, glowing edges, corner button studs, or status-bar strips.
