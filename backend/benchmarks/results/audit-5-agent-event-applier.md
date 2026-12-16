# Agent event applier

Re-measured for audit #5 in #91 on the final wiring (`69/91-z2-performance`), both sides in one run. The fix shipped in S (#86); its own numbers stay in [`agent-event-applier.md`](agent-event-applier.md).

**Verdict:** Applying agent events now meets every target (🟡): one event 948 µs, 16 events 6.83 ms, 64 events 14.5 ms, against 1.39 / 10.8 / 24.0 ms in the track's file and 2.64 / 22.5 / 101 ms before. The gain since the track comes from #91: the store keeps the caller's sequence instead of computing `MAX(sequence) + 1` per insert, the next sequence reads one column, and the connection pragmas and the plain integer key cut the commit cost. One event still allocates 40% more than before (58.8 KB), as in the track's file.

**Target:** 1.00 ms p50, because one streamed event reaches the store and the UI well within one 16 ms frame.
**Indicator:** 🟡 After is 95% of target (`ApplyBatch(Events=1)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `AgentSessionManager.ApplyEventAsync, one scope and one commit per event (AgentSessionScopes.PumpAsync)` | `69/86-s-sessions-live` (#86), `AgentEventApplier.ApplyAsync in one unit of work + commit` |
| Entry | `bench/baseline`, `AgentEventApplierBenchmarks` | `AgentEventApplierBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: a batch of text events for one managed session, applied and committed the way the run loop does (old: one commit per event); generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `ApplyBatch(Events=1)` | 2.64 ms | 948 μs | -64% ✅ | 42.09 KB | 58.78 KB | +40% ❌ | 95% | 🟡 | 2 |
| `ApplyBatch(Events=16)` | 22.5 ms | 6.83 ms | -70% ✅ | 671 KB | 113 KB | -83% ✅ | 85% | 🟡 | 1, 2 |
| `ApplyBatch(Events=64)` | 101 ms | 14.5 ms | -86% ✅ | 2.62 MB | 288 KB | -89% ✅ | 91% | 🟡 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | The run loop drains up to 64 queued events into one batch, and `AgentEventApplier.ApplyAsync` applies them in one unit of work with one commit, instead of `AgentSessionManager.ApplyEventAsync` opening a scope, a database and a commit per event | #86 | feat(app): implement sessions, live sessions and hooks |
| 2 | Each batch reads the next event sequence once, prepares media once, publishes `AgentEventAdded` per event and one `AgentSessionChanged` with the session view; the old path re-read and re-wrote the session row for every event | #86 | feat(app): implement sessions, live sessions and hooks |

**Trade-offs:** a single event allocates 44% more (61 KB instead of 42 KB) for the session view published with every batch.

**Over target:** all cases are 🔴 (135–150% of target). The fixed cost per batch is about 1.4 ms, of which the raw commit is only ~20 µs (see `store-commit.md`); the rest is the unit-of-work setup, building the `AgentSessionChanged` view (`views.ToContractAsync`) and dispatching the published events after commit. Not profiled yet; a per-step trace of one batch is the next step. An earlier short run of the same benchmark (#86 commit) reported 450 µs for one event; this MediumRun on an idle machine did not reproduce that.
