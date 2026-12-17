# Store tuning

**Verdict:** Ship, including the `AUTOINCREMENT` removal. On the final connection settings a 64-row commit takes 169 µs with `AUTOINCREMENT` and 154 µs without it (-9%, over the 5% bar of #91), so `agent_events` and `operation_steps` were rebuilt as plain `INTEGER PRIMARY KEY`. Single-row commits drop from 19.9 to 16.2 µs. Reads are in `store-read.md`.

**Target:** 10.0 ms p50, because a 64-row batch commits within one frame.
**Indicator:** 🟢 After is 2% of target (`CommitAgentEvents(Inserts=64)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `LaneforgeDatabase.AgentEvents.Add + SaveChangesAsync (one scoped database per commit)` | `69/91-z2-performance` (#91), `LaneforgeConnection.BeginImmediate + Table<AgentEventRecord>.Add + Commit`; `...WithoutAutoincrement` on a copy of `agent_events` rebuilt without `AUTOINCREMENT` |
| Entry | `bench/baseline`, `StoreCommitBenchmarks` | `StoreCommitBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: agent event rows committed in one transaction on a migrated WAL database with the app's connection settings; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `CommitAgentEvents(Inserts=1)` | 43.7 μs | 19.9 μs | -55% ✅ | 5.14 KB | 1.23 KB | -76% ✅ | <1% | 🟢 | 1, 2, 3, 4 |
| `CommitAgentEventsWithoutAutoincrement(Inserts=1)` | new in #91 | 16.2 μs | — | new in #91 | 1.23 KB | — | <1% | 🟢 | 5 |
| `CommitAgentEvents(Inserts=64)` | 340 μs | 169 μs | -50% ✅ | 127 KB | 34.21 KB | -73% ✅ | 2% | 🟢 | 1, 2, 3, 4 |
| `CommitAgentEventsWithoutAutoincrement(Inserts=64)` | new in #91 | 154 μs | — | new in #91 | 34.21 KB | — | 2% | 🟢 | 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | The app connection sets `PRAGMA synchronous = NORMAL` on the WAL database; the old pool kept SQLite's default `FULL`, which syncs on every commit | #93 | refactor: add App and Server foundation |
| 2 | Writes go straight to `LaneforgeConnection.Table<T>` inside `BeginImmediate`, instead of a scoped `LaneforgeDatabase` with a change tracker, deferred actions and an event dispatcher per save | #93 | refactor: add App and Server foundation |
| 3 | The benchmark writes through `Table<T>` with the caller's sequence; until #91 the app's `AgentEventSet` still ran `SELECT MAX(sequence) + 1 ... RETURNING` per row | #93 | refactor: add App and Server foundation |
| 4 | Every pooled connection sets `cache_size`, `temp_store = MEMORY`, `mmap_size` and `journal_size_limit`; `AgentEventSet` stores the caller's sequence and returns only the id | #91 | perf(app): tune store connections and keep the caller's event sequence |
| 5 | `agent_events` and `operation_steps` use a plain `INTEGER PRIMARY KEY` (rowid alias) instead of `AUTOINCREMENT`, so an insert no longer updates `sqlite_sequence` | #91 | perf(app): drop AUTOINCREMENT from event and step keys |

**Trade-offs:** without `AUTOINCREMENT`, SQLite may reuse the id of a deleted newest row; nothing reads event or step ids across deletes. With `synchronous = NORMAL` in WAL mode, a power loss can drop the last committed transactions (the database stays consistent). Callers read the next sequence once (`NextSequenceAsync`) and count up for a batch; writes that must survive power loss can open a durable connection (`synchronous = FULL`).
