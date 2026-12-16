# Lane file

**Verdict:** Ship. A worktree file over the size limit or binary is answered from its length or its first 8,000 bytes (10 µs instead of 252 ms and 191 MB for 50 MB), and a small worktree file reads 41% faster. From a commit, large and binary blobs are classified from `cat-file --batch-check` without reading them (17 ms instead of 326 ms). One regression: a small blob from a commit takes 31.2 ms instead of 15.2 ms, because it now costs two git processes (`cat-file --batch-check`, then `cat-file blob`) where the old reader ran one; still 🟢 at 31% of the target.

**Target:** 100 ms p50, because a lane file diff opens instantly, also for files over the size limit and binaries.
**Indicator:** 🟢 After is 31% of target (`Revision(File=10KB)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `LaneContentReader.ReadWorktreeFileAsync (File.ReadAllTextAsync) / ReadFileAtCommitAsync with an empty LaneContentCache, then LaneFileContent.Classify` | `69/91-z2-performance` (#91), `LaneContentReader.ReadWorktreeAsync / ReadCommitAsync with an empty cache, then LaneFileContent.Classify (old: LaneContentReader.ReadWorktreeFileAsync / ReadFileAtCommitAsync, then LaneFileContent.Classify)` |
| Entry | `bench/baseline`, `LaneFileBenchmarks` | `LaneFileBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one file of a real git repository read cold from the worktree and from the commit: 10 KB text, 3 MB text (over the 2 MiB limit), 50 MB binary; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `Worktree(File=10KB)` | 47.2 μs | 27.9 μs | -41% ✅ | 64.26 KB | 24.74 KB | -61% ✅ | <1% | 🟢 | 1 |
| `Revision(File=10KB)` | 15.2 ms | 31.2 ms | +106% ❌ | 133 KB | 203 KB | +52% ❌ | 31% | 🟢 | 2 |
| `Worktree(File=3MB)` | 2.04 ms | 10.2 μs | -100% ✅ | 12.16 MB | 3.89 KB | -100% ✅ | <1% | 🟢 | 1 |
| `Revision(File=3MB)` | 23.8 ms | 17.4 ms | -27% ✅ | 12.12 MB | 93.39 KB | -99% ✅ | 17% | 🟢 | 2 |
| `Worktree(File=50MB-binary)` | 252 ms | 10.2 μs | -100% ✅ | 191 MB | 3.91 KB | -100% ✅ | <1% | 🟢 | 1 |
| `Revision(File=50MB-binary)` | 326 ms | 17.5 ms | -95% ✅ | 190 MB | 93.30 KB | -100% ✅ | 18% | 🟢 | 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `LaneContentReader.ReadWorktreeAsync` stats the file, answers too-large from its length, reads the first 8,000 bytes into a pooled buffer to detect binaries and reads the rest only for text, instead of `File.ReadAllTextAsync` of the whole file | #91 | perf(app): probe worktree lane files before reading them |
| 2 | Commit content goes through the Git module's `GitBlobReader` (`cat-file --batch-check` for size and type, then `cat-file blob` only for small text) | #84 | feat(git): implement Git module |

**Trade-offs:** none for worktree files. A small committed file costs one extra git process.
