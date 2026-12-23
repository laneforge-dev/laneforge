import { expect, test, type Page, type Route } from "@playwright/test";
import { agentCatalog, settings } from "../src/test/fixtures";

const apiBase = "http://127.0.0.1:4174";
const repository = { id: "repo-1", name: "api-gateway", path: "/Users/test/api-gateway", baseBranch: "main", mainLaneId: "lane-main", registeredAt: "2026-12-01T10:00:00Z", taskPrefix: "API" };

function lane(id: string, name: string, kind = "Branch", overrides: Record<string, unknown> = {}) {
  return {
    id,
    repositoryId: repository.id,
    name,
    kind,
    branch: kind === "Main" ? "main" : `lf/${id}`,
    worktreePath: `/Users/test/lanes/${id}`,
    headCommit: "a".repeat(40),
    aheadBy: kind === "Main" ? 0 : 2,
    behindBy: kind === "Main" ? 0 : 7,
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

const radar = {
  repositoryId: repository.id,
  baseBranch: "main",
  baseCommit: "b".repeat(40),
  analyzedAt: "2026-12-18T10:00:00Z",
  lanes: [
    lane("lane-release", "Release prep", "Branch", { changedFiles: [{ path: "README.md", changeKind: "Modified", committed: true, uncommitted: false, additions: 12, deletions: 4 }] }),
    lane("lane-docs", "Docs refresh"),
    lane("lane-main", "main", "Main")
  ],
  overlaps: [],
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

test.describe("tooltip content", () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 860 });
    await mockHost(page);
  });

  test("shows the lane count of a repository only while it is collapsed", async ({ page }) => {
    await page.goto("/#/repositories");
    const tree = page.getByRole("navigation", { name: "Repositories" });
    const count = tree.getByRole("button", { name: /^api-gateway/ }).locator("[data-tree-count]");
    await expect(count).not.toBeVisible();
    await tree.getByRole("button", { name: "Collapse api-gateway" }).click();
    await expect(count).toBeVisible();
    await expect(count).toHaveText("2 lanes");
  });

  test("shows only the count tooltip when hovering a number inside a tree row", async ({ page }) => {
    await page.goto("/#/repositories");
    const tree = page.getByRole("navigation", { name: "Repositories" });
    await tree.getByRole("button", { name: /^Release prep/ }).locator("[data-changed-count]").hover();
    await expect(page.locator(openTooltip)).toHaveText("1 changed file");
    await expect(page.locator(openTooltip)).toHaveCount(1);
  });

  test("gives the last activity on home an absolute time", async ({ page }) => {
    await page.goto("/#/home");
    const row = page.locator(`[data-lane-row="${repository.id}:lane-release"]`);
    await row.locator("[data-row-age]").hover();
    await expect(page.locator(openTooltip)).toHaveText(/^Last activity .+ · .+\d{1,2}:\d{2}/);
  });

  test("spells out ahead and behind on the lane list", async ({ page }) => {
    await page.goto(`/#/repositories/${repository.id}`);
    const row = page.getByRole("row", { name: /^Release prep,/ });
    await row.locator("[data-lane-base]").hover();
    await expect(page.locator(openTooltip)).toHaveText("2 commits ahead of main, 7 behind · 5 or more behind, consider updating");
  });
});
