# Sidecar log volume

**Verdict:** Ship (finding #19 verified). With one running agent the old Host wrote 40 stderr lines in 10 min, all within the first 20 s (request and startup logs at Information); `Laneforge.Server` writes none: the minimum level is Warning and per-request success logs are Debug.

**Target:** per case in the table; the reasons are in `targets.md`.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `Laneforge.Host` | `69/91-z2-performance`, `Laneforge.Server` |
| Entry | `scripts/measure-sidecar-log.sh --api old` | `scripts/measure-sidecar-log.sh --api new` |

Machine: Apple M5, macOS 27.2.1, Native AOT, default logging configuration.
Input: one repository and one managed Claude Code session (the deterministic fake `desktop/ui/e2e-real/fixtures/bin/claude`) started through the API; stderr lines counted for 10 min after the start.

| Case | Before | After | Change | Target | Target share | |
|---|---:|---:|---:|---:|---:|:-:|
| `Sidecar stderr lines per 10 min, one running agent` | 40.0 lines | 0.0 lines | -100% ✅ | 20.0 lines | 0% | 🟢 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `LaneforgeServer` sets the minimum log level to Warning; `ObservabilityBehaviour` logs successful requests at Debug | #93 | refactor: add App and Server foundation |

**Trade-offs:** startup and request traces need `Logging__LogLevel__Default=Debug` when diagnosing. The script fakes `claude auth status` with a wrapper; it has no PowerShell counterpart yet.
