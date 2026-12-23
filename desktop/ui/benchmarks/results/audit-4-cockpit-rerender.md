# Audit 4: Home re-render on agent output

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#4).

**Verdict:** The cockpit stays within its targets (commit p95 4.9 ms) but re-renders all 30 cards for every event; chatTail scales with events per card (0.71 ms at 2,000).

**Indicator:** 🟡 Before is 69% of target (`10 agents streaming event to screen p95`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/04-cockpit.scenario.ts, bench/unit/timeline.measure.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: Home (named cockpit in case names) with 10 running agents (300 events each), 100 events round robin at 10/s; event to screen counts the events of the lane open in the Home panel; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| 10 agents streaming event to screen p50 | 61.0 ms |  |  |  | 5 |
| 10 agents streaming event to screen p95 | 69.0 ms | 100 ms (issue) | 69% | 🟡 | 5 |
| 10 agents streaming events not seen | 0.000 events |  |  |  | 5 |
| 10 agents streaming React commits | 10.0 commits |  |  |  | 5 |
| 10 agents streaming commit p50 | 3.40 ms |  |  |  | 5 |
| 10 agents streaming commit p95 | 4.80 ms | 16.0 ms (proposed) | 30% | 🟢 | 5 |
| 10 agents streaming commit total | 31.7 ms |  |  |  | 5 |
| 10 agents streaming frame p95 | 16.7 ms |  |  |  | 5 |
| 10 agents streaming long tasks | 0.000 tasks |  |  |  | 5 |
| per 20 events, Toaster self time | 1.60 ms |  |  |  | 4 |
| per 20 events, Toaster renders | 2.00 renders |  |  |  | 4 |
| per 20 events, LanePanel self time | 3.00 ms |  |  |  | 4 |
| per 20 events, LanePanel renders | 2.00 renders |  |  |  | 4 |
| per 20 events, Tooltip self time | 1.10 ms |  |  |  | 4 |
| per 20 events, Tooltip renders | 312 renders |  |  |  | 4 |
| per 20 events, TooltipTrigger self time | 1.00 ms |  |  |  | 2 |
| per 20 events, TooltipTrigger renders | 312 renders |  |  |  | 2 |
| per 20 events, Primitive.div.Slot self time | 0.900 ms |  |  |  | 3 |
| per 20 events, Primitive.div.Slot renders | 294 renders |  |  |  | 3 |
| per 20 events, SessionChat self time | 0.800 ms |  |  |  | 3 |
| per 20 events, SessionChat renders | 2.00 renders |  |  |  | 3 |
| per 20 events, Popper self time | 1.80 ms |  |  |  | 1 |
| per 20 events, Popper renders | 290 renders |  |  |  | 1 |
| per 20 events, Primitive.button.Slot self time | 0.800 ms |  |  |  | 2 |
| per 20 events, Primitive.button.Slot renders | 290 renders |  |  |  | 2 |
| per 20 events, Presence self time | 0.700 ms |  |  |  | 4 |
| per 20 events, Presence renders | 288 renders |  |  |  | 4 |
| per 20 events, Anonymous self time | 0.600 ms |  |  |  | 2 |
| per 20 events, Anonymous renders | 96.0 renders |  |  |  | 2 |
| per 20 events, PopperAnchor self time | 1.00 ms |  |  |  | 1 |
| per 20 events, PopperAnchor renders | 290 renders |  |  |  | 1 |
| chatTail per lane card, 400 events, median | 0.059 ms |  |  |  | 1 |
| chatTail per lane card, 400 events, p95 | 0.068 ms |  |  |  | 1 |
| chatTail per lane card, 2000 events, median | 0.059 ms | 0.500 ms (proposed) | 12% | 🟢 | 1 |
| chatTail per lane card, 2000 events, p95 | 0.061 ms |  |  |  | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

Nothing yet: this is the before side.

**Follow-up:** see the audit.
