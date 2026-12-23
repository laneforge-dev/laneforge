# Cli hook start

**Verdict:** One hook command takes 11.7 ms instead of 7.4 ms (+4.3 ms), 12% of the target. No user-visible effect: the agent waits about 12 ms per hook.

**Target:** per case in the table; the reasons are in `targets.md`.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `laneforge-cli hook claude session-start` | `69/90-z1-wire-remove-old`, `laneforge-cli hook claude-code session-start` |
| Entry | `scripts/measure-cli-hook.sh --api old` | `scripts/measure-cli-hook.sh --api new` |

Machine: Apple M5, macOS 27.2.1, Native AOT, started on an idle machine.
Input: wall time of one `hook` process from start to exit against a running sidecar, 50 runs after one warm-up run.

| Case | Before | After | Change | Target | Target share | |
|---|---:|---:|---:|---:|---:|:-:|
| `Hook command, median` | 7.4 ms | 11.7 ms | +58% ❌ | 100 ms | 12% | 🟢 |
| `Hook command, p90` | 8.0 ms | 11.8 ms | +48% ❌ | 200 ms | 6% | 🟢 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | The hook resolves the agent and its hook description through the Agents module (`IAgentFactory`, `HookSpec`) in a service container with Common and Agents, and sends the hook to the generic route `ILiveApp.HookAsync` | #86 | feat(app): implement sessions, live sessions and hooks |
| 2 | `laneforge-cli` references the Common, Git, Agents and App modules instead of Core; the Native AOT binary grows from 11.6 MB to 25.7 MB | #90 | refactor(backend)!: wire the modules, remove Core and Host |

**Trade-offs:** The hook is 4.3 ms slower (+58% median, ❌), accepted because it stays at 12% of the target and one code path now serves every agent. The time most likely goes into building the service container and loading the larger binary (refs 1, 2); it is not profiled yet. Possible fix if it ever matters: a hook-only container that registers just the agent descriptors and the HTTP client.
