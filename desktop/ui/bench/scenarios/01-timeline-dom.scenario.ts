import { bigSessionId } from "../fixtures/world";
import {
  domAndHeap,
  laneHash,
  loadedEvents,
  loadOlderUntil,
  median,
  openApp,
  percentile,
  sampleScrollFrames,
  test,
  waitForTimeline
} from "../harness";

const scrollFrames = 300;
const pixelsPerFrame = 40;
const allRows = 8_000;

test("01 timeline DOM growth and scroll frames", async ({ bench }) => {
  const plan = bench.host.world.sessions.find((entry) => entry.session.id === bigSessionId)!;
  await openApp(bench, laneHash(plan.session.repositoryId, plan.session.laneId, bigSessionId));
  await waitForTimeline(bench.page);

  const measureAt = async (label: string) => {
    const loaded = await loadedEvents(bench.page, bigSessionId, bench.host);
    const size = await domAndHeap(bench);
    bench.record(1, `${label} loaded events`, loaded, "events");
    bench.record(1, `${label} DOM elements`, size.elements, "elements");
    bench.record(1, `${label} DOM nodes`, size.nodes, "nodes");
    bench.record(1, `${label} JS heap`, size.heapMb, "MB");
    const sample = await sampleScrollFrames(bench.page, scrollFrames, pixelsPerFrame);
    bench.record(1, `${label} scroll frame p50`, median(sample.frames), "ms");
    bench.record(1, `${label} scroll frame p95`, percentile(sample.frames, 0.95), "ms");
    bench.record(1, `${label} scroll frame max`, Math.max(...sample.frames), "ms");
    bench.record(1, `${label} scroll dropped frames (over 25 ms)`, (sample.frames.filter((frame) => frame > 25).length / sample.frames.length) * 100, "%");
    bench.record(1, `${label} scroll long tasks`, sample.longTasks.length, "tasks");
  };

  await measureAt("200");

  const pageTimes: number[] = [];
  await loadOlderUntil(bench.page, 1_600, (_, ms) => pageTimes.push(ms));
  await measureAt("2k");
  const earlyPages = [...pageTimes];

  await loadOlderUntil(bench.page, allRows, (_, ms) => pageTimes.push(ms));
  await measureAt("10k");

  bench.record(1, "older page load, first 9 pages median", median(earlyPages), "ms");
  bench.record(1, "older page load, last 10 pages median", median(pageTimes.slice(-10)), "ms");
});
