# Discover repositories benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. The run shared the machine with a full backend test run, so error bars are wide; ratios are the useful number.

`DiscoverRepositoriesBenchmarks` sends `DiscoverRepositoriesQuery` through the real App and real git over a folder with 20 repositories (`AppHarness.WithRealGit`).

| Method | Repositories | Mean | StdDev | Allocated |
|---|---:|---:|---:|---:|
| Discover | 20 | 275.6 ms | 12.03 ms | 1.77 MB |

Git spawns per discovered repository (from `--git-process-counts` and the old `RepositoryDiscovery` code):

| Version | Spawns per repository | 20 repositories |
|---|---:|---:|
| Old: `rev-parse --show-toplevel`, current branch, last commit date, base branch probe (`rev-parse` per candidate, then remote default) | 4 or more | 80 or more |
| New: one `SummaryAsync` (`for-each-ref refs/heads`) | 1 | 20 |

No timed "before": the old discovery lives in `Laneforge.Core`, which the benchmark project does not reference.
