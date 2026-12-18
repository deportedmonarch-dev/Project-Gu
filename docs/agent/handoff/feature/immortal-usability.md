# Immortal usability handoff

## 2026-12-18

- Goal — make the blessed land entrance visible and its locations and targeting refusal legible.
- `135a1e3` — deduplicate placement and entrance locations, show tile IDs in Dev Mode, and style refusal text.
- `8e47010` — draw the native Cave Exit rope and recapture the clear entrance and targeting refusal.
- Verification — focused managed verification passed. T1 rendered run `20261218-track-c-followup-r2-8e47010` passed.
- Next step — review the selected entrance, unselected entrance, and cursor refusal in `~/.projectgu/evidence/track-c-followup-captures-20261218-r2/`.
- Future art task — create a recognizable blessed land entrance sprite for a 1×1-cell footprint with a 3×3-cell draw size, with open and closed states.
- Render path — `Source/ProjectGu/Immortal/Building_GuImmortalEntrance.cs`, lines 10–30. Fixture — `tests/ProjectGu.LiveVerification/Immortal/LiveImmortalUsability.cs`, lines 39–142 and 204–239.
