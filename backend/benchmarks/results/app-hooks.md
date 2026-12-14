# App hook benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. `HookBenchmarks` sends one hook through `ILiveApp.HookAsync` (scope, Mediator pipeline with validation, `HandleHookHandler`, session lookup by external id, reaction, `FakeAgent` parse and format) for an imported terminal session.

| Hook | Mean | StdDev | Allocated |
|---|---:|---:|---:|
| `stop` after the agent already continued (resolves open hook inputs, takes no queued message) | 44.7 μs | 5.2 μs | 59.58 KB |
| `notice-closed` (resolves one notice) | 35.4 μs | 5.9 μs | 59.48 KB |

The request and reply bodies are pooled (one rented reply buffer, returned when empty). The 59 KB per call come from the per-call scope, the Mediator pipeline, the store query for the session and one unit of work; #86's target of no App-side allocation besides the reply buffer is not met yet and is open for a follow-up.

No measured "before": the old host handled each hook kind in its own `Laneforge.Host` endpoint with no comparable entry point.
