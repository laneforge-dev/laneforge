# Agents hook parse and format benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. Hooks run once per tool call, so this is per call.

| Benchmark | Mean | Allocated |
|---|---:|---:|
| Claude `permission-request` parse + `AllowToolHookResult` format | 1,135.2 ns | 912 B |
| Claude `activity` (PostToolUse) parse | 445.8 ns | 424 B |

No "before": the old path parsed hooks in `Laneforge.Host` endpoints together with the App flow, so there is no comparable unit.
