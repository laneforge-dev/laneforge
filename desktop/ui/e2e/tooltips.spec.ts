import { expect, test, type Page, type Route } from "@playwright/test";
import { agentCatalog, settings } from "../src/test/fixtures";

const apiBase = "http://127.0.0.1:4174";
const repository = { id: "repo-1", name: "api-gateway", path: "/Users/test/api-gateway", baseBranch: "main", mainLaneId: "lane-main", registeredAt: "2026-12-01T10:00:00Z", taskPrefix: "API" };

function lane(id: string, name: string, kind = "Branch", changedFiles: unknown[] = []) {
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
    hasUncommittedChanges: changedFiles.length > 0,
    changedFiles,
    error: null,
    createdAt: "2026-12-18T09:00:00Z",
    archivedAt: null,
    mergedAt: null,
    deletionPending: false
  };
}

const changedFiles = [{ path: "README.md", changeKind: "Modified", committed: false, uncommitted: true }];
const radar = {
  repositoryId: repository.id,
  baseBranch: "main",
  baseCommit: "b".repeat(40),
  analyzedAt: "2026-12-18T10:00:00Z",
  lanes: [lane("lane-release", "release", "Branch", changedFiles), lane("lane-main", "main", "Main")],
  overlaps: [],
  error: null
};

function task(id: string, number: number, title: string, status: string) {
  return {
    id,
    repositoryId: repository.id,
    number,
    key: `API-${number}`,
    title,
    description: "",
    status,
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
}

const tasks = [task("task-13", 13, "Rotate the token signing keys", "todo"), task("task-12", 12, "Fix OAuth token refresh", "in-progress")];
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
      "/api/tasks": tasks,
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
    const taskMatch = /^\/api\/tasks\/(task-\d+)$/.exec(path);
    if (taskMatch && method === "GET") {
      await fulfillJson(route, tasks.find((candidate) => candidate.id === taskMatch[1]));
      return;
    }
    if (method === "GET" && path in replies) {
      await fulfillJson(route, replies[path]);
      return;
    }
    await fulfillJson(route, { title: `Unhandled E2E route: ${method} ${path}` }, 404);
  });
}

const openTooltip = "[data-slot=tooltip-content]:not([data-state=closed])";

async function expectNoTooltip(page: Page, moment: string) {
  await page.waitForTimeout(600);
  const shown = await page.locator(openTooltip).allTextContents();
  expect(shown, moment).toEqual([]);
}

type Overlay = "menu" | "dialog" | null;

interface Scenario {
  name: string;
  url: string;
  ready: (page: Page) => Promise<void>;
  key: string;
  overlay: Overlay;
  item?: string;
}

const taskDetail = { url: "/#/tasks/task-12", ready: (page: Page) => expect(page.getByRole("heading", { name: "API-12" })).toBeVisible() };
const board = { url: "/#/tasks", ready: (page: Page) => expect(page.getByText("Rotate the token signing keys")).toBeVisible() };
const laneView = { url: `/#/repositories/${repository.id}/lanes/lane-release`, ready: (page: Page) => expect(page.getByRole("button", { name: "Commit", exact: true })).toBeVisible() };
const home = { url: "/#/home", ready: (page: Page) => expect(page.getByRole("heading", { name: "Home" })).toBeVisible() };
const repositories = { url: "/#/repositories", ready: (page: Page) => expect(page.getByRole("heading", { name: "Repositories" })).toBeVisible() };

const scenarios: Scenario[] = [
  { name: "task detail more actions (M)", ...taskDetail, key: "m", overlay: "menu", item: "Copy key" },
  { name: "task detail copy key and title (Y)", ...taskDetail, key: "y", overlay: null },
  { name: "task detail start lane (L)", ...taskDetail, key: "l", overlay: "dialog" },
  { name: "tasks new task (C)", ...board, key: "c", overlay: "dialog" },
  { name: "tasks import (I)", ...board, key: "i", overlay: "dialog" },
  { name: "tasks archive (A)", ...board, key: "a", overlay: null },
  { name: "tasks trash (X)", ...board, key: "x", overlay: null },
  { name: "lane commit (⇧⌘C)", ...laneView, key: "ControlOrMeta+Shift+KeyC", overlay: "dialog" },
  { name: "lane ship (⇧⌘M)", ...laneView, key: "ControlOrMeta+Shift+KeyM", overlay: "dialog" },
  { name: "lane ship options (⇧⌘G)", ...laneView, key: "ControlOrMeta+Shift+KeyG", overlay: "menu" },
  { name: "lane actions (⇧⌘A)", ...laneView, key: "ControlOrMeta+Shift+KeyA", overlay: "menu" },
  { name: "lane view toggle (⇧⌘D)", ...laneView, key: "ControlOrMeta+Shift+KeyD", overlay: null },
  { name: "pane toggle (⌥⌘B)", ...repositories, key: "ControlOrMeta+Alt+KeyB", overlay: null },
  { name: "theme toggle (⇧⌘T)", ...home, key: "ControlOrMeta+Shift+KeyT", overlay: null },
  { name: "command menu (⌘K)", ...home, key: "ControlOrMeta+KeyK", overlay: "dialog" },
  { name: "shortcuts (⌘/)", ...home, key: "ControlOrMeta+Slash", overlay: "dialog" },
  { name: "shortcuts (?)", ...home, key: "Shift+Slash", overlay: "dialog" },
  { name: "settings (⌘,)", ...home, key: "ControlOrMeta+Comma", overlay: null },
  { name: "go to repositories (G R)", ...home, key: "g r", overlay: null },
  { name: "go home (G H)", ...board, key: "g h", overlay: null }
];

async function press(page: Page, key: string) {
  for (const part of key.split(" ")) {
    await page.keyboard.press(part);
  }
}

function overlayLocator(page: Page, overlay: Exclude<Overlay, null>) {
  return overlay === "menu" ? page.getByRole("menu") : page.locator("[role=dialog], [role=alertdialog]");
}

test.describe("tooltips after shortcuts", () => {
  test.use({ permissions: ["clipboard-read", "clipboard-write"] });

  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 860 });
    await mockHost(page);
  });

  for (const scenario of scenarios) {
    test(`shows no tooltip after ${scenario.name}`, async ({ page }) => {
      await page.goto(scenario.url);
      await scenario.ready(page);
      await press(page, scenario.key);
      if (!scenario.overlay) {
        await expectNoTooltip(page, "after the shortcut");
        return;
      }
      const overlay = overlayLocator(page, scenario.overlay);
      await expect(overlay.first()).toBeVisible();
      await expectNoTooltip(page, "while the overlay is open");
      await page.keyboard.press("Escape");
      await expect(overlay).toHaveCount(0);
      await expectNoTooltip(page, "after closing with Escape");
      if (scenario.overlay === "menu") {
        await press(page, scenario.key);
        await expect(overlay).toBeVisible();
        if (scenario.item) {
          await page.getByRole("menuitem", { name: scenario.item }).click();
          await page.mouse.move(640, 840);
        } else {
          await page.keyboard.press("ArrowDown");
          await page.keyboard.press("Enter");
        }
        await expect(overlay).toHaveCount(0);
        await expectNoTooltip(page, "after picking an item");
      }
    });
  }

  test("hides the tooltip of the more actions trigger when its menu opens from a click", async ({ page }) => {
    await page.goto(taskDetail.url);
    await taskDetail.ready(page);
    const trigger = page.getByRole("button", { name: "More actions for API-12" });
    await trigger.hover();
    await expect(page.locator(openTooltip)).toHaveText("More actions for API-12M");
    await trigger.click();
    await expect(page.getByRole("menu")).toBeVisible();
    await expectNoTooltip(page, "while the menu is open");
    await page.getByRole("menuitem", { name: "Copy key" }).click();
    await expect(page.getByRole("menu")).toHaveCount(0);
    await page.mouse.move(640, 840);
    await expectNoTooltip(page, "after picking an item with the mouse");
  });

  test("hides an open tooltip when its trigger's shortcut is pressed", async ({ page }) => {
    await page.goto(taskDetail.url);
    await taskDetail.ready(page);
    await page.getByRole("button", { name: "More actions for API-12" }).hover();
    await expect(page.locator(openTooltip)).toHaveText("More actions for API-12M");
    await page.keyboard.press("m");
    await expect(page.getByRole("menu")).toBeVisible();
    await expectNoTooltip(page, "while the menu is open");
  });

  test("still shows the tooltip when a trigger is reached with Tab", async ({ page }) => {
    await page.goto(taskDetail.url);
    await taskDetail.ready(page);
    for (let step = 0; step < 40; step++) {
      await page.keyboard.press("Tab");
      if ((await page.evaluate(() => document.activeElement?.getAttribute("aria-label"))) === "Copy key and title") {
        break;
      }
    }
    await expect(page.getByRole("button", { name: "Copy key and title" })).toBeFocused();
    await expect(page.locator(openTooltip)).toContainText("Copy key and title");
  });
});
