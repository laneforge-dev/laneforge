# Overlap detector

**Verdict:** Overlap detection for 30 lanes is 3.5x faster (0.26 ms instead of 0.94 ms) and allocates 70% less; it is now negligible next to the git processes of a radar refresh.

**Target:** 1.00 ms p50, because overlap detection for 30 lanes runs on every radar refresh; it must be negligible next to git.
**Indicator:** 🟢 After is 26% of target.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `OverlapDetector.Detect` | `69/84-g-git-module` (#84), `OverlapDetector.Detect` |
| Entry | `bench/baseline`, `OverlapDetectorBenchmarks` | `OverlapDetectorBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: 30 lanes with up to 50 changed files each over 80 shared paths, one 3-line hunk per file (`radar/overlap-30-lanes.tsv`); generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `Detect` | 935 μs | 263 μs | -72% ✅ | 4.00 MB | 1.21 MB | -70% ✅ | 26% | 🟢 | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `OverlapDetector` moved into the Git module and was rewritten without LINQ: one path-to-entries dictionary, in-place sorts and arrays sized up front, lanes named by `DisplayName` | #84 | feat(git): implement Git module |

**Trade-offs:** none.
