# Media registration

**Verdict:** Registering media for one event takes 601 µs (as before) and for a burst of 64 events 19.8 ms instead of 132 ms (85% faster), with 58-98% less allocation. Both cases are over target (120% and 248%); a burst of 64 screenshots can delay streaming by about one frame.

**Target:** 8.00 ms p50, because a 64-event burst with media stays within half a frame, so streaming never stutters.
**Indicator:** 🔴 After is 248% of target (`RegisterMedia(Events=64)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `SessionMediaRegistry.RegisterAsync per event (prepare + register + SaveChangesAsync per event)` | `69/89-e-settings-attachments` (#89), `SessionMediaRegistry.PrepareAsync per event, then BeginAsync + SessionMediaBatch.Register per event + Complete in one unit of work` |
| Entry | `bench/baseline`, `MediaRegistrationBenchmarks` | `MediaRegistrationBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: events with one 100 KB PNG each (unique content per invocation), registered for one running session, blob folder cleared after each iteration; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `RegisterMedia(Events=1)` | 626 μs | 601 μs | -4% ➖ | 237 KB | 99.05 KB | -58% ✅ | 120% | 🔴 | 1 |
| `RegisterMedia(Events=64)` | 132 ms | 19.8 ms | -85% ✅ | 101 MB | 1.90 MB | -98% ✅ | 248% | 🔴 | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `SessionMediaRegistry.PrepareAsync` writes the blobs per event, then `BeginAsync` loads the session's media rows once and `SessionMediaBatch.Register` adds every event in one unit of work with one commit, instead of `RegisterAsync` with prepare, register and `SaveChangesAsync` per event | #89 | feat(app): implement settings, attachments, blobs and media |

**Trade-offs:** Both cases are 🔴. About 300 µs per event remain, which is the work for each new 100 KB image: SHA-256 in `BlobKeys.Compute`, a second SHA-256 while `FileSystemBlobStore.PutAsync` writes a temporary file, then the rename into the shard folder. Not profiled yet. Possible fixes: hash once and pass the key to the blob store, or store the blobs before the applier batch so the batch only inserts rows. No follow-up issue opened, per the rule in `targets.md`.
