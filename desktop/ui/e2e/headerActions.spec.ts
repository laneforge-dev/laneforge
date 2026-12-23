import { expect, test, type Page, type Route } from "@playwright/test";
import { agentCatalog, settings } from "../src/test/fixtures";

const apiBase = "http://127.0.0.1:4174";
const repository = { id: "repo-1", name: "api-gateway", path: "/Users/test/api-gateway", baseBranch: "main", mainLaneId: "lane-main", registeredAt: "2026-12-01T10:00:00Z", taskPrefix: "API" };
const changedFiles = [{ path: "README.md", changeKind: "Modified", committed: false, uncommitted: true }];

function lane(id: string, name: string, kind = "Branch", files: unknown[] = []) {
  return {
    id,
    repositoryId: repository.id,
    name,
    kind,
    branch: kind === "Main" ? "main" : `lf/${name}`,
    worktreePath: `/Users/test/lanes/${name}`,
    headCommit: "a".repeat(40),
    aheadBy: kind === "Main" ? 0 : 1,
    behindBy: 0,
    hasUncommittedChanges: files.length > 0,
    changedFiles: files,
    error: null,
    createdAt: "2026-12-18T09:00:00Z",
    archivedAt: null,
    mergedAt: null,
    deletionPending: false
  };
}

const radar = {
  repositoryId: repository.id,
  baseBranch: "main",
  baseCommit: "b".repeat(40),
  analyzedAt: "2026-12-18T10:00:00Z",
  lanes: [lane("lane-release", "release", "Branch", changedFiles), lane("lane-main", "main", "Main")],
  overlaps: [],
  error: null
};

const task = {
  id: "task-12",
  repositoryId: repository.id,
  number: 12,
  key: "API-12",
  title: "Fix OAuth token refresh",
  description: "",
  status: "in-progress",
  priority: "medium",
  rank: "a",
  revision: 1,
  labels: [],
  laneIds: [],
  checklist: { done: 0, total: 0 },
  attachments: [],
  needsYou: false,
  issue: null,
  createdBy: null,
  updatedBy: null,
  createdAt: "2026-12-18T09:00:00Z",
  updatedAt: "2026-12-18T09:00:00Z",
  statusChangedAt: "2026-12-18T09:00:00Z",
  archivedAt: null,
  deletedAt: null
};

const releasePath = `/api/repos/${repository.id}/lanes/lane-release`;

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

async function mockHost(page: Page) {
  await page.route(`${apiBase}/api/**`, async (route) => {
    const request = route.request();
    const path = new URL(request.url()).pathname;
    const method = request.method();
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
      "/api/tasks": [task],
      [`/api/tasks/${task.id}`]: task,
      "/api/tasks/archived": { items: [], nextCursor: null },
      "/api/tasks/trash": { items: [], nextCursor: null },
      [`${releasePath}/history`]: { repositoryId: repository.id, laneId: "lane-release", commits: [], uncommitted: [{ path: "README.md", changeKind: "Modified" }], stashes: [] },
      [`${releasePath}/diff`]: { repositoryId: repository.id, laneId: "lane-release", baseBranch: "main", mergeBaseCommit: "b".repeat(40), headCommit: "a".repeat(40), changedFiles },
      [`${releasePath}/git`]: { branch: "lf/release", baseBranch: "main", aheadOfBase: 1, behindBase: 0, upstream: null, aheadOfUpstream: 0, behindUpstream: 0, hasRemote: true, uncommittedFiles: [{ path: "README.md", changeKind: "Modified" }], operation: "None", conflictedFiles: [], conflictMarkersRemain: false, agentRunning: false, localMergeBlocker: null, commitSubjects: ["Prepare"] },
      [`${releasePath}/pull-request`]: { gitHub: "Available", message: null, pullRequest: null }
    };
    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    if (method === "GET" && path in replies) {
      await fulfillJson(route, replies[path]);
      return;
    }
    await fulfillJson(route, { title: `Unhandled E2E route: ${method} ${path}` }, 404);
  });
}

interface HeaderAudit {
  primaries: string[];
  emphasized: string[];
}

function auditHeaders(page: Page): Promise<HeaderAudit> {
  return page.evaluate(() => {
    const name = (element: Element) => {
      const labelled = element.matches("button") ? element : (element.querySelector("button") ?? element);
      return labelled.getAttribute("aria-label") ?? labelled.textContent?.trim() ?? "";
    };
    const quiet = new Set(["ghost", "link"]);
    const headers = [...document.querySelectorAll("[data-slot=topbar]")];
    const buttons = headers.flatMap((header) => [...header.querySelectorAll("button[data-variant]:not([data-slot=toggle-group-item])")]);
    return {
      primaries: [...document.querySelectorAll("[data-header-primary]")].map(name),
      emphasized: buttons
        .filter((button) => !quiet.has(button.getAttribute("data-variant") ?? "") && !button.closest("[data-header-primary]"))
        .map((button) => `${name(button)} (${button.getAttribute("data-variant")})`)
    };
  });
}

async function expectHeaderRule(page: Page, view: string, primary: string | null) {
  await expect(page.locator("[data-slot=topbar]").first()).toBeVisible();
  await page.waitForLoadState("networkidle");
  await page.waitForTimeout(300);
  const audit = await auditHeaders(page);
  expect(audit.emphasized, `${view}: header buttons that are neither ghost nor part of the primary action`).toEqual([]);
  expect(audit.primaries, `${view}: primary actions`).toEqual(primary ? [primary] : []);
}

const lanePage = `/#/repositories/${repository.id}/lanes/lane-release`;
const repositoryPage = `/#/repositories/${repository.id}`;

const views: { name: string; url: string; primary: string | null; ready?: string }[] = [
  { name: "home", url: "/#/home", primary: "New lane…", ready: "Home" },
  { name: "tasks board", url: "/#/tasks", primary: "New task", ready: "Tasks" },
  { name: "task detail", url: `/#/tasks/${task.id}`, primary: "Start lane…", ready: "API-12" },
  { name: "tasks archive", url: "/#/tasks/archive", primary: null },
  { name: "tasks trash", url: "/#/tasks/trash", primary: null },
  { name: "repositories", url: "/#/repositories", primary: "New lane…", ready: "Repositories" },
  { name: "repository lanes", url: repositoryPage, primary: "New lane…", ready: "api-gateway" },
  { name: "repository tasks", url: `${repositoryPage}/tasks`, primary: "New task", ready: "api-gateway" },
  { name: "repository overlap", url: `${repositoryPage}/overlap`, primary: null, ready: "api-gateway" },
  { name: "repository overlap conflicts", url: `${repositoryPage}/overlap?overlap=conflicts`, primary: null, ready: "api-gateway" },
  { name: "repository overlap shared", url: `${repositoryPage}/overlap?overlap=shared`, primary: null, ready: "api-gateway" },
  { name: "repository overlap files", url: `${repositoryPage}/overlap?overlap=files`, primary: null, ready: "api-gateway" },
  { name: "repository overlap unchecked", url: `${repositoryPage}/overlap?overlap=unchecked`, primary: null, ready: "api-gateway" },
  { name: "repository settings", url: `${repositoryPage}/settings`, primary: null, ready: "api-gateway" },
  { name: "lane chat", url: lanePage, primary: "Create pull request", ready: "release" },
  { name: "lane diff", url: `${lanePage}?view=diff`, primary: "Create pull request", ready: "release" }
];

const settingsPrimaries: Record<string, string> = { Repositories: "Add repository…" };

test.describe("header actions", () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 860 });
    await mockHost(page);
  });

  for (const view of views) {
    test(`${view.name} keeps header buttons ghost except one primary action`, async ({ page }) => {
      await page.goto(view.url);
      if (view.ready) {
        await expect(page.locator("[data-slot=topbar] h2").first()).toContainText(view.ready);
      }
      await expectHeaderRule(page, view.name, view.primary);
    });
  }

  test("tasks list keeps header buttons ghost except one primary action", async ({ page }) => {
    await page.goto("/#/tasks");
    await page.getByRole("radio", { name: "List" }).click();
    await expectHeaderRule(page, "tasks list", "New task");
  });

  test("tasks import from GitHub shows the GitHub mark", async ({ page }) => {
    await page.goto("/#/tasks");
    await expect(page.locator("[data-slot=topbar]").getByRole("button", { name: "Import from GitHub" }).locator("svg[data-icon=github-mark]")).toBeVisible();
  });

  test("every settings section keeps header buttons ghost except at most one primary action", async ({ page }) => {
    await page.goto("/#/settings");
    const sections = page.getByRole("navigation", { name: "Settings sections" }).getByRole("button");
    await expect(sections.first()).toBeVisible();
    const names = (await sections.allTextContents()).map((text) => text.trim());
    expect(names).toContain("Repositories");
    for (let index = 0; index < names.length; index++) {
      await sections.nth(index).click();
      await expectHeaderRule(page, `settings ${names[index]}`, settingsPrimaries[names[index]] ?? null);
    }
  });
});
