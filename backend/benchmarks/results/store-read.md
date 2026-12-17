# Store read

**Verdict:** Ship. Reading the latest 200 events is slightly faster than before; the next sequence reads one column instead of the newest event row with its payload.

**Target:** 200 μs p50, because the next sequence is read once per applied batch; it must be negligible next to the commit.
**Indicator:** 🟢 After is 4% of target (`NextSequence`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `ILaneforgeDatabase.AgentEvents.LatestForSession(take 200).ToListAsync` | `69/91-z2-performance` (#91), `AgentEventQueries.LatestForSessionAsync and NextEventSequenceAsync on ILaneforgeStore (old: StoreQueries.LatestForSession on ILaneforgeDatabase)` |
| Entry | `bench/baseline`, `StoreReadBenchmarks` | `StoreReadBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one session with 10,000 events, every 10th event a 20 KB tool result; the latest 200 events, and the next sequence number; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `LatestForSession` | 182 μs | 153 μs | -16% ✅ | 890 KB | 889 KB | -0% ➖ | <1% | 🟢 | 1 |
| `NextSequence` | new in #91 | 8.17 μs | — | new in #91 | 16.16 KB | — | 4% | 🟢 | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `NextEventSequenceAsync` and the cost fallback project only the sequence column; `LatestForSessionAsync` reads through the same `(session_id, sequence)` index as before | #91 | perf(app): tune store connections and keep the caller's event sequence |

**Trade-offs:** None; the read paths keep their indexes and results.
