# Agent event applier benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. `AgentEventApplierBenchmarks` applies a batch of text events to one managed session the way the run loop does: one scope, one unit of work, `AgentEventApplier.ApplyAsync` with `AgentEventAdded` published per event, one commit, on a migrated WAL database with `synchronous=NORMAL`.

| Events per batch | Mean | StdDev | Allocated |
|---:|---:|---:|---:|
| 1 | 450.0 μs | 41.7 μs | 60.83 KB |
| 16 | 3,673.5 μs | 514.8 μs | 112.46 KB |
| 64 | 7,934.7 μs | 1,165.9 μs | 277.47 KB |

Before/after: the old host committed every event on its own, which is the batch of 1 repeated: 64 events cost about 64 × 450 μs = 28.8 ms and 3.8 MB. The run loop now drains up to 64 queued events into one batch: 7.9 ms and 277 KB for the same 64 events, about 3.6 times faster with 14 times less allocation. Per event, a batch of 64 costs 124 μs against 450 μs alone.
