# Observed ingestion benchmark

BenchmarkDotNet 0.15.8 short run on Apple M5, macOS 27.2.1, .NET 10.0.15. `ObservedIngestionBenchmarks` measures the first import of one terminal session through `ObservedIngestion.ImportAsync` against the `FakeAgent` observed reader: the lane is matched once from the folder, then every chunk of 64 text events is applied in its own unit of work with one cursor write and one `agent.events-appended` client event per chunk.

| Chunks (64 events each) | Events | Mean | StdDev | Allocated |
|---:|---:|---:|---:|---:|
| 16 | 1,024 | 14.2 ms | 0.7 ms | 4.74 MB |
| 256 | 16,384 | 330.4 ms | 13.2 ms | 74.71 MB |

256 chunks are about the event count of a 20 MB Claude log. Import cost grows linearly: about 20 μs and 4.6 KB per event, with one commit and one client event per chunk instead of one per event.

No measured "before": the old host imported through `ObservedSessionIngestor` in `Laneforge.Host` with one notification per event and a git lookup per scan, which has no comparable entry point outside the old host.
