import { expect, test, type Locator, type Page, type Route } from "@playwright/test";
import { agentCatalog, settings } from "../src/test/fixtures";
import { auditFocus, expectFocusNotOnBody, expectVisibleFocus } from "./focusAudit";

const apiBase = "http://127.0.0.1:4174";
const repository = { id: "repo-1", name: "api-gateway", path: "/Users/test/api-gateway", baseBranch: "main", mainLaneId: "lane-main", registeredAt: "2026-12-01T10:00:00Z", taskPrefix: "API" };
const changedFiles = [
  { path: "src/app/App.tsx", changeKind: "Modified", committed: true, uncommitted: false },
  { path: "README.md", changeKind: "Modified", committed: false, uncommitted: true }
];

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
  lanes: [lane("lane-release", "release", "Branch", changedFiles), lane("lane-docs", "docs"), lane("lane-main", "main", "Main")],
  overlaps: [],
  error: null
};

const session = {
  id: "agent-release",
  kind: "Managed",
  agentId: "claude-code",
  repositoryId: repository.id,
  laneId: "lane-release",
  externalSessionId: "session-1",
  cwd: "/Users/test/lanes/release",
  mode: "acceptEdits",
  status: "Idle",
  title: "Prepare the release",
  totalCostUsd: 0.42,
  costEstimated: false,
  isLive: false,
  createdAt: "2026-12-18T10:00:00Z",
  updatedAt: "2026-12-18T10:05:00Z",
  isConnected: false,
  queuedMessages: [],
  revision: 0
};

const textEvent = {
  sessionId: session.id,
  sequence: 1,
  kind: "Text",
  createdAt: "2026-12-18T10:04:00Z",
  text: "The release notes are ready.",
  toolName: null,
  toolUseId: null,
  toolInput: null,
  filePath: null,
  status: null,
  externalSessionId: null,
  costUsd: null,
  totalCostUsd: null,
  inputTokens: null,
  outputTokens: null,
  isError: false,
  usage: null,
  costSource: null,
  toolResultData: null
};

function approval(id: string, command: string, minute: number) {
  return {
    id,
    sessionId: session.id,
    kind: "Approval",
    source: "Managed",
    status: "Open",
    title: `Allow ${command}?`,
    detail: null,
    reason: null,
    toolName: "Bash",
    toolUseId: `tool-${id}`,
    toolInput: JSON.stringify({ command }),
    questions: [],
    laneId: session.laneId,
    action: "RunCommand",
    workingDirectory: null,
    canAllowForSession: false,
    isSubagent: false,
    createdAt: `2026-12-18T10:0${minute}:00Z`,
    resolvedAt: null
  };
}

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

function gitStatus(branch: string) {
  return { branch, baseBranch: "main", aheadOfBase: 1, behindBase: 0, upstream: null, aheadOfUpstream: 0, behindUpstream: 0, hasRemote: true, uncommittedFiles: [{ path: "README.md", changeKind: "Modified" }], operation: "None", conflictedFiles: [], conflictMarkersRemain: false, agentRunning: false, localMergeBlocker: null, commitSubjects: ["Prepare"] };
}

function laneReplies(laneId: string, branch: string): Record<string, unknown> {
  const base = `/api/repos/${repository.id}/lanes/${laneId}`;
  return {
    [`${base}/history`]: { repositoryId: repository.id, laneId, commits: [{ sha: "c".repeat(40), shortSha: "ccccccc", subject: "Prepare", author: "Test", authoredAt: "2026-12-18T09:30:00Z", files: changedFiles.slice(0, 1) }], uncommitted: [{ path: "README.md", changeKind: "Modified" }], stashes: [] },
    [`${base}/diff`]: { repositoryId: repository.id, laneId, baseBranch: "main", mergeBaseCommit: "b".repeat(40), headCommit: "a".repeat(40), changedFiles },
    [`${base}/git`]: gitStatus(branch),
    [`${base}/pull-request`]: { gitHub: "Available", message: null, pullRequest: null }
  };
}

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

async function mockHost(page: Page, options: { pending?: ReturnType<typeof approval>[] } = {}) {
  let pending = [...(options.pending ?? [])];
  await page.route(`${apiBase}/api/**`, async (route) => {
    const request = route.request();
    const path = new URL(request.url()).pathname;
    const method = request.method();
    const replies: Record<string, unknown> = {
      "/api/repos": [repository],
      [`/api/repos/${repository.id}/radar`]: radar,
      [`/api/repos/${repository.id}/labels`]: [],
      [`/api/repos/${repository.id}/issues`]: [],
      [`/api/repos/${repository.id}/branches`]: { baseBranch: "main", branches: [{ name: "main", isLane: false }] },
      "/api/agents": { sessions: [session], next: null },
      [`/api/agents/${session.id}`]: session,
      [`/api/agents/${session.id}/events`]: [textEvent],
      "/api/agent-catalog": agentCatalog(),
      "/api/usage-limits": { agents: [] },
      "/api/pending-inputs": pending,
      "/api/settings": settings(),
      "/api/tasks": [task],
      [`/api/tasks/${task.id}`]: task,
      "/api/tasks/archived": { items: [], nextCursor: null },
      "/api/tasks/trash": { items: [], nextCursor: null },
      ...laneReplies("lane-release", "lf/release"),
      ...laneReplies("lane-docs", "lf/docs")
    };
    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    const answer = /^\/api\/pending-inputs\/([^/]+)\/answer$/.exec(path);
    if (answer && method === "POST") {
      const input = pending.find((candidate) => candidate.id === answer[1]);
      pending = pending.filter((candidate) => candidate.id !== answer[1]);
      await fulfillJson(route, { ...input, status: "Answered", decision: "Allow", resolvedAt: "2026-12-18T10:09:00Z" });
      return;
    }
    if (method === "GET" && path in replies) {
      await fulfillJson(route, replies[path]);
      return;
    }
    await fulfillJson(route, { title: `Unhandled E2E route: ${method} ${path}` }, 404);
  });
}

async function settle(page: Page) {
  await page.waitForLoadState("networkidle");
  await page.evaluate(() => Promise.all(document.getAnimations().map((animation) => animation.finished.catch(() => undefined))));
}

async function scanTabStops(page: Page, where: string, limit = 45) {
  await page.mouse.move(2, page.viewportSize()!.height - 2);
  let first: string | null = null;
  let checked = 0;
  for (let index = 0; index < limit; index += 1) {
    await page.keyboard.press("Tab");
    const audit = await auditFocus(page);
    if (audit.onBody && checked > 0) {
      break;
    }
    const identity = await page.evaluate(() => {
      const element = document.activeElement;
      return element ? `${element.tagName}|${element.getAttribute("aria-label") ?? element.textContent?.slice(0, 40)}|${Math.round(element.getBoundingClientRect().top)}` : "";
    });
    if (identity === first) {
      break;
    }
    first ??= identity;
    await expectVisibleFocus(page, `${where} stop ${index + 1}`);
    checked += 1;
  }
  expect(checked, `${where}: Tab reached focusable controls`).toBeGreaterThan(3);
}

async function focusWithKeyboard(page: Page, target: Locator) {
  await target.focus();
  await page.keyboard.press("Shift+Tab");
  await page.keyboard.press("Tab");
  await expect(target).toBeFocused();
}

const lanePage = `/#/repositories/${repository.id}/lanes/lane-release`;
const docsLanePage = `/#/repositories/${repository.id}/lanes/lane-docs`;

const views = [
  { name: "home", url: "/#/home", heading: "Home" },
  { name: "tasks board", url: "/#/tasks", heading: "Tasks" },
  { name: "task detail", url: `/#/tasks/${task.id}`, heading: "API-12" },
  { name: "repositories", url: "/#/repositories", heading: "Repositories" },
  { name: "repository lanes", url: `/#/repositories/${repository.id}`, heading: "api-gateway" },
  { name: "lane chat", url: lanePage, heading: "release" },
  { name: "lane diff", url: `${lanePage}?view=diff`, heading: "release" },
  { name: "settings", url: "/#/settings", heading: "General" }
];

for (const scheme of ["dark", "light"] as const) {
  test.describe(`focus scan (${scheme})`, () => {
    test.use({ colorScheme: scheme, viewport: { width: 1280, height: 860 } });

    test.beforeEach(async ({ page }) => {
      await mockHost(page);
    });

    for (const view of views) {
      test(`${view.name} shows a visible, unclipped focus indicator on every Tab stop`, async ({ page }) => {
        await page.goto(view.url);
        await expect(page.locator("[data-slot=topbar] h2").first()).toContainText(view.heading);
        await settle(page);
        await scanTabStops(page, view.name);
      });
    }

    test("command launcher and shortcuts dialog keep focus visible and marked", async ({ page }) => {
      await page.goto("/#/home");
      await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
      await page.keyboard.press("ControlOrMeta+k");
      const launcher = page.getByRole("dialog", { name: "Command launcher" });
      await expect(launcher).toBeVisible();
      await expectVisibleFocus(page, "launcher input");
      await page.keyboard.press("ArrowDown");
      const highlighted = launcher.locator("[cmdk-item][data-selected=true]");
      await expect(highlighted).toHaveCount(1);
      expect(await highlighted.evaluate((element) => getComputedStyle(element).boxShadow)).not.toBe("none");
      await page.keyboard.press("Escape");
      await expect(launcher).toBeHidden();
      await expectFocusNotOnBody(page, "after closing the launcher");

      await page.keyboard.press("?");
      const shortcuts = page.getByRole("dialog", { name: "Keyboard shortcuts" });
      await expect(shortcuts).toBeVisible();
      await settle(page);
      await page.keyboard.press("Tab");
      await expectVisibleFocus(page, "shortcuts scroller");
    });
  });
}

test.describe("focus return", () => {
  test.use({ viewport: { width: 1280, height: 860 } });

  test("closing the Home lane panel returns focus to the row that opened it", async ({ page }) => {
    await mockHost(page);
    await page.goto("/#/home");
    const row = page.locator("[data-lane-row]").filter({ hasText: "release" }).locator("[data-row-main]");
    await focusWithKeyboard(page, row);
    await page.keyboard.press("Space");
    const panel = page.getByRole("complementary", { name: /release/ });
    await expect(panel).toBeVisible();
    await page.keyboard.press("Escape");
    await expect(row).toBeFocused();
    await expectVisibleFocus(page, "row after Escape");

    await page.keyboard.press("Space");
    await expect(panel).toBeVisible();
    await panel.getByRole("button", { name: "Close" }).focus();
    await page.keyboard.press("Enter");
    await expect(row).toBeFocused();
    await page.keyboard.press("Tab");
    await expectFocusNotOnBody(page, "Tab after closing the panel");
  });

  test("the Home row chevron opens the lane", async ({ page }) => {
    await mockHost(page);
    await page.goto("/#/home");
    await page.locator("[data-lane-row]").filter({ hasText: "release" }).getByRole("button", { name: /^Open release/ }).click();
    await expect(page).toHaveURL(/lanes\/lane-release/);
  });

  test("keyboard navigation moves focus to the new page instead of the body", async ({ page }) => {
    await mockHost(page);
    await page.goto("/#/home");
    const row = page.locator("[data-lane-row]").filter({ hasText: "release" }).locator("[data-row-main]");
    await focusWithKeyboard(page, row);
    await page.keyboard.press("Enter");
    await expect(page).toHaveURL(/lanes\/lane-release/);
    await expect(page.locator("main [data-page-heading]")).toBeFocused();

    await page.keyboard.press("g");
    await page.keyboard.press("t");
    await expect(page.getByRole("heading", { name: "Tasks" })).toBeVisible();
    await expect(page.locator("main [data-page-heading]")).toBeFocused();
    await page.keyboard.press("Tab");
    await expectVisibleFocus(page, "first Tab stop after G T");
  });

  test("resolving an approval moves focus to the next request, then to the composer", async ({ page }) => {
    await mockHost(page, { pending: [approval("pending-1", "pnpm test", 6), approval("pending-2", "pnpm build", 7)] });
    await page.goto(lanePage);
    const dock = page.locator("[data-pending-dock]");
    await expect(dock.getByRole("button", { name: "Allow once" })).toHaveCount(2);
    await expect(dock.getByRole("button", { name: "Allow once" }).first()).toBeEnabled();
    await focusWithKeyboard(page, dock.getByRole("button", { name: "Allow once" }).first());
    await page.keyboard.press("Enter");
    await expect(dock.getByRole("button", { name: "Allow once" })).toHaveCount(1);
    await expectFocusNotOnBody(page, "after the first approval");
    expect(await page.evaluate(() => Boolean(document.activeElement?.closest("[data-pending-dock]")))).toBe(true);

    await expect(dock.getByRole("button", { name: "Allow once" })).toBeEnabled();
    await focusWithKeyboard(page, dock.getByRole("button", { name: "Allow once" }));
    await page.keyboard.press("Enter");
    await expect(dock).toHaveCount(0);
    await expect(page.locator("form textarea").first()).toBeFocused();
  });

  test("the rename dialog opened from the lane menu with the mouse returns focus to the menu trigger", async ({ page }) => {
    await mockHost(page);
    await page.goto(lanePage);
    const trigger = page.getByRole("button", { name: "More lane actions" });
    await focusWithKeyboard(page, trigger);
    await page.keyboard.press("Enter");
    await page.getByRole("menuitem", { name: /Rename lane/ }).click();
    const dialog = page.getByRole("dialog");
    await expect(dialog).toBeVisible();
    await page.keyboard.press("Escape");
    await expect(dialog).toBeHidden();
    await expect(trigger).toBeFocused();
  });

  test("the task picker opened from the composer returns focus to the composer", async ({ page }) => {
    await mockHost(page);
    await page.goto(docsLanePage);
    const composer = page.locator("form textarea").first();
    await composer.click();
    await page.keyboard.press("ControlOrMeta+t");
    await expect(page.getByRole("combobox", { name: /Search tasks/i })).toBeFocused();
    await page.keyboard.press("Escape");
    await expect(composer).toBeFocused();
  });
});
