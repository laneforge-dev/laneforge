# Radar refresher

Re-measured for audit #1 in #91 after the Z3 cleanup (`69/91-z3-cleanup`), both sides in one run. The fix shipped in W (#87); its own numbers stay in [`radar-refresher.md`](radar-refresher.md).

**Verdict:** A cold refresh of 30 changed lanes takes 1.32 s instead of 3.02 s (2.02 s at Z2): changed lanes are read eight at a time, the merge base computed for the radar is passed on instead of read again, and git runs from the selected Xcode instead of through the `/usr/bin/git` shim. It is still 🔴 at 132% of the 1 s target; this overage is accepted for #91. A warm refresh is 15.1 ms.

**Target:** 1.00 s p50, because after a lane changes, the conflict radar shows the new state within a second.
**Indicator:** 🔴 After is 132% of target (`Cold(Lanes=30)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `ConflictRadarService.RefreshAsync -> ConflictRadarAnalyzer.AnalyzeAsync with real git` | `69/91-z3-cleanup` (#91), `RadarRefresher.RefreshAsync with real git` |
| Entry | `bench/baseline`, `RadarRefresherBenchmarks` | `RadarRefresherBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one repository with 30 worktree lanes built from `radar/radar-30-lanes.json` (one shared file of five and one own file per lane), refreshed with real git; `Cold` changes every lane first, `Warm` refreshes unchanged lanes; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `Cold(Lanes=30)` | 3.02 s | 1.32 s | -56% ✅ | 13.10 MB | 10.98 MB | -16% ✅ | 132% | 🔴 | 2, 3, 4, 5 |
| `Warm(Lanes=30)` | 3.03 s | 15.1 ms | -100% ✅ | 13.07 MB | 223 KB | -98% ✅ | 8% | 🟢 | 1, 2, 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | Lane changes are cached per lane, head, merge base and dirty stamp, and merge bases per commit pair; a refresh with unchanged heads runs one `for-each-ref` and reads no lane, and an unchanged snapshot is not published again | #87 | feat(app): implement repositories, lanes and radar |
| 2 | Lane reads go through the Git module's `LaneChangeReader` and parsers (see `git-parsers.md`) | #84 | feat(git): implement Git module |
| 3 | Lanes missing from the cache are read in parallel (`RadarOptions.ReadParallelism`, 8) instead of one after another | #91 | perf(app): read changed radar lanes in parallel |
| 4 | The merge base the radar already resolved is passed to `LaneChangeReader` (`RadarLaneQuery.MergeBase`), which then skips its own `merge-base` call | #91 | perf(app): read changed radar lanes in parallel |
| 5 | On macOS the git found at `/usr/bin/git` is resolved to the selected Xcode or Command Line Tools git, skipping the `xcrun` shim that costs about 3 ms per process | #91 | perf(git): run the selected Xcode git instead of the /usr/bin/git shim |

**Trade-offs:** the caches live in memory per repository and are rebuilt after a restart, so the first refresh after start is a cold one; it now runs in the background after the port is reported. Up to eight lanes start git at the same time during a cold refresh.

**Over target (accepted):** `Cold(Lanes=30)` is 🔴 at 132% of target (1.32 s against 1 s). Each changed lane still costs four git processes (divergence, committed diff, status, working-tree diff), about 120 processes for 30 lanes; with eight in parallel the remaining time is process start and per-worktree index reads. A change to a single lane, the usual case, re-reads only that lane. Further options, not taken: more parallel reads, or one diff against the merge base instead of separate committed and working-tree diffs.
