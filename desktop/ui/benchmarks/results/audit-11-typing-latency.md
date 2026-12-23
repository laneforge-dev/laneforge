# Audit 11: Key press to visible letter

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#11).

**Verdict:** Typing stays at 32–40 ms p95 unless the open 10k session streams, then every key waits 672 ms (p95) behind the timeline commit.

**Indicator:** 🟡 Before is 96% of target (`10k loaded, 9 other agents streaming 20 events/s, key to paint p95`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/scenarios/11-typing.scenario.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: 40 key presses at 80 ms in the composer, with and without streaming output; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| 200 loaded, idle, key to paint p50 | 24.0 ms |  |  |  | 5 |
| 200 loaded, idle, key to paint p95 | 32.0 ms |  |  |  | 5 |
| 200 loaded, idle, key to paint max | 48.0 ms |  |  |  | 5 |
| 200 loaded, 9 other agents streaming 20 events/s, key to paint p50 | 24.0 ms |  |  |  | 5 |
| 200 loaded, 9 other agents streaming 20 events/s, key to paint p95 | 32.0 ms |  |  |  | 5 |
| 200 loaded, 9 other agents streaming 20 events/s, key to paint max | 32.0 ms |  |  |  | 5 |
| 200 loaded, own agent streaming 20 events/s, key to paint p50 | 32.0 ms |  |  |  | 5 |
| 200 loaded, own agent streaming 20 events/s, key to paint p95 | 40.0 ms | 50.0 ms (issue) | 80% | 🟡 | 5 |
| 200 loaded, own agent streaming 20 events/s, key to paint max | 40.0 ms |  |  |  | 5 |
| 10k loaded, idle, key to paint p50 | 40.0 ms |  |  |  | 5 |
| 10k loaded, idle, key to paint p95 | 48.0 ms |  |  |  | 5 |
| 10k loaded, idle, key to paint max | 48.0 ms |  |  |  | 5 |
| 10k loaded, 9 other agents streaming 20 events/s, key to paint p50 | 40.0 ms |  |  |  | 5 |
| 10k loaded, 9 other agents streaming 20 events/s, key to paint p95 | 48.0 ms | 50.0 ms (issue) | 96% | 🟡 | 5 |
| 10k loaded, 9 other agents streaming 20 events/s, key to paint max | 48.0 ms |  |  |  | 5 |
| 10k loaded, own agent streaming 20 events/s, key to paint p50 | 32.0 ms |  |  |  | 5 |
| 10k loaded, own agent streaming 20 events/s, key to paint p95 | 48.0 ms | 50.0 ms (issue) | 96% | 🟡 | 5 |
| 10k loaded, own agent streaming 20 events/s, key to paint max | 48.0 ms |  |  |  | 5 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

Nothing yet: this is the before side.

**Follow-up:** see the audit.
