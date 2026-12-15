# Discover repositories

**Verdict:** Discovering 20 repositories takes 189 ms instead of 547 ms, about 3x faster with 71% less allocation, because each repository now costs one git process instead of four.

**Target:** 1.00 s p50, because the user waits on the add-repository dialog; 20 repositories appear within a second.
**Indicator:** 🟢 After is 19% of target.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `DiscoverRepositoriesQueryHandler (via IMediator) -> RepositoryDiscovery.DiscoverAsync with real git` | `69/87-w-workspaces` (#87), `DiscoverRepositoriesHandler (via IMediator) with real git` |
| Entry | `bench/baseline`, `DiscoverRepositoriesBenchmarks` | `DiscoverRepositoriesBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: the fixture folder `discover/` with 20 repositories (half of them one level deeper) and one plain folder, discovered with real git; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | git spawns before | git spawns after | repositories before | repositories after | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `Discover` | 547 ms | 189 ms | -66% ✅ | 6.36 MB | 1.81 MB | -71% ✅ | 80 | 20 | 20 | 20 | 19% | 🟢 | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | Each found repository is summarized with one `for-each-ref refs/heads` call (`SummaryAsync`: branch, last commit date, base branch) instead of `rev-parse --show-toplevel`, current branch, last commit date and a base branch probe per repository (80 git spawns down to 20) | #87 | feat(app): implement repositories, lanes and radar |

**Trade-offs:** none. Both sides read up to 8 repositories in parallel; the gain comes only from fewer git processes.
