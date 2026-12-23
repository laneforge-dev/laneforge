# Audit 9: App start

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#9).

**Verdict:** The app is usable 300 ms after navigation start (🟢).

**Indicator:** 🟢 Before is 44% of target (`navigation start to cockpit with lane cards`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/09-app-start.scenario.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: 5 repositories, 30 lanes, 10 running agents, 61 sessions; usable means Home (named cockpit in case names) shows its lane rows and the panel chat; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| navigation start to cockpit with lane cards | 436 ms | 1,000 ms (issue) | 44% | 🟢 | 5 |
| first contentful paint | 84.0 ms |  |  |  | 5 |
| DOM content loaded | 34.3 ms |  |  |  | 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

The values in the table were measured while Home still opened the first lane in its panel by itself. Since #170 the scenario starts with the panel closed, so compare new values only with a new before side.

Nothing yet: this is the before side.

**Follow-up:** see the audit.
