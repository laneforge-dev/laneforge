# Radar refresher

Re-measured for audit #1 in #91 on the final wiring (`69/91-z2-performance`), both sides in one run. The fix shipped in W (#87); its own numbers stay in [`radar-refresher.md`](radar-refresher.md).

**Verdict:** Warm refresh of 30 unchanged lanes is 17.4 ms instead of 2.73 s and stays far inside its target. A cold refresh is 2.02 s instead of 2.68 s and is still 🔴 against 1 s: the cold path starts real git processes for each of the 30 lanes, and neither this run nor the track's file profiles which of them dominate. No regression against the track's numbers (2.38 s there). Follow-up proposed in the #91 report: profile the cold refresh and decide on parallel or batched lane reads.

**Target:** 1.00 s p50, because after a lane changes, the conflict radar shows the new state within a second.
**Indicator:** 🔴 After is 202% of target (`Cold(Lanes=30)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `ConflictRadarService.RefreshAsync -> ConflictRadarAnalyzer.AnalyzeAsync with real git` | `69/87-w-workspaces` (#87), `RadarRefresher.RefreshAsync with real git` |
| Entry | `bench/baseline`, `RadarRefresherBenchmarks` | `RadarRefresherBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one repository with 30 worktree lanes built from `radar/radar-30-lanes.json` (one shared file of five and one own file per lane), refreshed with real git; `Cold` changes every lane first, `Warm` refreshes unchanged lanes; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `Cold(Lanes=30)` | 2.68 s | 2.02 s | -25% ✅ | 13.11 MB | 13.54 MB | +3% ➖ | 202% | 🔴 | 2 |
| `Warm(Lanes=30)` | 2.73 s | 17.4 ms | -99% ✅ | 13.06 MB | 222 KB | -98% ✅ | 9% | 🟢 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | Lane changes are cached per lane, head, merge base and dirty stamp, and merge bases per commit pair; a refresh with unchanged heads runs one `for-each-ref` and reads no lane, and an unchanged snapshot is not published again | #87 | feat(app): implement repositories, lanes and radar |
| 2 | Lane reads go through the Git module's `LaneChangeReader` and parsers (see `git-parsers.md`) | #84 | feat(git): implement Git module |

**Trade-offs:** the caches live in memory per repository and are rebuilt after a restart, so the first refresh after start is a cold one.

**Over target:** `Cold(Lanes=30)` is 🔴 at 238% of target (2.38 s against 1 s). Each changed lane is read one after another with at least five git processes (divergence, merge base, committed diff, status, working-tree diff), about 80 ms per lane. Reading lanes in parallel with a small limit, as discovery does, and combining the committed and working-tree diff into one call are the likely fixes. A change to a single lane (the usual case) re-reads only that lane.
