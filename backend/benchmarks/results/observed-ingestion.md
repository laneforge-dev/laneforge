# Observed ingestion

**Verdict:** Importing a 20 MB terminal session takes 273 ms instead of 318 ms (14% faster) and allocates half as much, 14% of the target. Most of the time is reading and applying the 20 MB transcript, which both sides do.

**Target:** 2.00 s p50, because the user waits after clicking import; a 20 MB session is imported within two seconds.
**Indicator:** 🟢 After is 14% of target.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `POST /api/session-imports -> ImportSessionsCommandHandler -> ObservedSessionIngestor.ImportAsync` | `69/86-s-sessions-live` (#86), `POST /api/session-imports -> ImportSessionsHandler -> ObservedIngestion.ImportAsync` |
| Entry | `bench/baseline`, `ObservedIngestionBenchmarks` | `ObservedIngestionBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: first import of one terminal session from `observed/claude-20mb.jsonl` (cwd rewritten to a registered git repository, session id made unique per iteration), sent as in-process HTTP to the running server; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `FirstImport` | 318 ms | 273 ms | -14% ✅ | 305 MB | 160 MB | -48% ✅ | 14% | 🟢 | 1, 2, 3 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | The transcript is read with `ObservedLogFiles` in pooled chunks and parsed from UTF-8 spans (see `agents-observed-read.md`) | #85 | feat(agents): implement Agents module and readiness |
| 2 | `ObservedIngestion.ImportAsync` matches the lane once from the folder, then applies each chunk of up to 64 events in its own unit of work with one cursor write and one `agent.events-appended` client event per chunk, instead of one notification per event | #86 | feat(app): implement sessions, live sessions and hooks |
| 3 | Usage is priced once at write time and stored as `cost_records` in the same unit of work | #88 | feat(app): implement costs, budgets and usage limits |

**Trade-offs:** none. The import still allocates 160 MB for 20 MB of transcript, of which reading the Claude transcript accounts for about 43 MB (see `agents-observed-read.md`); the rest comes from mapping, storing and pricing the events and is not broken down yet.
