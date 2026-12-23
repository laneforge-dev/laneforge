import { olderSessionCount } from "../fixtures/world";
import { domAndHeap, expect, goHome, laneHash, openHome, settle, test, type Bench } from "../harness";

async function openSession(bench: Bench, sessionId: string): Promise<void> {
  const plan = bench.host.world.sessions.find((entry) => entry.session.id === sessionId)!;
  const lastKey = String(bench.host.world.events(sessionId).at(-1)?.sequence);
  await bench.page.evaluate((hash) => {
    location.hash = hash;
  }, laneHash(plan.session.repositoryId, plan.session.laneId, sessionId));
  await expect(bench.page.locator(`[data-key="${lastKey}"]`)).toBeAttached({ timeout: 30_000 });
}

test("15 memory growth over 50 opened sessions", async ({ bench }) => {
  await openHome(bench);
  await settle(bench.page, 30);
  const idle = await domAndHeap(bench);
  bench.record(15, "cockpit idle, JS heap", idle.heapMb, "MB");
  bench.record(15, "cockpit idle, DOM nodes", idle.nodes, "nodes");

  for (let index = 1; index <= olderSessionCount; index++) {
    await openSession(bench, `s-old-${index}`);
    if (index === 1 || index === 10 || index === olderSessionCount) {
      await goHome(bench.page);
      const size = await domAndHeap(bench);
      bench.record(15, `after ${index} opened sessions, back on cockpit, JS heap`, size.heapMb, "MB");
      bench.record(15, `after ${index} opened sessions, back on cockpit, DOM nodes`, size.nodes, "nodes");
      bench.record(15, `after ${index} opened sessions, back on cockpit, listeners`, size.listeners, "listeners");
    }
  }
});
