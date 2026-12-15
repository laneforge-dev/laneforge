# Model pricing

**Verdict:** Pricing is 15x faster and allocation-free: 5 ns per usage instead of 77 ns and 45 B, because a model name is normalized once instead of on every estimate.

**Target:** 20.0 μs p50, because pricing 10 usage records runs per usage event and per report row; it must be negligible.
**Indicator:** 🟢 After is <1% of target.

| | Before | After |
|---|---|---|
| Code | `pre-69`, `ModelPricing.Estimate (ModelNames.Normalize on every call)` | `69/88-k-costs-budgets` (#88), `ModelPricing.Estimate (per-model-string memo)` |
| Entry | `bench/baseline`, `ModelPricingBenchmarks` | `ModelPricingBenchmarks` |

Machine: Apple M5, macOS 27.2.1, .NET 10.0.15, BenchmarkDotNet 0.15.8, MediumRun, CPU idle check passed.
Input: one usage estimate for each of the 10 model strings in `costs/models.txt` (dated, dotted, bracketed, Bedrock, Vertex, Codex and unknown names); generator seed 69.

| Case | Before | After | Change | Alloc before | Alloc after | Change | Target share | | Ref |
|---|---:|---:|---:|---:|---:|---:|---:|:-:|:-:|
| `Estimate` | 774 ns | 50.4 ns | -93% ✅ | 448 B | 0 B | -100% ✅ | <1% | 🟢 | 1, 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

| Ref | Change | Issue | Commit |
|:-:|---|---|---|
| 1 | `ModelPricing` keeps a per-model-string memo of the resolved price (capped at 256 entries) instead of running the `ModelNames.Normalize` regexes on every estimate | #88 | feat(app): implement costs, budgets and usage limits |
| 2 | Usage is priced once when the event is written, so reports no longer re-price every row (not visible in this benchmark, see `cost-report.md`) | #88 | feat(app): implement costs, budgets and usage limits |

**Trade-offs:** up to 256 cached model strings stay in memory; unknown names beyond the cap are normalized on every call as before.
