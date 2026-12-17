# Session list

**Verdict:** Ship. The first page costs the same for 1,000 and 50,000 sessions; before, the list loaded and mapped every session.

**Target:** 100 ms p50, because the session list opens instantly, however many sessions the store holds.
**Indicator:** 🟢 After is <1% of target (`FirstPage(Sessions=50000)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `GetAgentsQueryHandler (via IMediator): AgentSessions.ListVisibleAsync loads every session newest first and maps all of them` | `69/91-z2-performance` (#91), `GetSessionsHandler (via IMediator): keyset page of 100 on ix_agent_sessions_updated_at (old: GetAgentsQueryHandler, every visible session newest first)` |
| Entry | `bench/baseline`, `SessionListBenchmarks` | `SessionListBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: the first page of the session list with 1,000 / 10,000 / 50,000 sessions in the store, 10% archived; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `FirstPage(Sessions=1000)` | 1.44 ms | 272 μs | -81% ✅ | 1.51 MB | 263 KB | -83% ✅ | <1% | 🟢 | 1 |
| `FirstPage(Sessions=10000)` | 22.2 ms | 282 μs | -99% ✅ | 15.06 MB | 263 KB | -98% ✅ | <1% | 🟢 | 1 |
| `FirstPage(Sessions=50000)` | 119 ms | 286 μs | -100% ✅ | 74.41 MB | 263 KB | -100% ✅ | <1% | 🟢 | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `GET /api/agents` returns a keyset page (`take` default 100, at most 500, opaque `next` cursor) read through the partial index `ix_agent_sessions_updated_at (updated_at, id) WHERE deleted_at IS NULL`; archived sessions are filtered in SQL | #91 | perf(app): page the session list by update time |

**Trade-offs:** Callers that need every session page through `next` (the CLI does); the UI still expects an array and moves to paging in #123 phase 8.
