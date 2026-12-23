# Audit 1: Timeline DOM growth

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#1).

**Verdict:** The timeline grows by about 30 DOM nodes and 15 KB of heap per event (299,944 nodes and 163 MB at 10,000 events) and each older page gets slower (1.8 s at the end). Scrolling static content holds 60 fps in Chromium.

**Indicator:** 🔴 Before is 1475% of target (`10k DOM nodes`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/01-timeline-dom.scenario.ts, bench/unit/timeline.measure.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: one session with 10,000 events, older pages loaded by scrolling up; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| 200 loaded events | 200 events |  |  |  | 5 |
| 200 DOM elements | 4,062 elements |  |  |  | 5 |
| 200 DOM nodes | 6,911 nodes |  |  |  | 5 |
| 200 JS heap | 26.3 MB |  |  |  | 5 |
| 200 scroll frame p50 | 16.7 ms |  |  |  | 5 |
| 200 scroll frame p95 | 16.8 ms |  |  |  | 5 |
| 200 scroll frame max | 16.8 ms |  |  |  | 5 |
| 200 scroll dropped frames (over 25 ms) | 0.000 % |  |  |  | 5 |
| 200 scroll long tasks | 0.000 tasks |  |  |  | 5 |
| 2k loaded events | 2,000 events |  |  |  | 5 |
| 2k DOM elements | 33,762 elements |  |  |  | 5 |
| 2k DOM nodes | 59,835 nodes |  |  |  | 5 |
| 2k JS heap | 59.2 MB |  |  |  | 5 |
| 2k scroll frame p50 | 16.7 ms |  |  |  | 5 |
| 2k scroll frame p95 | 16.7 ms |  |  |  | 5 |
| 2k scroll frame max | 16.8 ms |  |  |  | 5 |
| 2k scroll dropped frames (over 25 ms) | 0.000 % |  |  |  | 5 |
| 2k scroll long tasks | 0.000 tasks |  |  |  | 5 |
| 10k loaded events | 10,000 events |  |  |  | 5 |
| 10k DOM elements | 165,762 elements |  |  |  | 5 |
| 10k DOM nodes | 295,038 nodes | 20,000 nodes (proposed) | 1475% | 🔴 | 5 |
| 10k JS heap | 199 MB |  |  |  | 5 |
| 10k scroll frame p50 | 16.7 ms |  |  |  | 5 |
| 10k scroll frame p95 | 16.8 ms | 16.0 ms (issue) | 105% | 🔴 | 5 |
| 10k scroll frame max | 683 ms |  |  |  | 5 |
| 10k scroll dropped frames (over 25 ms) | 3.34 % |  |  |  | 5 |
| 10k scroll long tasks | 8.00 tasks |  |  |  | 5 |
| older page load, first 9 pages median | 150 ms |  |  |  | 5 |
| older page load, last 10 pages median | 812 ms | 300 ms (proposed) | 271% | 🔴 | 5 |
| older page: mergeEvents + buildTimeline, 200 loaded, median | 0.018 ms |  |  |  | 1 |
| older page: mergeEvents + buildTimeline, 200 loaded, p95 | 0.019 ms |  |  |  | 1 |
| older page: mergeEvents + buildTimeline, 2000 loaded, median | 0.108 ms |  |  |  | 1 |
| older page: mergeEvents + buildTimeline, 2000 loaded, p95 | 0.117 ms |  |  |  | 1 |
| older page: mergeEvents + buildTimeline, 10000 loaded, median | 0.573 ms |  |  |  | 1 |
| older page: mergeEvents + buildTimeline, 10000 loaded, p95 | 0.753 ms |  |  |  | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

Nothing yet: this is the before side.

**Follow-up:** see the audit.
