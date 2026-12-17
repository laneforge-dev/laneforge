# Git parsers

**Verdict:** The diff parser, the only one that matters for time, is 6x faster and allocates 98% less (0.34 ms instead of 2 ms for a 300-file diff). The small parsers allocate about half as much but are slower in absolute terms by 1–6 µs, because they read richer git formats; all stay far below the target and below the cost of starting git.

**Target:** 2.00 ms p50, because each git output is parsed per lane on every radar refresh; parsing must stay far below the git process time.
**Indicator:** 🟢 After is 17% of target (`Diff`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `GitDiffParser.Parse / GitOutputParser / GitHistoryParser over decoded strings` | `69/84-g-git-module` (#84), `DiffParser / StatusParser / LogParser / WorktreeListParser / ForEachRefParser over UTF-8 spans` |
| Entry | `bench/baseline`, `GitParsersBenchmarks` | `GitParsersBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: raw git output of one repository with 300 files, 200 commits, 30 branches and 5 worktrees (`git/*.out`, written by the generator with fixed dates); each side parses the output of the git command it runs; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `Diff` | 1.97 ms | 338 μs | -83% ✅ | 3.34 MB | 69.52 KB | -98% ✅ | 17% | 🟢 | 1 |
| `Status` | 4.02 μs | 9.53 μs | +137% ❌ | 52.91 KB | 25.52 KB | -52% ✅ | <1% | 🟢 | 1, 2 |
| `Log` | 30.5 μs | 33.9 μs | +11% ❌ | 206 KB | 93.85 KB | -54% ✅ | 2% | 🟢 | 1, 3 |
| `WorktreeList` | 968 ns | 1.03 μs | +6% ❌ | 13.13 KB | 4.10 KB | -69% ✅ | <1% | 🟢 | 1 |
| `ForEachRef` | 1.62 μs | 4.75 μs | +193% ❌ | 21.38 KB | 10.55 KB | -51% ✅ | <1% | 🟢 | 1, 4 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | Parsers work on the raw UTF-8 bytes of git output (pooled buffer, `IGitParser<T>`) instead of a decoded string split into lines; only kept values become strings | #84 | feat(git): implement Git module |
| 2 | Status reads `git status --porcelain=v2 --branch -z` (branch header plus mode and object fields per file) instead of v1 lines | #84 | feat(git): implement Git module |
| 3 | Log reads headers and name-status from one `git log` output instead of two commands | #84 | feat(git): implement Git module |
| 4 | Branch listing reads the HEAD marker, commit, committer date and symref per ref instead of name and commit only | #84 | feat(git): implement Git module |

**Trade-offs:** `Status`, `Log`, `WorktreeList` and `ForEachRef` are 6–193% slower on these small outputs (at most +6 µs) because they parse more fields per line (and `Log` covers what used to take two git commands). Each git process costs milliseconds, so this does not show in practice. Not a target miss, no follow-up.
