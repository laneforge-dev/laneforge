# Audit 3: Event merge and batching

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#3).

**Verdict:** mergeEvents plus buildTimeline costs 0.48 ms per event at 10k (🟢); a 64-event burst is coalesced into 4 commits, but at 10k it still takes 610 ms to appear. No time-based batching exists.

**Indicator:** 🔴 Before is 680% of target (`10k loaded burst of 64 events, last event on screen`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/02-live-events.scenario.ts, bench/unit/timeline.measure.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: one live event and a 64-event burst in one SSE chunk; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| 200 loaded burst of 64 events, React commits | 5.00 commits |  |  |  | 5 |
| 200 loaded burst of 64 events, commit total | 17.7 ms |  |  |  | 5 |
| 200 loaded burst of 64 events, last event on screen | 84.0 ms |  |  |  | 5 |
| 10k loaded burst of 64 events, React commits | 5.00 commits |  |  |  | 5 |
| 10k loaded burst of 64 events, commit total | 331 ms |  |  |  | 5 |
| 10k loaded burst of 64 events, last event on screen | 680 ms | 100 ms (proposed) | 680% | 🔴 | 5 |
| mergeEvents, 1 live event into 200, median | 0.000 ms |  |  |  | 1 |
| mergeEvents, 1 live event into 200, p95 | 0.000 ms |  |  |  | 1 |
| one live event (mergeEvents + buildTimeline), 200 loaded, median | 0.005 ms |  |  |  | 1 |
| one live event (mergeEvents + buildTimeline), 200 loaded, p95 | 0.005 ms |  |  |  | 1 |
| mergeEvents, 1 live event into 2000, median | 0.001 ms |  |  |  | 1 |
| mergeEvents, 1 live event into 2000, p95 | 0.002 ms |  |  |  | 1 |
| one live event (mergeEvents + buildTimeline), 2000 loaded, median | 0.046 ms |  |  |  | 1 |
| one live event (mergeEvents + buildTimeline), 2000 loaded, p95 | 0.048 ms |  |  |  | 1 |
| mergeEvents, 1 live event into 10000, median | 0.004 ms |  |  |  | 1 |
| mergeEvents, 1 live event into 10000, p95 | 0.004 ms |  |  |  | 1 |
| one live event (mergeEvents + buildTimeline), 10000 loaded, median | 0.252 ms | 1.00 ms (proposed) | 25% | 🟢 | 1 |
| one live event (mergeEvents + buildTimeline), 10000 loaded, p95 | 0.418 ms |  |  |  | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

Nothing yet: this is the before side.

**Follow-up:** see the audit.
