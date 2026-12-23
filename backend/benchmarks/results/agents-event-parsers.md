# Agents event parsers

**Verdict:** Codex parsing is 35% faster and allocates 61% less; streaming deltas are skipped without allocating. Claude parsing is only 8% faster (127 ms per 10,000 lines) and misses its 50 ms target: deserializing whole lines with large tool results still dominates.

**Target:** 50.0 ms p50, because 10,000 agent output lines parse in well under a second, so a fast agent never queues output behind the parser.
**Indicator:** 🔴 After is 255% of target (`ClaudeParse`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `ClaudeCodeEventParser.Parse(string) / JsonLine.TryRead<JsonRpcMessage> + CodexEventParser.Parse` | `69/85-a-agents-module` (#85), `ClaudeEventParser.Parse / CodexEnvelope.Read + CodexEventParser.Parse` |
| Entry | `bench/baseline`, `AgentsEventParsersBenchmarks` | `AgentsEventParsersBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: 10,000 Claude stream-json lines (`agents/claude-10k.jsonl`) and 10,000 Codex JSON-RPC messages (`agents/codex-10k.jsonl`), one full pass per operation; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `ClaudeParse` | 139 ms | 127 ms | -8% ✅ | 223 MB | 116 MB | -48% ✅ | 255% | 🔴 | 1 |
| `CodexParse` | 63.0 ms | 40.7 ms | -35% ✅ | 113 MB | 43.68 MB | -61% ✅ | 81% | 🟡 | 2, 3 |
| `CodexEnvelopeOnly` | new in #85 | 12.7 ms | — | new in #85 | 0 B | — | 25% | 🟢 | 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `ClaudeEventParser.Parse` reads each line from UTF-8 bytes with source-generated JSON instead of `ClaudeCodeEventParser.Parse` on a decoded string, halving allocation | #85 | feat(agents): implement Agents module and readiness |
| 2 | `CodexEnvelope.Read` reads method and id with a `Utf8JsonReader` and skips `item/agentMessage/delta` notifications before any allocation, instead of building a `JsonRpcMessage` DOM per message | #85 | feat(agents): implement Agents module and readiness |
| 3 | `CodexEventParser` reads only the params it maps from the remaining span | #85 | feat(agents): implement Agents module and readiness |

**Trade-offs:** none.

**Over target:** `ClaudeParse` is 🔴 at 255% of target (12.7 µs per line, 116 MB per 10,000 lines). Each line is deserialized whole into a typed `ClaudeStreamMessage`, including 20 KB tool results and `ToolUseResult`/`Input` as `JsonElement` documents; reading those parts as raw UTF-8 slices until they are needed should bring it under target.
