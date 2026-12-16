# Prune resolved pending inputs

**Verdict:** Ship. Pruning 10,000 expired rows takes 37 ms in 20 commits of 500 rows, 7% of the target; each write lock is held for about 2 ms.

**Target:** 500 ms p50, because the daily prune holds the write lock only briefly, so no user action waits on it.
**Indicator:** 🟢 After is 7% of target.

| | Current |
|---|---|
| Code | `69/91-z2-performance` (#91), `PruneResolvedPendingInputs.RunAsync: batches of 500 rows on ix_resolved_pending_inputs_resolved_at, one commit per batch` |
| Entry | `PruneResolvedPendingInputsBenchmarks` |
| Before | none, new in #91 |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: 10,000 resolved pending inputs older than 30 days and 1,000 newer ones that stay; generator seed 69.

| Case | Time | Alloc | Target share | | Ref |
|---|---:|---:|---:|:-:|:-:|
| `Prune` | 37.3 ms | 12.81 MB | 7% | 🟢 | 1 |

🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `PruneResolvedPendingInputsJob` runs daily and deletes resolved pending inputs older than `KeepResolved` (30 days) in batches of `BatchSize` (500), one commit per batch, ordered by `ix_resolved_pending_inputs_resolved_at` | #91 | perf(app): prune resolved pending inputs in batches |

**Follow-up:** None.
