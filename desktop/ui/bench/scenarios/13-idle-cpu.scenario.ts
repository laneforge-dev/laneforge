import { bigSessionId } from "../fixtures/world";
import { delay, laneHash, openHome, settle, taskSeconds, test, waitForTimeline, type Bench } from "../harness";

const idleSeconds = 60;

async function idle(bench: Bench, label: string): Promise<void> {
  await settle(bench.page, 30);
  await delay(5_000);
  const before = await taskSeconds(bench.cdp);
  const wakeups = await bench.page.evaluate(() => window.__bench.commits.length);
  await delay(idleSeconds * 1_000);
  const after = await taskSeconds(bench.cdp);
  const wakeupsAfter = await bench.page.evaluate(() => window.__bench.commits.length);
  bench.record(13, `${label}, main thread busy`, ((after - before) / idleSeconds) * 100, "%");
  bench.record(13, `${label}, React commits per minute`, ((wakeupsAfter - wakeups) / idleSeconds) * 60, "commits");
}

test("13 idle CPU", async ({ bench }) => {
  await openHome(bench);
  await idle(bench, "cockpit, 10 running agents, no output");

  const plan = bench.host.world.sessions.find((entry) => entry.session.id === bigSessionId)!;
  await bench.page.evaluate((hash) => {
    location.hash = hash;
  }, laneHash(plan.session.repositoryId, plan.session.laneId, bigSessionId));
  await waitForTimeline(bench.page);
  await idle(bench, "running session open, no output");
});
