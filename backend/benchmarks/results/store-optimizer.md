# Store optimizer

**Verdict:** Ship. `PRAGMA optimize` with an analysis limit costs microseconds once the statistics are current.

**Target:** 100 ms p50, because the periodic optimize holds one pooled connection; it must go unnoticed.
**Indicator:** 🟢 After is <1% of target.

| | Current |
|---|---|
| Code | `69/91-z2-performance` (#91), `StoreOptimizer.RunAsync: PRAGMA analysis_limit = 400; PRAGMA optimize = 0x10002 on a pooled connection` |
| Entry | `StoreOptimizerBenchmarks` |
| Before | none, new in #91 |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: a store with one session and 50,000 events; the first run analyzes, later runs find nothing to do; generator seed 69.

| Case | Time | Alloc | Target share | | Ref |
|---|---:|---:|---:|:-:|:-:|
| `Optimize` | 4.07 μs | 1.09 KB | <1% | 🟢 | 1 |

🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `StoreOptimizeJob` runs `PRAGMA analysis_limit = 400; PRAGMA optimize = 0x10002` after startup and every `OptimizeInterval` (6 h) | #91 | perf(app): tune store connections and keep the caller's event sequence |

**Follow-up:** None.
