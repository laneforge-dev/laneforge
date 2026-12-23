# Client event stream

**Verdict:** Without an open window, publishing is now free (4 ns, no allocation). With one or three windows open, one event costs 90–150 ns: up to 41% slower than before, because every event also goes into the replay ring. That is about 1% of the target and invisible next to the event itself.

**Target:** 10.0 μs p50, because one event fan-out runs for every agent event; it must be negligible next to the event itself.
**Indicator:** 🟢 After is 1% of target (`Publish(Subscribers=3)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `event handler JsonSerializer.Serialize to string + ServerEventBroadcaster.Publish + subscription drain` | `69/93-f5-app-server-foundation` (#93), `ClientEventStream.Publish + subscriber drain` |
| Entry | `bench/baseline`, `ClientEventStreamBenchmarks` | `ClientEventStreamBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one `ready` client event published and drained by every subscriber; `Burst64` publishes 64 events per drain and reports the time per event; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `Publish(Subscribers=0)` | 51.2 ns | 4.21 ns | -92% ✅ | 112 B | 0 B | -100% ✅ | <1% | 🟢 | 1 |
| `Burst64(Subscribers=0)` | 48.2 ns | 4.44 ns | -91% ✅ | 112 B | 0 B | -100% ✅ | <1% | 🟢 | 1 |
| `Publish(Subscribers=1)` | 74.3 ns | 105 ns | +41% ❌ | 112 B | 152 B | +36% ❌ | 1% | 🟢 | 2, 3 |
| `Burst64(Subscribers=1)` | 67.3 ns | 87.4 ns | +30% ❌ | 112 B | 152 B | +36% ❌ | <1% | 🟢 | 2, 3 |
| `Publish(Subscribers=3)` | 165 ns | 148 ns | -11% ✅ | 112 B | 152 B | +36% ❌ | 1% | 🟢 | 2, 3 |
| `Burst64(Subscribers=3)` | 85.1 ns | 115 ns | +35% ❌ | 112 B | 152 B | +36% ❌ | <1% | 🟢 | 2, 3 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `ClientEventStream` skips serialization entirely when nobody is subscribed | #93 | refactor: add App and Server foundation |
| 2 | Each event is serialized once to UTF-8 bytes shared by all subscribers instead of a string per publish | #93 | refactor: add App and Server foundation |
| 3 | Every event is also written to a replay ring with a sequence number, so a reconnecting window resumes or resyncs instead of missing events | #93 | refactor: add App and Server foundation |

**Trade-offs:** with subscribers, publishing is mostly 30–41% slower (a single publish to three windows is 11% faster) and allocates 40 B more per event (152 B instead of 112 B) for the replay ring; this buys lossless reconnects. Absolute cost stays below 150 ns, about 1% of the target.
