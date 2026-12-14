# Process line reader benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. The input is a 20 MB stream with mixed line lengths from 100 B to 1 MB.

| Method | Mean | StdDev | Ratio | Allocated | Alloc ratio |
|---|---:|---:|---:|---:|---:|
| `ProcessLineReader` + `IBufferPool.Copy` | 1.085 ms | 0.0074 ms | 1.00 | 2.97 KB | 1.00 |
| `StreamReader.ReadLineAsync` | 4.713 ms | 0.8297 ms | 4.35 | 40,986.05 KB | 13,805.83 |
