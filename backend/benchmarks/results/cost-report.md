# Cost report benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15.

`CostReportBenchmarks` seeds one `TestStore` with 50 managed sessions, 50,000 usage events with their `cost_records` rows and 50,000 tool events (25,000 started + 25,000 finished with 2 KB results), all inside the default 30-day range.

| Method | Mean | StdDev | Ratio | Allocated | Alloc Ratio |
|---|---:|---:|---:|---:|---:|
| OldPathPayloadScan (stand-in: deserialize every event payload in the range, price each usage twice) | 188.1 ms | 3.0 ms | 1.00 | 364.67 MB | 1.00 |
| ColdCache (`GetCostReportHandler`, activity and yield caches cleared) | 396.0 ms | 2.9 ms | 2.11 | 88.30 MB | 0.24 |
| WarmCache (`GetCostReportHandler`, caches warm) | 263.6 ms | 1.8 ms | 1.40 | 61.32 MB | 0.17 |

The old `CostEventReader` + `CostAnalyzer.BuildInputs` + `CostAggregator.Summarize` path lives in the legacy Core/Host store and was not run against the pre-K commit; the baseline is a stand-in for only its read and pricing part, without the aggregation, insights, yield and budget work the full report does. The new path allocates 4-6x less, but its wall time is not yet below the stand-in. Follow-up: profile the warm path (per-session `cost_records` materialization and insight evaluation over 50k rows).
