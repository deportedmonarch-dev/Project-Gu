# Branch consolidation audit for CM-1

2026-12-22. The audit itself was read-only. Steps 1 and 2 below were then authorized (CM1-15). No cleanup is authorized: every branch, worktree and uncommitted file stays.

## Merging CM-1

- `main` and `origin/main` are both at `ff666d8`, and `feature/cm1-cultivation-management` descends directly from it. The merge is a **fast-forward with no conflicts**.
- The product (`Source`, `Defs`) at the branch head is identical to accepted commit `154d494`.
- The change adds no saves, DLLs or logs, and a search for common credential patterns found none.
- **All CM-1 commits and the `accepted/cm1-*` tags exist only on this PC.** Pushing the branch and tags would back them up without changing `main`.

**Recommended order, each step needing approval**
1. Push the CM-1 branch and its two acceptance tags.
2. Fast-forward `main` to the branch head and push it.
3. Decide separately what to do with old branches.

**Save compatibility after merging:** once a colony is saved with CM-1, older builds cannot read its cultivation policies. Backups of the owner's saves exist.

## Other local branches

65 branches, counting `main` and CM-1 itself, are fully contained in CM-1. 13 have commits it does not contain:

| Branch | What it holds | Recommendation |
|---|---|---|
| `art/breakthrough-assets` | Breakthrough artwork, never integrated | **Keep.** Local commits only |
| `qa/qa-01` | 30-day test fixture, deferred | **Keep.** Local commit only; useful for mature-colony testing |
| `feature/m0-tps-harness` | Speed probe | **Keep**, or bring in as a test-only change |
| `acu-bench-a`, `acu-bench-b` | Two benchmark versions of the blessed land controls | Archive; the shipped version came from `feature/immortal-usability` |
| `feature/alpha6-wild-gu-ecology`, `feature/alpha6-owner-art-integration` | Gu artwork | Retire; the artwork is already in CM-1, file for file |
| `research/alpha6-wild-gu-ecology`, `production/base` | Research notes; one decision record | Retire after a check; the main RFC and decision S39 are already in CM-1 |
| `agent-foundation-local` and three `ao/…` branches | Agent guidance | Retire; the same changes are already in CM-1 |

## Uncommitted work in other folders

- `Downloads/gu-s0r`: four changed files and two new ones from old Slice 0 testing. **Review before removing.**
- `Project-Gu-alpha6-implementation`: an `ArtInbox` folder. **Review before removing.**
- Four others hold one stray file or folder each.

Most old branches are checked out in their own folders. Removing them is a separate cleanup and needs its own approval.
