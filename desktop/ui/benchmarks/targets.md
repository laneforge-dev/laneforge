# UI benchmark targets

Same rules as [backend targets](../../../backend/benchmarks/targets.md) and [Choosing a target](../../../docs/agents/benchmarks.md#choosing-a-target): a target says what is good enough for the user on the fixture's input size and is never derived from the measurement. The result file compares the after (or current) median with it: 🟢 under 50% of the target, 🟡 50–100%, 🔴 over the target.

Rows marked **issue** come from the "UI performance targets" table in #123. Rows marked **proposed** are new for the audit and need the user's confirmation before they bind a step. Cases without a row are reported without an indicator.

`Finding` is the audit number, `Case` the exact case name a scenario records (`bench/scenarios/*.scenario.ts`, `bench/unit/*.measure.ts`, `bench/bundle-size.ts`).

| Finding | Case | Target | Source | Reason |
|---|---|---:|---|---|
| 1 | 10k scroll frame p95 | 16 ms | issue | scrolling 10,000 events never drops a frame |
| 1 | 10k DOM nodes | 20000 nodes | proposed | the timeline keeps a few screens of rows, not the whole session; scrolling, search and memory stay flat with session length |
| 1 | older page load, last 10 pages median | 300 ms | proposed | scrolling up into an older page feels like opening an older session |
| 2 | 200 loaded event to screen p95 | 100 ms | issue | agent output reaches the screen without a visible lag |
| 2 | 10k loaded event to screen p95 | 100 ms | issue | the same with a 10,000-event session open |
| 2 | 10k loaded commit p95 | 16 ms | proposed | one streamed event is rendered within one frame |
| 3 | 10k loaded burst of 64 events, last event on screen | 100 ms | proposed | a burst of output appears as fast as a single event |
| 3 | one live event (mergeEvents + buildTimeline), 10000 loaded, median | 1 ms | proposed | per-event data work is negligible next to the 16 ms frame |
| 4 | 10 agents streaming event to screen p95 | 100 ms | issue | output of any agent reaches its cockpit card without a visible lag |
| 4 | 10 agents streaming commit p95 | 16 ms | proposed | one event re-renders only its own card, within one frame |
| 4 | chatTail per lane card, 2000 events, median | 0.5 ms | proposed | 30 cards may recompute in one frame |
| 5 | open session to message visible | 300 ms | issue | a session with a 200 KB message opens like an older session |
| 5 | later events commit p95 | 16 ms | proposed | a long message already on screen costs nothing when new output arrives |
| 6 | cold open, diff computed | 1000 ms | proposed | the first large diff keeps the user in flow |
| 6 | warm open, diff computed | 300 ms | proposed | opening another file of the same size feels like opening an older session |
| 7 | cold, first highlighted token | 300 ms | proposed | code in tool cards is coloured while the session is still opening |
| 8 | main script (initial JS), raw | 500 KB | issue | the app starts fast and the main script stays small |
| 9 | navigation start to cockpit with lane cards | 1000 ms | issue | app start to usable |
| 10 | recent session (events in memory from the cockpit) | 100 ms | issue | open a recent session |
| 10 | older session (first open, 200 of 2,000 events) | 300 ms | issue | open an older session |
| 11 | 200 loaded, own agent streaming 20 events/s, key to paint p95 | 50 ms | issue | key press to visible letter, p95 |
| 11 | 10k loaded, own agent streaming 20 events/s, key to paint p95 | 50 ms | issue | the same in a 10,000-event session |
| 11 | 10k loaded, 9 other agents streaming 20 events/s, key to paint p95 | 50 ms | issue | other agents' output does not slow typing |
| 12 | cockpit, key to menu visible (median of 5) | 100 ms | issue | open the command menu |
| 12 | long session open, key to menu visible (median of 5) | 100 ms | issue | the same with a long session open |
| 13 | cockpit, 10 running agents, no output, main thread busy | 1 % | issue | UI idle CPU |
| 13 | running session open, no output, main thread busy | 1 % | issue | UI idle CPU with a running session open |
