# Cost report

Re-measured for audit #3 in #91 after the Z3 cleanup (`69/91-z3-cleanup`), both sides in one run. The fix shipped in K (#88); its own numbers stay in [`cost-report.md`](cost-report.md).

**Verdict:** Both cases are now 🟢. The warm report is 47.5 ms instead of 364 ms (219 ms at Z2) and the cold one 166 ms instead of 365 ms (339 ms at Z2), with 90–96% less allocation. The report is aggregated from one grouped scan of `cost_records` instead of seven grouped queries, and the per-session record lists the insights need are cached by session and last event sequence.

**Target:** 100 ms p50, because re-opening or filtering the cost page feels instant.
**Indicator:** 🟢 After is 48% of target (`WarmCache`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `GetCostsQueryHandler (via IMediator) -> CostReportService.BuildAsync, no cache` | `69/91-z3-cleanup` (#91), `GetCostReportHandler (via IMediator)` |
| Entry | `bench/baseline`, `CostReportBenchmarks` | `CostReportBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: 50 managed sessions with the 50,000 usage events and 25,000 tool calls (2 KB results) of `costs/cost-history.tsv`, report over the default 30-day range; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `ColdCache` | 365 ms | 166 ms | -55% ✅ | 454 MB | 44.17 MB | -90% ✅ | 33% | 🟢 | 1, 2, 3, 4, 5 |
| `WarmCache` | 364 ms | 47.5 ms | -87% ✅ | 454 MB | 17.18 MB | -96% ✅ | 48% | 🟢 | 1, 2, 3, 4, 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | Usage is priced once at write time into `cost_records`; the report aggregates those rows in SQL through `IStoreSqlReader` (`CostReportSql`) instead of `CostEventReader` deserializing and pricing every usage event payload of the range on each request | #88 | feat(app): implement costs, budgets and usage limits |
| 2 | Tool activity is read with `json_extract` as slim `CostActivity` rows and cached per session and last event sequence (`CostActivityCache`) | #88 | feat(app): implement costs, budgets and usage limits |
| 3 | Lane yield is cached per git state (`LaneYieldCache`) and read with at most three lanes in parallel | #88 | feat(app): implement costs, budgets and usage limits |
| 4 | One grouped scan (`CostReportSql.Groups`: session, repository, lane, model and day or hour bucket) replaces the seven grouped queries; totals, days, hours and the per-repository, lane, model and session lists are folded from its rows in `CostReportGroups`, and names are read only for the ids that appear | #91 | perf(app): aggregate the cost report from one grouped scan and cache session records |
| 5 | The per-session `cost_records` the insights need are read as slim rows and cached per session and last event sequence (`CostRecordReader`, `SessionCostRecordsKey`) instead of loaded through the ORM on each request | #91 | perf(app): aggregate the cost report from one grouped scan and cache session records |

**Trade-offs:** the activity, yield and session record caches fill on the first report; the record cache holds at most 2,048 sessions for 30 minutes. In exchange memory drops from 454 MB to 17–44 MB per report and every report is faster.
