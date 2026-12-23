import { bigSessionId } from "../fixtures/world";
import { delay, expect, laneHash, median, openHome, settle, test, waitForTimeline, type Bench } from "../harness";

async function openMenu(bench: Bench): Promise<number> {
  await bench.page.evaluate(() => {
    const state = window as unknown as { __menuOpened?: Promise<number> };
    state.__menuOpened = new Promise<number>((resolve) => {
      window.addEventListener(
        "keydown",
        (event) => {
          const started = event.timeStamp;
          const check = () => {
            const now = performance.now();
            if (document.querySelector("[role=dialog] [cmdk-input]")) resolve(now - started);
            else if (now - started > 10_000) resolve(Number.NaN);
            else requestAnimationFrame(check);
          };
          requestAnimationFrame(check);
        },
        { capture: true, once: true }
      );
    });
  });
  await bench.page.keyboard.press("ControlOrMeta+k");
  const ms = await bench.page.evaluate(() => (window as unknown as { __menuOpened: Promise<number> }).__menuOpened);
  expect(ms, "command menu opens within 10 s").not.toBeNaN();
  await bench.page.keyboard.press("Escape");
  await expect(bench.page.locator("[cmdk-input]")).toHaveCount(0);
  await settle(bench.page, 5);
  return ms;
}

async function measure(bench: Bench, label: string): Promise<void> {
  const samples: number[] = [];
  for (let attempt = 0; attempt < 5; attempt++) {
    samples.push(await openMenu(bench));
    await delay(200);
  }
  bench.record(12, `${label}, key to menu visible (median of 5)`, median(samples), "ms");
  bench.record(12, `${label}, first open`, samples[0], "ms");
}

test("12 open the command menu", async ({ bench }) => {
  await openHome(bench);
  await settle(bench.page, 30);
  await measure(bench, "cockpit");

  const plan = bench.host.world.sessions.find((entry) => entry.session.id === bigSessionId)!;
  await bench.page.evaluate((hash) => {
    location.hash = hash;
  }, laneHash(plan.session.repositoryId, plan.session.laneId, bigSessionId));
  await waitForTimeline(bench.page);
  await bench.page.locator("body").click({ position: { x: 5, y: 5 } });
  await measure(bench, "long session open");
});
