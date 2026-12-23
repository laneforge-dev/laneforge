# Audit 14: Refetch on appended events and resync

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#14).

**Verdict:** agent.events-appended costs one small request; a resync refetches every session the cockpit loaded (41 requests, 78 KB).

**Indicator:** no case has a target.

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/14-refetch.scenario.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: one agent.events-appended event; one resync with Home and one open session; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| agent.events-appended for 1 event, requests | 1.00 requests |  |  |  | 5 |
| agent.events-appended for 1 event, response size | 0.412 KB |  |  |  | 5 |
| resync with one open session, requests | 14.0 requests |  |  |  | 5 |
| resync with one open session, response size | 75.6 KB |  |  |  | 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

The values in the table were measured while Home still opened the first lane in its panel by itself. Since #170 the scenario starts with the panel closed, so compare new values only with a new before side.

Nothing yet: this is the before side.

**Follow-up:** see the audit.
