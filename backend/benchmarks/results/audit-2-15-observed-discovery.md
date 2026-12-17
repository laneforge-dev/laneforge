# Observed discovery idle and restart

**Verdict:** Measured for audits #2 and #15 in #91, both sides in one run. With discovery on and a week of transcripts, the idle sidecar uses 0.4% of one core (0.3% before), a restart reaches its port in 100 ms (91 ms before) and uses 0.3 s of CPU in its first 30 s, like the old Host: a restart does not re-read the week of transcripts. Every case is 🟢; the idle and start differences are a few milliseconds per scan and per start.

**Target:** per case in the table; the reasons are in `targets.md`.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `Laneforge.Host` | `69/91-z3-cleanup`, `Laneforge.Server` |
| Entry | `scripts/measure-sidecar-observed.sh --api old` | `scripts/measure-sidecar-observed.sh --api new` |

Machine: Apple M5, macOS 27.2.1, Native AOT, started on an idle machine.
Input: 140 Claude Code transcripts (20.8 MB, slices of `observed/claude-20mb.jsonl`) spread over the last 7 days in one project of a registered repository; discovery on, settled for 60 s; idle CPU over 300 s as a share of one core; 5 restarts on the same data, CPU time used in the first 30 s after each start.

| Case | Before | After | Change | Target | Target share | |
|---|---:|---:|---:|---:|---:|:-:|
| `Idle CPU with discovery on` | 0.3 % | 0.4 % | +37% ❌ | 1.0 % | 41% | 🟢 |
| `Restart with 7 days of files, start to port, median` | 91.0 ms | 100 ms | +10% ❌ | 500 ms | 20% | 🟢 |
| `Restart with 7 days of files, CPU in the first 30 s, median` | 0.3 s | 0.3 s | -13% ✅ | 3.0 s | 9% | 🟢 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `ObservedIngestionJob` scans the agents' transcript folders every 5 s and skips files whose last write time matches the stored cursor, with discovery of unknown sessions behind the `discoverSessions` setting | #86 | feat(app): implement sessions, live sessions and hooks |
| 2 | `scripts/measure-sidecar-observed.sh` measures idle CPU and restarts against the old Host and the new Server | #91 | perf: measure observed discovery and watcher events during a build |

**Trade-offs:** none measured; the scan interval (5 s) bounds how soon a new transcript shows up.
