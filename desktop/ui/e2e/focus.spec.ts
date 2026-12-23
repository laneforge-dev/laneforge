import { expect, test, type Page, type Route } from "@playwright/test";
import { agentCatalog, settings } from "../src/test/fixtures";

const apiBase = "http://127.0.0.1:4174";
const repository = { id: "repo-1", name: "api-gateway", path: "/Users/test/api-gateway", baseBranch: "main", mainLaneId: "lane-main", registeredAt: "2026-12-01T10:00:00Z", taskPrefix: "API" };
const session = {
  id: "agent-1",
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

const changedFiles = [
  { path: "src/app/App.tsx", changeKind: "Modified", committed: true, uncommitted: false },
  { path: "README.md", changeKind: "Modified", committed: false, uncommitted: true }
];
const radar = {
  repositoryId: repository.id,
  baseBranch: "main",
  baseCommit: "b".repeat(40),
  analyzedAt: "2026-12-18T10:00:00Z",
  lanes: [lane("lane-release", "release", "Branch", changedFiles), lane("lane-main", "main", "Main")],
  overlaps: [],
  error: null
};

function task(id: string, number: number, title: string, status: string, overrides: Record<string, unknown> = {}) {
  return {
    id,
    repositoryId: repository.id,
    number,
    key: `API-${number}`,
    title,
    description: "## Acceptance\n\n- [x] First step\n- [ ] Second step",
    status,
    priority: "medium",
    rank: "a",
    revision: 1,
    labels: [],
    laneIds: [],
    checklist: { done: 1, total: 2 },
    attachments: [],
    needsYou: false,
    issue: null,
    createdBy: null,
    updatedBy: null,
    createdAt: "2026-12-18T09:00:00Z",
    updatedAt: "2026-12-18T09:00:00Z",
    statusChangedAt: "2026-12-18T09:00:00Z",
    archivedAt: null,
    deletedAt: null,
    ...overrides
  };
}

const tasks = [task("task-13", 13, "Rotate the token signing keys", "todo"), task("task-12", 12, "Fix OAuth token refresh", "in-progress", { laneIds: ["lane-release"] })];
const releasePath = `/api/repos/${repository.id}/lanes/lane-release`;

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

async function mockHost(page: Page) {
  let current = settings();
  await page.route(`${apiBase}/api/**`, async (route) => {
    const request = route.request();
    const path = new URL(request.url()).pathname;
    const method = request.method();
    const replies: Record<string, unknown> = {
      "/api/repos": [repository],
      [`/api/repos/${repository.id}/radar`]: radar,
      [`/api/repos/${repository.id}/labels`]: [{ id: "label-auth", name: "auth", color: "#9b7be0" }],
      "/api/agents": { sessions: [session], next: null },
      [`/api/agents/${session.id}/events`]: [],
      "/api/agent-catalog": agentCatalog(),
      "/api/usage-limits": { agents: [] },
      "/api/pending-inputs": [],
      "/api/tasks": tasks,
      "/api/tasks/archived": { items: [], nextCursor: null },
      "/api/tasks/trash": { items: [], nextCursor: null },
      [`${releasePath}/history`]: { repositoryId: repository.id, laneId: "lane-release", commits: [], uncommitted: [{ path: "README.md", changeKind: "Modified" }], stashes: [] },
      [`${releasePath}/diff`]: { repositoryId: repository.id, laneId: "lane-release", baseBranch: "main", mergeBaseCommit: "b".repeat(40), headCommit: "a".repeat(40), changedFiles },
      [`${releasePath}/file`]: { repositoryId: repository.id, laneId: "lane-release", path: "README.md", mergeBaseCommit: "b".repeat(40), original: "# A\n", modified: "# A\n\nB\n", isBinary: false, isTooLarge: false },
      [`${releasePath}/git`]: { branch: "lf/release", baseBranch: "main", aheadOfBase: 1, behindBase: 0, upstream: null, aheadOfUpstream: 0, behindUpstream: 0, hasRemote: true, uncommittedFiles: [{ path: "README.md", changeKind: "Modified" }], operation: "None", conflictedFiles: [], conflictMarkersRemain: false, agentRunning: false, localMergeBlocker: null, commitSubjects: ["Prepare"] },
      [`${releasePath}/pull-request`]: { gitHub: "Available", message: null, pullRequest: null }
    };
    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    if (path === "/api/settings") {
      if (method !== "GET") {
        current = { ...current, ...(request.postDataJSON() as object) };
      }
      await fulfillJson(route, current);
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

async function emulateScriptFocusRing(page: Page) {
  await page.addInitScript(() => {
    const focus = HTMLElement.prototype.focus;
    HTMLElement.prototype.focus = function (options?: FocusOptions) {
      focus.call(this, { ...options, focusVisible: true } as FocusOptions);
    };
  });
}

async function freezeTransitions(page: Page) {
  await page.addInitScript(() => {
    document.addEventListener("DOMContentLoaded", () => {
      const style = document.createElement("style");
      style.textContent = "*, *::before, *::after { transition: none !important; }";
      document.head.append(style);
    });
  });
}

async function setUp(page: Page, scriptFocusRing: boolean) {
  await page.setViewportSize({ width: 1280, height: 860 });
  await freezeTransitions(page);
  if (scriptFocusRing) {
    await emulateScriptFocusRing(page);
  }
  await mockHost(page);
}

async function visibleFocusIndicator(page: Page): Promise<string | null> {
  return page.evaluate(() => {
    const active = document.activeElement;
    if (!(active instanceof HTMLElement) || active === document.body) {
      return null;
    }
    const chain: Element[] = [];
    for (let node: Element | null = active; node && chain.length < 6; node = node.parentElement) {
      chain.push(node);
    }
    const looks = () =>
      chain
        .map((node) => {
          const style = getComputedStyle(node);
          return [style.outlineStyle, style.outlineWidth, style.outlineColor, style.boxShadow, style.borderColor, style.backgroundColor, style.textDecorationLine].join(" ");
        })
        .join("\n");
    const focused = looks();
    active.blur();
    const blurred = looks();
    if (focused === blurred) {
      return null;
    }
    const name = active.getAttribute("aria-label") ?? active.textContent?.trim().slice(0, 60) ?? "";
    return `<${active.tagName.toLowerCase()} role=${active.getAttribute("role") ?? ""}> "${name}"`;
  });
}

async function clickEmptySpot(page: Page) {
  const spot = await page.evaluate(() => {
    const interactive =
      "button, a[href], input, textarea, select, label, summary, [contenteditable], [role=button], [role=tab], [role=radio], [role=switch], [role=checkbox], [role=menuitem], [role=option], [role=treeitem], [role=link], [role=slider], [data-sidebar-row], [data-task-card], [draggable=true]";
    const overlay = "[role=dialog], [role=alertdialog], [role=menu], [role=listbox], [data-radix-popper-content-wrapper], [data-sonner-toaster], [data-vaul-overlay], [data-slot$=overlay]";
    for (let y = 140; y < window.innerHeight - 20; y += 23) {
      for (let x = window.innerWidth - 40; x > 260; x -= 37) {
        const element = document.elementFromPoint(x, y);
        const dialogs = [...document.querySelectorAll("[role=dialog], [role=alertdialog]")].filter((dialog) => dialog.getClientRects().length > 0);
        const base = dialogs.at(-1);
        if (!element || (base && !base.contains(element)) || element.closest(interactive) || (!base && element.closest(overlay)) || (base && element.closest(overlay) !== base) || getComputedStyle(element).cursor === "pointer") {
          continue;
        }
        if (element.closest("[role=row], [role=gridcell], [data-lane-list], .cm-editor, [data-slot=resizable-handle]")) {
          continue;
        }
        return { x, y };
      }
    }
    return null;
  });
  expect(spot, "an empty spot to click").not.toBeNull();
  await page.mouse.click(spot!.x, spot!.y);
}

async function clickOutside(page: Page) {
  if (await page.locator("[data-focus-base]").count()) {
    await clickEmptySpot(page);
  } else {
    await page.mouse.click(8, 8);
  }
}

const overlaySelector = "[role=dialog], [role=alertdialog], [role=menu], [role=listbox], [data-radix-popper-content-wrapper]:has([role]), [data-vaul-drawer]";

async function closeOverlays(page: Page): Promise<boolean> {
  for (let attempt = 0; attempt < 5; attempt++) {
    const open = page.locator(overlaySelector).filter({ visible: true }).and(page.locator(":not([data-focus-base])"));
    if ((await open.count()) === 0) {
      return true;
    }
    if (attempt < 2) {
      await clickOutside(page);
    } else {
      const close = open.last().getByRole("button", { name: /^(Close|Cancel|Done|Not now|Keep|Back|Dismiss|OK|Got it)$/i });
      if (await close.count()) {
        await close.first().click();
      } else {
        await clickOutside(page);
      }
    }
    await page.waitForTimeout(300);
  }
  return false;
}

const skippedNames =
  /delete|remove|archive|trash|discard|merge|push|commit|stop|quit|reset|clear|sign ?out|install|import|open in|reveal|finder|terminal|editor|copy|pull request|stash|drop|resolve|deny|allow|approve|send|start|continue|take over|retry|add repo|scan|rebase|sync|publish|github|choose|browse|folder|restore|empty|export|download|update|check for|full screen|expand diff/i;

interface Offender {
  page: string;
  clicked: string;
  focused: string;
}

async function markBase(page: Page) {
  await page.evaluate(() => document.querySelectorAll("[role=dialog]").forEach((dialog) => dialog.setAttribute("data-focus-base", "")));
}

async function crawl(page: Page, url: string, ready: () => Promise<void>, offenders: Offender[]): Promise<number> {
  await page.goto(url);
  await ready();
  await markBase(page);
  const seen = new Set<string>();
  for (let step = 0; step < 120; step++) {
    const target = await page.evaluate(
      ({ seenKeys, skip }) => {
        document.querySelectorAll("[data-focus-probe]").forEach((element) => element.removeAttribute("data-focus-probe"));
        const clickable =
          "button, a[href], summary, [role=button], [role=tab], [role=radio], [role=switch], [role=checkbox], [role=link], [role=treeitem], [role=option], [tabindex='0'], [data-task-card], [data-sidebar-row]";
        const skipPattern = new RegExp(skip, "i");
        const keys = new Set(seenKeys);
        for (const element of document.querySelectorAll<HTMLElement>(clickable)) {
          if (element.closest("[aria-hidden=true], [inert], [data-sonner-toaster]") || element.matches(":disabled, [aria-disabled=true], [data-slot=scroll-area-viewport]")) {
            continue;
          }
          const box = element.getBoundingClientRect();
          if (box.width < 4 || box.height < 4 || box.bottom < 0 || box.top > window.innerHeight || getComputedStyle(element).visibility === "hidden") {
            continue;
          }
          const hit = document.elementFromPoint(box.left + box.width / 2, box.top + box.height / 2);
          if (!hit || !(element === hit || element.contains(hit))) {
            continue;
          }
          const name = (element.getAttribute("aria-label") ?? element.textContent ?? "").trim().replace(/\s+/g, " ").slice(0, 60);
          if (skipPattern.test(name) || (element instanceof HTMLAnchorElement && /^https?:/.test(element.getAttribute("href") ?? ""))) {
            continue;
          }
          const key = `${element.tagName}|${element.getAttribute("role") ?? ""}|${name}|${Math.round(box.left / 40)}|${Math.round(box.top / 40)}`;
          if (keys.has(key)) {
            continue;
          }
          element.setAttribute("data-focus-probe", "");
          return { key, name: `${element.tagName.toLowerCase()} "${name}"` };
        }
        return null;
      },
      { seenKeys: [...seen], skip: skippedNames.source }
    );
    if (!target) {
      return seen.size;
    }
    seen.add(target.key);
    await page.locator("[data-focus-probe]").click({ timeout: 2000 }).catch(() => undefined);
    await page.waitForTimeout(250);
    if (!(await closeOverlays(page))) {
      console.log(`${url}: ${target.name} left an overlay open`);
      await page.goto(url);
      await ready();
      await markBase(page);
      continue;
    }
    await clickEmptySpot(page);
    await page.waitForTimeout(100);
    const focused = await visibleFocusIndicator(page);
    if (focused) {
      offenders.push({ page: url, clicked: target.name, focused });
    }
    if (!page.url().endsWith(url)) {
      await page.goto(url);
      await ready();
      await markBase(page);
    }
  }
  return seen.size;
}

const pages: { url: string; ready: (page: Page) => Promise<void> }[] = [
  { url: "/#/home", ready: (page) => expect(page.getByRole("heading", { name: "Home" })).toBeVisible() },
  { url: "/#/tasks", ready: (page) => expect(page.getByText("Rotate the token signing keys")).toBeVisible() },
  { url: "/#/tasks/task-12", ready: (page) => expect(page.getByRole("heading", { name: "Fix OAuth token refresh" })).toBeVisible() },
  { url: "/#/repositories", ready: (page) => expect(page.getByRole("heading", { name: "Repositories" })).toBeVisible() },
  { url: `/#/repositories/${repository.id}`, ready: (page) => expect(page.getByRole("heading", { name: repository.name })).toBeVisible() },
  { url: `/#/repositories/${repository.id}/lanes/lane-release`, ready: (page) => expect(page.getByRole("heading", { name: "release", exact: true })).toBeVisible() },
  { url: `/#/repositories/${repository.id}/lanes/lane-release?view=diff`, ready: (page) => expect(page.getByRole("radio", { name: "Diff" })).toBeChecked() },
  { url: "/#/settings", ready: (page) => expect(page.getByRole("region", { name: "Settings" })).toBeVisible() }
];

for (const scriptFocusRing of [false, true]) {
  const mode = scriptFocusRing ? "when script focus shows a ring" : "with native focus rules";
  test.describe(`mouse focus ${mode}`, () => {
    for (const target of pages) {
      test(`shows no focus ring after mouse clicks on ${target.url}`, async ({ page }) => {
        test.setTimeout(240_000);
        await setUp(page, scriptFocusRing);
        const offenders: Offender[] = [];
        const clicked = await crawl(page, target.url, () => target.ready(page), offenders);
        console.log(`${target.url}: clicked ${clicked} elements`);
        expect(clicked).toBeGreaterThan(3);
        expect(offenders).toEqual([]);
      });
    }

    test("shows no focus ring after a dropdown item is picked with the mouse", async ({ page }) => {
      await setUp(page, scriptFocusRing);
      await page.goto("/#/tasks");
      const card = page.locator("[data-task-card]").filter({ hasText: "Rotate the token signing keys" });
      await card.hover();
      await card.getByRole("button", { name: /actions|more/i }).click();
      await expect(page.getByRole("menu")).toBeVisible();
      await page.getByRole("menuitem").first().click();
      await closeOverlays(page);
      await clickEmptySpot(page);
      expect(await visibleFocusIndicator(page)).toBeNull();
    });

    test("shows no focus ring after a dialog is closed with the mouse", async ({ page }) => {
      await setUp(page, scriptFocusRing);
      await page.goto("/#/tasks");
      await expect(page.getByText("Rotate the token signing keys")).toBeVisible();
      for (const close of ["Cancel", "Close"]) {
        await page.getByRole("button", { name: "New task", exact: true }).click();
        const dialog = page.getByRole("dialog");
        await expect(dialog).toBeVisible();
        expect(await page.evaluate(() => document.activeElement?.matches(":focus-visible") && !(document.activeElement instanceof HTMLInputElement || document.activeElement instanceof HTMLTextAreaElement))).toBeFalsy();
        await dialog.getByRole("button", { name: close, exact: true }).first().click();
        await expect(dialog).toHaveCount(0);
        expect(await visibleFocusIndicator(page), `after ${close}`).toBeNull();
        await clickEmptySpot(page);
        expect(await visibleFocusIndicator(page), `after ${close} and an outside click`).toBeNull();
      }
    });

    test("shows no focus ring after a select option is picked with the mouse", async ({ page }) => {
      await setUp(page, scriptFocusRing);
      await page.goto("/#/repositories");
      await page.getByRole("button", { name: "New lane…" }).first().click();
      const dialog = page.getByRole("dialog");
      await dialog.getByRole("button", { name: /^Base branch:/ }).click();
      await page.getByRole("option").first().click();
      await expect(page.getByRole("listbox")).toHaveCount(0);
      expect(await visibleFocusIndicator(page)).toBeNull();
      await dialog.getByRole("button", { name: "Cancel", exact: true }).click();
      await clickEmptySpot(page);
      expect(await visibleFocusIndicator(page)).toBeNull();
    });

    test("shows no focus ring after a toast button is clicked", async ({ page }) => {
      await setUp(page, scriptFocusRing);
      await page.context().grantPermissions(["clipboard-read", "clipboard-write"]);
      await page.goto(`/#/repositories/${repository.id}`);
      await page.locator("[data-lane-row]").first().click({ button: "right" });
      await page.getByRole("menuitem", { name: /Copy branch name/ }).click();
      const toast = page.locator("[data-sonner-toast]").filter({ hasText: "Copied lf/release" });
      await expect(toast).toBeVisible();
      await toast.hover();
      await toast.getByRole("button", { name: "Dismiss" }).click();
      await expect(toast).toHaveCount(0);
      await clickEmptySpot(page);
      expect(await visibleFocusIndicator(page)).toBeNull();
    });

    test("keeps only the current rail item highlighted after navigating away", async ({ page }) => {
      await setUp(page, scriptFocusRing);
      await page.goto("/#/home");
      const rail = page.getByRole("navigation", { name: "Main" });
      const repositories = rail.getByRole("button", { name: "Repositories", exact: true });
      const usage = rail.getByRole("button", { name: "Tasks", exact: true });
      await repositories.click();
      await expect(page.getByRole("heading", { name: "Repositories" })).toBeVisible();
      await page.getByRole("navigation", { name: "Repositories" }).getByRole("button", { name: /^release/ }).first().click();
      await page.mouse.move(900, 500);
      await page.goto("/#/settings");
      await expect(page.getByRole("region", { name: "Settings" })).toBeVisible();
      const background = (locator: typeof repositories) => locator.evaluate((element) => getComputedStyle(element).backgroundColor);
      expect(await background(repositories)).toBe(await background(usage));
      await clickEmptySpot(page);
      expect(await background(repositories)).toBe(await background(usage));
      expect(await visibleFocusIndicator(page)).toBeNull();
    });
  });
}

test("still shows the focus ring when navigating with the keyboard", async ({ page }) => {
  await setUp(page, false);
  await page.goto("/#/tasks");
  await expect(page.getByText("Rotate the token signing keys")).toBeVisible();
  await page.getByRole("button", { name: "New task", exact: true }).click();
  await page.getByRole("dialog").getByRole("button", { name: "Cancel", exact: true }).click();
  await page.keyboard.press("Tab");
  expect(await page.evaluate(() => document.activeElement?.matches(":focus-visible"))).toBe(true);
  expect(await visibleFocusIndicator(page)).not.toBeNull();
});

test("leaves no focus ring on the page heading after navigating from the command menu with the keyboard", async ({ page }) => {
  await setUp(page, false);
  await page.goto("/#/home");
  await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
  await page.keyboard.press("ControlOrMeta+K");
  const menu = page.getByRole("dialog");
  await expect(menu).toBeVisible();
  await page.keyboard.type("Tasks");
  await page.keyboard.press("Enter");
  const heading = page.getByRole("heading", { name: "Tasks", exact: true });
  await expect(heading).toBeFocused();
  expect(await heading.evaluate((element) => element.matches(":focus-visible"))).toBe(true);
  expect(await heading.evaluate((element) => getComputedStyle(element).outlineStyle)).toBe("none");
});
