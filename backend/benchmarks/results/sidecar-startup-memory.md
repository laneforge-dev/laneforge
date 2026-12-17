# Sidecar startup and memory

**Verdict:** Re-measured for #91 after the Z3 cleanup, both sides in one run. A start with a registered repository takes 80 ms again (167 ms at Z2, 75 ms before), because the radar is now refreshed in the background after the port is reported. A first start is 83 ms (75 ms before). Memory after a 20 MB import is 229 MB instead of 306 MB (25% less); idle memory is 87.7 MB, 8% above the old Host. Every case stays within its target.

**Target:** per case in the table; the reasons are in `targets.md`.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `Laneforge.Host` | `69/91-z3-cleanup`, `Laneforge.Server` |
| Entry | `scripts/measure-sidecar.sh --api old` | `scripts/measure-sidecar.sh --api new` |

Machine: Apple M5, macOS 27.2.1, Native AOT, started on an idle machine.
Input: 10 starts per case; resident set size (RSS) 60 s after ready without a UI, and right after importing `observed/claude-20mb.jsonl` through the import route.

| Case | Before | After | Change | Target | Target share | |
|---|---:|---:|---:|---:|---:|:-:|
| `Start to port, fresh data, median` | 75.0 ms | 83.0 ms | +11% ❌ | 500 ms | 17% | 🟢 |
| `Start to port, fresh data, p90` | 82.0 ms | 85.0 ms | +4% ➖ | 1,000 ms | 9% | 🟢 |
| `Start to port, populated database, median` | 75.0 ms | 80.0 ms | +7% ❌ | 500 ms | 16% | 🟢 |
| `Start to port, populated database, p90` | 79.0 ms | 81.0 ms | +3% ➖ | 1,000 ms | 8% | 🟢 |
| `RSS idle` | 81.3 MB | 87.7 MB | +8% ❌ | 150 MB | 58% | 🟡 |
| `RSS after a 20 MB import` | 306 MB | 229 MB | -25% ✅ | 300 MB | 76% | 🟡 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `AppStartup` runs migrations, recovery and every `IAppStateLoader` before the server reports its port, so the UI never talks to a half-loaded app | #93 | refactor: add App and Server foundation |
| 2 | The radar is no longer loaded during startup: `RadarStateLoader` is removed and `RadarRefreshJob` runs its first refresh in the background right after the startup gate opens, as the old Host did | #91 | perf(app): refresh the radar after the sidecar reports its port |
| 3 | The import reads the transcript in pooled chunks and applies up to 64 events per unit of work (see `observed-ingestion.md`) | #86 | feat(app): implement sessions, live sessions and hooks |
| 4 | `Laneforge.Server` replaces `Laneforge.Host` and wires the Common, Git, Agents and App modules | #90 | refactor(backend)!: wire the modules, remove Core and Host |

**Trade-offs:** Until the first background refresh finishes (about 1.3 s with 30 changed lanes, see `audit-1-radar-refresher.md`) the app holds no radar snapshot for a repository; the refresh publishes `RadarUpdated` when it is done. A first start is 8 ms slower and idle memory 6 MB higher than the old Host, from the additional modules (ref 4); both are far inside their targets and not broken down.
