# Budget guard benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15.

`BudgetGuardBenchmarks` runs the in-memory `BudgetGuard` with daily, weekly, monthly and per-agent limits over a full 45-day ledger (4,320 buckets).

| Method | Mean | StdDev | Allocated |
|---|---:|---:|---:|
| EnsureNewWorkAllowed (allow path) | 3.531 μs | 0.009 μs | 0 B |
| Current (3 periods) | 3.625 μs | 0.063 μs | 312 B |
| Record (one spend) | 6.998 μs | 0.009 μs | 32 B |

The old path read the budget period's cost events from SQLite on every check and saved budgets as 6 SQLite commits plus a reload; the new guard does no database work and a budget save is one atomic `budgets.json` write.
