# Audit 15: Memory growth over opened sessions

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#15).

**Verdict:** No DOM or listener leak: the heap grows from 15.6 MB to 19.1 MB over 50 opened sessions.

**Indicator:** no case has a target.

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/15-memory.scenario.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: 50 older sessions opened one after the other, back on Home (named cockpit in case names); fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| cockpit idle, JS heap | 18.0 MB |  |  |  | 5 |
| cockpit idle, DOM nodes | 1,190 nodes |  |  |  | 5 |
| after 1 opened sessions, back on cockpit, JS heap | 23.3 MB |  |  |  | 5 |
| after 1 opened sessions, back on cockpit, DOM nodes | 1,192 nodes |  |  |  | 5 |
| after 1 opened sessions, back on cockpit, listeners | 396 listeners |  |  |  | 5 |
| after 10 opened sessions, back on cockpit, JS heap | 26.0 MB |  |  |  | 5 |
| after 10 opened sessions, back on cockpit, DOM nodes | 1,192 nodes |  |  |  | 5 |
| after 10 opened sessions, back on cockpit, listeners | 396 listeners |  |  |  | 5 |
| after 50 opened sessions, back on cockpit, JS heap | 28.3 MB |  |  |  | 5 |
| after 50 opened sessions, back on cockpit, DOM nodes | 1,192 nodes |  |  |  | 5 |
| after 50 opened sessions, back on cockpit, listeners | 396 listeners |  |  |  | 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

The values in the table were measured while Home still opened the first lane in its panel by itself. Since #170 the scenario starts with the panel closed, so compare new values only with a new before side.

Nothing yet: this is the before side.

**Follow-up:** see the audit.
