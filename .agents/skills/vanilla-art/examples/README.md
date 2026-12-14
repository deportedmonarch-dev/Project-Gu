# Visual Learning Library (Project GU Examples)

These sheets contain **Project GU-only artwork** so they stay clean in Git. For side-by-side comparisons with actual native RimWorld sprites (`PlantPot`, `Urn`, `SmallAltar`, `IncenseShrine`, `Brazier`, `RusticTable2x2`), inspect `%USERPROFILE%\.projectgu\art-library\5b-furniture\sheets\pass3-correction-comparison.png` or regenerate it locally with [Rebuild-LocalComparisonSheets.ps1](../tools/Rebuild-LocalComparisonSheets.ps1).

## 1. [5b-furniture-progression.png](5b-furniture-progression.png)

- **Small Storage Bowl (`Pass 1 → Pass 2 → Pass 3`)**:
  - *Artificial (Pass 1)*: Front-heavy `50/50` cabinet perspective, dark wireframe strokes around every bevel, machined concentric rim rings.
  - *What fixed it (Pass 2–3)*: Shifted to ~68% overhead projection, removed internal dark strokes, flattened the stone top into a crisp directional granite plane with subtle left/right chamfer and rim asymmetry.
  - *Avoid*: Squashed perspective ellipses and perfectly symmetric mirror corners.
- **Large Storage Bowl (`Pass 1 → Pass 2 → Pass 3`)**:
  - *Artificial (Pass 1 & Pass 2B)*: Pass 1 looked like a twin-drawer cabinet; Pass 2B's rounded-square deep tub looked overly custom and un-RimWorld.
  - *What fixed it (Pass 2–3)*: Removed rectangular cabinet recesses entirely, gave ~78% weight to a broad shallow circular wooden basin on a solid flat-top granite dais (`LargeStorageBowlA_v3`). Retired `LargeStorageBowlB` in favor of family unity.
- **Gu Feeding Altar (`Pass 1A/1B → Pass 2 → Pass 3`)**:
  - *Artificial (Pass 1A/1B)*: `FeedingAltarA` looked like an electronic terminal (tilted screen angle + bright green borders/studs); `FeedingAltarB` looked like a birdbath on a stem.
  - *What fixed it (Pass 2–3)*: Adopted Ideology `SmallAltar`'s ~80% top / ~18% front step proportion, muted mineral jade into a thin collar ring, and widened/flattened the stone offering platter so it reads clearly as a food-offering altar at `28 px/cell`.

## 2. [spring-passage-progression.png](spring-passage-progression.png)

- **Spirit Spring Surface Entrances (`bc95bbe → 26275c7`)**:
  - *Artificial (`bc95bbe`)*: Uniform concentric ring shading and a cool-toned wide alpha halo against warm soil.
  - *What fixed it (`26275c7`)*: Asymmetric warm soil shoulders, broken lip highlights, and varied descending stone fractures fading into deep shadow (`Collapsed Earth A` and `Slate Fissure B`), while retiring custom rope sprites in favor of Core `CaveExit_Rope`.

## Case studies

- [Structural shape recognition versus numerical similarity](case-study-open-east-structural-shape.md): the Moonlight Manual `Open_east`. A correction matched native page-area ratios and was still rejected, because the silhouette topology was wrong. Write the silhouette rule in words first, and use metrics only as ranges.
