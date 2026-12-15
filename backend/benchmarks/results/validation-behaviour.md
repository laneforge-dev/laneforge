# Validation behaviour

**Verdict:** Validation is now free on the success path: 3 ns and no allocation instead of 43 ns and 288 B per command. A failing command is twice as fast; most of the remaining 2 µs is throwing `ValidationException`.

**Target:** 5.00 μs p50, because validation runs on every command and query; it must be invisible in request time.
**Indicator:** 🟢 After is 41% of target (`OneFailingValidator`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `ValidationBehaviour.Handle` | `69/93-f5-app-server-foundation` (#93), `ValidationBehaviour.Handle` |
| Entry | `bench/baseline`, `ValidationBehaviourBenchmarks` | `ValidationBehaviourBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one command with a single `NotEmpty` rule through the validation pipeline behaviour; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `NoValidators` | 13.8 ns | 2.44 ns | -82% ✅ | 40 B | 0 B | -100% ✅ | <1% | 🟢 | 1 |
| `OneValidValidator` | 43.1 ns | 3.16 ns | -93% ✅ | 288 B | 0 B | -100% ✅ | <1% | 🟢 | 1 |
| `OneFailingValidator` | 4.42 μs | 2.07 μs | -53% ✅ | 1.29 KB | 960 B | -27% ✅ | 41% | 🟢 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | Validators come from a precomputed `ValidatorRegistry` array per message type instead of an `IEnumerable<IValidator<T>>` resolved and enumerated per call | #93 | refactor: add App and Server foundation |
| 2 | Validators write into a stack `ValidationErrors` struct by `ref`; a failure list is only built when a rule fails | #93 | refactor: add App and Server foundation |

**Trade-offs:** none measured; validators must be registered at startup through the registry.
