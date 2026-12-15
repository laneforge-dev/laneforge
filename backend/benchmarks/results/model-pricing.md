# Model pricing benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15.

`ModelPricingBenchmarks` prices one usage for each of 10 model strings (dated, dotted, bracketed, Bedrock, Vertex, Codex and unknown names).

| Method | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|
| NormalizePerCall (old: `ModelNames.Normalize` regexes on every estimate) | 787.26 ns | 2.10 ns | 1.00 | 448 B |
| Memoized (new: per-model-string lookup memo, cap 256) | 49.80 ns | 0.01 ns | 0.06 | 0 B |

Pricing now also runs once per usage event at write time instead of on every report.
