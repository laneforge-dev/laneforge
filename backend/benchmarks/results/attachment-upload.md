# Attachment upload

**Verdict:** Staging and committing an attachment takes 833 µs for 100 KB, 5.82 ms for 5 MB and 52.5 ms for 50 MB, 5-11% faster than before, and allocates 76-87% less. At most 2% of the target; no user-visible effect.

**Target:** 3.00 s p50, because the largest allowed file is ready within a few seconds of the user picking it.
**Indicator:** 🟢 After is 2% of target (`UploadAndCommit(Size=50MB)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `pre-69`, `UploadAttachmentCommandHandler (via IMediator) -> AttachmentStore.StageAsync, then AttachmentStore.ResolveStagedAsync + CommitAsync` | `69/89-e-settings-attachments` (#89), `UploadAttachmentCommand -> AttachmentStore.StageAsync, then AttachmentStore.CommitAsync in one unit of work` |
| Entry | `bench/baseline`, `AttachmentUploadBenchmarks` | `AttachmentUploadBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: stage + commit of one file with unique content per invocation (100 KB, 5 MB, 50 MB), attachment and blob folders cleared after each iteration; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `UploadAndCommit(Size=100KB)` | 887 μs | 833 μs | -6% ✅ | 342 KB | 43.13 KB | -87% ✅ | <1% | 🟢 | 1 |
| `UploadAndCommit(Size=50MB)` | 55.4 ms | 52.5 ms | -5% ✅ | 181 KB | 43.34 KB | -76% ✅ | 2% | 🟢 | 1 |
| `UploadAndCommit(Size=5MB)` | 6.52 ms | 5.82 ms | -11% ✅ | 181 KB | 43.13 KB | -76% ✅ | <1% | 🟢 | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `UploadAttachmentCommand` stages the file through `AttachmentStore.StageAsync` and commits it with `AttachmentStore.CommitAsync` in one unit of work, without the separate `ResolveStagedAsync` lookup and the mediator pipeline | #89 | feat(app): implement settings, attachments, blobs and media |

**Trade-offs:** none. The time is copying and hashing the file, which both sides do.
