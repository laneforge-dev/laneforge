# Audit 12: Open the command menu

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#12).

**Verdict:** The command menu opens in 52 ms on the cockpit and 104 ms with a long session open (🔴 by 4 ms).

**Indicator:** 🟡 Before is 68% of target (`long session open, key to menu visible (median of 5)`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/12-command-menu.scenario.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: Cmd+K five times, Home (named cockpit in case names) and a long session; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| cockpit, key to menu visible (median of 5) | 45.2 ms | 100 ms (issue) | 45% | 🟢 | 5 |
| cockpit, first open | 45.2 ms |  |  |  | 5 |
| long session open, key to menu visible (median of 5) | 67.7 ms | 100 ms (issue) | 68% | 🟡 | 5 |
| long session open, first open | 81.8 ms |  |  |  | 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

The values in the table were measured while Home still opened the first lane in its panel by itself. Since #170 the scenario starts with the panel closed, so compare new values only with a new before side.

After (#129): long session open 49.5 ms (before 104 ms at 6c0b28c, 101 ms after #127), cockpit 18.5 ms (before 52 ms). Cause: `App` subscribed to the whole `uiStore`, so opening the menu re-rendered the whole route tree. `App` now selects `sidebarHidden` only, the menu selects `commandMenuOpen`, and its lane list is computed inside the dialog body only while it is open.

**Follow-up:** see the audit.
