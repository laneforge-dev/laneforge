# Client tokens benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. Matches a 64-character bearer token in constant time. The legacy row encodes the candidate to a new byte array before comparing.

| Method | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|
| Legacy, match UI token | 165.1 ns | 0.68 ns | 1.00 | 240 B |
| Match UI token | 160.2 ns | 1.89 ns | 0.97 | 0 B |
| Match CLI token | 308.6 ns | 0.48 ns | 1.87 | 0 B |
| Mismatch | 305.5 ns | 1.92 ns | 1.85 | 0 B |

Matching allocates nothing. CLI and mismatched tokens compare against both tokens, so they take two constant-time comparisons.
