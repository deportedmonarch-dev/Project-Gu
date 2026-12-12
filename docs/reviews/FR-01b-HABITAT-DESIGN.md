# FR-01b habitat custody design

## Record shape and accounting

Append `Habitat = 3` to `GuContainerKind`. The existing canonical `GuRecord` becomes dormant, contained, and keyed by the stable `GuSpringResource.Id`. Its identity, refinement, provenance and nourishment travel with it. The spring owns its existing anonymous cohorts. A retained member is counted from living canonical records in that spring, once per Gu ID. A transfer neither credits nor debits a cohort. In 5B, eligible retained records and eligible anonymous mature units can contribute to the B4 threshold separately. Juveniles are separate, and a cohort unit materialized as a record already carries a debit receipt. Founding eligibility, capacity and reproduction rules belong to 5B.

## Transactions

1. Deposit resolves the selected dormant Thing against the canonical Gu ID and expected custody revision. It checks a unique live managed spring claim on the same map, actionable custody, a single authorized projection and no pending refinement. The initial dev action accepts a spawned Thing and remembers its origin cell. Settle sustenance before detaching it.
2. Under the registry custody guard, stage by despawning the Thing. Revalidate its binding and the spring after native callbacks. Commit contained custody, update the registry binding and write a receipt before retiring the detached Thing. After commit, the old projection revision cannot authorize any action.
3. Withdrawal rechecks the spring, Gu ID, dormant habitat placement and revision. Stage a dormant Thing at a clear cell near the same spring while the canonical record remains contained. After spawn callbacks, revalidate both owners and the staged Thing, then commit manifestation, advance the binding revision and write the receipt. Either direction returns the receipt. A stale request cannot repeat a transition.

## Failure, reload and save keys

Before commit, failed deposit restores the original Thing and binding. Failed withdrawal retires the staged Thing and leaves the record contained. If a native callback defeats rollback, retain the canonical claim and surface the failed projection as unresolved or rogue, as appropriate. An unavailable spring prevents withdrawal. After load, permanent spring or map loss goes through the registry's abandonment path, preserving individuals at a world site and retiring other members without crediting a cohort. Save/load resolves habitat custody from the stable resource claim and the saved map and cell. The registry's existing transition guard blocks saving and other custody actions during staging.

Reuse `condition`, `placement`, `containerKind`, `containerId`, `anchorHint`, `projectionId`, `custodyRevision`, `lastKnown` and `history`. Record deposits and withdrawals with two appended lifecycle event values and return a structured receipt from each committed transfer. Existing saves retain their current placements. No new habitat save key is needed. Sustenance advances at the spring's optional rate, with a default of 1.0. FR-01b supplies no direct feeding action for habitat records.

The focused T3 fixture checks stale revisions, interruption before commit in both directions, one identity across fresh-process reload, unchanged cohort counts, successful withdrawal of the same Gu and habitat map removal. FR-01b exposes these transfers only through development actions.
