# Benchmarks

These rules apply to the backend and the UI.

## When a benchmark is required

- A hot path: work per event, per line, per request or per frame.
- Something the user waits for.
- Something that grows with data.
- A claimed improvement.

Rare work on small data that nobody waits for gets no benchmark. Assert a claimed lower count there, such as fewer git processes, in a test.

## Procedure

1. **Before:** measure the unchanged code before the first edit. If no scenario covers it, write the benchmark first and run it against the old code.
2. **After:** run the same scenario with the same fixtures on the same machine.
3. **Compare:** put the values into the pull request and the result file. If a value is more than 5% worse, repeat both sides once.
4. **New function:** agree on a target with the user during planning and measure only the current state.

The [pull request gate](workflow.md#pull-request-gate) decides whether the result blocks the change. A target that was already missed must not get worse.

"Before" is the real old code, never a copy of it inside the new code and never the new code configured to act like the old one. If the old code has no callable unit, measure both sides at the same outer boundary, such as an HTTP request or an imported log file, and add counts as extra columns.

## Choosing a target

Targets live in [backend targets](../../backend/benchmarks/targets.md) and [UI targets](../../desktop/ui/benchmarks/targets.md). A target says what is good enough for the user on the fixture's input size. Never derive it from the current measurement. Pick the rule that fits, round to a plain number and write the reason in user terms:

1. **The user sees the result:** 16 ms (one frame) for streamed output and UI updates, 100 ms for what should feel instant, 1 s for what should keep the user in flow, a few seconds for an action the user started, such as an import.
2. **Something blocks on the answer:** an agent hook or another waiting process gets a budget that adds no noticeable delay, in low milliseconds.
3. **Hot path:** negligible next to what surrounds it, such as the event, a git process or an HTTP request. This gives budgets in microseconds.
4. **Throughput:** stay far ahead of the producer. State the rate and turn it into a time for the fixture.
5. **Grows with data:** fix the input size, then apply rule 1 or 2 to it.

Give cases of different weight their own row, otherwise use one `*` row. Change a confirmed target only with the user's agreement and say why in the commit.

## Backend

Scenarios are classes in `backend/tests/Laneforge.Benchmarks`. Run one from `backend/` with a separate artifacts folder per side:

```bash
rtk dotnet run -c Release --project tests/Laneforge.Benchmarks -- --filter "*StoreReadBenchmarks*" --artifacts benchmarks/artifacts/before
```

Repeat it on the changed code with `--artifacts benchmarks/artifacts/after`. `--local` adds a short job for a quick look; do not publish its numbers.

- Generate the fixtures once with `rtk sh scripts/benchmark.sh fixtures` from the repository root. They are deterministic (seed 69), git-ignored and found through `LANEFORGE_BENCH_FIXTURES` or `backend/benchmarks/fixtures/`. Never commit real logs.
- A class extends `BenchmarkBase` and carries `[Scenario(title, code, issue, branch, input)]`. Mark a new class or method with `[NewInIssue(n)]`. Report counts through `BenchmarkCounters`.
- Git process counts: `rtk dotnet run -c Release --project tests/Laneforge.Benchmarks -- --git-process-counts`

### Stored results

Most files in `backend/benchmarks/results/` compare the current code with `pre-69`, the code before the backend refactoring. Neither that code nor its branch `bench/baseline` is in this repository, so `benchmark.sh run` cannot measure it again. Issue numbers and branch names in results come from the previous repository and do not match the issues here.

### Whole-process measurements

`scripts/measure-*` measure the published Native AOT binaries: sidecar start and memory, hook start, log volume, radar work during a build. Run them only on the reference Mac (Apple M5). `benchmark.sh script-report <measurement> before|after <result file>` writes one side into a result file.

## UI

Browser scenarios are in `desktop/ui/bench/scenarios/`, data measurements in `bench/unit/`. Run from `desktop/ui`:

```bash
BENCH_SIDE=before rtk pnpm bench:ui 11-typing
```

Repeat it on the changed code with `BENCH_SIDE=after`. `bench:unit` and `bench:bundle` work the same way, and `rtk pnpm bench` runs everything.

- `BENCH_SIDE` defaults to `before`. Set it on every run.
- Every run appends to `desktop/ui/benchmarks/artifacts/`, and `rtk pnpm bench:report` takes the median of everything there. Move old artifacts away before a new comparison, or they are mixed in.
- `bench:report` rewrites the file of every finding that has artifacts.

## Result files

Every result says what it was before, what it is now, which change made the difference and whether the number is good enough. The tables are generated. Write `Verdict`, `What changed`, `Trade-offs` and `Follow-up` by hand; they survive a new report.

- The indicator compares the current median with the target: 🟢 under 50%, 🟡 50 to 100%, 🔴 over it.
- The change column means ✅ better by more than 5%, ➖ within 5%, ❌ worse by more than 5%.
- Describe a 🔴 result with its cause and a possible fix. Open a follow-up issue only when that is decided.
- Name a change by issue and commit title, never by a hash.
