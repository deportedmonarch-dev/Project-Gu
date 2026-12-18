# Track B handoff

## 2026-12-18 · Daylight checkpoint

The fresh Track B assignment started at `4a90166` on `feature/immortal-i1f`.

- `b822dfe` aligns the blessed-land clock and sun with its saved surface anchor. Without an anchor the land keeps its address longitude and uses latitude 35°. No Scribe changes.
- The rendered fixture checks native camera selection, owner location and overview dialogs separately. It places the land before checking the surface clock.

Verification

- Managed verifier `20261218-015942-track-b-verify` passed with 182 PASS lines.
- T2 rendered daylight `20261218-020127-track-b-ImmortalFoundation` passed fresh, fresh-process reload and rendered comparison checks.
- T2 default regression `20261218-020742-track-b-ImmortalFoundation` passed foundation generation and fresh-process reload.

Claude visually accepted the same interior camera at 08h (100% light) and 00h (0%). Captures are preserved under `~/.projectgu/evidence/track-b-daylight-20261218/`.

Files

- `Source/ProjectGu/Immortal/GuImmortalDaylight.cs`, lines 11–59, selects coordinates for local date, sun and the native date readout.
- `Source/ProjectGu/Immortal/GuImmortalEnvironments.cs`, lines 14–42, 124–158 and 218–231, indexes land records by address.
- `tests/ProjectGu.LiveVerification/Immortal/LiveImmortalDaylight.cs`, lines 13–149, checks fallback, anchor, reload and rendered daylight.

## 2026-12-18 · I-1d checkpoint

- Step 0 passed in `2c823f1`. `ca927a4` projects elapsed internal time from the existing saved baseline and preserves it through materialization. No Scribe changes.
- Managed verifier `20261218-021557-track-b-verify` passed with 182 PASS lines.
- T3 economy `20261218-021727-track-b-ImmortalFoundation` passed new, fresh-process reload and rendered stages. Both lands earned the same essence with the loaded owner inside. Native crop and pawn ticks kept their normal cadence. The owner harvested 12 stones and hauled them through the entrance into surface storage.
- T3 legacy `20261218-022312-track-b-ImmortalFoundation` passed the hash-verified archive and fresh-process reload of a generated B1-shaped save.
- T3 foundation `20261218-022842-track-b-ImmortalFoundation` passed generation and fresh-process reload.

Economy captures are preserved with matching SHA-256 hashes under `~/.projectgu/evidence/track-b-i1d-20261218/`. Visual review should confirm a readable spring reserve and ready stone count, harvested stacks, the same output in the surface stockpile and a readable essence balance.

`Source/ProjectGu/Immortal/GuImmortalEnvironmentRecord.cs` implements the clock projection. `tests/ProjectGu.LiveVerification/Immortal/LiveImmortalEconomy.cs` checks accounting and reload. `LiveImmortalEconomyVisual.cs` drives native entry, production and hauling.

The first economy captures were rejected because the native naming dialog obscured the spring, harvest and storage views. Fixture-only commit `b022de7` dismisses the naming prompt and frames the selected spring, harvest and stored stack. T3 run `20261218-032307-track-b-ImmortalFoundation` passed economy, fresh-process reload and rendered stages. The four recaptured PNGs and SHA-256 manifest are under `~/.projectgu/evidence/track-b-i1d-r3-20261218/` for visual review. G5 is deferred to CR53.

## 2026-12-18 · I-1f checkpoint

- `9130f75` implements the ratified death lifecycle and records I-1f-Q1/Q2. A land keeps its contents and production, exits remain available, and entry is sealed. Placement uses the existing address or the best available owner location. Unknown placements stay unplaced and an unrevealed location stays hidden.
- Fixture corrections `355499b`, `690f394` and `8715e2a` cover caravan selection, assertion diagnostics and explicit pawn factions. The first three death runs failed before the final fixture correction.
- Managed verifier `20261218-024358-track-b-verify` passed with 182 PASS lines.
- T3 death campaign `20261218-025643-track-b-ImmortalFoundation` passed fresh, fresh-process reload and rendered stages across nine death cases. It verified persisted contents, denied entry, colonist and animal exit, and continued production.
- T3 legacy `20261218-030227-track-b-ImmortalFoundation` passed the archive and generated pre-I-1f owned/placed save with fresh-process reload.
- T3 default `20261218-030745-track-b-ImmortalFoundation` passed foundation generation and fresh-process reload. Environment `20261218-031259-track-b-ImmortalFoundation` passed fresh, reload and retracted stages.
- Four captures are preserved for visual review under `~/.projectgu/evidence/track-b-i1f-20261218/`.

The revised 57-line [I-1b plan](immortal-i1b-plan.md) was sent for owner review in `292c4f9`. I-1b implementation awaits owner review.
