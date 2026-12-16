# Cost report

Re-measured for audit #3 in #91 on the final wiring (`69/91-z2-performance`), both sides in one run. The fix shipped in K (#88); its own numbers stay in [`cost-report.md`](cost-report.md).

**Verdict:** The cold report is 339 ms (🟡) and the warm one 219 ms, against 369 / 362 ms before and with 81–86% less allocation. Warm stays 🔴 against 100 ms, as in the track's file (265 ms there); this run does not profile where the warm time goes. No regression against the track's numbers. Follow-up proposed in the #91 report: profile the warm report.

**Target:** 100 ms p50, because re-opening or filtering the cost page feels instant.
**Indicator:** 🔴 After is 219% of target (`WarmCache`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `GetCostsQueryHandler (via IMediator) -> CostReportService.BuildAsync, no cache` | `69/88-k-costs-budgets` (#88), `GetCostReportHandler (via IMediator)` |
| Entry | `bench/baseline`, `CostReportBenchmarks` | `CostReportBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: 50 managed sessions with the 50,000 usage events and 25,000 tool calls (2 KB results) of `costs/cost-history.tsv`, report over the default 30-day range; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `ColdCache` | 369 ms | 339 ms | -8% ✅ | 454 MB | 88.32 MB | -81% ✅ | 68% | 🟡 | 1, 2, 3 |
| `WarmCache` | 362 ms | 219 ms | -40% ✅ | 454 MB | 61.34 MB | -86% ✅ | 219% | 🔴 | 1, 2, 3 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | Usage is priced once at write time into `cost_records`; the report aggregates those rows in SQL through `IStoreSqlReader` (`CostReportSql`) instead of `CostEventReader` deserializing and pricing every usage event payload of the range on each request | #88 | feat(app): implement costs, budgets and usage limits |
| 2 | Tool activity is read with `json_extract` as slim `CostActivity` rows and cached per session and last event sequence (`CostActivityCache`) | #88 | feat(app): implement costs, budgets and usage limits |
| 3 | Lane yield is cached per git state (`LaneYieldCache`) and read with at most three lanes in parallel | #88 | feat(app): implement costs, budgets and usage limits |

**Trade-offs:** a cold report is 9% slower than before; it also fills the activity and yield caches; in exchange memory drops from 454 MB to 61–88 MB per report and repeated reports are faster.

**Over target:** `WarmCache` is 🔴 at 265% of target (265 ms against 100 ms). With both caches warm, the time goes into materializing the 50,000 per-session `cost_records` rows and evaluating insights over them; aggregating more in SQL and caching the per-session summary by last sequence are the likely fixes. Not profiled yet.
