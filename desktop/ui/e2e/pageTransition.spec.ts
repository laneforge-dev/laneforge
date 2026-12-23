import { expect, test, type Page, type Route } from "@playwright/test";
import { agentCatalog, settings } from "../src/test/fixtures";

const apiBase = "http://127.0.0.1:4174";

interface CapturedTransition {
  rootCaptured: boolean;
  pageCaptured: boolean;
  animatedParts: string[];
}

type RecordingWindow = Window & { capturedTransitions: CapturedTransition[] };

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

async function mockHost(page: Page) {
  const replies: Record<string, unknown> = {
    "/api/repos": [],
    "/api/agents": { sessions: [], next: null },
    "/api/agent-catalog": agentCatalog(),
    "/api/usage-limits": { agents: [] },
    "/api/pending-inputs": [],
    "/api/settings": settings(),
    "/api/tasks": [],
    "/api/tasks/archived": { items: [], nextCursor: null },
    "/api/tasks/trash": { items: [], nextCursor: null }
  };
  await page.route(`${apiBase}/api/**`, async (route) => {
    const path = new URL(route.request().url()).pathname;
    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    if (path in replies) {
      await fulfillJson(route, replies[path]);
      return;
    }
    await fulfillJson(route, { title: "Not found" }, 404);
  });
}

async function recordViewTransitions(page: Page) {
  await page.addInitScript(() => {
    const recording = window as unknown as RecordingWindow;
    recording.capturedTransitions = [];
    const start = document.startViewTransition.bind(document);
    const isCaptured = (name: string) => getComputedStyle(document.documentElement, `::view-transition-group(${name})`).width.endsWith("px");
    document.startViewTransition = (update) => {
      const transition = start(update);
      transition.ready.then(
        () => {
          recording.capturedTransitions.push({
            rootCaptured: isCaptured("root"),
            pageCaptured: isCaptured("lf-page"),
            animatedParts: document
              .getAnimations()
              .map((animation) => (animation.effect as KeyframeEffect).pseudoElement ?? "")
              .filter((part) => part.startsWith("::view-transition"))
          });
        },
        () => undefined
      );
      return transition;
    };
  });
}

function capturedTransitions(page: Page): Promise<CapturedTransition[]> {
  return page.evaluate(() => (window as unknown as RecordingWindow).capturedTransitions);
}

function railItem(page: Page, name: string) {
  return page.getByRole("navigation", { name: "Main" }).getByRole("button", { name, exact: true });
}

test.describe("page transitions", () => {
  test.beforeEach(async ({ page }) => {
    await mockHost(page);
    await recordViewTransitions(page);
  });

  test("fade the page without capturing the app shell around it", async ({ page }) => {
    await page.goto("/#/home");
    await expect(railItem(page, "Home")).toHaveAttribute("aria-current", "page");

    await railItem(page, "Repositories").click();
    await expect(railItem(page, "Repositories")).toHaveAttribute("aria-current", "page");

    await expect.poll(() => capturedTransitions(page)).toHaveLength(1);
    const [transition] = await capturedTransitions(page);
    expect(transition.pageCaptured).toBe(true);
    expect(transition.animatedParts).toContain("::view-transition-new(lf-page)");
    expect(transition.rootCaptured).toBe(false);
  });

  test("are skipped with reduced motion and the rail still selects the new page", async ({ page }) => {
    await page.emulateMedia({ reducedMotion: "reduce" });
    await page.goto("/#/home");
    await expect(railItem(page, "Home")).toHaveAttribute("aria-current", "page");

    await railItem(page, "Repositories").click();
    await expect(railItem(page, "Repositories")).toHaveAttribute("aria-current", "page");
    await expect(railItem(page, "Home")).not.toHaveAttribute("aria-current", "page");

    expect(await capturedTransitions(page)).toEqual([]);
    expect(await page.evaluate(() => document.getAnimations().length)).toBe(0);
  });
});
