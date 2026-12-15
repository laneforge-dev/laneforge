# Process line reader

**Verdict:** Splitting 20 MiB of agent output into lines is 7.5x faster (0.65 ms instead of 4.9 ms) and allocates 3 KB instead of 40 MB, because lines stay UTF-8 bytes in pooled buffers instead of becoming strings.

**Target:** 100 ms p50, because 20 MiB of agent output is split into lines at 200 MB/s or more, far faster than any agent writes.
**Indicator:** 🟢 After is <1% of target.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `StreamReader.ReadLineAsync (AgentProcessRun.PumpAsync)` | `69/73-f3-common-building-blocks` (#73), `ProcessLineReader.TryReadLine + IBufferPool.Copy` |
| Entry | `bench/baseline`, `ProcessLineReaderBenchmarks` | `ProcessLineReaderBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: 20 MiB of process output with mixed line lengths from 100 B to 1 MiB (`lines/mixed-20mb.txt`), read line by line; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `ReadLines` | 4.88 ms | 647 μs | -87% ✅ | 40.02 MB | 2.97 KB | -100% ✅ | <1% | 🟢 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `ProcessLineReader.TryReadLine` finds line ends in a `ReadOnlySequence<byte>` from the process pipe (with a configurable line limit; the benchmark uses 2 MiB) instead of `StreamReader.ReadLineAsync` decoding every line into a new string | #73 | feat(common): add shared building blocks |
| 2 | A line is copied into a rented `IBufferPool` buffer and returned after use, so steady-state reading allocates nothing | #73 | feat(common): add shared building blocks |

**Trade-offs:** consumers get UTF-8 bytes, not strings; decoding happens only where a parser needs text. Lines longer than the configured limit raise `ProcessLineTooLongException` instead of being read whole.
