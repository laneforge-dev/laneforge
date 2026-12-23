import { appendFileSync, mkdirSync } from "node:fs";
import path from "node:path";
import { test } from "vitest";
import { buildTimeline } from "../../src/domain/timeline/buildTimeline";
import { chatTail } from "../../src/domain/lanes/cockpitLanes";
import { mergeEvents } from "../../src/state/mergeEvents";
import { generateEvents, liveTextEvent } from "../fixtures/world";

const artifacts = path.resolve(import.meta.dirname, "../../benchmarks/artifacts");
const rawFile = path.join(artifacts, "unit-raw.jsonl");
const sizes = [200, 2_000, 10_000];

function measure(work: () => void, budgetMs = 1_000): { medianMs: number; p95Ms: number; samples: number } {
  for (let warm = 0; warm < 20; warm++) work();
  const samples: number[] = [];
  const started = performance.now();
  while (performance.now() - started < budgetMs || samples.length < 30) {
    const before = performance.now();
    work();
    samples.push(performance.now() - before);
  }
  samples.sort((left, right) => left - right);
  return {
    medianMs: samples[Math.floor(samples.length / 2)],
    p95Ms: samples[Math.min(samples.length - 1, Math.ceil(samples.length * 0.95) - 1)],
    samples: samples.length
  };
}

function record(finding: number, caseName: string, result: { medianMs: number; p95Ms: number }): void {
  mkdirSync(artifacts, { recursive: true });
  const at = new Date().toISOString();
  const side = process.env.BENCH_SIDE ?? "before";
  appendFileSync(rawFile, `${JSON.stringify({ finding, case: `${caseName}, median`, value: result.medianMs, unit: "ms", side, at })}\n`);
  appendFileSync(rawFile, `${JSON.stringify({ finding, case: `${caseName}, p95`, value: result.p95Ms, unit: "ms", side, at })}\n`);
  console.log(`#${finding} ${caseName}: median ${result.medianMs.toFixed(3)} ms, p95 ${result.p95Ms.toFixed(3)} ms`);
}

test("pure timeline functions", () => {
  for (const size of sizes) {
    const events = generateEvents("s-unit", size);
    const next = [liveTextEvent("s-unit", size + 1, "live")];
    record(2, `buildTimeline over ${size} events`, measure(() => buildTimeline(events)));
    record(3, `mergeEvents, 1 live event into ${size}`, measure(() => mergeEvents(events, next)));
    record(3, `one live event (mergeEvents + buildTimeline), ${size} loaded`, measure(() => buildTimeline(mergeEvents(events, next))));
  }

  for (const size of sizes) {
    const all = generateEvents("s-unit-older", size + 200);
    const older = all.slice(0, 200);
    const loaded = all.slice(200);
    record(1, `older page: mergeEvents + buildTimeline, ${size} loaded`, measure(() => buildTimeline(mergeEvents(loaded, older))));
  }

  const rowClockOptions: Intl.DateTimeFormatOptions = { hour: "2-digit", minute: "2-digit" };
  const cachedClock = new Intl.DateTimeFormat("en-GB", rowClockOptions);
  for (const size of sizes) {
    const events = generateEvents("s-unit", size);
    record(2, `TimelineList row clocks, toLocaleTimeString per row, ${size} events`, measure(() => events.map((event) => new Date(event.createdAt).toLocaleTimeString("en-GB", rowClockOptions))));
    record(2, `TimelineList row clocks, cached Intl.DateTimeFormat, ${size} events`, measure(() => events.map((event) => cachedClock.format(new Date(event.createdAt)))));
  }

  for (const size of [400, 2_000]) {
    const events = generateEvents("s-unit-cockpit", size);
    record(4, `chatTail per lane card, ${size} events`, measure(() => chatTail(events, 12)));
  }
});
