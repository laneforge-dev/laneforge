# Sidecar startup and memory

**Verdict:** Re-measured for #91 (audit #29) on the final code. A first start is as fast as before (80 ms). A start with a registered repository takes 167 ms instead of 72 ms (159 ms at Z1), because the radar is refreshed before the port is reported. Memory after a 20 MB import is 241 MB instead of 305 MB (21% less, under target; 209 MB at Z1); idle memory is 86.4 MB, 6 MB higher than before. Every case stays within its target; the populated start (+132%) and idle memory (+7%) are regressions against the old Host and are carried as follow-ups in the #91 report.

**Target:** per case in the table; the reasons are in `targets.md`.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `Laneforge.Host` | `69/91-z2-performance`, `Laneforge.Server` |
| Entry | `scripts/measure-sidecar.sh --api old` | `scripts/measure-sidecar.sh --api new` |

Machine: Apple M5, macOS 27.2.1, Native AOT, started on an idle machine.
Input: 10 starts per case; resident set size (RSS) 60 s after ready without a UI, and right after importing `observed/claude-20mb.jsonl` through the import route.

| Case | Before | After | Change | Target | Target share | |
|---|---:|---:|---:|---:|---:|:-:|
| `Start to port, fresh data, median` | 77.0 ms | 80.0 ms | +4% ➖ | 500 ms | 16% | 🟢 |
| `Start to port, fresh data, p90` | 82.0 ms | 83.0 ms | +1% ➖ | 1,000 ms | 8% | 🟢 |
| `Start to port, populated database, median` | 72.0 ms | 167 ms | +132% ❌ | 500 ms | 33% | 🟢 |
| `Start to port, populated database, p90` | 81.0 ms | 170 ms | +110% ❌ | 1,000 ms | 17% | 🟢 |
| `RSS idle` | 80.5 MB | 86.4 MB | +7% ❌ | 150 MB | 58% | 🟡 |
| `RSS after a 20 MB import` | 305 MB | 241 MB | -21% ✅ | 300 MB | 80% | 🟡 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `AppStartup` runs migrations, recovery and every `IAppStateLoader` before the server reports its port, so the UI never talks to a half-loaded app | #93 | refactor: add App and Server foundation |
| 2 | `RadarStateLoader` refreshes the radar of every registered repository during startup, with git processes per lane; the old Host refreshed it in a background service after the port | #87 | feat(app): implement repositories, lanes and radar |
| 3 | The import reads the transcript in pooled chunks and applies up to 64 events per unit of work (see `observed-ingestion.md`) | #86 | feat(app): implement sessions, live sessions and hooks |
| 4 | `Laneforge.Server` replaces `Laneforge.Host` and wires the Common, Git, Agents and App modules | #90 | refactor(backend)!: wire the modules, remove Core and Host |

**Trade-offs:** The populated start is slower (+132% median, ❌) by about 95 ms: with the same database and the repository folder moved away, the start takes 79-83 ms again, so the extra time is the startup radar refresh of the one registered repository (ref 2). It grows with the number of lanes; `radar-refresher.md` measures 2.38 s for a cold refresh of 30 lanes, which would push a daily start with 30 lanes far over the 500 ms target. Possible fix: report the port first and load the radar in the background, with the radar endpoint waiting for the first refresh. Idle memory is 7% higher (❌, 🟡 at 58%) from the additional modules (ref 4); not broken down yet.
