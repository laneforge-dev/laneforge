# Lane file

**Verdict:** Ship. A worktree file over the size limit or binary is answered from its length or its first 8,000 bytes (10 µs instead of 257 ms and 191 MB for 50 MB), and a small worktree file reads 33% faster. A file from a commit is read with one `cat-file --batch` process whose output is cut at the size limit: a small blob takes 13.8 ms instead of 17.8 ms (31.2 ms at Z2, when it cost two git processes), and large or binary blobs 20–22 ms instead of 22–327 ms. Every case is 🟢.

**Target:** 100 ms p50, because a lane file diff opens instantly, also for files over the size limit and binaries.
**Indicator:** 🟢 After is 22% of target (`Revision(File=50MB-binary)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `LaneContentReader.ReadWorktreeFileAsync (File.ReadAllTextAsync) / ReadFileAtCommitAsync with an empty LaneContentCache, then LaneFileContent.Classify` | `69/91-z3-cleanup` (#91), `LaneContentReader.ReadWorktreeAsync / ReadCommitAsync with an empty cache, then LaneFileContent.Classify (old: LaneContentReader.ReadWorktreeFileAsync / ReadFileAtCommitAsync, then LaneFileContent.Classify)` |
| Entry | `bench/baseline`, `LaneFileBenchmarks` | `LaneFileBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one file of a real git repository read cold from the worktree and from the commit: 10 KB text, 3 MB text (over the 2 MiB limit), 50 MB binary; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `Worktree(File=10KB)` | 42.0 μs | 28.2 μs | -33% ✅ | 64.31 KB | 24.84 KB | -61% ✅ | <1% | 🟢 | 1 |
| `Revision(File=10KB)` | 17.8 ms | 13.8 ms | -22% ✅ | 133 KB | 114 KB | -14% ✅ | 14% | 🟢 | 2 |
| `Worktree(File=3MB)` | 2.02 ms | 10.2 μs | -99% ✅ | 12.16 MB | 3.99 KB | -100% ✅ | <1% | 🟢 | 1 |
| `Revision(File=3MB)` | 22.4 ms | 20.4 ms | -9% ✅ | 12.12 MB | 2.85 MB | -76% ✅ | 20% | 🟢 | 2 |
| `Worktree(File=50MB-binary)` | 257 ms | 10.4 μs | -100% ✅ | 191 MB | 4.01 KB | -100% ✅ | <1% | 🟢 | 1 |
| `Revision(File=50MB-binary)` | 327 ms | 22.3 ms | -93% ✅ | 190 MB | 2.85 MB | -98% ✅ | 22% | 🟢 | 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `LaneContentReader.ReadWorktreeAsync` stats the file, answers too-large from its length, reads the first 8,000 bytes into a pooled buffer to detect binaries and reads the rest only for text, instead of `File.ReadAllTextAsync` of the whole file | #91 | perf(app): probe worktree lane files before reading them |
| 2 | Commit content goes through the Git module's `GitBlobReader`: one `cat-file --batch -z` process for all requested blobs, with the output cut and the process stopped once it passes the size limit plus headers; entries after a cut are read again in a new batch | #91 | perf(git): read committed files with one cat-file --batch process |

**Trade-offs:** none for worktree files. A large or binary blob from a commit now streams up to the 2 MiB limit before git is stopped, instead of being classified from `cat-file --batch-check` alone: 2.85 MB allocated instead of 93 KB and 20–22 ms instead of 17–18 ms at Z2, still 🟢 at 22% of the target. In exchange the common small file costs one git process instead of two.
