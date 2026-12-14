# Agents event parser benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. Inputs come from `AgentBenchmarkData`: 10,000 Claude stream-json lines (text, tool use, 20 KB tool result, result) and 10,000 Codex JSON-RPC messages (70 % `item/agentMessage/delta`, agent message, command execution with a 20 KB output, token usage).

"Before" is `Laneforge.Core` on the same machine, measured in the same run through a temporary `InternalsVisibleTo("Laneforge.Benchmarks")` on `Laneforge.Core` that was removed afterwards. The old pipeline received one `string` per line, so its numbers include the UTF-8 decode.

| Benchmark | Before | After | Allocated before | Allocated after |
|---|---:|---:|---:|---:|
| Claude parse (`ClaudeCodeEventParser.Parse(string)` -> `ClaudeEventParser.Parse(span)`) | 127.66 ms | 127.2 ms | 222.99 MB | 115.93 MB |
| Codex parse (`JsonRpcMessage` DOM + `CodexEventParser` -> `CodexEnvelope.Read` + span parser) | 54.34 ms | 41.93 ms | 112.51 MB | 43.68 MB |
| Codex `CodexEnvelope.Read` alone | n/a | 14.07 ms | n/a | 0 B |

Deltas are skipped before any allocation: `EnvelopeOnly` allocates nothing. Claude time is unchanged; the remaining cost is the typed deserialisation of large tool results.
