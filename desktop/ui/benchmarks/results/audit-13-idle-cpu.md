# Audit 13: Idle CPU

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#13).

**Verdict:** Idle main-thread load is 0.10% on the cockpit and 0.83% with a running session open (one commit per second).

**Indicator:** 🔴 Before is 205% of target (`running session open, no output, main thread busy`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/13-idle-cpu.scenario.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: 60 s without output, on Home (named cockpit in case names) and with a running session open; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| cockpit, 10 running agents, no output, main thread busy | 0.711 % | 1.00 % (issue) | 71% | 🟡 | 5 |
| cockpit, 10 running agents, no output, React commits per minute | 15.0 commits |  |  |  | 5 |
| running session open, no output, main thread busy | 2.05 % | 1.00 % (issue) | 205% | 🔴 | 5 |
| running session open, no output, React commits per minute | 92.0 commits |  |  |  | 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

The values in the table were measured while Home still opened the first lane in its panel by itself. Since #170 the scenario starts with the panel closed, so compare new values only with a new before side.

Nothing yet: this is the before side.

**Follow-up:** see the audit.
