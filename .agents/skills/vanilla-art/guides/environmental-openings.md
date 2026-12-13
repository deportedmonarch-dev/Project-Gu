# Environmental Openings & Terrain Guide

Migrated from the accepted Alpha 6 Spirit Spring passage campaign (`Collapsed Earth A`, `Slate Fissure B`, and Core `CaveExit_Rope`).

## 1. Structural value groups & geology
- Separate openings into three readable value groups: **surrounding ground lip**, **exposed descending interior faces**, and **deepest shadow throat**.
- Keep broad wall faces and a few directional fractures as you strip away small chips and noisy marks:
  - `PitGate` (`1024×1024`, `8×8`) achieves depth via long uneven fracture faces that taper and lose contrast into shadow.
  - `PitBurrowA` (`128×128`, `3×3`) reads at smaller scale from a few broad broken faces and an uneven lip.
- Vary rock face widths and lengths and let lower planes disappear into shadow. Avoid repeated inset contours, equally bright concentric bevels, and regularly spaced facets (which read as vector steps).

## 2. Borders, alpha edges & terrain-relative color
- Vary borders by material and exposure: combine short, hard cut edges with short, uneven soft soil shoulders (`Collapsed Earth` concentrated translucent feathering into short shoulders rather than wide haloes).
- Judge neutral colors against actual terrain (`Soil`, `RoughStone`), not a white or gray editor canvas. A warm brown edge can still read cool/gray on warmer soil if broad semitransparent coverage blends weakly.
- Audit low-alpha pixels (`Test-ExportPng.ps1 -CheckCoolFringe`) to ensure no blue-dominant pixels sit in translucent edges; keep low-alpha shoulder RGB close to warm earth (`~(92, 75, 57)`). Check in-game glowers and shaders separately from source RGB.

## 3. Reusing native components
- Before drawing a custom component (such as a rope or anchor), verify whether a native asset fits the role (`CaveExit_Rope` in Core, `192×192`, `Graphic_Single_AgeSecs`, `CaveExitRope` shader, `(0, 1, 1)` draw offset).
- Sample opaque body and edge pixels from the native component (`#945219` / `#693D0F`) rather than translucent anti-aliased fringe, and test with relevant DLCs disabled when relying on Core resources.
