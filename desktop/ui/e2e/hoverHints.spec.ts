import { expect, test, type Page, type Route } from "@playwright/test";
import { agentCatalog, settings } from "../src/test/fixtures";

const apiBase = "http://127.0.0.1:4174";
const repository = { id: "repo-1", name: "storefront", path: "/Users/test/storefront", baseBranch: "main", mainLaneId: "lane-main", registeredAt: "2026-12-01T10:00:00Z", taskPrefix: "SF" };

function lane(id: string, name: string, kind = "Branch", overrides: Record<string, unknown> = {}) {
  return {
    id,
    repositoryId: repository.id,
    name,
    kind,
    branch: kind === "Main" ? "main" : `lf/${id}`,
    worktreePath: `/Users/test/lanes/${id}`,
    baseBranch: "main",
    headCommit: "a".repeat(40),
    aheadBy: kind === "Main" ? 0 : 1,
    behindBy: 0,
    hasUncommittedChanges: false,
    changedFiles: [],
    error: null,
    createdAt: "2026-12-18T09:00:00Z",
    archivedAt: null,
    mergedAt: null,
    deletionPending: false,
    ...overrides
  };
}

const headerFile = { path: "src/header.tsx", changeKind: "Modified", committed: true, uncommitted: false, additions: 3, deletions: 1 };

const radar = {
  repositoryId: repository.id,
  baseBranch: "main",
  baseCommit: "b".repeat(40),
  analyzedAt: "2026-12-18T10:00:00Z",
  lanes: [
    lane("lane-dark", "Dark mode", "Branch", { baseConflictFiles: ["src/theme.ts"] }),
    lane("lane-checkout", "Checkout redesign", "Branch", { changedFiles: [headerFile] }),
    lane("lane-header", "Fix header overlap", "Branch", { changedFiles: [headerFile] }),
    lane("lane-main", "main", "Main")
  ],
  overlaps: [
    {
      path: "src/header.tsx",
      risk: "Low",
      summary: { code: "Overlap.Low", text: "Both lanes edit the header.", values: {} },
      lanes: [
        { laneId: "lane-checkout", laneName: "Checkout redesign", changeKind: "Modified", committed: true, uncommitted: false },
        { laneId: "lane-header", laneName: "Fix header overlap", changeKind: "Modified", committed: true, uncommitted: false }
      ]
    }
  ],
  error: null
};

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

async function mockHost(page: Page) {
  await page.route(`${apiBase}/api/**`, async (route) => {
    const request = route.request();
    const path = new URL(request.url()).pathname;
    const replies: Record<string, unknown> = {
      "/api/repos": [repository],
      [`/api/repos/${repository.id}/radar`]: radar,
      [`/api/repos/${repository.id}/labels`]: [],
      [`/api/repos/${repository.id}/issues`]: [],
      "/api/agents": { sessions: [], next: null },
      "/api/agent-catalog": agentCatalog(),
      "/api/usage-limits": { agents: [] },
      "/api/pending-inputs": [],
      "/api/settings": settings(),
      "/api/tasks": [],
      "/api/tasks/archived": { items: [], nextCursor: null },
      "/api/tasks/trash": { items: [], nextCursor: null }
    };
    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    if (request.method() === "GET" && path in replies) {
      await fulfillJson(route, replies[path]);
      return;
    }
    await fulfillJson(route, { title: `Unhandled E2E route: ${request.method()} ${path}` }, 404);
  });
}

const openTooltip = "[data-slot=tooltip-content]:not([data-state=closed])";

test.describe("hover hints", () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 860 });
    await mockHost(page);
  });

  test("counts conflicts but not overlaps in the rail badge and shows the home keys", async ({ page }) => {
    await page.goto("/#/home");
    const attention = page.locator("[data-lane-attention]");
    await expect(attention).toHaveCount(2);
    await expect(page.getByRole("button", { name: /^1 thing needs you: Conflict: / })).toHaveCount(1);
    await expect(page.getByRole("button", { name: /^1 thing needs you: Overlap: / })).toHaveCount(1);
    await expect(page.getByText("3 lanes · 1 needs you")).toBeVisible();

    const home = page.getByRole("navigation", { name: "Main" }).getByRole("button", { name: /^Home/ });
    await expect(home).toContainText("1");
    await home.hover();
    const tooltip = page.locator(openTooltip);
    await expect(tooltip).toHaveText("Home · 1 needs you (1 conflict)GthenH");
    await expect(tooltip.locator("kbd")).toHaveText(["G", "H"]);
  });

  test("opens the overlap hint of a home row on hover", async ({ page }) => {
    await page.goto("/#/home");
    const row = page.locator(`[data-lane-row="${repository.id}:lane-checkout"]`);
    await row.getByRole("img", { name: "Overlaps with Fix header overlap" }).hover();
    await expect(page.locator(openTooltip)).toHaveText("Overlaps with Fix header overlap");
  });
});
