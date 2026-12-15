# App hooks

**Verdict:** A hook for a known terminal session answers in 68 µs end to end over HTTP, the same as before (within 3%) and 1% of the target. It allocates about 19 KB (40%) more per call.

**Target:** 5.00 ms p50, because a hook for a known session, including the database write, adds no noticeable delay to a tool call or turn end.
**Indicator:** 🟢 After is 1% of target (`PostToolUse`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `POST /api/hooks/claude-code/stop and /pending-input for a known observed session` | `69/86-s-sessions-live` (#86), `ILiveApp.HookAsync -> HandleHookHandler` |
| Entry | `bench/baseline`, `AppHooksBenchmarks` | `AppHooksBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: Claude `Stop` and `PostToolUse` hook bodies (`hooks/claude-stop.json`, `hooks/claude-post-tool-use.json`) for a known observed session, sent as in-process HTTP to the running server; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `Stop` | 67.0 μs | 68.1 μs | +2% ➖ | 47.36 KB | 66.25 KB | +40% ❌ | 1% | 🟢 | 1, 2 |
| `PostToolUse` | 66.1 μs | 68.3 μs | +3% ➖ | 47.76 KB | 66.58 KB | +39% ❌ | 1% | 🟢 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | Every hook goes through `ILiveApp.HookAsync`: a scope, the Mediator pipeline with validation and `HandleHookHandler`, which looks up the session by external id, reacts (resolve open inputs, deliver a queued message) and formats the reply through the agent, instead of one Host endpoint per Claude hook kind | #86 | feat(app): implement sessions, live sessions and hooks |
| 2 | Request and reply bodies use pooled buffers on the server edge | #85 | feat(agents): implement Agents module and readiness |

**Trade-offs:** +40% allocation per hook (66 KB instead of 47 KB) from the per-call scope, the Mediator pipeline, the session query and a unit of work; #86 aimed for no app-side allocation besides the reply buffer, which is not met. Time is unchanged and far inside the target.
