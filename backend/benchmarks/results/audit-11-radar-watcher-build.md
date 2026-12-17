# Radar watcher events during a build

**Verdict:** Measured for audit #11 in #91. A clean `dotnet build` of a console project inside a lane produces about 77 file events in the lane; every one of them is under `bin` or `obj` and is dropped by the ignore filter, so no event reaches the radar and the build starts no radar refresh. The old Host has no counter for this, so there is no before.

**Target:** per case in the table; the reasons are in `targets.md`.

| | Before | After |
|---|---|---|
| Code | — | `69/91-z3-cleanup`, `Laneforge.Server` |
| Entry | — | `scripts/measure-radar-build.sh` |

Machine: Apple M5, macOS 27.2.1, Native AOT, started on an idle machine.
Input: one registered repository with a `dotnet new console` project and one lane; 3 clean `dotnet build` runs inside the lane worktree; file events counted by `app.radar.watcher.events` and radar refreshes by `app.radar.refresh.duration` (GET /api/diagnostics/metrics) per build, median.

| Case | Before | After | Change | Target | Target share | |
|---|---:|---:|---:|---:|---:|:-:|
| `Watcher events per build, kept` | — | 0.0 events | — | 20.0 events | 0% | 🟢 |
| `Watcher events per build, ignored` | — | 77.0 events | — | 10,000 events | 1% | 🟢 |
| `Radar refreshes per build` | — | 0.0 refreshes | — | 2.0 refreshes | 0% | 🟢 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `RadarWatcher.OnChanged` drops events under `node_modules`, `bin`, `obj`, `target`, `dist` and `.git/objects` or `.git/logs` before marking the lane dirty (see `audit-11-radar-watcher-ignore.md`) | #87 | feat(app): implement repositories, lanes and radar |
| 2 | `app.radar.watcher.events` counts kept and ignored events, and `scripts/measure-radar-build.sh` reads it from the diagnostics metrics around each build | #91 | perf: measure observed discovery and watcher events during a build |

**Trade-offs:** macOS coalesces file-system events, so the count is the number of events the watcher sees, not the number of files written; a larger build (a solution, `node_modules` installs) produces more ignored events, which `RadarWatcherIgnoreBenchmarks` covers up to 10,000 per burst.
