# Audit 8: Bundle size

Measured for the UI performance audit of #123. Findings: [ui-performance-audit.md](../ui-performance-audit.md#8).

**Verdict:** The initial script is 958 KB raw (287 KB gzip), 192% of the 500 KB target; there is no route splitting.

**Indicator:** 🔴 Before is 142% of target (`main script (initial JS), raw`, the highest share).

| | Before | After |
|---|---|---|
| Code | `69/131-p5-pages at 9a629ec8` | not measured yet |
| Entry | `bench/bundle-size.ts` | same |

Machine: Apple M5, darwin 27.2.0, Node v26.13.0, Playwright Chromium (new headless).
Input: production build of desktop/ui; fixtures from `bench/fixtures/world.ts`, seed 123. Value per case: median over runs.

| Case | Before | Target | Target share | | Runs |
|---|---:|---:|---:|:-:|---:|
| main script (initial JS), raw | 712 KB | 500 KB (issue) | 142% | 🔴 | 1 |
| main script (initial JS), gzip | 219 KB |  |  |  | 1 |
| all JS, raw | 12,541 KB |  |  |  | 1 |
| JS files | 305 files |  |  |  | 1 |
| CSS, raw | 210 KB |  |  |  | 1 |
| chunk assets/monacoSyntax.js, raw | 2,641 KB |  |  |  | 1 |
| chunk assets/emacs-lisp.js, raw | 771 KB |  |  |  | 1 |
| chunk assets/cpp.js, raw | 767 KB |  |  |  | 1 |
| chunk assets/index.js, raw | 298 KB |  |  |  | 1 |
| chunk assets/editor.worker.js, raw | 297 KB |  |  |  | 1 |
| chunk assets/wolfram.js, raw | 256 KB |  |  |  | 1 |
| chunk assets/RepositoriesRoute.js, raw | 256 KB |  |  |  | 1 |
| chunk assets/i18n.js, raw | 229 KB |  |  |  | 1 |

✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target

## What changed

After (#129): initial JS 515 KB raw / 163 KB gzip. Before: 958 KB at 6c0b28c, 1,101 KB after the i18n foundation of #127. The 500 KB target is missed by 3%. All route views (cockpit included), the four app dialogs and the command menu are lazy chunks, and `@tauri-apps/plugin-notification` loads on the first notification. Remaining weight: react-dom, i18next with ICU, sonner and tooltip positioning.

**Follow-up:** see the audit.
