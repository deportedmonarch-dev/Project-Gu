# Integration A + B + C — playable owner-test build

Branch `integration/abc-playable` from foundation `a441d73`; merges preserve branch histories, in order
A (`feature/c6-autonomous-cultivation` 6970a04) → B (`feature/immortal-i1b` a069953, includes I-1f) →
C (`feature/immortal-usability` 242628c). Not pushed; not merged to main.

## Conflict resolutions

- `ITab_Pawn_Aperture.Cultivation.cs`: order is ascension readiness entry (B), autonomous cultivation (A),
  blessed land section (C); `DrawPermission` and `DrawBlessedLand` both kept.
- `MainButtonWorker_GuImmortalLands.cs`: C's `Window_GuImmortalLands`.
- `GuImmortalLandPanel.ShowActions`: C's actions plus B's "Inspect land and essence".
- `GuImmortalEnvironments.cs`: both B's `RecordAt(PlanetTile)` and C's `CanUseLandCommands`.
- `GuImmortalRemoteView.cs`: semantic clash (CS0128); C's pattern variable renamed `stateRecord`.
- Runner, live stages and managed verification program: unions; the usability guard is exclusive with
  every B immortal switch.

## Coverage

- Managed suite: 188 PASS, exactly the union of branch baselines (A 182, B 186, C 182); none missing.
- Live coverage (stages, runner switches, units): nothing missing compared with any branch.
- New live checks: `-IntegrationAbc` (I1B-14: Track A cultivation into both ascension phases, Gu identity,
  allegiance, condition and sustenance kept once, essence per internal day × time flow, C land commands,
  fresh-process reload, owner death and sealed-land conservation) and `-OwnerTestSave` (accelerated owner
  save, stripped of test content, fresh-process reload).
- Usability fixture (8cc2da9): the elder is moved to open ground before carried-entrance targeting,
  because Track A cultivation can leave the elder in a cramped cell. Test-only.

## Result

Full native campaign PASS (all five DLCs); exact-payload smoke and `verify-install` PASS.
Candidate, receipt and owner instructions: `~/.projectgu/candidates/abc-8cc2da9/` (outside Git).
Gameplay source has not changed since merge 6a6b9ac.
