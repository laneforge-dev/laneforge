import { markdownSessionId } from "../fixtures/world";
import { laneHash, openHome, recordStream, recordTopComponents, resetProbe, commits, streamEvents, test, settle } from "../harness";

test("05 long Markdown message", async ({ bench }) => {
  const plan = bench.host.world.sessions.find((entry) => entry.session.id === markdownSessionId)!;
  const text = bench.host.world.events(markdownSessionId).at(-1)?.text ?? "";
  const lastHeading = [...text.matchAll(/^## (Section \d+)/gm)].at(-1)?.[1] ?? "";
  bench.record(5, "message size", text.length / 1024, "KB");

  await openHome(bench);
  await settle(bench.page, 10);
  await resetProbe(bench.page);
  const openMs = await bench.page.evaluate(
    ({ hash, heading }) =>
      new Promise<number>((resolve) => {
        const started = performance.now();
        location.hash = hash;
        const check = () => {
          const found = [...document.querySelectorAll("h2")].some((element) => element.textContent?.includes(heading));
          if (found) resolve(performance.now() - started);
          else requestAnimationFrame(check);
        };
        requestAnimationFrame(check);
      }),
    { hash: laneHash(plan.session.repositoryId, plan.session.laneId, markdownSessionId), heading: lastHeading }
  );
  bench.record(5, "open session to message visible", openMs, "ms");
  const openCommits = await commits(bench.page);
  bench.record(5, "open, largest commit", Math.max(...openCommits), "ms");
  await settle(bench.page, 10);

  recordStream(bench, 5, "later events", await streamEvents(bench, [markdownSessionId], 30, 150, "md"));
  await streamEvents(bench, [markdownSessionId], 10, 150, "md-tracked", true);
  await recordTopComponents(bench, 5, "per 10 events,", 4);
});
