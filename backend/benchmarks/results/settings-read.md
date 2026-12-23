# Settings read

**Verdict:** Reading the settings takes 325 ns instead of 8.01 µs (96% faster) and allocates 91% less, under 1% of the target. No user-visible effect.

**Target:** 100 μs p50, because settings are read on every settings page load, agent start, continue and cost report; the read must be negligible next to the request it serves.
**Indicator:** 🟢 After is <1% of target.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `GetSettingsQueryHandler (via IMediator) -> SettingsService.GetAsync, settings rows in SQLite` | `69/89-e-settings-attachments` (#89), `GetSettingsQuery -> GetSettingsHandler -> SettingsViews.ToContractAsync` |
| Entry | `bench/baseline`, `SettingsReadBenchmarks` | `SettingsReadBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: GetSettings with stored `general` and `agents` groups, 2 known agents, preferred agent set; generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `GetSettings` | 8.01 μs | 325 ns | -96% ✅ | 16.93 KB | 1.48 KB | -91% ✅ | <1% | 🟢 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `ISettings<T>.Current` keeps the general and agent settings in memory; a read no longer queries the settings rows in SQLite through `SettingsService.GetAsync` | #89 | feat(app): implement settings, attachments, blobs and media |
| 2 | `SettingsViews.ToContractAsync` builds the contract with the generated `Mapper` | #89 | refactor(app): map through one partial Mapper class |

**Trade-offs:** none.
