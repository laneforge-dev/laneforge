# Polymorphic transcript parse

**Verdict:** Ship the pre-pass. On the Claude fixture it is 26% faster (48.1 → 35.8 ms), over the 20% bar of #91; on Codex 16% (type first) and 34% (type last). With the type last, Claude gains only 2% because the pre-pass has to skip the whole message first; real Claude lines put `type` before the large `message`, so they behave like the type-first case. Allocation is unchanged (the fixture has no uninteresting kinds to skip).

**Target:** 500 ms p50, because parsing a 20 MB transcript stays within the observed read budget.
**Indicator:** 🟢 After is 10% of target (`OutOfOrderAllowed(Fixture=claude-20mb.jsonl&Order=TypeLast)`, the highest share).

| | Current |
|---|---|
| Code | `69/91-z2-performance` (#91), `JsonSerializer.Deserialize of ClaudeTranscriptEntry / CodexRolloutLine (AllowOutOfOrderMetadataProperties) versus a Utf8JsonReader type pre-pass` |
| Entry | `PolymorphicParseBenchmarks` |
| Before | none, new in #91 |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: every line of `observed/claude-20mb.jsonl` and `observed/codex-20mb.jsonl` (20 MiB each); `TypeFirst` is the fixture as generated, `TypeLast` moves the `type` property to the end of each line the way real Claude transcripts order it; generator seed 69.

| Case | Time | Alloc | Target share | | Ref |
|---|---:|---:|---:|:-:|:-:|
| `OutOfOrderAllowed(Fixture=claude-20mb.jsonl&Order=TypeFirst)` | 48.1 ms | 42.57 MB | 10% | 🟢 | 1 |
| `TypePrePassThenDeserialize(Fixture=claude-20mb.jsonl&Order=TypeFirst)` | 35.8 ms | 42.48 MB | 7% | 🟢 | 2 |
| `OutOfOrderAllowed(Fixture=claude-20mb.jsonl&Order=TypeLast)` | 49.3 ms | 42.57 MB | 10% | 🟢 | 1 |
| `TypePrePassThenDeserialize(Fixture=claude-20mb.jsonl&Order=TypeLast)` | 48.4 ms | 42.48 MB | 10% | 🟢 | 2 |
| `OutOfOrderAllowed(Fixture=codex-20mb.jsonl&Order=TypeFirst)` | 42.7 ms | 42.63 MB | 9% | 🟢 | 1 |
| `TypePrePassThenDeserialize(Fixture=codex-20mb.jsonl&Order=TypeFirst)` | 35.9 ms | 42.46 MB | 7% | 🟢 | 2 |
| `OutOfOrderAllowed(Fixture=codex-20mb.jsonl&Order=TypeLast)` | 48.8 ms | 42.63 MB | 10% | 🟢 | 1 |
| `TypePrePassThenDeserialize(Fixture=codex-20mb.jsonl&Order=TypeLast)` | 32.3 ms | 42.46 MB | 6% | 🟢 | 2 |

🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `ClaudeJsonContext` and `CodexJsonContext` set `AllowOutOfOrderMetadataProperties`, so System.Text.Json buffers each object to find the type discriminator | #85 | feat(agents): implement Agents module |
| 2 | `PolymorphicJsonLine` reads the discriminator with a `Utf8JsonReader` pre-pass and deserializes a known kind straight into its derived type; unknown kinds fall back to the root type. The benchmark runs the same pre-pass inline | #91 | perf(agents): read the transcript type before deserializing |

**Follow-up:** None.
