# Audit 5: Long Markdown message

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#5).

**Verdict:** A 196 KB message opens in 162 ms but is re-parsed on every later event (commit p95 72 ms).

**Indicator:** 🔴 Before is 450% of target (`later events commit p95`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/05-long-markdown.scenario.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: one 196 KB Markdown message, then 30 small events; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| message size | 196 KB |  |  |  | 5 |
| open session to message visible | 244 ms | 300 ms (issue) | 81% | 🟡 | 5 |
| open, largest commit | 91.0 ms |  |  |  | 5 |
| later events event to screen p50 | 124 ms |  |  |  | 5 |
| later events event to screen p95 | 134 ms |  |  |  | 5 |
| later events events not seen | 0.000 events |  |  |  | 5 |
| later events React commits | 60.0 commits |  |  |  | 5 |
| later events commit p50 | 0.100 ms |  |  |  | 5 |
| later events commit p95 | 72.0 ms | 16.0 ms (proposed) | 450% | 🔴 | 5 |
| later events commit total | 2,015 ms |  |  |  | 5 |
| later events frame p95 | 66.6 ms |  |  |  | 5 |
| later events long tasks | 30.0 tasks |  |  |  | 5 |
| per 10 events, Markdown self time | 1,329 ms |  |  |  | 5 |
| per 10 events, Markdown renders | 810 renders |  |  |  | 5 |
| per 10 events, Tooltip self time | 14.6 ms |  |  |  | 2 |
| per 10 events, Tooltip renders | 2,980 renders |  |  |  | 2 |
| per 10 events, Primitive.button.Slot self time | 12.2 ms |  |  |  | 1 |
| per 10 events, Primitive.button.Slot renders | 3,460 renders |  |  |  | 1 |
| per 10 events, Anonymous self time | 12.4 ms |  |  |  | 5 |
| per 10 events, Anonymous renders | 1,100 renders |  |  |  | 5 |
| per 10 events, Primitive.div.Slot self time | 9.20 ms |  |  |  | 2 |
| per 10 events, Primitive.div.Slot renders | 3,380 renders |  |  |  | 2 |
| per 10 events, TooltipTrigger self time | 9.60 ms |  |  |  | 3 |
| per 10 events, TooltipTrigger renders | 3,000 renders |  |  |  | 3 |
| per 10 events, Button self time | 11.0 ms |  |  |  | 2 |
| per 10 events, Button renders | 980 renders |  |  |  | 2 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

The values in the table were measured while Home still opened the first lane in its panel by itself. Since #170 the scenario starts with the panel closed, so compare new values only with a new before side.

Nothing yet: this is the before side.

**Follow-up:** see the audit.
