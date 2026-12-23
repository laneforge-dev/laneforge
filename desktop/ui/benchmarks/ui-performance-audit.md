# UI performance audit (#123)

Before numbers for the UI rebuild, modelled on the backend audit for #69. Every finding has a measurement, a target where one applies, the cause found in the code and a candidate fix. The candidate fixes are input for the sub-issues #127–#134, not decisions.

| | |
|---|---|
| Code | `main` at 6c0b28c (UI after phase 8, PR #124 and #125) |
| Machine | Apple M5, 24 GB, macOS 27.2.1, Node 26.13, Playwright 1.65.1 Chromium (new headless) |
| Load | 5 repositories, 30 lanes, 10 running agents, 61 sessions; one session with 10,000 events; a 196 KB Markdown message; a 10,000-line diff (`bench/fixtures/world.ts`, seed 123) |
| Method | Profiling production build (`react-dom/profiling`, not minified) against a mock host with real SSE; React commit times from the DevTools hook; frame intervals from `requestAnimationFrame`; input latency from the Event Timing API; DOM, heap and CPU from CDP. Pure functions timed in Node. Every UI case is the median of 5 runs |
| Results | One file per finding in [`results/`](results/), targets in [`targets.md`](targets.md) |

## Reference run for #131

The tables in [`results/`](results/) were re-measured on `69/131-p5-pages` at 9a629ec8 (after the UI redesign and the diff editor speed-up), 5 runs per UI case. They are the new reference; the numbers quoted below and in the `**Verdict:**` lines are from the first audit, except for finding 6. The scenarios now start on Home (`#/home`); case names that say "cockpit" mean Home. Changes in meaning:

- 4: Home shows output only for the lane open in its panel, so event to screen counts that lane's events; all 10 agents still stream.
- 10: the recent session's lane is selected on Home first so its events are in memory.
- 12: the command menu times were measured with `waitForFunction` polling, which added about 500 ms on the redesigned UI; the scenario now times the first frame in the page.
- 14: the resync cases are now named "resync with one open session"; Home no longer loads 30 sessions.

## Re-run

From `desktop/ui`:

- Everything: `rtk pnpm bench` (unit timings, bundle size, UI scenarios, report). UI scenarios take about 8 minutes per pass.
- Five passes as in this audit: `rtk pnpm bench:unit && rtk pnpm bench:bundle && rtk pnpm bench:ui --repeat-each 5 && rtk pnpm bench:report`
- One finding: `rtk pnpm bench:ui bench/scenarios/02-live-events.scenario.ts`
- After numbers: delete `benchmarks/artifacts/` or keep it and set `BENCH_SIDE=after` for the new runs; `bench:report` then writes before, after and change columns. Hand-written `**Verdict:**` and `## What changed` sections are kept.

Requires `rtk pnpm test:e2e:install` once. Raw values land in the git-ignored `benchmarks/artifacts/`.

## Limits of the method

- **Chromium, not WebKit.** The macOS app runs in WKWebView. These numbers are a proxy; relative costs (what dominates a commit) carry over, absolute frame numbers may not. A WebKit pass (`playwright install webkit`, then a `webkit` project in `playwright.bench.config.ts`) is the follow-up before the after numbers.
- **Frame intervals are vsync-locked.** Chromium paces `requestAnimationFrame` at 16.7 ms (60 Hz), so a frame p95 of 16.7 ms means no dropped frame, yet it reads as 104% of the issue's 16 ms target. Dropped frames (over 25 ms) and long tasks are the better signal; the target could be restated as "no frame over 25 ms".
- **Mock host.** Network time is near zero; server-side latency is covered by the backend benchmarks.
- **Profiling build.** About 10% slower than the shipped build; the relative split between components is what matters.

## Summary

| # | Finding | Worst case | Before | Target | | Feeds |
|---|---|---|---:|---:|:-:|---|
| [1](#1) | Timeline keeps every loaded event in the DOM | DOM nodes at 10k events | 299,944 | 20,000 | 🔴 | #134 |
| [2](#2) | Every live event re-renders every timeline row | event to screen p95, 10k loaded | 1,141 ms | 100 ms | 🔴 | #134, #133, #127 |
| [3](#3) | No batching; merge and `buildTimeline` are cheap | 64-event burst on screen, 10k loaded | 610 ms | 100 ms | 🔴 | #130 |
| [4](#4) | Cockpit re-renders all 30 cards per event | commit p95 | 4.9 ms | 16 ms | 🟢 | #130, #131 |
| [5](#5) | Markdown is re-parsed on every render | commit p95 with a 196 KB message | 72 ms | 16 ms | 🔴 | #133 |
| [6](#6) | Monaco: 2.6 MB chunk, fast enough | cold diff of 10,000 lines | 486 ms | 1,000 ms | 🟢 | #132 |
| [7](#7) | Shiki: lazy, but every grammar ships | first highlighted token | 260 ms | 300 ms | 🟡 | #133 |
| [8](#8) | Main script twice the target, no route splitting | initial JS, raw | 958 KB | 500 KB | 🔴 | #129, #130 |
| [9](#9) | App start is fast | start to usable cockpit | 300 ms | 1,000 ms | 🟢 | |
| [10](#10) | Opening a session is fast, recent is borderline | recent session | 107 ms | 100 ms | 🔴 | #133, #134 |
| [11](#11) | Typing blocks behind timeline commits | key to paint p95, 10k loaded, own agent streaming | 672 ms | 50 ms | 🔴 | #134, #130 |
| [12](#12) | Command menu borderline in a long session | key to menu, long session | 104 ms | 100 ms | 🔴 | #129 |
| [13](#13) | Idle CPU under 1%, one commit per second while working | running session open | 0.83 % | 1 % | 🟡 | #133 |
| [14](#14) | Resync refetches every loaded session | requests per resync | 41 | none | | #130 |
| [15](#15) | Memory stays flat over 50 opened sessions | heap after 50 sessions | 19.1 MB | not set | | #130 |

Main conclusions:

1. The felt slowdown is the timeline, and its cost is **React rendering of every row on every change**, not `buildTimeline`. At 10,000 loaded events one live event costs a 424 ms commit (p50); the data work behind it (`mergeEvents` + `buildTimeline`) is 0.48 ms. Virtualization (#134) cuts the row count; memoized rows and a cached time formatter cut the per-row cost; both are needed.
2. The timeline cost leaks into everything on the same thread: typing (finding 11) and the command menu (finding 12) wait behind the commits.
3. Monaco, Shiki, app start, idle CPU and memory are within or close to their targets. They are not reasons to reorder the phases; the bundle size is the exception.

<a id="1"></a>
## 1. Timeline keeps every loaded event in the DOM

`EventStream.tsx` loads older pages of 200 events (`EVENT_PAGE`, `state/actions.ts:20`) when the user scrolls to the top, and `TimelineList.tsx` renders one `<li>` per item with no virtualization. Nothing is ever removed.

| Loaded events | DOM elements | DOM nodes | JS heap | Scroll frame p95 | Dropped frames |
|---:|---:|---:|---:|---:|---:|
| 200 | 3,861 | 6,917 | 15.9 MB | 16.7 ms | 0 % |
| 2,000 | 33,381 | 60,741 | 43.8 MB | 16.7 ms | 0 % |
| 10,000 | 164,581 | 299,944 | 163 MB | 16.7 ms | 0 % |

- DOM and heap grow linearly: about 30 nodes and 15 KB of heap per event.
- Scrolling a **static** 10k timeline does not drop frames in Chromium: scrolling does not invalidate layout. The cost shows as soon as the content changes (finding 2: frame p95 600 ms while one event per 100 ms arrives).
- Loading an older page gets slower with every page: median 236 ms for the first nine pages, 1,828 ms for the last ten (target 300 ms, 🔴). The data work per page is 0.51 ms at 10k (`mergeEvents` + `buildTimeline`); the rest is the full re-render of every row (finding 2) plus the scroll anchor restore.

**Candidate fix (#134):** window the list (render only the rows near the viewport plus overscan); keep the scroll anchor by item key; replace browser find-in-page with an in-app search over the event data; optionally drop pages far outside the viewport from the store. Target: DOM nodes independent of session length (proposed 20,000 at 10k events) and an older page within 300 ms.

Result: [audit-1-timeline-dom.md](results/audit-1-timeline-dom.md).

<a id="2"></a>
## 2. Every live event re-renders every timeline row

One `agent.event` replaces the session's event array (`mergeEvents`), `EventStream` rebuilds all items with `buildTimeline` (new objects for every item), and `TimelineList` re-renders every `TimelineEntry`. Neither `TimelineEntry` nor `MarkdownText` is memoized, so every text row is parsed again by `react-markdown`.

| Loaded events | Event to screen p50 / p95 | Commit p50 / p95 | Frame p95 | Long tasks per 100 events |
|---:|---:|---:|---:|---:|
| 200 | 25 / 29 ms | 16.9 / 20.2 ms | 16.7 ms | 0 |
| 10,000 | 862 / 1,141 ms | 424 / 485 ms | 600 ms | 19 |

At 10k events the 100 events arrive in 19 commits: React coalesces updates because each commit takes longer than the gap between events.

Where a 10k commit goes (React Profiler, 20 events, about 5 commits):

| Component | Self time | Renders |
|---|---:|---:|
| `Markdown` (react-markdown) | 1,310 ms | 13,808 |
| `TimelineList` | 705 ms | 5 |
| anonymous (markdown element renderers) | 114 ms | 53,082 |
| `SyntaxText` | 32 ms | 41,160 |
| `Disclosure` | 12 ms | 17,640 |

- **Markdown:** about 260 ms per commit, re-parsing every text and thinking row.
- **`TimelineList` self time (141 ms per render) is the row clock.** `clock()` calls `toLocaleTimeString("en-GB", …)` per row per render (`TimelineList.tsx:19`), which builds a new `Intl` formatter each time. Measured alone: 8,000 calls cost 144 ms in Node; a cached `Intl.DateTimeFormat` costs 10 ms. This is also one of the hardcoded locales listed for i18n.
- **`buildTimeline` is not the problem:** 0.17 ms for 10,000 events.

**Candidate fixes:** keep item identity stable across events (only the changed tail gets new objects) and memoize `TimelineEntry` and `MarkdownText` by item (#133); one cached date formatter per locale from the i18n locale source (#127); virtualization bounds the rest (#134). Target: event to screen p95 100 ms (issue), commit p95 16 ms (proposed).

Result: [audit-2-live-event-render.md](results/audit-2-live-event-render.md).

<a id="3"></a>
## 3. No event batching; merge and `buildTimeline` are cheap

`serverEventBridge.ts` applies each SSE event at once (`applyAgentEvent` → `mergeEvents` → `agentEventsStore.set`). There is no 50 ms batch as the issue plans.

| Case | 200 loaded | 10,000 loaded |
|---|---:|---:|
| `mergeEvents`, one live event | 0.004 ms | 0.30 ms |
| one live event, `mergeEvents` + `buildTimeline` | 0.007 ms | 0.48 ms (target 1 ms, 🟢) |
| 64-event burst in one SSE chunk: React commits | 4 | 4 |
| 64-event burst: commit total | 34 ms | 435 ms |
| 64-event burst: last event on screen | 50 ms | 610 ms (target 100 ms, 🔴) |

- Events that arrive in one network chunk are already coalesced by React 19's automatic batching (64 events, 4 commits). Events spread over time are not (finding 2: 111 commits for 100 events at 200 loaded).
- `mergeEvents` rebuilds a `Map` and re-sorts the whole array per event (O(n log n)), but at 0.3 ms for 10k it is not worth optimizing on its own; an append fast path is trivial if the store is rewritten anyway.

**Candidate fix (#130):** the planned ~50 ms batch for agent output caps commits at 20/s; it only pays off once a commit is cheap (finding 2). Measure the batch window again after #134.

Result: [audit-3-event-merge-and-batching.md](results/audit-3-event-merge-and-batching.md).

<a id="4"></a>
## 4. Cockpit re-renders all 30 cards per event

`CockpitView.tsx:36` subscribes to the whole `agentEventsStore` (`createStore` has no selectors), so one event in any session re-renders every `LaneCard` and `SessionChat`. Each card with changed events recomputes `chatTail` (a full `buildTimeline` plus a `Map` over all its events, `cockpitLanes.ts:79`).

| Case | Before | Target | |
|---|---:|---:|:-:|
| event to screen p95, 10 agents streaming | 18 ms | 100 ms | 🟢 |
| commit p95 | 4.9 ms | 16 ms | 🟢 |
| renders per event: `LaneCard` / `SessionChat` | 30 / 30 | 1 / 1 | |
| `chatTail` per card, 2,000 events | 0.71 ms | 0.5 ms | 🔴 |

Cheap today because each card holds 400 events, but it scales with lanes × events: 30 cards × 2,000 events would be about 21 ms of `chatTail` per event. The same whole-store pattern is in `RadarView`, `RepositoriesPage`, `useRepositoryLanes`, `useAttentionCount`, `CommandMenu`, `NeedsYouView`, `SessionTarget`, `RunEntries` and `AgentView` (six whole-store subscriptions).

**Candidate fix (#130):** stores with selectors (`useStore(store, selector)` with equality), one slice per session; `chatTail` over the last few events only. Target: one card renders per event.

Result: [audit-4-cockpit-rerender.md](results/audit-4-cockpit-rerender.md).

<a id="5"></a>
## 5. Long Markdown is re-parsed on every render

| Case | Before | Target | |
|---|---:|---:|:-:|
| open a session with a 196 KB message | 162 ms | 300 ms | 🟡 |
| largest commit while opening | 102 ms | | |
| commit p50 / p95 per later event | 67 / 72 ms | 16 ms | 🔴 |
| frame p95 while events arrive | 50 ms | | |

`MarkdownText.tsx` has no `memo` and passes a new `remarkPlugins` array each render, so the 196 KB message is parsed again for every new event (Markdown self time 66 ms per event). Opening is fine; living next to it is not.

**Candidate fix (#133):** memoize the Markdown row by text (falls out of finding 2's stable items); hoist the plugin array.

Result: [audit-5-long-markdown.md](results/audit-5-long-markdown.md).

<a id="6"></a>
## 6. Monaco: 2.6 MB chunk, but fast enough

`MonacoDiff` is already lazy (`DiffEditorPane.tsx:8`).

| Case | Before | Target | |
|---|---:|---:|:-:|
| cold open, editor visible | 422 ms | | |
| cold open, 10,000-line diff computed | 486 ms | 1,000 ms | 🟢 |
| cold open, JS loaded | 6,040 KB in 4 files | | |
| warm open, diff computed | 116 ms | 300 ms | 🟢 |

The issue already decides to remove Monaco. These numbers are the bar for the replacement view: a 10,000-line diff in under 500 ms cold and 120 ms warm, without a 2.6 MB chunk (MonacoDiff 2,643 KB plus the 297 KB editor worker). The only size guard today is the 2 MB file limit; the replacement needs its own line limit or windowing for large files.

Result: [audit-6-large-diff.md](results/audit-6-large-diff.md).

<a id="7"></a>
## 7. Shiki is lazy, but every grammar ships

| Case | Before | Target | |
|---|---:|---:|:-:|
| timeline rows visible | 105 ms | | |
| first highlighted token | 260 ms | 300 ms | 🟡 |
| JS loaded for highlighting (core + TypeScript grammar) | 571 KB in 2 files | | |

Highlighting is lazy (`loadSyntaxTokenizer.ts` imports `syntaxHighlighter` on demand) and loads one grammar per language. But `syntaxHighlighter.ts` imports `bundledLanguages` from `shiki/langs`, so the build emits a chunk for every Shiki grammar: 248 JS files and 11.9 MB of JS in total, including `emacs-lisp` (771 KB), `cpp` (767 KB) and `wolfram` (256 KB). That is app download size, not start time.

**Candidate fix (#133):** an explicit list of grammars the agents actually produce (TS/JS, Python, C#, Rust, Go, shell, JSON, YAML, Markdown, …) with a plain-text fallback.

Result: [audit-7-syntax-highlight.md](results/audit-7-syntax-highlight.md).

<a id="8"></a>
## 8. Main script is twice the target; no route splitting

| Case | Before | Target | |
|---|---:|---:|:-:|
| initial JS (entry + modulepreload), raw | 958 KB | 500 KB | 🔴 |
| initial JS, gzip | 287 KB | | |
| all JS / files | 11,888 KB / 248 | | |
| CSS | 194 KB | | |

`vite.config.ts` has no `manualChunks` and every view is imported statically; the only lazy boundaries are Monaco and Shiki. Costs, Optimization, Limits, Settings, Radar and the dialogs ship in the start chunk. The issue does not say whether 500 KB means raw or gzip; raw is used here.

**Candidate fix (#129, #130):** lazy routes per feature through the new `features/*/index.ts` entry points; check `react-markdown`, `cmdk`, `@number-flow/react` and Radix in the entry chunk with a bundle visualizer.

Result: [audit-8-bundle-size.md](results/audit-8-bundle-size.md).

<a id="9"></a>
## 9. App start is fast

Navigation start to a cockpit with all lane cards and their chat tails: **300 ms** (target 1 s, 🟢); first contentful paint 100 ms. Not a reason to change anything; keep the number as a guard against regressions from lazy routes or the i18n setup (#127 loads message files at start).

Result: [audit-9-app-start.md](results/audit-9-app-start.md).

<a id="10"></a>
## 10. Opening a session is fast; recent is borderline

| Case | Before | Target | |
|---|---:|---:|:-:|
| recent session (300 events, already in memory from the cockpit) | 107 ms | 100 ms | 🔴 |
| older session (first open, newest 200 of 2,000 events) | 77 ms | 300 ms | 🟢 |
| older session, second open | 83 ms | | |

The recent session is slower than a fresh one because it renders 300 cached events instead of 200: the cost is rows, not network. Virtualization (#134) makes both independent of session length.

Result: [audit-10-open-session.md](results/audit-10-open-session.md).

<a id="11"></a>
## 11. Typing blocks behind timeline commits

Event Timing API, key down to next paint, 40 keys at 80 ms in the composer while agents stream 20 events/s:

| Loaded | Idle | 9 other agents streaming | Own agent streaming |
|---:|---:|---:|---:|
| 200 | 32 ms | 32 ms | 32 ms 🟡 |
| 10,000 | 40 ms | 40 ms 🟡 | **672 ms** 🔴 |

Output of other agents does not slow typing (their events do not reach the open timeline's rows). Output of the open session at 10k events blocks every key for the length of a commit (finding 2). `AgentView.tsx:59-64` also re-renders the composer's parent on every change to six whole stores.

**Candidate fix:** finding 2's fixes (#134, #133); move the composer out of the subtree that re-renders per event (#130). Target 50 ms p95 (issue).

Result: [audit-11-typing-latency.md](results/audit-11-typing-latency.md).

<a id="12"></a>
## 12. Command menu is borderline in a long session

Cmd+K to visible input: 52 ms on the cockpit (🟡), 104 ms with the 10k session open at its first 200 events (🔴, target 100 ms). `CommandMenu.tsx:34-38` subscribes to five whole stores. Not profiled per component; re-measure after #130 before optimizing the menu itself.

Result: [audit-12-command-menu.md](results/audit-12-command-menu.md).

<a id="13"></a>
## 13. Idle CPU is under 1 %

| Case | Main thread busy | React commits per minute |
|---|---:|---:|
| cockpit, 10 running agents, no output | 0.10 % 🟢 | 2 |
| running session open, no output | 0.83 % 🟡 | 61 |

The 61 commits per minute match the 1 s interval in `WorkingIndicator.tsx:24`, which runs while an agent works. Measured with 200 events loaded only. Candidate (#133): update the elapsed time with CSS or a text node instead of a React commit.

Result: [audit-13-idle-cpu.md](results/audit-13-idle-cpu.md).

<a id="14"></a>
## 14. Resync refetches every loaded session

| Case | Requests | Response size |
|---|---:|---:|
| `agent.events-appended` for 1 event | 1 | 0.4 KB |
| `resync` after the cockpit was open | 41 | 78 KB |

`agent.events-appended` is handled well: one `after=` request for the missing events. `resync` sends 11 requests for repositories, 5 radars, agents, pending inputs, settings, agent catalog and usage limits, plus one events request for **every session with loaded events** (`serverEventBridge.ts:143`): 30 here, because the cockpit loads the newest 400 events of every card's session (`CockpitView.tsx:52`), including idle lanes. Harmless on a local host; it grows with every session the user has looked at and adds load after each reconnect. Candidate (#130): resync only visible sessions; drop the rest from the store and reload them on open.

Result: [audit-14-refetch.md](results/audit-14-refetch.md).

<a id="15"></a>
## 15. Memory stays flat over 50 opened sessions

| Case | JS heap | DOM nodes | Listeners |
|---|---:|---:|---:|
| cockpit idle | 13.3 MB | 2,031 | |
| after 1 opened session, back on the cockpit | 15.6 MB | 2,033 | 343 |
| after 10 | 18.9 MB | 2,033 | 343 |
| after 50 | 19.1 MB | 2,033 | 343 |

No DOM or listener leak. Each opened session keeps its newest 200 events (about 0.1 MB) in `agentEventsStore`, with no eviction. The real memory risk is finding 1 (163 MB for one fully scrolled 10k session), not the number of opened sessions. This gives the numbers the issue asked for before setting the limits: keeping "the last 5 left sessions with their newest 200 events" is not needed for memory at this size; evicting the **older pages** of left sessions is.

Result: [audit-15-memory-growth.md](results/audit-15-memory-growth.md).

## Open points for the user

- Confirm or change the **proposed** targets in [`targets.md`](targets.md) (rows marked `proposed`).
- Does "Main script size 500 KB" in #123 mean raw or gzip? Raw is used here (gzip is 287 KB, 🟡).
- A WebKit pass for the macOS numbers needs a Playwright browser download (`rtk pnpm exec playwright install webkit`).
- Memory targets (idle, under load, growth after 50 sessions): measured values above; the issue says to set them after the first Mac run.
