# Breakthrough Visual Assets — Provenance

## Deliverables (Owner/Claude Review Candidates)

Delivered out of Git to `%USERPROFILE%\.projectgu\art-library\breakthrough\assets\` (with sheets under `sheets/` and specification in `README.md` / `QUALITY-GATE-RECORD.md`). Authoring sources and SHA-256 manifest live in `art-source/breakthrough/`.

| Asset | Purpose | Dimensions | Source (`art-source/breakthrough/export/`) | SHA-256 |
| --- | --- | --- | --- | --- |
| Orb crack stage 1 (~10%) | Aperture wall fracture overlay | `256 × 256` | `ApertureWall_Crack_01_10.png` | `35B25FF26A259656FF4BC4F036F6AB2CFFC5E3B59F4F7C8201413BE424043300` |
| Orb crack stage 2 (~30%) | Aperture wall fracture overlay | `256 × 256` | `ApertureWall_Crack_02_30.png` | `3FF746777D525C3C2EDC57FC792462611EA32B80B6371308CFC172D1DEAE32CF` |
| Orb crack stage 3 (~50%) | Aperture wall fracture overlay | `256 × 256` | `ApertureWall_Crack_03_50.png` | `0A10D15C1B5B79390E2F778C990523C2B0FCF7D71F25231EF8553EC8232040F9` |
| Orb crack stage 4 (~70%) | Aperture wall fracture overlay | `256 × 256` | `ApertureWall_Crack_04_70.png` | `3DA22236F143DEAB9DD448C25436246C99625D5E6396C9A84223AE08D994CDE2` |
| Orb crack stage 5 (~90%) | Aperture wall fracture overlay | `256 × 256` | `ApertureWall_Crack_05_90.png` | `F0CB0E3A97FE3FABD1FE9F0EEE7FB2E1C88A472E77207F2E6707863AD037D379` |
| Orb shatter flash | Wall-break peak flash | `256 × 256` | `ApertureWall_Shatter_01_Flash.png` | `0D98A0A81CEA8CC60080A0104348A4677FCF7E624494DBE5207FD51A4AB41FC8` |
| Orb shatter ring | Follow-up expanding shards | `256 × 256` | `ApertureWall_Shatter_02_Ring.png` | `BE1908A254754CDE9217815E79A91AF19ABA813EDB056B44C1BC9F46323A7020` |
| Orb shatter dissipate | Follow-up fading echo | `256 × 256` | `ApertureWall_Shatter_03_Dissipate.png` | `7EEBD71F383473A297A5B41EC0420A8A88CBA76C486B2DB5CBFDECD15FBD2666` |
| Pawn assault aura | Essence-assault ground ring | `128 × 128` | `PawnFx_AssaultAura.png` | `51AA16D26012669245C3C89D47CA5BF83F48E09A30636CE96801BD982CF43B9C` |
| Pawn instability overlay | High-cracks peripheral jitter | `128 × 128` | `PawnFx_InstabilityOverlay.png` | `154696CFC72F1057969CE5DD0A21814F4CBA5E45ABDF17319B97685EB4074D18` |
| Pawn breakthrough burst | Breakthrough shockwave mote | `128 × 128` | `PawnFx_BreakthroughBurst.png` | `05300A4C7D8E4C02D3D04E6FD120972FBD40642564CB56114D5251B314280828` |

- **No image generation used:** All sprites were authored reproducibly in `paint-breakthrough-assets.ps1` using `2×` supersampled float RGBA buffers via `RimWorldRaster.psm1`.
- **Legacy inspection:** `Textures/ProjectGU/UI/Aperture/Cracks.png` was inspected and rejected for crossing the primeval sea, spilling outside the shell, and lacking stage progression or mineral bevel contrast.
- **Native references:** Extracted proprietary RimWorld sprites (`SoftRingWhite`, `BestowField`, `PsychicDistortionCurrents`, `ShieldBubble_BrokenFlash`, `PawnHighlight`, etc.) are kept out of Git under `%USERPROFILE%\.projectgu\art-library\breakthrough\references\native-extracted\`.
