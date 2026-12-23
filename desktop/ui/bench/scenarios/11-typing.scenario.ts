import { bigSessionId } from "../fixtures/world";
import {
  delay,
  laneHash,
  liveMarker,
  loadOlderUntil,
  median,
  openApp,
  percentile,
  scrollToBottom,
  settle,
  test,
  waitForTimeline,
  type Bench
} from "../harness";

const keys = 40;
const text = "fix the flaky radar test and rerun it now".slice(0, keys);

async function typeWhile(bench: Bench, label: string, streamTo: string[]): Promise<void> {
  const box = bench.page.getByLabel("Message the agent", { exact: true });
  await box.click();
  await box.fill("");
  await settle(bench.page, 5);
  await bench.page.evaluate(() => {
    window.__bench.inputs = [];
  });
  let streaming = streamTo.length > 0;
  const stream = (async () => {
    let index = 0;
    while (streaming) {
      bench.host.pushText(streamTo[index % streamTo.length], liveMarker(`${label}-${index}`));
      index++;
      await delay(50);
    }
  })();
  await box.pressSequentially(text, { delay: 80 });
  streaming = false;
  await stream;
  await delay(1_500);
  const durations = await bench.page.evaluate(() => window.__bench.inputs.filter((entry) => entry.name === "keydown").map((entry) => entry.duration));
  bench.record(11, `${label}, key to paint p50`, median(durations), "ms");
  bench.record(11, `${label}, key to paint p95`, percentile(durations, 0.95), "ms");
  bench.record(11, `${label}, key to paint max`, Math.max(...durations), "ms");
  await box.fill("");
}

test("11 key press to visible letter in the composer", async ({ bench }) => {
  const plan = bench.host.world.sessions.find((entry) => entry.session.id === bigSessionId)!;
  await openApp(bench, laneHash(plan.session.repositoryId, plan.session.laneId, bigSessionId));
  await waitForTimeline(bench.page);
  const others = bench.host.world.sessions.filter((entry) => entry.session.status === "Running" && entry.session.id !== bigSessionId).map((entry) => entry.session.id);

  await typeWhile(bench, "200 loaded, idle", []);
  await typeWhile(bench, "200 loaded, 9 other agents streaming 20 events/s", others);
  await typeWhile(bench, "200 loaded, own agent streaming 20 events/s", [bigSessionId]);

  await loadOlderUntil(bench.page, 8_000);
  await scrollToBottom(bench.page);
  await typeWhile(bench, "10k loaded, idle", []);
  await typeWhile(bench, "10k loaded, 9 other agents streaming 20 events/s", others);
  await typeWhile(bench, "10k loaded, own agent streaming 20 events/s", [bigSessionId]);
});
