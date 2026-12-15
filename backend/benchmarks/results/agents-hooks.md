# Agents hooks

**Verdict:** A hook for a session the app does not know answers in 67 µs end to end over HTTP, the same as before (within 5%) and 3% of the target. It allocates about 18 KB (41%) more per call.

**Target:** 2.00 ms p50, because Claude Code blocks on every hook call; the answer must add no noticeable delay to a tool call.
**Indicator:** 🟢 After is 3% of target (`PermissionRequest`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `POST /api/hooks/claude-code/pending-input -> ClaudePendingInputHooks.HandleAsync` | `69/85-a-agents-module` (#85), `LiveEndpoints.HandleHookAsync -> ClaudeHooks.Parse/Format` |
| Entry | `bench/baseline`, `AgentsHooksBenchmarks` | `AgentsHooksBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: Claude `PermissionRequest` and `PostToolUse` hook bodies (`hooks/claude-permission-request.json`, `hooks/claude-post-tool-use.json`) for a session the app does not know, sent as in-process HTTP to the running server; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `PermissionRequest` | 65.1 μs | 67.6 μs | +4% ➖ | 44.41 KB | 62.66 KB | +41% ❌ | 3% | 🟢 | 1, 2 |
| `PostToolUse` | 65.6 μs | 66.9 μs | +2% ➖ | 43.81 KB | 62.08 KB | +42% ❌ | 3% | 🟢 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | One route per agent and hook kind (`/api/hooks/{agentId}/{hookKind}`) reads the body into a pooled buffer and hands the raw bytes to `ILiveApp.HookAsync`, where `ClaudeHooks.Parse/Format` turn them into a typed hook and back, instead of ASP.NET Core model binding a `ClaudePendingInputHookContract` per Claude route | #85 | feat(agents): implement Agents module and readiness |
| 2 | Hooks authenticate with the CLI client token through `RequireClient(ClientKind.Cli)` instead of a separate hook token in the discovery file | #93 | refactor: add App and Server foundation |

**Trade-offs:** +41% allocation per hook (62 KB instead of 44 KB), not broken down per step yet; time is unchanged and far inside the target.
