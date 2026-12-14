# Buffer pool benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. Each operation copies 64 KB.

| Method | Mean | StdDev | Ratio | Allocated | Alloc ratio |
|---|---:|---:|---:|---:|---:|
| Rent, append, dispose | 666.0 ns | 36.42 ns | 0.33 | 40 B | 0.001 |
| `new byte[]` | 2,051.7 ns | 336.42 ns | 1.02 | 65,560 B | 1.000 |
