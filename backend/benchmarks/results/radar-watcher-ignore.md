# Radar watcher ignore filter benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. The run shared the machine with a full backend test run, so error bars are wide; ratios are the useful number.

`RadarWatcherIgnoreBenchmarks` classifies 10,000 file-system event paths (eight shapes: source files, `.git/objects`, `.git/logs`, `.git/index`, `node_modules`, `bin`, `obj`, docs).

| Method | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|
| Old: `IgnoredSegments.Any(path.Contains)` on the full path | 202.92 μs | 32.44 μs | 1.00 | 880,000 B |
| New: `RadarWatcher.IsIgnored` span segment walk | 99.17 μs | 4.85 μs | 0.50 | 0 B |

The new filter also ignores `node_modules`, `bin`, `obj`, `target` and `dist`, which the old one let through to a radar refresh.
