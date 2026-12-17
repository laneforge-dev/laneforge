# Budget guard

**Verdict:** Checking budgets before an agent start no longer reads a month of usage events from SQLite: 3.5 µs and no allocation instead of 73 ms and 64 MB, about 20,000x faster. Recording spend, which is new, takes 7 µs per usage event: within target but at 71% of it.

**Target:** 10.0 μs p50, because recording spend runs per usage event; it must be negligible.
**Indicator:** 🟡 After is 71% of target (`Record`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `BudgetReportService.ReadAsync (usage events re-read from SQLite on every check)` | `69/88-k-costs-budgets` (#88), `BudgetGuard (in-memory ledger)` |
| Entry | `bench/baseline`, `BudgetGuardBenchmarks` | `BudgetGuardBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: daily, weekly, monthly and per-agent limits over the 50,000 usage rows of `costs/cost-history.tsv` (about 28 days of spend); generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `EnsureNewWorkAllowed` | 73.3 ms | 3.55 μs | -100% ✅ | 64.41 MB | 0 B | -100% ✅ | <1% | 🟢 | 1 |
| `Current` | 73.5 ms | 3.53 μs | -100% ✅ | 64.42 MB | 312 B | -100% ✅ | <1% | 🟢 | 1 |
| `Record` | new in #88 | 7.07 μs | — | new in #88 | 32 B | — | 71% | 🟡 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `BudgetGuard` keeps spend in an in-memory `BudgetLedger` of time buckets, seeded once from `cost_records` at start, instead of `BudgetReportService` deserializing and pricing every usage event of the longest budget period on every check | #88 | feat(app): implement costs, budgets and usage limits |
| 2 | Spend is recorded into the ledger after each commit and returns the budget crossings it caused, so per-period limits can warn, block or stop at the moment they are crossed | #88 | feat(app): implement costs, budgets and usage limits |

**Trade-offs:** the ledger holds 45 days of 15-minute buckets (4,320 values) in memory and must be seeded at start. `Record` (🟡, 71% of target) sums the ledger buckets of each period before and after the spend; keeping running totals per period would make it constant time. Within target.
