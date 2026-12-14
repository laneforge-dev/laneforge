# Client event stream benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. Publishes one `ready` event and drains every subscriber. The legacy row serializes to a string and writes it to one bounded channel per subscriber. `Burst64` publishes 64 events per drain and reports the time per event.

| Method | Subscribers | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|---:|
| Legacy serialize to string | 0 | 56.5 ns | 0.14 ns | 1.00 | 144 B |
| Publish | 0 | 4.2 ns | 0.00 ns | 0.07 | 0 B |
| Burst of 64 | 0 | 4.4 ns | 0.00 ns | 0.08 | 0 B |
| Legacy serialize to string | 1 | 77.1 ns | 0.11 ns | 1.00 | 144 B |
| Publish | 1 | 104.0 ns | 0.31 ns | 1.35 | 144 B |
| Burst of 64 | 1 | 85.3 ns | 0.25 ns | 1.11 | 144 B |
| Legacy serialize to string | 3 | 119.4 ns | 0.24 ns | 1.00 | 144 B |
| Publish | 3 | 147.7 ns | 0.07 ns | 1.24 | 144 B |
| Burst of 64 | 3 | 113.6 ns | 0.21 ns | 0.95 | 144 B |

Without subscribers nothing is serialized. With subscribers the stream serializes once to UTF-8 and also fills the replay ring, so one or three subscribers cost about the same as the string channel path while keeping replay and resync.
