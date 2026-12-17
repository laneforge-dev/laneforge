# Client tokens

**Verdict:** Token checks no longer allocate; a UI token matches as fast as before. A CLI or wrong token now costs two constant-time comparisons (~290 ns), still far below the 1 µs target and invisible in request time.

**Target:** 1.00 μs p50, because token matching runs on every HTTP request; it must be invisible in request time.
**Indicator:** 🟢 After is 29% of target (`MatchCli`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `SidecarToken.Matches` | `69/93-f5-app-server-foundation` (#93), `ClientTokens.Match` |
| Entry | `bench/baseline`, `ClientTokensBenchmarks` | `ClientTokensBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one 64-character bearer token per operation, compared in constant time; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `MatchUi` | 152 ns | 152 ns | +0% ➖ | 240 B | 0 B | -100% ✅ | 15% | 🟢 | 1 |
| `MatchCli` | new in #93 | 292 ns | — | new in #93 | 0 B | — | 29% | 🟢 | 1 |
| `Mismatch` | 150 ns | 291 ns | +94% ❌ | 240 B | 0 B | -100% ✅ | 29% | 🟢 | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `SidecarToken` became `ClientTokens` with separate UI and CLI tokens; the candidate is compared as UTF-8 bytes without encoding it into a new array, and a non-UI candidate is also compared against the CLI token | #93 | refactor: add App and Server foundation |

**Trade-offs:** a mismatch is about 2x slower than before because it checks both tokens; the cost is a constant ~150 ns per request and buys separate client identities.
