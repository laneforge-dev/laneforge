# Radar refresher benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. The run shared the machine with a full backend test run, so error bars are wide; ratios are the useful number.

`RadarRefresherBenchmarks` runs `RadarRefresher.RefreshAsync` for one repository with 30 branch lanes, backed by `FakeGit` and `FakeConflictRadar` (two changed files per lane, five shared paths so overlaps exist). `Cold` bumps every lane's dirty stamp first, so each lane misses the `(laneId, head, mergeBase, dirtyStamp)` cache, is read again and the new snapshot is published (store write + `radar.updated`). `Warm` refreshes with unchanged heads: one `for-each-ref`, no lane read, no merge base, no publish.

| Method | Lanes | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|---:|
| Cold (old behaviour: every lane read on every refresh) | 30 | 14,384.5 μs | 2,541.8 μs | 1.00 | 170.57 KB |
| Warm (new: unchanged heads hit the cache) | 30 | 125.4 μs | 5.2 μs | 0.009 | 104.96 KB |

The old host re-read every lane and serialized the snapshot to JSON on every 5 s poll; `Cold` is the closest stand-in for that path inside the new code. With real git each skipped lane read also saves its `git diff`/`merge-base` spawns; the fallback interval moved from 5 s to 30 s.
