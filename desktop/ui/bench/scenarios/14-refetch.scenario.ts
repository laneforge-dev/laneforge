import { bigSessionId, liveTextEvent } from "../fixtures/world";
import { delay, laneHash, openHome, settle, test, waitForTimeline, type Bench } from "../harness";

function countSince(bench: Bench, start: number): { requests: number; kb: number; paths: string[] } {
  const slice = bench.host.requests.slice(start);
  return { requests: slice.length, kb: slice.reduce((sum, entry) => sum + entry.bytes, 0) / 1024, paths: slice.map((entry) => entry.path) };
}

test("14 refetch on appended events and resync", async ({ bench }) => {
  await openHome(bench);
  await settle(bench.page, 30);
  await delay(1_000);

  const plan = bench.host.world.sessions.find((entry) => entry.session.id === bigSessionId)!;
  await bench.page.evaluate((hash) => {
    location.hash = hash;
  }, laneHash(plan.session.repositoryId, plan.session.laneId, bigSessionId));
  await waitForTimeline(bench.page);
  await delay(1_000);

  let start = bench.host.requests.length;
  const last = bench.host.world.events(bigSessionId).at(-1)!.sequence;
  bench.host.world.appendEvents(bigSessionId, [liveTextEvent(bigSessionId, last + 1, "appended")]);
  bench.host.send("agent.events-appended", { sessionId: bigSessionId, laneId: plan.session.laneId, fromSequence: last + 1, toSequence: last + 1 });
  await delay(2_000);
  const appended = countSince(bench, start);
  bench.record(14, "agent.events-appended for 1 event, requests", appended.requests, "requests");
  bench.record(14, "agent.events-appended for 1 event, response size", appended.kb, "KB");

  start = bench.host.requests.length;
  bench.host.send("resync", {});
  await delay(3_000);
  const resync = countSince(bench, start);
  bench.record(14, "resync with one open session, requests", resync.requests, "requests");
  bench.record(14, "resync with one open session, response size", resync.kb, "KB");
  console.log([...new Set(resync.paths)].join("\n"));
});
