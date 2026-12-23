# Agent event applier

**Verdict:** Applying agent events is 1.3x faster for a single event and 4x faster for a burst of 64 (24 ms instead of 100 ms, with 90% less allocation), because a burst is now one unit of work and one commit instead of one per event. All three cases are still over target: one event costs 1.4 ms, more than the 1 ms budget, and 64 events take 1.5 frames.

**Target:** 16.0 ms p50, because a burst of 64 events is applied within one frame, so streaming text never stutters.
**Indicator:** 🔴 After is 150% of target (`ApplyBatch(Events=64)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `AgentSessionManager.ApplyEventAsync, one scope and one commit per event (AgentSessionScopes.PumpAsync)` | `69/86-s-sessions-live` (#86), `AgentEventApplier.ApplyAsync in one unit of work + commit` |
| Entry | `bench/baseline`, `AgentEventApplierBenchmarks` | `AgentEventApplierBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: a batch of text events for one managed session, applied and committed the way the run loop does (old: one commit per event); generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `ApplyBatch(Events=1)` | 1.84 ms | 1.39 ms | -25% ✅ | 42.08 KB | 60.71 KB | +44% ❌ | 139% | 🔴 | 2 |
| `ApplyBatch(Events=16)` | 22.8 ms | 10.8 ms | -53% ✅ | 671 KB | 112 KB | -83% ✅ | 135% | 🔴 | 1, 2 |
| `ApplyBatch(Events=64)` | 99.8 ms | 24.0 ms | -76% ✅ | 2.62 MB | 277 KB | -90% ✅ | 150% | 🔴 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | The run loop drains up to 64 queued events into one batch, and `AgentEventApplier.ApplyAsync` applies them in one unit of work with one commit, instead of `AgentSessionManager.ApplyEventAsync` opening a scope, a database and a commit per event | #86 | feat(app): implement sessions, live sessions and hooks |
| 2 | Each batch reads the next event sequence once, prepares media once, publishes `AgentEventAdded` per event and one `AgentSessionChanged` with the session view; the old path re-read and re-wrote the session row for every event | #86 | feat(app): implement sessions, live sessions and hooks |

**Trade-offs:** a single event allocates 44% more (61 KB instead of 42 KB) for the session view published with every batch.

**Over target:** all cases are 🔴 (135–150% of target). The fixed cost per batch is about 1.4 ms, of which the raw commit is only ~20 µs (see `store-commit.md`); the rest is the unit-of-work setup, building the `AgentSessionChanged` view (`views.ToContractAsync`) and dispatching the published events after commit. Not profiled yet; a per-step trace of one batch is the next step. An earlier short run of the same benchmark (#86 commit) reported 450 µs for one event; this MediumRun on an idle machine did not reproduce that.
