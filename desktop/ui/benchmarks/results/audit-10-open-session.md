# Audit 10: Open a session

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#10).

**Verdict:** An older session opens in 77 ms (🟢); a recent session with 300 cached events takes 107 ms (🔴 by 7 ms).

**Indicator:** 🔴 Before is 168% of target (`recent session (events in memory from the cockpit)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/10-open-session.scenario.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: recent session (300 events, loaded by the Home panel, named cockpit in case names) and older session (2,000 events, first page of 200); fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| recent session (events in memory from the cockpit) | 168 ms | 100 ms (issue) | 168% | 🔴 | 5 |
| older session (first open, 200 of 2,000 events) | 166 ms | 300 ms (issue) | 55% | 🟡 | 5 |
| older session, second open | 109 ms |  |  |  | 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

The values in the table were measured while Home still opened the first lane in its panel by itself. Since #170 the scenario starts with the panel closed, so compare new values only with a new before side.

Nothing yet: this is the before side.

**Follow-up:** see the audit.
