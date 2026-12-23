# Audit 7: Shiki highlighting in tool cards

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#7).

**Verdict:** First highlighted token after 260 ms (🟡); highlighting is lazy, but every Shiki grammar is emitted as a chunk.

**Indicator:** 🟡 Before is 96% of target (`cold, first highlighted token`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/07-syntax-highlight.scenario.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: a session with 200 events (20 Edit cards open by default); fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| cold, timeline rows visible | 214 ms |  |  |  | 5 |
| cold, first highlighted token | 287 ms | 300 ms (proposed) | 96% | 🟡 | 5 |
| cold, JS loaded for highlighting | 187 KB |  |  |  | 5 |
| cold, JS files loaded for highlighting | 1.00 files |  |  |  | 5 |
| highlighted token spans in 200 events | 780 spans |  |  |  | 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

The values in the table were measured while Home still opened the first lane in its panel by itself. Since #170 the scenario starts with the panel closed, and it opens the Edit cards itself, which were open by default before. Compare new values only with a new before side.

Nothing yet: this is the before side.

**Follow-up:** see the audit.
