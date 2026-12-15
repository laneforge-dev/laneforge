# Store commit

**Verdict:** Committing agent events is about twice as fast and allocates about 75% less: 20 µs for one row and 168 µs for 64 rows, far inside the target.

**Target:** 10.0 ms p50, because a 64-row batch commits within one frame.
**Indicator:** 🟢 After is 2% of target (`CommitAgentEvents(Inserts=64)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `LaneforgeDatabase.AgentEvents.Add + SaveChangesAsync (one scoped database per commit)` | `69/93-f5-app-server-foundation` (#93), `LaneforgeConnection.BeginImmediate + Table<AgentEventRecord>.Add + Commit` |
| Entry | `bench/baseline`, `StoreCommitBenchmarks` | `StoreCommitBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: agent event rows committed in one transaction on a migrated WAL database with the app's connection settings; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `CommitAgentEvents(Inserts=1)` | 44.1 μs | 19.7 μs | -55% ✅ | 5.14 KB | 1.23 KB | -76% ✅ | <1% | 🟢 | 1, 2, 3 |
| `CommitAgentEvents(Inserts=64)` | 339 μs | 168 μs | -50% ✅ | 127 KB | 34.21 KB | -73% ✅ | 2% | 🟢 | 1, 2, 3 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | The app connection sets `PRAGMA synchronous = NORMAL` on the WAL database; the old pool kept SQLite's default `FULL`, which syncs on every commit | #93 | refactor: add App and Server foundation |
| 2 | Writes go straight to `LaneforgeConnection.Table<T>` inside `BeginImmediate`, instead of a scoped `LaneforgeDatabase` with a change tracker, deferred actions and an event dispatcher per save | #93 | refactor: add App and Server foundation |
| 3 | The caller supplies the event sequence, so an insert no longer runs `SELECT MAX(sequence) + 1 ... RETURNING` per row | #93 | refactor: add App and Server foundation |

**Trade-offs:** with `synchronous = NORMAL` in WAL mode, a power loss can drop the last committed transactions (the database stays consistent). Callers read the next sequence once (`NextSequenceAsync`) and count up for a batch; writes that must survive power loss can open a durable connection (`synchronous = FULL`).
