# Benchmark targets

One target per scenario, in user-facing terms, chosen by the rules in [Choosing a target](../../docs/agents/backend.md#choosing-a-target): perception thresholds where the user sees the result, a no-noticeable-delay budget where something blocks on the answer, negligible next to the surrounding cost on hot paths, and a rate ahead of the producer for streams. The result file compares the after (or current) median with it: 🟢 under 50% of the target, 🟡 50–100%, 🔴 over the target. A 🔴 result is documented in its result file (cause and a possible fix); a follow-up issue is opened only when decided, not automatically.

`Scenario` is the benchmark class, `Case` is the method, the method with parameters (`Publish(Subscribers=3)`), a parameter value (`64`) or `*` for every case of the class. The most specific match wins.

| Scenario | Case | Target | Reason |
|---|---|---|---|
| AgentsEventParsersBenchmarks | * | 50 ms | 10,000 agent output lines parse in well under a second, so a fast agent never queues output behind the parser |
| AgentsObservedReadBenchmarks | * | 500 ms | reading a 20 MB terminal transcript stays under half a second, so opening or importing a long session feels quick |
| AgentsHooksBenchmarks | * | 2 ms | Claude Code blocks on every hook call; the answer must add no noticeable delay to a tool call |
| AppHooksBenchmarks | * | 5 ms | a hook for a known session, including the database write, adds no noticeable delay to a tool call or turn end |
| AgentEventApplierBenchmarks | 1 | 1 ms | one streamed event reaches the store and the UI well within one 16 ms frame |
| AgentEventApplierBenchmarks | 16 | 8 ms | a burst of 16 events is applied within half a frame |
| AgentEventApplierBenchmarks | 64 | 16 ms | a burst of 64 events is applied within one frame, so streaming text never stutters |
| ClientEventStreamBenchmarks | Publish | 10 µs | one event fan-out runs for every agent event; it must be negligible next to the event itself |
| ClientEventStreamBenchmarks | Burst64 | 500 µs | a burst of 64 events reaches every open window well within one frame |
| ClientTokensBenchmarks | * | 1 µs | token matching runs on every HTTP request; it must be invisible in request time |
| ValidationBehaviourBenchmarks | * | 5 µs | validation runs on every command and query; it must be invisible in request time |
| StoreCommitBenchmarks | 1 | 2 ms | a single-row commit happens per event; it must leave room for many events per frame |
| StoreCommitBenchmarks | 64 | 10 ms | a 64-row batch commits within one frame |
| RadarRefresherBenchmarks | Cold | 1 s | after a lane changes, the conflict radar shows the new state within a second |
| RadarRefresherBenchmarks | Warm | 200 ms | a periodic refresh of unchanged lanes costs little CPU while agents run |
| RadarWatcherIgnoreBenchmarks | * | 10 ms | a burst of 10,000 file events (an install or build) is filtered without the app falling behind |
| BufferPoolBenchmarks | * | 1 µs | renting, filling and returning a buffer runs per output line; it must be negligible |
| ProcessLineReaderBenchmarks | * | 100 ms | 20 MiB of agent output is split into lines at 200 MB/s or more, far faster than any agent writes |
| DiscoverRepositoriesBenchmarks | * | 1 s | the user waits on the add-repository dialog; 20 repositories appear within a second |
| ObservedIngestionBenchmarks | * | 2 s | the user waits after clicking import; a 20 MB session is imported within two seconds |
| ModelPricingBenchmarks | * | 20 µs | pricing 10 usage records runs per usage event and per report row; it must be negligible |
| BudgetGuardBenchmarks | EnsureNewWorkAllowed | 1 ms | the budget is checked before every agent start and prompt; it must add no noticeable delay |
| BudgetGuardBenchmarks | Current | 5 ms | budget status shown in the UI updates within a frame |
| BudgetGuardBenchmarks | Record | 10 µs | recording spend runs per usage event; it must be negligible |
| CostReportBenchmarks | ColdCache | 500 ms | opening the cost page with a month of history renders within half a second |
| CostReportBenchmarks | WarmCache | 100 ms | re-opening or filtering the cost page feels instant |
| GitParsersBenchmarks | * | 2 ms | each git output is parsed per lane on every radar refresh; parsing must stay far below the git process time |
| OverlapDetectorBenchmarks | * | 1 ms | overlap detection for 30 lanes runs on every radar refresh; it must be negligible next to git |
| SettingsReadBenchmarks | * | 100 µs | settings are read on every settings page load, agent start, continue and cost report; the read must be negligible next to the request it serves |
| AttachmentUploadBenchmarks | 100KB | 100 ms | attaching a screenshot feels instant |
| AttachmentUploadBenchmarks | 5MB | 1 s | attaching a document keeps the user in flow |
| AttachmentUploadBenchmarks | 50MB | 3 s | the largest allowed file is ready within a few seconds of the user picking it |
| MediaRegistrationBenchmarks | 1 | 500 µs | media registration runs inside the applier batch; for one event it may take at most half of the applier's 1 ms target |
| MediaRegistrationBenchmarks | 64 | 8 ms | a 64-event burst with media stays within half a frame, so streaming never stutters |
| SessionListBenchmarks | * | 100 ms | the session list opens instantly, however many sessions the store holds |
| LaneFileBenchmarks | * | 100 ms | a lane file diff opens instantly, also for files over the size limit and binaries |
| StoreReadBenchmarks | LatestForSession | 100 ms | opening a session transcript shows its latest events instantly |
| StoreReadBenchmarks | NextSequence | 200 µs | the next sequence is read once per applied batch; it must be negligible next to the commit |
| LaneContentCacheBenchmarks | * | 10 ms | a burst of 10,000 build events is handled without the lane file cache falling behind |
| PolymorphicParseBenchmarks | * | 500 ms | parsing a 20 MB transcript stays within the observed read budget |
| PruneResolvedPendingInputsBenchmarks | * | 500 ms | the daily prune holds the write lock only briefly, so no user action waits on it |
| StoreOptimizerBenchmarks | * | 100 ms | the periodic optimize holds one pooled connection; it must go unnoticed |

## Script measurements

Measured by `scripts/measure-sidecar.*` and `scripts/measure-cli-hook.*` on the whole process, not by BenchmarkDotNet. The case is the name the script reports.

| Case | Target | Reason |
|---|---|---|
| `Start to port, fresh data, median` | 500 ms | the app window waits for the sidecar; a first start still feels immediate |
| `Start to port, fresh data, p90` | 1,000 ms | a slow first start stays below the second after which the user notices waiting |
| `Start to port, populated database, median` | 500 ms | every daily start of the app waits for the sidecar |
| `Start to port, populated database, p90` | 1,000 ms | a slow daily start stays below one second |
| `RSS idle` | 150 MB | the sidecar runs all day next to the agents; it should cost less than one browser tab |
| `RSS after a 20 MB import` | 300 MB | importing a long session must not push an 8 GB machine into swapping |
| `Hook command, median` | 100 ms | Claude Code and Codex wait for each hook; it must stay below what the user perceives as a delay |
| `Hook command, p90` | 200 ms | a slow hook stays a barely visible pause |
| `Usage limit probes per idle hour, no UI` | 1 probes | without a connected window the sidecar starts no `claude /usage` process |
| `Usage limit probes per idle hour, with UI` | 12 probes | with a window open, usage limits refresh every 5 minutes and no more often |
| `Sidecar stderr lines per 10 min, one running agent` | 20 lines | the shell forwards every stderr line; a quiet log keeps real warnings visible |
| `Idle CPU with discovery on` | 1 % | the sidecar runs all day; with discovery on it must stay invisible in Activity Monitor (under 1% of one core) |
| `Restart with 7 days of files, start to port, median` | 500 ms | a restart with a week of transcripts waits no longer than any other daily start |
| `Restart with 7 days of files, CPU in the first 30 s, median` | 3 s | a restart does not re-read the week of transcripts; checking file stamps costs at most a few seconds of CPU |
| `Watcher events per build, kept` | 20 events | build output (`bin`, `obj`) is ignored; only the few files a build touches outside them reach the radar |
| `Watcher events per build, ignored` | 10,000 events | a build's events are dropped cheaply; this bounds the filter work per build (see `RadarWatcherIgnoreBenchmarks`) |
| `Radar refreshes per build` | 2 refreshes | a build triggers at most one debounced refresh, plus one if it touches tracked files |
