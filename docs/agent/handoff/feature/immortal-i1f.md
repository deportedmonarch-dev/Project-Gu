# Track B handoff

## 2026-12-18 · Daylight checkpoint

The fresh Track B assignment started at `4a90166` on `feature/immortal-i1f`.

- `b822dfe` aligns the blessed-land clock and sun with its saved surface anchor. Without an anchor the land keeps its address longitude and uses latitude 35°. No Scribe changes.
- The rendered fixture checks native camera selection, owner location and overview dialogs separately. It places the land before checking the surface clock.

Verification

- Managed verifier `20261218-015942-track-b-verify` passed with 182 PASS lines.
- T2 rendered daylight `20261218-020127-track-b-ImmortalFoundation` passed fresh, fresh-process reload and rendered comparison checks.
- T2 default regression `20261218-020742-track-b-ImmortalFoundation` passed foundation generation and fresh-process reload.

Visual review remains pending. Compare `immortal-daylight-colony-morning.png` and `immortal-daylight-colony-midnight.png` under `tests/obj/Priority0-68d1f94b47844adf8c380b9a6ae0b4e7/ImmortalFoundation` in this worktree. The same interior camera should show a lit morning and a dark midnight.

On resumption, finish I-1d per `~/.projectgu/assignments/2026-12-18-TRACK-B-FRESH.md`. G5 is deferred to CR53. Step 0 already passed in `2c823f1`. Stop at the I-1d checkpoint before drafting the I-1b plan. The later I-1f owner decisions are ratified in the assignment.

Files

- `Source/ProjectGu/Immortal/GuImmortalDaylight.cs`, lines 11–59, selects coordinates for local date, sun and the native date readout.
- `Source/ProjectGu/Immortal/GuImmortalEnvironments.cs`, lines 14–42, 124–158 and 218–231, indexes land records by address.
- `tests/ProjectGu.LiveVerification/Immortal/LiveImmortalDaylight.cs`, lines 13–149, checks fallback, anchor, reload and rendered daylight.
