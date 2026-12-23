import { largeDiffLines, largeDiffPath, repositoryId } from "../fixtures/world";
import { expect, goHome, openHome, settle, test, type Bench } from "../harness";

const repository = repositoryId(0);
const editorOverlayText = "Opening the diff editor";
const expandedScope = "[data-testid=expanded-diff]";
const expandKeys = "ControlOrMeta+Shift+Enter";
const watchTimeoutMs = 30_000;

interface DiffOpen {
  editor: number;
  diff: number;
  since: number;
  overlayMs: number;
  overlayFrames: number;
}

interface WatchOptions {
  scope: string;
  hash: string | null;
  overlayText: string;
  timeoutMs: number;
}

function diffHash(laneId: string, path: string | null): string {
  return `#/repositories/${repository}/lanes/${laneId}?view=diff${path ? `&path=${encodeURIComponent(path)}` : ""}`;
}

async function scriptBytesSince(bench: Bench, since: number): Promise<{ kb: number; files: number; names: string[] }> {
  return bench.page.evaluate((start) => {
    const scripts = (performance.getEntriesByType("resource") as PerformanceResourceTiming[]).filter(
      (entry) => entry.startTime >= start && (entry.initiatorType === "script" || entry.name.endsWith(".js"))
    );
    return {
      kb: scripts.reduce((sum, entry) => sum + entry.decodedBodySize, 0) / 1024,
      files: scripts.length,
      names: scripts.map((entry) => entry.name.split("/").pop() ?? "")
    };
  }, since);
}

async function armDiffWatch(bench: Bench, scope: string, hash: string | null): Promise<void> {
  await bench.page.evaluate(
    ({ scope, hash, overlayText, timeoutMs }: WatchOptions) => {
      const state = window as unknown as { __diffOpened?: Promise<DiffOpen> };
      state.__diffOpened = new Promise<DiffOpen>((resolve) => {
        let started = 0;
        let editor = 0;
        let overlayFrames = 0;
        let overlayFirst = 0;
        let overlayLast = 0;
        const overlayVisible = () =>
          [...document.querySelectorAll(`${scope} [data-slot=loading-overlay]`)].some((element) => element.textContent?.includes(overlayText));
        const check = () => {
          const now = performance.now();
          if (overlayVisible()) {
            overlayFrames++;
            overlayFirst ||= now;
            overlayLast = now;
          }
          if (!editor && document.querySelector(`${scope} .monaco-diff-editor .view-line`)) editor = now - started;
          const done = editor && document.querySelector(`${scope} .monaco-diff-editor .line-insert, ${scope} .monaco-diff-editor .char-insert`);
          if (done || now - started > timeoutMs) {
            resolve({
              editor: editor || Number.NaN,
              diff: done ? now - started : Number.NaN,
              since: started,
              overlayMs: overlayFrames > 0 ? overlayLast - overlayFirst : 0,
              overlayFrames
            });
          } else {
            requestAnimationFrame(check);
          }
        };
        const begin = (at: number) => {
          started = at;
          requestAnimationFrame(check);
        };
        if (hash) {
          begin(performance.now());
          location.hash = hash;
        } else {
          window.addEventListener("keydown", (event) => begin(event.timeStamp), { capture: true, once: true });
        }
      });
    },
    { scope, hash, overlayText: editorOverlayText, timeoutMs: watchTimeoutMs }
  );
}

function diffOpened(bench: Bench): Promise<DiffOpen> {
  return bench.page.evaluate(() => (window as unknown as { __diffOpened: Promise<DiffOpen> }).__diffOpened);
}

async function openDiff(bench: Bench, laneId: string, path: string | null): Promise<DiffOpen> {
  await armDiffWatch(bench, "", diffHash(laneId, path));
  return diffOpened(bench);
}

async function openExpanded(bench: Bench): Promise<DiffOpen> {
  await bench.page.evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
  await armDiffWatch(bench, expandedScope, null);
  await bench.page.keyboard.press(expandKeys);
  return diffOpened(bench);
}

async function closeExpanded(bench: Bench): Promise<void> {
  await bench.page.keyboard.press("Escape");
  await expect(bench.page.locator(expandedScope)).toHaveCount(0);
  await settle(bench.page, 10);
}

function recordOpen(bench: Bench, label: string, open: DiffOpen): void {
  expect(open.diff, `${label}: decorated diff within ${watchTimeoutMs} ms`).not.toBeNaN();
  bench.record(6, `${label}, editor visible`, open.editor, "ms");
  bench.record(6, `${label}, diff computed`, open.diff, "ms");
  bench.record(6, `${label}, editor overlay visible`, open.overlayMs, "ms");
  bench.record(6, `${label}, editor overlay frames`, open.overlayFrames, "frames");
}

async function diffCases(bench: Bench, latencyMs: number): Promise<void> {
  const prefix = latencyMs > 0 ? `${latencyMs} ms host latency, ` : "";
  await openHome(bench);
  bench.host.setDiffLatency(latencyMs);

  const cold = await openDiff(bench, "lane-1-2", largeDiffPath);
  recordOpen(bench, `${prefix}cold open`, cold);
  const scripts = await scriptBytesSince(bench, cold.since);
  bench.record(6, `${prefix}cold open, JS loaded`, scripts.kb, "KB");
  bench.record(6, `${prefix}cold open, JS files loaded`, scripts.files, "files");
  console.log(scripts.names.join(", "));

  await goHome(bench.page);
  recordOpen(bench, `${prefix}warm open`, await openDiff(bench, "lane-1-3", largeDiffPath));

  await goHome(bench.page);
  recordOpen(bench, `${prefix}open without path`, await openDiff(bench, "lane-1-4", null));
  await settle(bench.page, 10);

  recordOpen(bench, `${prefix}expanded first open`, await openExpanded(bench));
  await closeExpanded(bench);
  recordOpen(bench, `${prefix}expanded reopen`, await openExpanded(bench));
  await closeExpanded(bench);
}

test("06 large diff in Monaco", async ({ bench }) => {
  bench.record(6, "diff size", largeDiffLines, "lines");
  await diffCases(bench, 0);
});

test("06 large diff in Monaco, 150 ms host latency", async ({ bench }) => {
  await diffCases(bench, 150);
});
