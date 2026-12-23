import { runningSessionCount } from "../fixtures/world";
import { homeHash, test, waitForHost } from "../harness";

test("09 app start to usable Home", async ({ bench }) => {
  await bench.page.setViewportSize({ width: 1440, height: 900 });
  await bench.page.addInitScript((cards) => {
    const state = window as unknown as { __usableAt?: number };
    const check = () => {
      if (document.querySelectorAll("[data-lane-row]").length >= cards) {
        state.__usableAt = performance.now();
      } else {
        requestAnimationFrame(check);
      }
    };
    requestAnimationFrame(check);
  }, runningSessionCount);
  await bench.page.goto(`/${homeHash}`);
  const usable = await bench.page.waitForFunction(() => (window as unknown as { __usableAt?: number }).__usableAt, undefined, { timeout: 30_000 });
  bench.record(9, "navigation start to cockpit with lane cards", Number(await usable.jsonValue()), "ms");
  const timing = await bench.page.evaluate(() => {
    const navigation = performance.getEntriesByType("navigation")[0] as PerformanceNavigationTiming;
    const paint = performance.getEntriesByName("first-contentful-paint")[0];
    return { domContentLoaded: navigation.domContentLoadedEventEnd, firstPaint: paint?.startTime ?? Number.NaN };
  });
  bench.record(9, "first contentful paint", timing.firstPaint, "ms");
  bench.record(9, "DOM content loaded", timing.domContentLoaded, "ms");
  await waitForHost(bench);
});
