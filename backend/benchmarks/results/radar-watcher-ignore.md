# Radar watcher ignore filter

**Verdict:** The change handler as a whole is about 2x slower than the old one and allocates twice as much: 1.5 ms instead of 0.77 ms for a burst of 10,000 file events. It is still only 15% of the target. The filter itself got cheaper; the extra cost is path normalization per event before filtering.

**Target:** 10.0 ms p50, because a burst of 10,000 file events (an install or build) is filtered without the app falling behind.
**Indicator:** 🟢 After is 15% of target.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `RadarRepositoryWatch.OnFileSystemEvent -> IgnoredSegments + LaneContentCache.InvalidatePath` | `69/87-w-workspaces` (#87), `RadarWatcher.OnChanged -> RadarWatcher.IsIgnored` |
| Entry | `bench/baseline`, `RadarWatcherIgnoreBenchmarks` | `RadarWatcherIgnoreBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: 10,000 file-system change paths under one lane worktree (`radar/watcher-paths.txt`: source files, `.git/objects`, `.git/logs`, `.git/index`, `node_modules`, `bin`, `obj`, docs), each passed through the watcher's change handler; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `HandleEvents` | 767 μs | 1.48 ms | +93% ❌ | 2.20 MB | 4.54 MB | +106% ❌ | 15% | 🟢 | 1, 2, 3 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `RadarWatcher.IsIgnored` walks path segments of the lane-relative path without allocating and also ignores `node_modules`, `bin`, `obj`, `target` and `dist`, which the old filter passed on to a radar refresh | #87 | feat(app): implement repositories, lanes and radar |
| 2 | Each event is first turned into a lane-relative path through `IPathRules.RelativeChildPath` (normalizes the lane root and the path, then slices and replaces separators), which allocates two to three strings per event | #87 | feat(app): implement repositories, lanes and radar |
| 3 | A kept event also checks that it does not belong to a nested lane, marks the lane dirty through `RadarSignals.Bump` and re-arms the debounce timer, instead of invalidating a content cache entry | #87 | feat(app): implement repositories, lanes and radar |

**Trade-offs:** +93% time and +106% allocation per burst, from normalizing every path before the ignore check; in exchange build and dependency folders no longer trigger radar refreshes, and nested lanes are attributed correctly. Within target; caching the normalized lane root and checking ignored segments on the raw path first would remove most of the allocation.
