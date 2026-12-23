import { expect, goHome, laneHash, openHome, selectHomeLane, settle, test, type Bench } from "../harness";

async function openAndWait(bench: Bench, sessionId: string): Promise<number> {
  const plan = bench.host.world.sessions.find((entry) => entry.session.id === sessionId)!;
  const lastKey = String(bench.host.world.events(sessionId).at(-1)?.sequence);
  return bench.page.evaluate(
    ({ hash, key }) =>
      new Promise<number>((resolve) => {
        const started = performance.now();
        location.hash = hash;
        const check = () => {
          if (document.querySelector(`[data-key="${key}"]`)) resolve(performance.now() - started);
          else requestAnimationFrame(check);
        };
        requestAnimationFrame(check);
      }),
    { hash: laneHash(plan.session.repositoryId, plan.session.laneId, sessionId), key: lastKey }
  );
}

async function loadInHomePanel(bench: Bench, sessionId: string): Promise<void> {
  const plan = bench.host.world.sessions.find((entry) => entry.session.id === sessionId)!;
  const eventsPath = `/api/agents/${sessionId}/events`;
  await selectHomeLane(bench.page, plan.session.repositoryId, plan.session.laneId);
  await expect.poll(() => bench.host.requests.some((request) => request.path === eventsPath), { timeout: 10_000 }).toBe(true);
  await settle(bench.page, 30);
}

test("10 open a recent and an older session", async ({ bench }) => {
  await openHome(bench, 30);
  await loadInHomePanel(bench, "s-run-3");

  bench.record(10, "recent session (events in memory from the cockpit)", await openAndWait(bench, "s-run-3"), "ms");
  await goHome(bench.page);
  bench.record(10, "older session (first open, 200 of 2,000 events)", await openAndWait(bench, "s-old-2"), "ms");
  await goHome(bench.page);
  bench.record(10, "older session, second open", await openAndWait(bench, "s-old-2"), "ms");
});
