# Furniture and Fixtures Guide

Grounded in RimWorld Core/Ideology/Royalty furniture (`PlantPot`, `Column`, `Urn`, `Altar1x1_south`, `IncenseShrine`, `Brazier`, `ShelfSmall_south`, `RusticTable2x2_north`) and the Alpha 6 5B storage/feeding campaign.

## 1. Perspective & surface proportions
- Check the closest comparable native building rather than assuming one universal angle:
  - **Top-surface / container / altar fixtures** (`Altar1x1_south`, `PlantPot`, `Brazier`, `IncenseShrine`, `RusticTable2x2`): RimWorld uses a **near-overhead (~70–75°) projection**. The functional upper surface takes **~68–80%** of sprite height (`Altar1x1` top runs `y=4..100` out of `4..123`), while the front vertical skirt/step takes only **~15–30%** at the bottom.
  - **Long workbenches** (`TableTailorHand`, `GuHuntingWorkbench`): Keep the tabletop broad from above (~70%) with a clean front apron and four short stubby legs (`3.5 × 1.5` drawSize on `224 × 96` px north/south).
  - **Architectural columns** (`Column`, `64 × 128`, `drawSize=(0.5, 1.25)`): Tall narrow vertical shafts are for full-height structural columns—do not reuse column proportions for offering altars or pedestals.

## 2. Outline hierarchy
- **Outer silhouette**: One bold, unbroken dark charcoal-black contour (`#12100F`–`#000000`, `~3.2–3.5 px` on `128×128`, `~6–6.5 px` on `256×256`), scaling to `~1 px` at `28 px/cell` gameplay zoom.
- **Internal boundaries**: **No thick dark wireframe strokes** inside the silhouette. Separate top decks, plinth steps, and bowl interiors with soft tonal steps, gentle edge shadow (`1–2 px`), and subtle lip highlights.

## 3. Shape language & dynamic contents
- Favor simple, sturdy block/vessel massing. Avoid adding rectangular cabinet recesses, drawer-like panels, or ornate corner hardware just to add detail.
- For containers and altars that hold real RimWorld items (`Building_Storage` / `ITab_Storage`), leave a broad, unobstructed, slightly lighter interior floor and **never** bake permanent Gu, food, or props into the base sprite.

## 4. Draw size, padding & adjacent placement
- Confirm `size`, `drawSize`, `rotatable`, and `graphicClass` in the Def XML before sizing the silhouette inside the canvas.
- Leave ~10–15% clean margin around `1×1` storage fixtures if they will be placed directly beside identical fixtures (e.g., `~0.18`-cell breathing gap at `drawSize=(1.0, 1.0)`), so adjacent rows read as distinct tiled units without overlapping.
- Use square `drawSize` proportions for square `1:1` canvases (`(1.05, 1.1)` rather than `Column`'s `1:2` `(1.1, 1.5)`).
