# Agents observed read

**Verdict:** Reading a 20 MiB terminal transcript is 11–17% faster (55–57 ms) and allocates 46–70% less. Both are far inside the target; Codex still allocates 120 MB because tool outputs become strings.

**Target:** 500 ms p50, because reading a 20 MB terminal transcript stays under half a second, so opening or importing a long session feels quick.
**Indicator:** 🟢 After is 11% of target (`CodexFullRead`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `ObservedLogReader.ReadCompleteLinesAsync + ObservedSessionSourceBase.Parse` | `69/85-a-agents-module` (#85), `ObservedLogFiles behind ClaudeObservedSessions / CodexObservedSessions.ReadAsync` |
| Entry | `bench/baseline`, `AgentsObservedReadBenchmarks` | `AgentsObservedReadBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one full read from offset 0 until `HasMore` is false of `observed/claude-20mb.jsonl` and `observed/codex-20mb.jsonl` (20 MiB each, 20 KB tool output per step); generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `ClaudeFullRead` | 61.4 ms | 54.6 ms | -11% ✅ | 146 MB | 43.37 MB | -70% ✅ | 11% | 🟢 | 1, 2 |
| `CodexFullRead` | 68.8 ms | 56.9 ms | -17% ✅ | 221 MB | 120 MB | -46% ✅ | 11% | 🟢 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `ObservedLogFiles` reads the log in pooled 64 KiB chunks and parses lines as UTF-8 spans, instead of `ObservedLogReader` reading into a 4 MiB `new byte[]` and decoding complete lines to UTF-16 strings | #85 | feat(agents): implement Agents module and readiness |
| 2 | The read boundary is checked with one hash per read and `ClaudeObservedSessions` / `CodexObservedSessions` parse events directly from the chunk | #85 | feat(agents): implement Agents module and readiness |

**Trade-offs:** none. Codex still materializes each 20 KB tool output as a `string` for `ToolFinished.Text`, which keeps 120 MB of allocation and Gen2 collections per 20 MiB; worth revisiting together with the Claude parser follow-up.
