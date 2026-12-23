# Audit 2: Live event render cost

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#2).

**Verdict:** One live event at 10,000 loaded events costs a 424 ms commit and reaches the screen after 1.1 s (p95); the cost is re-rendering every row (Markdown re-parse, per-row toLocaleTimeString), not buildTimeline (0.17 ms).

**Indicator:** 🔴 Before is 2082% of target (`10k loaded commit p95`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/02-live-events.scenario.ts, bench/unit/timeline.measure.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: 100 text events at 10/s into the open session, 200 and 10,000 events loaded; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| 200 loaded event to screen p50 | 78.0 ms |  |  |  | 5 |
| 200 loaded event to screen p95 | 81.0 ms | 100 ms (issue) | 81% | 🟡 | 5 |
| 200 loaded events not seen | 0.000 events |  |  |  | 5 |
| 200 loaded React commits | 211 commits |  |  |  | 5 |
| 200 loaded commit p50 | 0.100 ms |  |  |  | 5 |
| 200 loaded commit p95 | 16.3 ms |  |  |  | 5 |
| 200 loaded commit total | 1,434 ms |  |  |  | 5 |
| 200 loaded frame p95 | 16.7 ms |  |  |  | 5 |
| 200 loaded long tasks | 0.000 tasks |  |  |  | 5 |
| 10k loaded event to screen p50 | 948 ms |  |  |  | 5 |
| 10k loaded event to screen p95 | 1,254 ms | 100 ms (issue) | 1254% | 🔴 | 5 |
| 10k loaded events not seen | 0.000 events |  |  |  | 5 |
| 10k loaded React commits | 43.0 commits |  |  |  | 5 |
| 10k loaded commit p50 | 0.100 ms |  |  |  | 5 |
| 10k loaded commit p95 | 333 ms | 16.0 ms (proposed) | 2082% | 🔴 | 5 |
| 10k loaded commit total | 5,175 ms |  |  |  | 5 |
| 10k loaded frame p95 | 633 ms |  |  |  | 5 |
| 10k loaded long tasks | 21.0 tasks |  |  |  | 5 |
| 10k loaded, per 20 events, Markdown self time | 2,254 ms |  |  |  | 5 |
| 10k loaded, per 20 events, Markdown renders | 25,292 renders |  |  |  | 5 |
| 10k loaded, per 20 events, Anonymous self time | 239 ms |  |  |  | 5 |
| 10k loaded, per 20 events, Anonymous renders | 97,427 renders |  |  |  | 5 |
| 10k loaded, per 20 events, TurnSummary self time | 58.4 ms |  |  |  | 3 |
| 10k loaded, per 20 events, TurnSummary renders | 10,780 renders |  |  |  | 3 |
| 10k loaded, per 20 events, TimelineList self time | 51.9 ms |  |  |  | 3 |
| 10k loaded, per 20 events, TimelineList renders | 4.00 renders |  |  |  | 3 |
| 10k loaded, per 20 events, Button self time | 56.7 ms |  |  |  | 5 |
| 10k loaded, per 20 events, Button renders | 65,098 renders |  |  |  | 5 |
| 10k loaded, per 20 events, Tooltip self time | 55.2 ms |  |  |  | 4 |
| 10k loaded, per 20 events, Tooltip renders | 23,177 renders |  |  |  | 4 |
| 10k loaded, per 20 events, SyntaxText self time | 60.6 ms |  |  |  | 4 |
| 10k loaded, per 20 events, SyntaxText renders | 75,460 renders |  |  |  | 4 |
| 10k loaded, per 20 events, Toaster self time | 52.8 ms |  |  |  | 1 |
| 10k loaded, per 20 events, Toaster renders | 11.0 renders |  |  |  | 1 |
| buildTimeline over 200 events, median | 0.004 ms |  |  |  | 1 |
| buildTimeline over 200 events, p95 | 0.005 ms |  |  |  | 1 |
| buildTimeline over 2000 events, median | 0.045 ms |  |  |  | 1 |
| buildTimeline over 2000 events, p95 | 0.048 ms |  |  |  | 1 |
| buildTimeline over 10000 events, median | 0.247 ms |  |  |  | 1 |
| buildTimeline over 10000 events, p95 | 0.271 ms |  |  |  | 1 |
| TimelineList row clocks, toLocaleTimeString per row, 200 events, median | 3.20 ms |  |  |  | 1 |
| TimelineList row clocks, toLocaleTimeString per row, 200 events, p95 | 3.28 ms |  |  |  | 1 |
| TimelineList row clocks, cached Intl.DateTimeFormat, 200 events, median | 0.082 ms |  |  |  | 1 |
| TimelineList row clocks, cached Intl.DateTimeFormat, 200 events, p95 | 0.085 ms |  |  |  | 1 |
| TimelineList row clocks, toLocaleTimeString per row, 2000 events, median | 31.8 ms |  |  |  | 1 |
| TimelineList row clocks, toLocaleTimeString per row, 2000 events, p95 | 33.2 ms |  |  |  | 1 |
| TimelineList row clocks, cached Intl.DateTimeFormat, 2000 events, median | 0.825 ms |  |  |  | 1 |
| TimelineList row clocks, cached Intl.DateTimeFormat, 2000 events, p95 | 0.874 ms |  |  |  | 1 |
| TimelineList row clocks, toLocaleTimeString per row, 10000 events, median | 160 ms |  |  |  | 1 |
| TimelineList row clocks, toLocaleTimeString per row, 10000 events, p95 | 659 ms |  |  |  | 1 |
| TimelineList row clocks, cached Intl.DateTimeFormat, 10000 events, median | 4.16 ms |  |  |  | 1 |
| TimelineList row clocks, cached Intl.DateTimeFormat, 10000 events, p95 | 4.30 ms |  |  |  | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

Nothing yet: this is the before side.

**Follow-up:** see the audit.
