import { expect, laneHash, openHome, settle, test } from "../harness";

test("07 Shiki highlighting in tool cards", async ({ bench }) => {
  await openHome(bench);
  await settle(bench.page, 10);

  const plan = bench.host.world.sessions.find((entry) => entry.session.id === "s-old-1")!;
  const result = await bench.page.evaluate(
    ({ hash }) =>
      new Promise<{ rows: number; highlighted: number; since: number }>((resolve) => {
        const started = performance.now();
        let rows = 0;
        const opened = new Set<Element>();
        const openEditCards = () => {
          for (const button of document.querySelectorAll<HTMLButtonElement>("[data-disclosure-row] > button[aria-expanded=false]")) {
            if (!opened.has(button) && button.querySelector("[data-tool-group], .lucide-file-pen")) {
              opened.add(button);
              button.click();
            }
          }
        };
        location.hash = hash;
        const check = () => {
          const now = performance.now();
          if (!rows && document.querySelector("[data-key]")) rows = now - started;
          openEditCards();
          if (rows && document.querySelector("[data-syntax]")) resolve({ rows, highlighted: now - started, since: started });
          else if (now - started > 20_000) resolve({ rows, highlighted: Number.NaN, since: started });
          else requestAnimationFrame(check);
        };
        requestAnimationFrame(check);
      }),
    { hash: laneHash(plan.session.repositoryId, plan.session.laneId, plan.session.id) }
  );
  expect(result.highlighted, "a highlighted token within 20 s").not.toBeNaN();
  bench.record(7, "cold, timeline rows visible", result.rows, "ms");
  bench.record(7, "cold, first highlighted token", result.highlighted, "ms");
  await settle(bench.page, 30);

  const loaded = await bench.page.evaluate((start) => {
    const scripts = (performance.getEntriesByType("resource") as PerformanceResourceTiming[]).filter(
      (entry) => entry.startTime >= start && entry.name.endsWith(".js")
    );
    return {
      kb: scripts.reduce((sum, entry) => sum + entry.decodedBodySize, 0) / 1024,
      files: scripts.length,
      names: scripts.map((entry) => entry.name.split("/").pop() ?? "")
    };
  }, result.since);
  bench.record(7, "cold, JS loaded for highlighting", loaded.kb, "KB");
  bench.record(7, "cold, JS files loaded for highlighting", loaded.files, "files");
  console.log(loaded.names.join(", "));
  const highlightedRows = await bench.page.locator("[data-syntax]").count();
  bench.record(7, "highlighted token spans in 200 events", highlightedRows, "spans");
});
