# Validation behaviour benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. One command with a single `NotEmpty` rule. The legacy row resolves validators from the container and collects failures into a list on every call.

| Method | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|
| Legacy, one valid validator | 23.0 ns | 0.16 ns | 1.00 | 96 B |
| No validators | 3.0 ns | 0.02 ns | 0.13 | 0 B |
| One valid validator | 3.7 ns | 0.02 ns | 0.16 | 0 B |
| One failing validator | 2,136.2 ns | 31.16 ns | 92.82 | 960 B |

The success path allocates nothing. The failing path is dominated by throwing `ValidationException`.
