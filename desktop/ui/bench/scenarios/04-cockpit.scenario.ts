import { runningSessionCount } from "../fixtures/world";
import { expect, openHome, recordStream, recordTopComponents, recordUpdates, selectedHomeSession, selectFirstHomeLane, settle, streamEvents, test } from "../harness";

test("04 Home re-render on agent output", async ({ bench }) => {
  await openHome(bench);
  await expect.poll(() => bench.page.locator("[data-lane-row]").count(), { timeout: 30_000 }).toBeGreaterThanOrEqual(runningSessionCount);
  await selectFirstHomeLane(bench.page);
  await settle(bench.page, 30);

  const running = bench.host.world.sessions.filter((plan) => plan.session.status === "Running").map((plan) => plan.session.id);
  const visible = [await selectedHomeSession(bench)];
  recordStream(bench, 4, "10 agents streaming", await streamEvents(bench, running, 100, 100, "cockpit", false, visible));
  await streamEvents(bench, running, 20, 100, "cockpit-tracked", true, visible);
  await recordTopComponents(bench, 4, "per 20 events,");

  const homeComponents = ["HomePage", "LaneRow", "LanePanel"];
  const { world } = bench.host;
  await recordUpdates(bench, 4, "20 session updates", 20, 100, homeComponents, (index) => {
    const plan = world.sessions.find(({ session }) => session.id === running[index % running.length]);
    if (!plan) throw new Error("running session not found");
    plan.session = { ...plan.session, revision: plan.session.revision + 1, updatedAt: new Date().toISOString() };
    bench.host.send("agent.updated", { sessionId: plan.session.id, session: plan.session });
  });

  await recordUpdates(bench, 4, "10 radar updates", 10, 200, homeComponents, (index) => {
    const repository = world.repositories[index % world.repositories.length];
    const current = world.radar.get(repository.id);
    if (!current) throw new Error("radar snapshot not found");
    const changed = current.lanes.findIndex((lane) => lane.kind === "Branch");
    const lanes = current.lanes.map((lane, position) => (position === changed ? { ...lane, changedFiles: lane.changedFiles.slice(1) } : lane));
    const snapshot = { ...current, analyzedAt: new Date().toISOString(), lanes };
    world.radar.set(repository.id, snapshot);
    bench.host.send("radar.updated", { repositoryId: repository.id, snapshot });
  });
});
