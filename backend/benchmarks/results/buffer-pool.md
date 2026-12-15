# Buffer pool

**Verdict:** Renting a pooled buffer, copying 64 KiB into it and returning it takes 0.6 µs and allocates only the 40 B handle; the 64 KiB itself is reused. Within target, dominated by the memory copy.

**Target:** 1.00 μs p50, because renting, filling and returning a buffer runs per output line; it must be negligible.
**Indicator:** 🟡 After is 60% of target.

| | Current |
|---|---|
| Code | `69/73-f3-common-building-blocks` (#73), `BufferPool.Rent + PooledBuffer.Append` |
| Entry | `BufferPoolBenchmarks` |
| Before | none, new in #73 |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one 64 KiB copy into a rented buffer per operation; generator seed 69.

| Case | Time | Alloc | Target share | | Ref |
|---|---:|---:|---:|:-:|:-:|
| `RentAppendDispose` | 603 ns | 40 B | 60% | 🟡 | 1 |

🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | New `IBufferPool`/`BufferPool` with a disposable `PooledBuffer<T>` that rents from the shared array pool and tracks outstanding buffers in a metric | #73 | feat(common): add shared building blocks |

**Follow-up:** none; the copy of 64 KiB is the floor. A pooled handle object (40 B) could become a struct if allocation counts ever matter on this path.
