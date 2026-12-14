# Case study: structural shape recognition versus numerical similarity

**Asset:** `MoonlightManual_Open_east.png`, the Ancestral Moonlight Manual held open by an east-facing reader. West is mirrored automatically by `Graphic_Multi`.

**Outcome:** accepted by the owner on 2026-12-13 with grade **C**: substantially improved and consistent enough with native artwork. Further iterations were judged not worthwhile. Accepted SHA-256 `36E1C09A…49B9`, commit `0927f6d`.

## What happened

| Pass | Commit | SHA-256 prefix | Page area | Measured match to native | Owner verdict |
|---|---|---|---:|---|---|
| Pass 2 | `df3b11a` | `828ED715` | not measured | — | Rejected: reads as a closed book with paper protruding from the top |
| Correction 1 | `1e11609` | `5A84363B` | 28.6 % | Poor | Rejected: too much paper; spine moved to the opposite edge from the closed sprite |
| Correction 2 | `8143980` | `25EF6FC5` | **15.0 %** | **Close** (Novel 14.0 %, Textbook 14.1 %) | Rejected: top silhouette messy; paper inflated and petal-like; fold logic wrong |
| Correction 3 | `0927f6d` | `36E1C09A` | 16.0 % | Slightly further | **Accepted (C)** |

Correction 2 matched the native page-area ratio *better* than the accepted version and still failed. The number was right and the shape was wrong.

## Why the metric misled

- **Page-area ratio, alpha bounds and outline width are summary statistics.** Many different silhouettes share them. A compact, correctly folded top and an inflated, multi-lobed top can cover the same number of pixels.
- The eye reads a book's identity from the **topology of the outline**: how many humps, where the notch is, and which side is taller. It does not read area.
- Optimizing toward a number invited local fixes, such as trimming paper here and adding a rim there. Those fixes kept the ratio on target while the silhouette drifted into extra lobes.

## What worked

1. **Crop to the defect.** Only the top band of `Novel_Open_east` and `Textbook_Open_east` (rows 2–30, columns 18–62) was studied, at 10× nearest-neighbour scale on a grid, beside the same crop of the candidate.
2. **Abstract a structural rule before painting.**
   - One compact folded-paper silhouette.
   - A **broader, rounder left** wing flowing from the cover shoulder.
   - A **sharp asymmetric V-notch** at top centre.
   - A **taller, narrower right** wing.
   - No extra lobes or petals.
3. **Repaint only the defective region.** The cover body, spine, stitches, title slip, emblem, palette and outline stayed byte-for-byte unchanged in intent. The other six sprites stayed byte-identical.
4. **Use numbers as guard rails, not targets.** Page area stayed in a 14–16 % band. The decision was made on the silhouette.

## Rules to apply next time

- Before matching a native asset, **write its silhouette rule in words**: count the humps, name the notch, and state which side is taller or wider. Check the candidate against that rule first.
- Compare **cropped, enlarged regions** of the defect, not whole-sprite sheets, when the owner names a specific part.
- Treat ratio and bounds metrics as acceptance *ranges*. A metric match does not prove resemblance. When a correction meets the metric but the owner still rejects it, change the method rather than tuning the metric.
- Limit a correction to the region the owner names. Lock everything else with SHA-256 checks against a checkpoint.
- Stop iterating when the owner judges the result sufficient. Diminishing returns are an acceptable outcome (here, grade C).

See also [books-and-items.md](../guides/books-and-items.md) §2 and the full pass record in `art-source/moonlight-manual/PROVENANCE.md`.
