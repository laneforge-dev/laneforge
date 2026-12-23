import { bigSessionId } from "../fixtures/world";
import {
  commits,
  delay,
  laneHash,
  liveMarker,
  loadOlderUntil,
  markerTimes,
  openApp,
  recordStream,
  recordTopComponents,
  resetProbe,
  scrollToBottom,
  streamEvents,
  test,
  waitForTimeline,
  watchMarkers,
  type Bench
} from "../harness";

const streamCount = 100;
const streamIntervalMs = 100;
const burstSize = 64;
const allRows = 8_000;

async function burst(bench: Bench, label: string): Promise<void> {
  const markers = Array.from({ length: burstSize }, (_, index) => liveMarker(`${label}-burst-${index}`));
  await resetProbe(bench.page);
  await watchMarkers(bench.page, [markers.at(-1)!]);
  const sentAt = Date.now();
  const events = markers.map((marker) => {
    const sequence = (bench.host.world.events(bigSessionId).at(-1)?.sequence ?? 0) + 1;
    const event = {
      ...bench.host.world.events(bigSessionId)[0],
      sequence,
      kind: "Text" as const,
      toolName: null,
      toolUseId: null,
      toolInput: null,
      filePath: null,
      usage: null,
      text: `${marker} burst output`
    };
    bench.host.world.appendEvents(bigSessionId, [event]);
    return { type: "agent.event", data: { sessionId: bigSessionId, laneId: "", event } };
  });
  bench.host.sendBatch(events);
  await delay(3_000);
  const seen = await markerTimes(bench.page);
  const list = await commits(bench.page);
  bench.record(3, `${label} burst of ${burstSize} events, React commits`, list.length, "commits");
  bench.record(3, `${label} burst of ${burstSize} events, commit total`, list.reduce((sum, value) => sum + value, 0), "ms");
  bench.record(3, `${label} burst of ${burstSize} events, last event on screen`, (seen[markers.at(-1)!] ?? Number.NaN) - sentAt, "ms");
}

test("02 live events into the open timeline, 03 burst", async ({ bench }) => {
  const plan = bench.host.world.sessions.find((entry) => entry.session.id === bigSessionId)!;
  await openApp(bench, laneHash(plan.session.repositoryId, plan.session.laneId, bigSessionId));
  await waitForTimeline(bench.page);
  await scrollToBottom(bench.page);

  recordStream(bench, 2, "200 loaded", await streamEvents(bench, [bigSessionId], streamCount, streamIntervalMs, "a"));
  await burst(bench, "200 loaded");
  await scrollToBottom(bench.page);

  await loadOlderUntil(bench.page, allRows);
  await scrollToBottom(bench.page);

  recordStream(bench, 2, "10k loaded", await streamEvents(bench, [bigSessionId], streamCount, streamIntervalMs, "b"));
  await burst(bench, "10k loaded");
  await scrollToBottom(bench.page);

  await streamEvents(bench, [bigSessionId], 20, streamIntervalMs, "c", true);
  await recordTopComponents(bench, 2, "10k loaded, per 20 events,");
});
