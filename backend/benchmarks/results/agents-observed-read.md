# Agents observed read benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. One full read, from offset 0 until `HasMore` is false, of a 20 MiB Claude transcript (user prompt, tool use, 20 KB tool result per step) and a 20 MiB Codex rollout (prompt, `exec_command`, 20 KB output, `token_count` per step).

"Before" is `ObservedLogReader.ReadCompleteLinesAsync` + `ObservedSessionSourceBase.Parse` from `Laneforge.Core`, measured in the same run through a temporary `InternalsVisibleTo("Laneforge.Benchmarks")` that was removed afterwards. "After" is `ObservedLogFiles` (pooled 64 KiB chunks, spans, one boundary hash per read) behind `ClaudeObservedSessions` / `CodexObservedSessions`.

| Benchmark | Before | After | Allocated before | Allocated after | Gen2 before | Gen2 after |
|---|---:|---:|---:|---:|---:|---:|
| Claude 20 MiB full read | 58.47 ms | 54.49 ms | 146.11 MB | 43.37 MB | 1000 | 200 |
| Codex 20 MiB full read | 64.99 ms | 60.78 ms | 221.79 MB | 120.22 MB | 1000 | 2000 |

Codex still allocates 120 MB: the rollout tool outputs are materialised as `string` for `ToolFinished.Text`, and the Gen2 count comes from those 20 KB strings in the per-chunk event lists. The 4 MiB `new byte[]` and the UTF-16 copy of the old reader are gone in both paths.
