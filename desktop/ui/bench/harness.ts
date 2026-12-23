import { appendFileSync, mkdirSync } from "node:fs";
import path from "node:path";
import { test as base, expect, type CDPSession, type Page } from "@playwright/test";
import { installProbes, type ComponentSample } from "./browser/probes";
import { createWorld } from "./fixtures/world";
import { startMockHost, type MockHost } from "./mockHost";

export const artifactsDirectory = path.resolve(import.meta.dirname, "../benchmarks/artifacts");
export const rawResultsFile = path.join(artifactsDirectory, "ui-raw.jsonl");
export const benchSide = process.env.BENCH_SIDE ?? "before";

export interface Measurement {
  finding: number;
  case: string;
  value: number;
  unit: string;
}

export interface Bench {
  page: Page;
  host: MockHost;
  cdp: CDPSession;
  record(finding: number, caseName: string, value: number, unit: string): void;
}

export const test = base.extend<{ bench: Bench }>({
  bench: async ({ page }, use, testInfo) => {
    const host = await startMockHost(createWorld());
    await page.addInitScript(installProbes);
    const cdp = await page.context().newCDPSession(page);
    await cdp.send("Performance.enable");
    mkdirSync(artifactsDirectory, { recursive: true });
    const record = (finding: number, caseName: string, value: number, unit: string) => {
      const entry = { finding, case: caseName, value, unit, side: benchSide, run: testInfo.repeatEachIndex, at: new Date().toISOString() };
      appendFileSync(rawResultsFile, `${JSON.stringify(entry)}\n`);
      console.log(`#${finding} ${caseName}: ${Math.round(value * 100) / 100} ${unit}`);
    };
    await use({ page, host, cdp, record });
    await cdp.detach().catch(() => undefined);
    await host.close();
  }
});

export { expect };

export function laneHash(repositoryId: string, laneId: string, run?: string): string {
  return `#/repositories/${repositoryId}/lanes/${laneId}${run ? `?run=${run}` : ""}`;
}

export function percentile(values: number[], fraction: number): number {
  if (values.length === 0) return 0;
  const sorted = [...values].sort((left, right) => left - right);
  return sorted[Math.min(sorted.length - 1, Math.ceil(fraction * sorted.length) - 1)];
}

export function median(values: number[]): number {
  return percentile(values, 0.5);
}

export async function waitForHost(bench: Bench): Promise<void> {
  await expect.poll(() => bench.host.clients(), { timeout: 15_000 }).toBeGreaterThan(0);
}

export async function timelineRows(page: Page): Promise<number> {
  return page.locator("[data-key]").count();
}

export async function waitForTimeline(page: Page): Promise<void> {
  await expect(page.locator("[data-key]").first()).toBeVisible({ timeout: 30_000 });
  await settle(page);
}

export async function settle(page: Page, frames = 3): Promise<void> {
  await page.evaluate(
    (count) =>
      new Promise<void>((resolve) => {
        let left = count;
        const tick = () => (--left <= 0 ? resolve() : requestAnimationFrame(tick));
        requestAnimationFrame(tick);
      }),
    frames
  );
}

export async function scrollerHandle(page: Page) {
  return page.evaluateHandle(() => {
    const row = document.querySelector("[data-key]");
    let element = row?.parentElement ?? null;
    while (element && getComputedStyle(element).overflowY !== "auto") {
      element = element.parentElement;
    }
    if (!element) throw new Error("timeline scroller not found");
    return element as HTMLElement;
  });
}

export async function loadOlderUntil(page: Page, minimumRows: number, onPage?: (rows: number, ms: number) => void): Promise<number> {
  const scroller = await scrollerHandle(page);
  let rows = await timelineRows(page);
  for (let attempt = 0; attempt < 200 && rows < minimumRows; attempt++) {
    const started = Date.now();
    const before = rows;
    await scroller.evaluate((element) => {
      element.scrollTop = 1_000;
      element.scrollTop = 0;
    });
    try {
      await expect.poll(() => timelineRows(page), { timeout: 20_000, intervals: [16, 16, 32, 50] }).toBeGreaterThan(before);
    } catch {
      break;
    }
    await settle(page, 1);
    rows = await timelineRows(page);
    onPage?.(rows, Date.now() - started);
  }
  return rows;
}

export async function loadedEvents(page: Page, sessionId: string, host: MockHost): Promise<number> {
  const firstKey = await page.locator("[data-key]").first().getAttribute("data-key");
  const first = Number(firstKey);
  return host.world.events(sessionId).filter((event) => event.sequence >= first).length;
}

export async function collectGarbage(cdp: CDPSession): Promise<void> {
  await cdp.send("HeapProfiler.collectGarbage");
}

export async function domAndHeap(bench: Bench): Promise<{ elements: number; nodes: number; heapMb: number; listeners: number }> {
  await collectGarbage(bench.cdp);
  const { metrics } = await bench.cdp.send("Performance.getMetrics");
  const metric = (name: string) => metrics.find((entry) => entry.name === name)?.value ?? 0;
  const elements = await bench.page.evaluate(() => document.getElementsByTagName("*").length);
  return { elements, nodes: metric("Nodes"), heapMb: metric("JSHeapUsedSize") / 1_048_576, listeners: metric("JSEventListeners") };
}

export async function taskSeconds(cdp: CDPSession): Promise<number> {
  const { metrics } = await cdp.send("Performance.getMetrics");
  return metrics.find((entry) => entry.name === "TaskDuration")?.value ?? 0;
}

export async function resetProbe(page: Page, trackComponents = false): Promise<void> {
  await page.evaluate((track) => {
    window.__bench.reset();
    window.__bench.trackComponents = track;
  }, trackComponents);
}

export async function commits(page: Page): Promise<number[]> {
  return page.evaluate(() => window.__bench.commits.map((commit) => commit.duration));
}

export async function components(page: Page): Promise<ComponentSample[]> {
  return page.evaluate(() =>
    Object.entries(window.__bench.components)
      .map(([name, entry]) => ({ name, renders: entry.renders, selfMs: entry.selfMs }))
      .sort((left, right) => right.selfMs - left.selfMs)
  );
}

export function liveMarker(index: number | string): string {
  return `⟦live-${index}⟧`;
}

export async function watchMarkers(page: Page, markers: string[]): Promise<void> {
  await page.evaluate((list) => {
    window.__bench.watchMarkers.push(...list);
  }, markers);
}

export async function markerTimes(page: Page): Promise<Record<string, number>> {
  return page.evaluate(() => ({ ...window.__bench.markers }));
}

export async function sampleScrollFrames(page: Page, frameCount: number, pixelsPerFrame: number): Promise<{ frames: number[]; longTasks: number[] }> {
  const scroller = await scrollerHandle(page);
  return scroller.evaluate(
    (element, options) =>
      new Promise<{ frames: number[]; longTasks: number[] }>((resolve) => {
        const frames: number[] = [];
        const longTasksBefore = window.__bench.longTasks.length;
        let last = performance.now();
        let left = options.frameCount;
        const direction = element.scrollTop > element.scrollHeight / 2 ? -1 : 1;
        const step = (now: number) => {
          frames.push(now - last);
          last = now;
          element.scrollTop += direction * options.pixelsPerFrame;
          if (--left > 0) {
            requestAnimationFrame(step);
          } else {
            resolve({ frames: frames.slice(1), longTasks: window.__bench.longTasks.slice(longTasksBefore) });
          }
        };
        requestAnimationFrame((now) => {
          last = now;
          requestAnimationFrame(step);
        });
      }),
    { frameCount, pixelsPerFrame }
  );
}

export async function startFrameSampling(page: Page): Promise<void> {
  await page.evaluate(() => {
    const state = window as unknown as { __frames?: { frames: number[]; running: boolean } };
    state.__frames = { frames: [], running: true };
    let last = performance.now();
    const step = (now: number) => {
      const frames = state.__frames;
      if (!frames?.running) return;
      frames.frames.push(now - last);
      last = now;
      requestAnimationFrame(step);
    };
    requestAnimationFrame((now) => {
      last = now;
      requestAnimationFrame(step);
    });
  });
}

export async function stopFrameSampling(page: Page): Promise<number[]> {
  return page.evaluate(() => {
    const state = window as unknown as { __frames?: { frames: number[]; running: boolean } };
    const frames = state.__frames;
    if (!frames) return [];
    frames.running = false;
    return frames.frames;
  });
}

export function delay(ms: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

export interface StreamResult {
  latencies: number[];
  commits: number[];
  frames: number[];
  longTasks: number[];
  missing: number;
}

export async function streamEvents(
  bench: Bench,
  sessionIds: string[],
  count: number,
  intervalMs: number,
  prefix: string,
  trackComponents = false,
  visibleSessionIds: string[] = sessionIds
): Promise<StreamResult> {
  const markers = Array.from({ length: count }, (_, index) => liveMarker(`${prefix}-${index}`));
  const watched = markers.filter((_, index) => visibleSessionIds.includes(sessionIds[index % sessionIds.length]));
  await resetProbe(bench.page, trackComponents);
  await watchMarkers(bench.page, watched);
  await startFrameSampling(bench.page);
  const sentAt: Record<string, number> = {};
  for (let index = 0; index < count; index++) {
    sentAt[markers[index]] = Date.now();
    bench.host.pushText(sessionIds[index % sessionIds.length], markers[index]);
    await delay(intervalMs);
  }
  await delay(1_000);
  const frames = await stopFrameSampling(bench.page);
  const seen = await markerTimes(bench.page);
  const latencies = watched.filter((marker) => seen[marker]).map((marker) => seen[marker] - sentAt[marker]);
  const longTasks = await bench.page.evaluate(() => [...window.__bench.longTasks]);
  return { latencies, commits: await commits(bench.page), frames, longTasks, missing: watched.length - latencies.length };
}

export function recordStream(bench: Bench, finding: number, label: string, result: StreamResult, options: { latency?: boolean } = {}): void {
  if (options.latency !== false) {
    bench.record(finding, `${label} event to screen p50`, median(result.latencies), "ms");
    bench.record(finding, `${label} event to screen p95`, percentile(result.latencies, 0.95), "ms");
    bench.record(finding, `${label} events not seen`, result.missing, "events");
  }
  bench.record(finding, `${label} React commits`, result.commits.length, "commits");
  bench.record(finding, `${label} commit p50`, median(result.commits), "ms");
  bench.record(finding, `${label} commit p95`, percentile(result.commits, 0.95), "ms");
  bench.record(finding, `${label} commit total`, result.commits.reduce((sum, value) => sum + value, 0), "ms");
  bench.record(finding, `${label} frame p95`, percentile(result.frames, 0.95), "ms");
  bench.record(finding, `${label} long tasks`, result.longTasks.length, "tasks");
}

export async function recordUpdates(bench: Bench, finding: number, label: string, count: number, intervalMs: number, componentNames: string[], push: (index: number) => void): Promise<void> {
  await resetProbe(bench.page, true);
  for (let index = 0; index < count; index++) {
    push(index);
    await delay(intervalMs);
  }
  await delay(1_000);
  const durations = await commits(bench.page);
  const samples = await components(bench.page);
  bench.record(finding, `${label} React commits`, durations.length, "commits");
  bench.record(finding, `${label} commit p50`, median(durations), "ms");
  bench.record(finding, `${label} commit p95`, percentile(durations, 0.95), "ms");
  bench.record(finding, `${label} commit total`, durations.reduce((sum, value) => sum + value, 0), "ms");
  for (const name of componentNames) {
    bench.record(finding, `${label} ${name} renders`, samples.find((sample) => sample.name === name)?.renders ?? 0, "renders");
  }
}

export async function recordTopComponents(bench: Bench, finding: number, label: string, top = 6): Promise<void> {
  const list = await components(bench.page);
  list.slice(0, top).forEach((entry) => {
    bench.record(finding, `${label} ${entry.name} self time`, entry.selfMs, "ms");
    bench.record(finding, `${label} ${entry.name} renders`, entry.renders, "renders");
  });
}

export async function scrollToBottom(page: Page): Promise<void> {
  const scroller = await scrollerHandle(page);
  await scroller.evaluate((element) => {
    element.scrollTop = element.scrollHeight;
  });
  await settle(page, 5);
}

export async function openApp(bench: Bench, hash = ""): Promise<void> {
  await bench.page.setViewportSize({ width: 1440, height: 900 });
  await bench.page.goto(`/${hash}`);
  await waitForHost(bench);
}

export const homeHash = "#/home";

export async function waitForHome(page: Page, frames = 10): Promise<void> {
  await expect(page.locator("[data-lane-row]").first()).toBeVisible({ timeout: 30_000 });
  await settle(page, frames);
}

export async function openHome(bench: Bench, frames = 10): Promise<void> {
  await openApp(bench, homeHash);
  await waitForHome(bench.page, frames);
}

export async function goHome(page: Page, frames = 10): Promise<void> {
  await page.evaluate((hash) => {
    location.hash = hash;
  }, homeHash);
  await waitForHome(page, frames);
}

function homeRowKey(repositoryId: string, laneId: string): string {
  return `${repositoryId}:${laneId}`;
}

export async function selectHomeLane(page: Page, repositoryId: string, laneId: string): Promise<void> {
  await page.locator(`[data-lane-row="${homeRowKey(repositoryId, laneId)}"] button`).first().click();
  await expect(page.locator(`[data-lane-row="${homeRowKey(repositoryId, laneId)}"] button[aria-current=true]`)).toBeVisible();
}

export async function selectFirstHomeLane(page: Page): Promise<void> {
  await page.locator("[data-lane-row] [data-row-main]").first().click();
  await expect(page.getByRole("log").getByRole("article").first()).toBeVisible({ timeout: 30_000 });
}

export async function selectedHomeSession(bench: Bench): Promise<string> {
  const key = await bench.page.locator("[data-lane-row]:has(button[aria-current=true])").first().getAttribute("data-lane-row");
  const plan = bench.host.world.sessions.find((entry) => key === homeRowKey(entry.session.repositoryId, entry.session.laneId) && entry.session.status === "Running");
  if (!plan) throw new Error(`no running session on the selected Home lane ${key}`);
  return plan.session.id;
}
