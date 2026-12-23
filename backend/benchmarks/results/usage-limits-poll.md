# Usage limit polling

**Verdict:** Ship. Without a connected window the sidecar starts no usage probe in an idle hour (12 before); with a window it keeps the 5-minute refresh. The before numbers are read from the `pre-69` code, not measured: its monitor refreshed every `RefreshInterval` with no UI condition.

**Target:** per case in the table; the reasons are in `targets.md`.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `UsageLimitsMonitorBackgroundService` (RefreshInterval 5 min, CheckInterval 1 min, no UI condition) | `69/91-z2-performance` (#91), `UsageLimitsRefresher` probes only with a connected UI or a manual refresh; a push postpones the next refresh |
| Entry | read from `pre-69` `UsageLimitsOptions` and `UsageLimitsMonitorBackgroundService`; the service has no UI check, so it probes once per refresh interval | `UsageLimitsPollTests` (FakeTimeProvider, 60 runs at 1 min steps, counted by `FakeAgentUsageLimits.Reads`) |

Machine: Apple M5, macOS 27.2.1
Input: one agent with usage limits, one idle hour

| Case | Before | After | Change | Target | Target share | |
|---|---:|---:|---:|---:|---:|:-:|
| `Usage limit probes per idle hour, no UI` | 12.0 probes | 0.0 probes | -100% ✅ | 1.0 probes | 0% | 🟢 |
| `Usage limit probes per idle hour, with UI` | 12.0 probes | 12.0 probes | 0% ➖ | 12.0 probes | 100% | 🟡 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `UsageLimitsRefresher` probes only while `IClientEventStream.SubscriberCount > 0` or on a manual refresh; `GET /api/usage-limits` requests a refresh when an entry is due; a pushed update moves `NextRefreshAt` by `RefreshInterval` | #91 | perf(app): skip usage limit probes without a connected UI |

**Trade-offs:** limits shown right after a window connects can be up to one refresh interval old until the requested probe finishes and publishes `usage-limits.updated`.
