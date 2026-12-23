# Audit 6: Large diff in Monaco

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#6).

**Verdict:** Reference after the diff editor speed-up (#131): the 10,000-line diff is decorated 396 ms after the first open and 216 ms after a warm open, 197 ms when opened without a path, 125 ms in the expanded diff; 150 ms host latency adds about 0-70 ms because the first file is fetched while the lane diff loads. The "Opening the diff editor" overlay never showed.

**Indicator:** 🟡 Before is 72% of target (`warm open, diff computed`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/06-large-diff.scenario.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: a 10,000-line TypeScript file with about 600 changed lines, opened from Home with and without a path and in the expanded diff (Shift+Cmd+Enter), with 0 and 150 ms mock host latency per /diff and /file request; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| diff size | 10,000 lines |  |  |  | 5 |
| cold open, editor visible | 252 ms |  |  |  | 5 |
| cold open, diff computed | 396 ms | 1,000 ms (proposed) | 40% | 🟢 | 5 |
| cold open, editor overlay visible | 0.000 ms |  |  |  | 5 |
| cold open, editor overlay frames | 0.000 frames |  |  |  | 5 |
| cold open, JS loaded | 773 KB |  |  |  | 5 |
| cold open, JS files loaded | 2.00 files |  |  |  | 5 |
| warm open, editor visible | 180 ms |  |  |  | 5 |
| warm open, diff computed | 216 ms | 300 ms (proposed) | 72% | 🟡 | 5 |
| warm open, editor overlay visible | 0.000 ms |  |  |  | 5 |
| warm open, editor overlay frames | 0.000 frames |  |  |  | 5 |
| open without path, editor visible | 153 ms |  |  |  | 5 |
| open without path, diff computed | 197 ms |  |  |  | 5 |
| open without path, editor overlay visible | 0.000 ms |  |  |  | 5 |
| open without path, editor overlay frames | 0.000 frames |  |  |  | 5 |
| expanded first open, editor visible | 68.5 ms |  |  |  | 5 |
| expanded first open, diff computed | 125 ms |  |  |  | 5 |
| expanded first open, editor overlay visible | 0.000 ms |  |  |  | 5 |
| expanded first open, editor overlay frames | 0.000 frames |  |  |  | 5 |
| expanded reopen, editor visible | 69.6 ms |  |  |  | 5 |
| expanded reopen, diff computed | 122 ms |  |  |  | 5 |
| expanded reopen, editor overlay visible | 0.000 ms |  |  |  | 5 |
| expanded reopen, editor overlay frames | 0.000 frames |  |  |  | 5 |
| 150 ms host latency, cold open, editor visible | 286 ms |  |  |  | 5 |
| 150 ms host latency, cold open, diff computed | 403 ms |  |  |  | 5 |
| 150 ms host latency, cold open, editor overlay visible | 0.000 ms |  |  |  | 5 |
| 150 ms host latency, cold open, editor overlay frames | 0.000 frames |  |  |  | 5 |
| 150 ms host latency, cold open, JS loaded | 773 KB |  |  |  | 5 |
| 150 ms host latency, cold open, JS files loaded | 2.00 files |  |  |  | 5 |
| 150 ms host latency, warm open, editor visible | 250 ms |  |  |  | 5 |
| 150 ms host latency, warm open, diff computed | 282 ms |  |  |  | 5 |
| 150 ms host latency, warm open, editor overlay visible | 0.000 ms |  |  |  | 5 |
| 150 ms host latency, warm open, editor overlay frames | 0.000 frames |  |  |  | 5 |
| 150 ms host latency, open without path, editor visible | 232 ms |  |  |  | 5 |
| 150 ms host latency, open without path, diff computed | 266 ms |  |  |  | 5 |
| 150 ms host latency, open without path, editor overlay visible | 0.000 ms |  |  |  | 5 |
| 150 ms host latency, open without path, editor overlay frames | 0.000 frames |  |  |  | 5 |
| 150 ms host latency, expanded first open, editor visible | 73.2 ms |  |  |  | 5 |
| 150 ms host latency, expanded first open, diff computed | 133 ms |  |  |  | 5 |
| 150 ms host latency, expanded first open, editor overlay visible | 0.000 ms |  |  |  | 5 |
| 150 ms host latency, expanded first open, editor overlay frames | 0.000 frames |  |  |  | 5 |
| 150 ms host latency, expanded reopen, editor visible | 67.6 ms |  |  |  | 5 |
| 150 ms host latency, expanded reopen, diff computed | 123 ms |  |  |  | 5 |
| 150 ms host latency, expanded reopen, editor overlay visible | 0.000 ms |  |  |  | 5 |
| 150 ms host latency, expanded reopen, editor overlay frames | 0.000 frames |  |  |  | 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

The values in the table were measured while Home still opened the first lane in its panel by itself. Since #170 the scenario starts with the panel closed, so compare new values only with a new before side.

The Before column is the reference for #131, measured after the UI redesign and the diff editor speed-up: 4dbf28d7 (preload the diff editors, skip Suspense once loaded), 382bb28d (fetch the first file while the lane diff loads), 47085750 (keep the Monaco worker alive). The audit's first numbers (cockpit at 8783db0: 499 ms cold, 166 ms warm) are in the git history of this file.

- **Cold open** is the first diff in the session. Monaco itself is preloaded when the app is idle, so the 773 KB loaded on open are the TypeScript language chunk and the editor worker.
- **Open without path** is how Home and the lane menu open the diff (`?view=diff`); the first changed file, the large one, is selected.
- **Expanded** opens the full-screen diff with Shift+Cmd+Enter from the open lane diff.
- **150 ms host latency** delays every `/diff` and `/file` response of the mock host (`MockHost.setDiffLatency`); each latency case runs in a fresh page.
- **Editor overlay** is how long "Opening the diff editor…" was painted (frames counted per animation frame); 0 frames means it never showed.
- Not measured: the first open in the Vite dev server (98bc7c21 warms the modules there); the harness runs only against the profiling build.

**Follow-up:** none; every case is within its proposed target.
