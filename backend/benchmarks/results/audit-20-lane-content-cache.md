# Lane content cache

**Verdict:** Fixed by W (#87), re-measured on the final code. A build burst costs the lane file cache nothing: the cache checks a file's stamp on read and no longer scans its keys per deleted or renamed path (13.6 ms before, 9.9 µs for the read after).

**Target:** 10.0 ms p50, because a burst of 10,000 build events is handled without the lane file cache falling behind.
**Indicator:** 🟢 After is <1% of target.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `LaneContentCache.InvalidatePath(path, includeChildren: true) per delete event (RadarRepositoryWatch), then LaneContentReader.ReadWorktreeFileAsync of a cached file` | `69/91-z2-performance` (#91), `watcher events, then LaneContentReader.ReadWorktreeAsync of a cached file; the stamp-only cache does no work per watcher event (old: LaneContentCache.InvalidatePath per event, a key scan for deleted and renamed paths)` |
| Entry | `bench/baseline`, `LaneContentCacheBenchmarks` | `LaneContentCacheBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: 1,000 worktree files in the cache, 10,000 delete events of build output, then one read of an unchanged cached file; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `BuildBurstThenRead` | 13.6 ms | 9.89 μs | -100% ✅ | 7.01 MB | 2.22 KB | -100% ✅ | <1% | 🟢 | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | The lane content cache is stamp-only (`LaneFileStamp` of write time and length checked on read); the radar watcher no longer invalidates cache entries per file event | #87 | feat(app): implement repositories, lanes and radar |

**Trade-offs:** a changed file is detected by its write time and length on the next read; an edit that keeps both is served from the cache until it is evicted.
