# Store commit benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. Commits agent event rows in one `BEGIN IMMEDIATE` transaction on a migrated WAL database, with `synchronous` set to NORMAL (the app default) or FULL.

| Inserts | Synchronous | Mean | StdDev | Allocated |
|---:|---|---:|---:|---:|
| 1 | NORMAL | 22.4 μs | 0.54 μs | 1.23 KB |
| 1 | FULL | 49.1 μs | 6.18 μs | 1.23 KB |
| 64 | NORMAL | 172.8 μs | 1.47 μs | 34.21 KB |
| 64 | FULL | 206.0 μs | 6.71 μs | 34.21 KB |

NORMAL halves the cost of a single-row commit. Batching 64 rows into one commit costs about 2.7 μs per row.
