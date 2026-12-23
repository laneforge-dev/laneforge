import { expect, test, type Locator, type Page, type Route } from "@playwright/test";
import { SettledAxeBuilder } from "./accessibility";
import { agentCatalog, settings } from "../src/test/fixtures";
import { waitForAnimations, waitForMotionToSettle } from "./motion";

const apiBase = "http://127.0.0.1:4174";
const repository = { id: "repo-1", name: "api-gateway", path: "/Users/test/api-gateway", baseBranch: "main", mainLaneId: "lane-main", registeredAt: "2026-12-01T10:00:00Z", taskPrefix: "API" };
const website = { id: "repo-2", name: "website", path: "/Users/test/website", baseBranch: "main", mainLaneId: "lane-site-main", registeredAt: "2026-12-01T10:00:00Z", taskPrefix: null };

type Task = Record<string, unknown> & { id: string; revision: number; status: string; rank: string; description: string };
type Label = { id: string; name: string; color: string };

function task(overrides: Partial<Task> & { id: string }): Task {
  return {
    repositoryId: repository.id,
    number: 1,
    key: "API-1",
    title: "Task",
    description: "",
    status: "backlog",
    priority: "none",
    rank: "V",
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
    deletedAt: null,
    ...overrides
  };
}

const rateLimit = task({ id: "task-15", number: 15, key: "API-15", title: "Rate limit per API key", status: "backlog", rank: "a", priority: "medium" });
const signingKeys = task({ id: "task-13", number: 13, key: "API-13", title: "Rotate the token signing keys", status: "todo", rank: "a", priority: "high" });
const oauth = task({
  id: "task-12",
  number: 12,
  key: "API-12",
  title: "Fix OAuth token refresh",
  status: "in-progress",
  rank: "a",
  priority: "urgent",
  needsYou: true,
  laneIds: ["lane-oauth"],
  description: "## Acceptance\n\n- [x] Normalize token expiry\n- [ ] Retry once on timeout",
  checklist: { done: 1, total: 2 },
  createdBy: { sessionId: "session-1", agent: "codex", laneName: "lf/oauth-refresh" }
});

interface HostOptions {
  tasks?: Task[];
  repositories?: unknown[];
  moveConflict?: Task;
}

interface HostState {
  tasks: Map<string, Task>;
  requests: { method: string; path: string; body: unknown }[];
  prefixes: string[];
  defaultPrefix: string | null;
}

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

function lane(id: string, name: string, kind = "Branch") {
  return {
    id,
    repositoryId: repository.id,
    name,
    kind,
    branch: kind === "Main" ? "main" : `lf/${name}`,
    worktreePath: `/Users/test/lanes/${name}`,
    headCommit: "c".repeat(40),
    aheadBy: 0,
    behindBy: 0,
    hasUncommittedChanges: false,
    changedFiles: [],
    error: null,
    createdAt: "2026-12-18T09:00:00Z",
    archivedAt: null,
    mergedAt: null,
    deletionPending: false
  };
}

async function mockHost(page: Page, options: HostOptions = {}): Promise<HostState> {
  const state: HostState = { tasks: new Map((options.tasks ?? [rateLimit, signingKeys, oauth]).map((candidate) => [candidate.id, candidate])), requests: [], prefixes: ["API"], defaultPrefix: "API" };
  const repositories = options.repositories ?? [repository];
  const labels: Label[] = [{ id: "label-auth", name: "auth", color: "#9b7be0" }];
  let nextNumber = 20;
  let nextLabel = 1;

  const withLabelObjects = (changes: Record<string, unknown> | null) =>
    Array.isArray(changes?.labels) ? { ...changes, labels: (changes.labels as string[]).map((name) => labels.find((label) => label.name === name) ?? { id: `label-${name}`, name, color: "#8b8d98" }) } : changes;

  const patchTaskLabels = (change: (label: Label) => Label | null) => {
    for (const current of state.tasks.values()) {
      const next = (current.labels as Label[]).map(change).filter((label): label is Label => label !== null);
      save({ ...current, labels: next });
    }
  };

  const currentRepository = () => ({ ...repository, taskPrefix: state.defaultPrefix, taskPrefixes: [...state.prefixes] });

  const prefixUsage = () =>
    state.prefixes.map((prefix) => {
      const numbers = [...state.tasks.values()].filter((candidate) => String(candidate.key).startsWith(`${prefix}-`)).map((candidate) => Number(candidate.number));
      return { prefix, isDefault: prefix === state.defaultPrefix, taskCount: numbers.length, firstNumber: numbers.length ? Math.min(...numbers) : null, lastNumber: numbers.length ? Math.max(...numbers) : null };
    });

  const save = (next: Task) => {
    state.tasks.set(next.id, next);
    return next;
  };

  await page.route(`${apiBase}/api/**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;
    const method = request.method();
    const body = request.postData() ? (request.postDataJSON() as Record<string, unknown>) : null;
    if (path.startsWith("/api/tasks") || path.startsWith("/api/repos/") || path.startsWith("/api/labels/")) {
      state.requests.push({ method, path, body });
    }

    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    if (path === "/api/repos") {
      await fulfillJson(route, repositories);
      return;
    }
    if (path === `/api/repos/${repository.id}/radar`) {
      await fulfillJson(route, { repositoryId: repository.id, baseBranch: "main", baseCommit: "b".repeat(40), analyzedAt: "2026-12-18T10:00:00Z", lanes: [lane("lane-main", "main", "Main"), lane("lane-oauth", "oauth-refresh"), lane("lane-spike", "spike")], overlaps: [], error: null });
      return;
    }
    if (path === `/api/repos/${website.id}/radar`) {
      await fulfillJson(route, { repositoryId: website.id, baseBranch: "main", baseCommit: "b".repeat(40), analyzedAt: "2026-12-18T10:00:00Z", lanes: [], overlaps: [], error: null });
      return;
    }
    if (path === "/api/agents") {
      await fulfillJson(route, { sessions: [], next: null });
      return;
    }
    if (path === "/api/settings" && method === "GET") {
      await fulfillJson(route, settings());
      return;
    }
    if (path === "/api/agent-catalog") {
      await fulfillJson(route, agentCatalog());
      return;
    }
    if (path === "/api/usage-limits") {
      await fulfillJson(route, { agents: [] });
      return;
    }
    if (path === "/api/pending-inputs") {
      await fulfillJson(route, []);
      return;
    }
    if (path === "/api/tasks" && method === "GET") {
      await fulfillJson(route, [...state.tasks.values()].filter((candidate) => !candidate.archivedAt && !candidate.deletedAt));
      return;
    }
    if (path === "/api/tasks" && method === "POST") {
      const number = nextNumber++;
      await fulfillJson(route, save(task({ id: `task-${number}`, number, key: `API-${number}`, title: String(body?.title), status: String(body?.status ?? "backlog"), priority: String(body?.priority ?? "none"), description: String(body?.description ?? ""), rank: "0" })));
      return;
    }
    if (path === "/api/tasks/trash" && method === "DELETE") {
      for (const removed of [...state.tasks.values()].filter((candidate) => candidate.deletedAt)) {
        state.tasks.delete(removed.id);
      }
      await route.fulfill({ status: 204 });
      return;
    }
    if (path === "/api/tasks/trash") {
      await fulfillJson(route, { items: [...state.tasks.values()].filter((candidate) => candidate.deletedAt), nextCursor: null });
      return;
    }
    if (path === "/api/tasks/archived") {
      await fulfillJson(route, { items: [...state.tasks.values()].filter((candidate) => candidate.archivedAt && !candidate.deletedAt), nextCursor: null });
      return;
    }
    if (path === "/api/tasks/issue-repositories") {
      await fulfillJson(route, [repository.id]);
      return;
    }
    const taskMatch = /^\/api\/tasks\/([^/]+)(?:\/([a-z-]+))?$/.exec(path);
    if (taskMatch) {
      const [, id, action] = taskMatch;
      const current = state.tasks.get(id);
      if (!current) {
        await fulfillJson(route, { title: "Not found" }, 404);
        return;
      }
      if (!action && method === "GET") {
        await fulfillJson(route, current);
        return;
      }
      if (!action && method === "DELETE") {
        state.tasks.delete(id);
        await route.fulfill({ status: 204 });
        return;
      }
      const revision = Number(body?.revision);
      if (action === "check-item") {
        const lines = current.description.split("\n");
        const items = lines.map((line, at) => (/^- \[[ x]\] /.test(line) ? at : -1)).filter((at) => at >= 0);
        const at = items[Number(body?.index)];
        lines[at] = lines[at].replace(/\[[ x]\]/, body?.checked ? "[x]" : "[ ]");
        const description = lines.join("\n");
        const done = lines.filter((line) => line.startsWith("- [x]")).length;
        await fulfillJson(route, save({ ...current, description, checklist: { done, total: items.length }, revision: current.revision + 1 }));
        return;
      }
      if (action === "start-lane") {
        const additional = ((body?.additionalTaskIds as string[] | undefined) ?? []).flatMap((other) => state.tasks.get(other) ?? []);
        const linked = [current, ...additional].map((linkedTask) => save({ ...linkedTask, status: "in-progress", laneIds: [...(linkedTask.laneIds as string[]), "lane-new"], revision: linkedTask.revision + 1 }));
        await fulfillJson(route, { task: linked[0], tasks: linked, laneId: "lane-new", sessionId: body?.startAgent === false ? null : "session-new", sessionError: null });
        return;
      }
      if (revision !== current.revision) {
        await fulfillJson(route, { title: "The task changed", errorCode: "Task.RevisionConflict", current }, 409);
        return;
      }
      if (action === "move") {
        if (options.moveConflict) {
          await fulfillJson(route, { title: "The task changed", errorCode: "Task.RevisionConflict", current: save(options.moveConflict) }, 409);
          return;
        }
        await fulfillJson(route, save({ ...current, status: String(body?.status), rank: body?.afterTaskId ? "z" : "0", revision: current.revision + 1 }));
        return;
      }
      if (!action && method === "PATCH") {
        await fulfillJson(route, save({ ...current, ...withLabelObjects(body), revision: current.revision + 1 }));
        return;
      }
      const stamps: Record<string, Partial<Task>> = {
        archive: { archivedAt: "2026-12-18T11:00:00Z" },
        unarchive: { archivedAt: null },
        delete: { deletedAt: "2026-12-18T11:00:00Z" },
        restore: { deletedAt: null }
      };
      if (action && stamps[action]) {
        await fulfillJson(route, save({ ...current, ...stamps[action], revision: current.revision + 1 }));
        return;
      }
    }
    if (path === `/api/repos/${repository.id}/lanes` && method === "POST") {
      await fulfillJson(route, lane("lane-new", String(body?.name)), 201);
      return;
    }
    if (path === `/api/repos/${repository.id}/issues`) {
      await fulfillJson(route, [
        { number: 118, nodeId: "I_118", title: "Rotate the token signing keys", url: "https://github.com/acme/api/issues/118", labels: ["security"], imported: false },
        { number: 131, nodeId: "I_131", title: "Fix OAuth token refresh", url: "https://github.com/acme/api/issues/131", labels: [], imported: true }
      ]);
      return;
    }
    if (path === `/api/repos/${repository.id}/issues/import`) {
      await fulfillJson(route, [save(task({ id: "task-30", number: 30, key: "API-30", title: "Imported issue 118", issue: { number: 118, url: "https://github.com/acme/api/issues/118" }, rank: "0" }))]);
      return;
    }
    if (path === `/api/repos/${website.id}/task-prefixes` && method === "POST") {
      await fulfillJson(route, { ...website, taskPrefix: String(body?.prefix), taskPrefixes: [String(body?.prefix)] });
      return;
    }
    if (path === `/api/repos/${repository.id}/task-prefixes`) {
      if (method === "POST") {
        const added = String(body?.prefix);
        state.prefixes.push(added);
        state.defaultPrefix ??= added;
        await fulfillJson(route, currentRepository());
        return;
      }
      await fulfillJson(route, prefixUsage());
      return;
    }
    if (path === `/api/repos/${repository.id}/task-prefixes/default` && method === "PUT") {
      state.defaultPrefix = String(body?.prefix);
      await fulfillJson(route, currentRepository());
      return;
    }
    const prefixMatch = new RegExp(`^/api/repos/${repository.id}/task-prefixes/([^/]+)$`).exec(path);
    if (prefixMatch && method === "DELETE") {
      const removed = decodeURIComponent(prefixMatch[1]);
      state.prefixes = state.prefixes.filter((candidate) => candidate !== removed);
      for (const current of [...state.tasks.values()]) {
        if (String(current.key).startsWith(`${removed}-`)) {
          save({ ...current, key: `${state.defaultPrefix}-${nextNumber}`, number: nextNumber++, revision: current.revision + 1 });
        }
      }
      await fulfillJson(route, currentRepository());
      return;
    }
    if (/^\/api\/repos\/([^/]+)\/labels$/.test(path)) {
      if (method === "POST") {
        const created = { id: `label-new-${nextLabel++}`, name: String(body?.name), color: String(body?.color) };
        labels.push(created);
        await fulfillJson(route, created);
        return;
      }
      await fulfillJson(route, labels);
      return;
    }
    const labelMatch = /^\/api\/labels\/([^/]+)$/.exec(path);
    if (labelMatch) {
      const at = labels.findIndex((label) => label.id === labelMatch[1]);
      if (method === "DELETE") {
        const [removed] = labels.splice(at, 1);
        patchTaskLabels((label) => (label.id === removed.id ? null : label));
        await route.fulfill({ status: 204 });
        return;
      }
      labels[at] = { ...labels[at], ...(body as Partial<Label>) };
      const updated = labels[at];
      patchTaskLabels((label) => (label.id === updated.id ? updated : label));
      await fulfillJson(route, updated);
      return;
    }
    await fulfillJson(route, { title: `Unhandled E2E route: ${method} ${path}` }, 404);
  });

  return state;
}

function column(page: Page, name: string) {
  return page.getByRole("region", { name, exact: true });
}

function card(page: Page, title: string) {
  return page.locator("[data-task-card]").filter({ hasText: title });
}

function longTasks(): Task[] {
  const unbroken = "Refreshhandler".repeat(36).slice(0, 500);
  const longLabel = (at: number) => ({ id: `label-${at}`, name: `${at}-${"unbrokenlabel".repeat(5)}`.slice(0, 64), color: "#5b8def" });
  const attachments = Array.from({ length: 14 }, (_, at) => ({ id: `file-${at}`, name: `${at}-${"a very long attachment file name ".repeat(5)}.txt`, mediaType: "text/plain", size: 10, createdAt: "2026-12-18T09:00:00Z" }));
  return [
    task({ id: "short-1", number: 1, key: "API-1", title: "Short", labels: [{ id: "label-21", name: "a label with 21 chars", color: "#000000" }], checklist: { done: 0, total: 1 } }),
    task({ id: "long-1", number: 2, key: "API-2", title: unbroken, labels: Array.from({ length: 30 }, (_, at) => longLabel(at)), checklist: { done: 150, total: 150 }, attachments, laneIds: ["lane-oauth"], createdBy: { sessionId: "session-1", agent: "codex", laneName: "lane-name-without-a-single-space".repeat(4) } }),
    task({ id: "long-2", number: 3, key: "API-3", title: "The refresh handler reads the current token ".repeat(11), status: "todo", labels: [longLabel(1), { id: "label-ui", name: "ui", color: "#3fa37a" }], checklist: { done: 75, total: 150 } }),
    task({ id: "long-3", number: 4, key: "API-4", title: "x", status: "review", labels: [{ id: "label-frontend", name: "frontend", color: "#5b8def" }, { id: "label-new", name: "needs review", color: "#3fa37a" }], checklist: { done: 75, total: 150 } })
  ];
}

async function secondClickOfDoubleClick(page: Page): Promise<void> {
  await waitForMotionToSettle(page);
  await page.mouse.down({ clickCount: 2 });
  await page.mouse.up({ clickCount: 2 });
  await page.waitForTimeout(300);
}

async function cutOrOverflowing(page: Page, containers: string, parts: string): Promise<string[]> {
  return page.locator(containers).evaluateAll(
    (elements, selector) =>
      elements.flatMap((element) => {
        const box = element.getBoundingClientRect();
        const outside = [...element.querySelectorAll(selector)].filter((part) => {
          const inner = part.getBoundingClientRect();
          return inner.width > 0 && (inner.right > box.right + 0.5 || inner.left < box.left - 0.5);
        });
        const hardCut = [...element.querySelectorAll(selector)].filter((part) => part.scrollWidth > part.clientWidth + 1 && getComputedStyle(part).textOverflow !== "ellipsis");
        const scrolls = element.scrollWidth > element.clientWidth ? [`scrolls ${element.scrollWidth - element.clientWidth}`] : [];
        return [...scrolls, ...outside.map((part) => `outside: ${part.textContent?.slice(0, 30)}`), ...hardCut.map((part) => `cut: ${part.textContent?.slice(0, 30)}`)];
      }),
    parts
  );
}

async function openBoard(page: Page) {
  await page.goto("/#/tasks");
  await expect(page.getByRole("heading", { name: "Tasks", exact: true })).toBeVisible();
}

test.describe("tasks", () => {
  test("shows the board with provenance and the needs-you marker", async ({ page }) => {
    await mockHost(page);
    await openBoard(page);

    const progress = column(page, "In progress");
    await expect(progress.getByText("Fix OAuth token refresh")).toBeVisible();
    await expect(progress.getByText("Needs you")).toBeVisible();
    await expect(progress.getByText("lf/oauth-refresh").first()).toBeVisible();
    await expect(progress.getByText("by Codex · lf/oauth-refresh")).toBeVisible();
  });

  test("moves a card to another column by drag and drop", async ({ page }) => {
    const host = await mockHost(page);
    await openBoard(page);

    await card(page, "Rate limit per API key").dragTo(card(page, "Rotate the token signing keys"), { targetPosition: { x: 40, y: 60 } });

    await expect(column(page, "To do").getByText("Rate limit per API key")).toBeVisible();
    await expect.poll(() => host.requests.find((request) => request.path === "/api/tasks/task-15/move")?.body).toEqual({ revision: 1, status: "todo", afterTaskId: "task-13" });
  });

  test("moves a card through its menu by fading it in at the top of the new column and keeps focus on its menu", async ({ page }) => {
    await page.addInitScript(() => {
      const transforms: string[] = [];
      Object.assign(window, { cardAnimations: transforms });
      const animate = Element.prototype.animate;
      Element.prototype.animate = function (this: Element, keyframes: Keyframe[] | PropertyIndexedKeyframes | null, options?: number | KeyframeAnimationOptions) {
        if (this instanceof HTMLElement && this.dataset.taskCard === "task-12" && !this.hasAttribute("data-flip-ghost") && Array.isArray(keyframes)) {
          transforms.push(String(keyframes[0]?.transform));
        }
        return animate.call(this, keyframes, options);
      };
    });
    await mockHost(page);
    await openBoard(page);
    await expect(card(page, "Fix OAuth token refresh")).toBeVisible();
    await waitForAnimations(page);
    await page.evaluate(() => (window as unknown as { cardAnimations: string[] }).cardAnimations.splice(0));

    const trigger = card(page, "Fix OAuth token refresh").getByRole("button", { name: "More actions for API-12" });
    await trigger.click();
    await page.getByRole("menuitem", { name: "Status" }).click();
    await page.getByRole("menuitemradio", { name: "To do" }).click();

    await expect(column(page, "To do").getByText("Fix OAuth token refresh")).toBeVisible();
    await expect(trigger).toBeFocused();
    await page.keyboard.press("Escape");
    await expect(trigger).toBeFocused();
    await expect.poll(() => page.evaluate(() => (window as unknown as { cardAnimations: string[] }).cardAnimations)).toEqual(["translateY(-8px)"]);
  });

  test("takes the current task when a move conflicts", async ({ page }) => {
    await mockHost(page, { moveConflict: { ...rateLimit, title: "Rate limit per API key (edited by Codex)", status: "review", revision: 4 } });
    await openBoard(page);

    await card(page, "Rate limit per API key").dragTo(column(page, "Done"));

    await expect(page.getByText("API-15 changed in the meantime")).toBeVisible();
    await expect(column(page, "Review").getByText("Rate limit per API key (edited by Codex)")).toBeVisible();
  });

  test("creates a task from the keyboard", async ({ page }) => {
    const host = await mockHost(page);
    await openBoard(page);

    await page.keyboard.press("c");
    const dialog = page.getByRole("dialog");
    await dialog.getByRole("textbox", { name: "Title" }).fill("Document the retry headers");
    await dialog.getByRole("textbox", { name: "Description" }).fill("- [ ] Headers");
    await dialog.getByRole("button", { name: /Create task/ }).click();

    await expect(column(page, "Backlog").getByText("Document the retry headers")).toBeVisible();
    expect(host.requests.find((request) => request.method === "POST" && request.path === "/api/tasks")?.body).toEqual({
      repositoryId: repository.id,
      title: "Document the retry headers",
      status: "backlog",
      priority: "none",
      description: "- [ ] Headers"
    });
  });

  test("announces a task created on a lane page and opens it from the toast", async ({ page }) => {
    await mockHost(page);
    await page.goto(`/#/repositories/${repository.id}/lanes/lane-oauth`);
    await expect(page.getByRole("heading", { name: "oauth-refresh" })).toBeVisible();

    await page.keyboard.press("ControlOrMeta+k");
    await page.getByRole("dialog", { name: "Command launcher" }).getByRole("option", { name: /^New task/ }).click();
    const dialog = page.getByRole("dialog", { name: "New task" });
    await dialog.getByRole("textbox", { name: "Title" }).fill("Add retry metrics");
    await page.keyboard.press("ControlOrMeta+Enter");
    await expect(dialog).toHaveCount(0);

    const created = page.locator("[data-sonner-toast]").filter({ hasText: "Add retry metrics" });
    await expect(created).toContainText(/API-\d+Add retry metricscreated/);
    await created.getByRole("button", { name: "Open" }).click();

    await expect(page).toHaveURL(/#\/tasks\/task-\d+$/);
    await expect(page.locator("[data-slot=topbar]").getByRole("heading", { name: /^API-\d+$/ })).toBeVisible();
  });

  test("does not announce a task created on the task board", async ({ page }) => {
    await mockHost(page);
    await openBoard(page);

    await page.keyboard.press("c");
    const dialog = page.getByRole("dialog", { name: "New task" });
    await dialog.getByRole("textbox", { name: "Title" }).fill("Quiet task");
    await page.keyboard.press("ControlOrMeta+Enter");

    await expect(column(page, "Backlog").getByText("Quiet task")).toBeVisible();
    await expect(page.locator("[data-sonner-toast]").filter({ hasText: "Quiet task" })).toHaveCount(0);
  });

  test("submits the new task with ⌘↵ while a select has focus", async ({ page }) => {
    const host = await mockHost(page);
    await openBoard(page);

    await page.keyboard.press("c");
    const dialog = page.getByRole("dialog", { name: "New task" });
    await dialog.getByRole("textbox", { name: "Title" }).fill("Fix README typo");
    await dialog.getByRole("combobox", { name: "Priority" }).click();
    await page.getByRole("option", { name: /Medium/ }).click();
    await expect(dialog.getByRole("combobox", { name: "Priority" })).toBeFocused();
    await page.keyboard.press("ControlOrMeta+Enter");

    await expect(page.getByRole("listbox")).toHaveCount(0);
    await expect(dialog).toHaveCount(0);
    expect(host.requests.find((request) => request.method === "POST" && request.path === "/api/tasks")?.body).toMatchObject({ title: "Fix README typo", priority: "medium" });
  });

  test("shows task not found for an unknown task id", async ({ page }) => {
    const host = await mockHost(page);
    await page.goto("/#/tasks/doesnotexist");

    await expect(page.getByText("Task not found")).toBeVisible();
    await expect(page.getByRole("button", { name: "Try again" })).toHaveCount(0);
    expect(host.requests.filter((request) => request.path === "/api/tasks/doesnotexist")).toHaveLength(1);
    await page.getByRole("button", { name: "Back to tasks" }).first().click();
    await expect(page).toHaveURL(/#\/tasks$/);
  });

  test("asks for a task prefix before the first task", async ({ page }) => {
    const host = await mockHost(page, { repositories: [repository, website], tasks: [] });
    await openBoard(page);

    await page.getByRole("button", { name: /New task/ }).first().click();
    const dialog = page.getByRole("dialog", { name: "New task" });
    await dialog.getByRole("combobox", { name: "Repository" }).click();
    await page.getByRole("option", { name: "website" }).click();
    const prefix = dialog.getByRole("button", { name: /^Task prefix:/ });
    await expect(prefix).toHaveText("No prefix");
    await expect(dialog.getByRole("button", { name: /Create task/ })).toBeDisabled();
    await expect(dialog.getByText("Tasks in website need a prefix, like WEB-1.")).toBeVisible();

    await dialog.getByRole("button", { name: "Set prefix" }).click();
    const picker = page.getByRole("dialog", { name: "Task prefix for website" });
    await expect(picker.getByRole("textbox", { name: "Task prefix" })).toHaveValue("WEB");
    await picker.getByRole("textbox", { name: "Task prefix" }).fill("TOOLONGX");
    await expect(picker.getByText("Use 2 to 6 uppercase letters or digits.")).toBeVisible();
    await expect(picker.getByRole("button", { name: "Create prefix" })).toBeDisabled();
    await picker.getByRole("textbox", { name: "Task prefix" }).fill("site");
    await expect(picker.getByText("Use 2 to 6 uppercase letters or digits, for example SITE-1, SITE-2…")).toBeVisible();
    await picker.getByRole("textbox", { name: "Task prefix" }).press("Enter");

    await expect(picker).toHaveCount(0);
    await expect(prefix).toHaveCount(0);
    await expect(dialog.getByText("Tasks in website need a prefix, like WEB-1.")).toHaveCount(0);
    await expect(dialog.getByRole("button", { name: /Create task/ })).toBeEnabled();
    expect(host.requests.find((request) => request.path === `/api/repos/${website.id}/task-prefixes`)?.body).toEqual({ prefix: "SITE" });
  });

  test("adds a prefix, makes it the default and removes the old one in the settings tab", async ({ page }) => {
    const host = await mockHost(page);
    await page.goto(`/#/repositories/${repository.id}/settings`);
    const prefixes = page.getByRole("region", { name: "Task prefixes" });
    await expect(prefixes.getByText("3 tasks")).toBeVisible();

    const add = prefixes.getByRole("button", { name: "Add prefix" });
    const input = prefixes.getByRole("textbox", { name: "New task prefix" });
    const cancel = prefixes.getByRole("button", { name: "Cancel" });
    const removeApi = prefixes.getByRole("button", { name: "Remove prefix API" });
    const headingAdd = (await add.boundingBox())!;
    const removeBox = (await removeApi.boundingBox())!;
    expect(headingAdd.x + headingAdd.width).toBeCloseTo(removeBox.x + removeBox.width, 0);
    expect(headingAdd.width).toBeCloseTo(removeBox.width, 0);
    expect(headingAdd.y).toBeLessThan(removeBox.y);

    await add.click();
    await expect(input).toBeFocused();
    await expect(add).toHaveCount(1);
    await cancel.click();
    await expect(input).toHaveCount(0);
    await expect(add).toBeFocused();

    await add.click();
    await input.fill("ab");
    await input.press("Escape");
    await expect(input).toHaveCount(0);
    await expect(add).toBeFocused();

    await add.click();
    await expect(input).toBeFocused();
    const submitBox = (await add.boundingBox())!;
    const cancelBox = (await cancel.boundingBox())!;
    expect(submitBox.x + submitBox.width).toBeCloseTo(removeBox.x + removeBox.width, 0);
    expect(cancelBox.x + cancelBox.width).toBeLessThan(submitBox.x);
    await input.fill("x");
    await input.press("Enter");
    await expect(prefixes.getByRole("alert")).toHaveText("Use 2 to 6 uppercase letters or digits.");
    await input.fill("core");
    await add.click();
    await expect(input).toHaveCount(0);
    await expect(add).toBeFocused();
    await expect(prefixes.getByText("CORE", { exact: true })).toBeVisible();

    await prefixes.getByRole("button", { name: "Make default: CORE" }).click();
    await expect(prefixes.getByRole("button", { name: "Remove prefix CORE" })).toBeFocused();
    await expect(prefixes.getByRole("button", { name: "Make default: API" })).toBeVisible();

    await prefixes.getByRole("button", { name: "Remove prefix API" }).click();
    const dialog = page.getByRole("alertdialog", { name: "Remove prefix API?" });
    await expect(dialog).toContainText("3 tasks use it (API-12 to API-15). They move to CORE and get new keys.");
    await dialog.getByRole("button", { name: "Remove prefix" }).click();

    await expect(dialog).toHaveCount(0);
    await expect(prefixes.getByRole("button", { name: "Remove prefix API" })).toHaveCount(0);
    await expect(prefixes.getByRole("button", { name: "Remove prefix CORE" })).toBeFocused();
    await expect(prefixes.getByText("3 tasks")).toBeVisible();
    expect(host.requests.filter((request) => request.path.includes("/task-prefixes") && request.method !== "GET").map((request) => `${request.method} ${request.path}`)).toEqual([
      `POST /api/repos/${repository.id}/task-prefixes`,
      `PUT /api/repos/${repository.id}/task-prefixes/default`,
      `DELETE /api/repos/${repository.id}/task-prefixes/API`
    ]);
    const results = await new SettledAxeBuilder({ page }).include("main").analyze();
    expect(results.violations).toEqual([]);
  });

  test("opens the detail, checks an item and edits the description", async ({ page }) => {
    const host = await mockHost(page);
    await openBoard(page);

    await card(page, "Fix OAuth token refresh").click();
    await expect(page).toHaveURL(/#\/tasks\/task-12$/);
    await expect(page.getByRole("heading", { name: "Fix OAuth token refresh" })).toBeVisible();

    await page.getByRole("checkbox", { name: "Checklist item 2" }).click();
    await expect.poll(() => host.requests.find((request) => request.path === "/api/tasks/task-12/check-item")?.body).toEqual({ index: 1, checked: true });
    await expect(page.getByRole("checkbox", { name: "Checklist item 2" })).toBeChecked();

    await page.getByRole("button", { name: "Edit description" }).click();
    const editor = page.getByRole("textbox", { name: "Description" });
    await editor.press("Enter");
    await editor.pressSequentially("Add docs");
    await expect(editor).toHaveValue(/- \[ \] Add docs$/);
    await page.getByRole("button", { name: "Save" }).click();

    await expect(editor).toHaveCount(0);
    const patch = host.requests.find((request) => request.method === "PATCH");
    expect(patch?.body).toMatchObject({ revision: 2, description: expect.stringContaining("- [ ] Add docs") });
  });

  test("closes the description editor with Escape and asks before discarding edits", async ({ page }) => {
    const host = await mockHost(page);
    await page.goto("/#/tasks/task-12");
    await expect(page.getByRole("heading", { name: "Fix OAuth token refresh" })).toBeVisible();

    await page.getByRole("button", { name: "Edit description" }).click();
    const editor = page.getByRole("textbox", { name: "Description" });
    await editor.press("Escape");
    await expect(editor).toHaveCount(0);
    await expect(page).toHaveURL(/#\/tasks\/task-12$/);

    await page.getByRole("button", { name: "Edit description" }).click();
    await editor.pressSequentially(" draft");
    await editor.press("Escape");
    const confirm = page.getByRole("alertdialog");
    await expect(confirm).toContainText("Discard changes?");
    await expect(confirm.getByRole("button", { name: "Keep editing" })).toBeFocused();
    await page.keyboard.press("Escape");
    await expect(confirm).toHaveCount(0);
    await expect(editor).toBeFocused();
    await expect(editor).toHaveValue(/ draft$/);

    await page.getByRole("button", { name: "Full screen" }).click();
    const fullScreen = page.getByRole("textbox", { name: "Description" });
    await fullScreen.press("Escape");
    await confirm.getByRole("button", { name: "Discard" }).click();
    await expect(page.getByRole("dialog")).toHaveCount(0);
    await expect(editor).toHaveCount(0);
    await expect(page.getByText("Normalize token expiry")).toBeVisible();
    await expect(page).toHaveURL(/#\/tasks\/task-12$/);
    expect(host.requests.find((request) => request.method === "PATCH")).toBeUndefined();
  });

  test("creates, assigns, renames and clears labels from the task detail", async ({ page }) => {
    const host = await mockHost(page);
    await page.goto("/#/tasks/task-12");
    await expect(page.getByRole("heading", { name: "Fix OAuth token refresh" })).toBeVisible();

    const properties = page.getByRole("complementary", { name: "Properties" });
    await properties.getByRole("button", { name: "Labels: No labels" }).click();
    const picker = page.getByRole("dialog", { name: /^(Labels for api-gateway|Edit label)$/ });
    await expect(picker.getByRole("checkbox", { name: "auth" })).toBeVisible();
    const search = picker.getByRole("textbox", { name: "Search or create a label" });
    await search.fill("infra");
    await expect(picker.getByText("Create “infra” with Enter")).toBeVisible();
    await search.press("Enter");

    await expect(picker.getByRole("checkbox", { name: "infra" })).toHaveAttribute("aria-checked", "true");
    await expect.poll(() => host.requests.find((request) => request.method === "POST" && request.path === `/api/repos/${repository.id}/labels`)?.body).toEqual({ name: "infra", color: "#8b8d98" });
    await expect.poll(() => host.requests.filter((request) => request.path === "/api/tasks/task-12" && request.method === "PATCH").at(-1)?.body).toMatchObject({ labels: ["infra"] });

    await picker.getByRole("checkbox", { name: "auth" }).click();
    await expect(properties.getByRole("button", { name: "Labels: infra, auth" })).toBeVisible();

    await picker.getByRole("checkbox", { name: "infra" }).hover();
    await picker.getByRole("button", { name: "Edit infra" }).click();
    await expect(page.getByRole("dialog", { name: "Edit label" })).toBeVisible();
    await picker.getByRole("textbox", { name: "Label name" }).fill("infrastructure");
    await picker.getByRole("button", { name: "Save" }).click();

    await expect(picker.getByRole("checkbox", { name: "infrastructure" })).toHaveAttribute("aria-checked", "true");
    expect(host.requests.find((request) => request.method === "PATCH" && request.path.startsWith("/api/labels/"))?.body).toEqual({ name: "infrastructure" });

    await picker.getByRole("button", { name: "Clear labels" }).click();
    await expect.poll(() => host.requests.filter((request) => request.path === "/api/tasks/task-12" && request.method === "PATCH").at(-1)?.body).toMatchObject({ labels: [] });
    await expect(properties.getByRole("button", { name: "Labels: No labels" })).toBeVisible();
    await expect(picker.getByRole("button", { name: "Clear labels" })).toHaveCount(0);
  });

  test("moves a task to the trash and restores it", async ({ page }) => {
    await mockHost(page);
    await openBoard(page);

    const target = card(page, "Rotate the token signing keys");
    await target.click({ button: "right" });
    await page.getByRole("menuitem", { name: "Move to trash" }).click();
    await expect(page.getByText("API-13 moved to trash")).toBeVisible();
    await expect(target).toHaveCount(0);

    await page.getByRole("button", { name: "Trash" }).click();
    const trash = page.getByRole("list", { name: "Trash" });
    await expect(trash.getByText("Rotate the token signing keys")).toBeVisible();
    await trash.getByRole("button", { name: "Restore API-13" }).click();
    await expect(trash.getByText("Rotate the token signing keys")).toHaveCount(0);

    await page.getByRole("button", { name: "Back to tasks" }).click();
    await expect(column(page, "To do").getByText("Rotate the token signing keys")).toBeVisible();
  });

  test("deletes a trashed task permanently after confirming", async ({ page }) => {
    const host = await mockHost(page);
    await openBoard(page);

    await card(page, "Rotate the token signing keys").click({ button: "right" });
    await page.getByRole("menuitem", { name: "Move to trash" }).click();
    await page.getByRole("button", { name: "Trash" }).click();
    const trash = page.getByRole("list", { name: "Trash" });
    await trash.getByRole("button", { name: "Delete permanently: API-13" }).click();
    const confirm = page.getByRole("alertdialog");
    await expect(confirm.getByText("Delete API-13 permanently?")).toBeVisible();
    await confirm.getByRole("button", { name: "Delete permanently" }).click();

    await expect(trash.getByText("Rotate the token signing keys")).toHaveCount(0);
    expect(host.requests.some((request) => request.method === "DELETE" && request.path.endsWith(`/api/tasks/${signingKeys.id}`))).toBe(true);
  });

  test("opens the archive and the trash on their own routes from the keyboard", async ({ page }) => {
    await mockHost(page);
    await openBoard(page);

    await expect(page.getByRole("button", { name: "Trash" })).toHaveAttribute("aria-keyshortcuts", "X");
    await expect(page.getByRole("button", { name: "Archive" })).toHaveAttribute("aria-keyshortcuts", "A");
    await page.keyboard.press("x");
    await expect(page).toHaveURL(/#\/tasks\/trash$/);
    await expect(page.getByRole("heading", { name: "Trash", exact: true })).toBeVisible();
    await page.goBack();
    await expect(page).toHaveURL(/#\/tasks$/);
    await expect(page.getByRole("heading", { name: "Tasks", exact: true })).toBeVisible();

    await page.keyboard.press("a");
    await expect(page).toHaveURL(/#\/tasks\/archive$/);
    await expect(page.getByRole("heading", { name: "Archive", exact: true })).toBeVisible();
    await page.getByRole("button", { name: "Back to tasks" }).click();
    await expect(page).toHaveURL(/#\/tasks$/);
    await expect(page.getByRole("heading", { name: "Tasks", exact: true })).toBeVisible();
    await expect(page.getByRole("heading", { name: "Archive", exact: true })).toHaveCount(0);
    await page.keyboard.press("ControlOrMeta+]");
    await expect(page).toHaveURL(/#\/tasks\/archive$/);
    await expect(page.getByRole("heading", { name: "Archive", exact: true })).toBeVisible();
  });

  test("moves an archived task to the trash and deletes it permanently from its detail", async ({ page }) => {
    const host = await mockHost(page);
    await openBoard(page);

    await card(page, "Rotate the token signing keys").click({ button: "right" });
    await page.getByRole("menuitem", { name: "Archive" }).click();
    await expect(page.getByText("API-13 archived")).toBeVisible();
    await page.goto("/#/tasks/archive");
    const archive = page.getByRole("list", { name: "Archive" });
    await archive.getByRole("button", { name: "Move to trash: API-13" }).click();
    await expect(page.getByText("API-13 moved to trash")).toBeVisible();
    await expect(archive.getByText("Rotate the token signing keys")).toHaveCount(0);

    await page.goto(`/#/tasks/${signingKeys.id}`);
    await expect(page.getByText("This task is in the trash.")).toBeVisible();
    await page.getByRole("button", { name: "Delete permanently" }).click();
    await page.getByRole("alertdialog").getByRole("button", { name: "Delete permanently" }).click();

    await expect(page.getByText("This task is in the trash.")).toHaveCount(0);
    expect(host.requests.some((request) => request.method === "DELETE" && request.path.endsWith(`/api/tasks/${signingKeys.id}`))).toBe(true);
  });

  test("shows the task key, repository and status in the detail header", async ({ page }) => {
    await mockHost(page);
    await page.goto(`/#/tasks/${signingKeys.id}`);

    const header = page.locator("[data-slot=topbar]");
    await expect(header.getByRole("heading", { name: "API-13" })).toBeVisible();
    await expect(header.getByText("api-gateway · To do")).toBeVisible();
    await expect(header.getByRole("button", { name: "Copy key and title" })).toHaveAttribute("aria-keyshortcuts", "Y");
    await expect(header.getByRole("button", { name: "Start lane…" })).toHaveAttribute("aria-keyshortcuts", "L");
    await expect(header.getByRole("button", { name: "More actions for API-13" })).toHaveAttribute("aria-keyshortcuts", "M");

    await page.keyboard.press("m");
    await expect(page.getByRole("menuitem", { name: "Copy key" })).toBeVisible();
  });

  test("fits every board column into a 1280 pixel window", async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 800 });
    await mockHost(page);
    await openBoard(page);

    const board = page.getByRole("group", { name: "Task board" });
    const boardBox = await board.boundingBox();
    const doneBox = await column(page, "Done").boundingBox();
    expect(boardBox && doneBox && doneBox.x + doneBox.width <= boardBox.x + boardBox.width).toBe(true);
    await expect(column(page, "Done").getByText("Archived after 14 days")).toBeInViewport({ ratio: 1 });
  });

  test("keeps the board filter after opening a task and going back", async ({ page }) => {
    await mockHost(page);
    await openBoard(page);

    await page.getByRole("radio", { name: "List" }).click();
    await page.getByText("Rotate the token signing keys").first().click();
    await expect(page.getByRole("heading", { name: "Rotate the token signing keys" })).toBeVisible();
    await page.locator("[data-slot=topbar]").getByRole("button", { name: "Back to tasks", exact: true }).click();

    await expect(page).toHaveURL(/#\/tasks$/);
    await expect(page.getByRole("heading", { name: "Rotate the token signing keys" })).toHaveCount(0);
    await expect(page.getByRole("radio", { name: "List" })).toHaveAttribute("aria-checked", "true");
  });

  test("imports issues from GitHub", async ({ page }) => {
    const host = await mockHost(page);
    await openBoard(page);

    await page.getByRole("button", { name: "Import from GitHub" }).first().click();
    const dialog = page.getByRole("dialog");
    await dialog.getByRole("combobox", { name: "Repository" }).click();
    await page.getByRole("option", { name: "api-gateway" }).click();
    await expect(dialog.getByRole("checkbox", { name: "Import issue #131" })).toBeDisabled();
    await dialog.getByRole("checkbox", { name: "Import issue #118" }).click();
    await dialog.getByRole("button", { name: "Import 1 issue" }).click();

    await expect(page.getByText("1 issue imported")).toBeVisible();
    await expect(column(page, "Backlog").getByText("Imported issue 118")).toBeVisible();
    expect(host.requests.find((request) => request.path.endsWith("/issues/import"))?.body).toEqual({ numbers: [118] });
  });

  test("creates a lane with a typed branch name and no agent", async ({ page }) => {
    const host = await mockHost(page);
    await page.goto(`/#/tasks/${signingKeys.id}`);

    await page.getByRole("button", { name: "Start lane…" }).click();
    const dialog = page.getByRole("dialog", { name: "New lane" });
    await expect(dialog.getByTestId("task-chip")).toHaveText("API-13Rotate the token signing keys");
    await expect(dialog.getByRole("button", { name: /^Base branch:/ })).toBeVisible();
    await expect(dialog.getByRole("textbox", { name: "Branch name" })).toHaveValue("api-13-rotate-the-token-signing-keys");
    await expect(dialog.getByRole("textbox")).toHaveCount(1);
    await expect(dialog.getByTestId("agent-model-picker")).toHaveCount(0);
    await dialog.getByRole("textbox", { name: "Branch name" }).fill("");
    await dialog.getByRole("button", { name: "Create lane" }).click();
    await expect(dialog.getByText("Enter a branch name.")).toBeVisible();

    await dialog.getByRole("textbox", { name: "Branch name" }).fill("bad name");
    await expect(dialog.getByText("This is not a valid Git branch name.")).toBeVisible();
    await dialog.getByRole("textbox", { name: "Branch name" }).fill("fix/signing-keys");
    await dialog.getByRole("button", { name: "Create lane" }).click();

    await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-new/);
    expect(host.requests.find((request) => request.path.endsWith("/start-lane"))?.body).toEqual({
      branchName: "fix/signing-keys",
      startAgent: false
    });
  });

  test("links two tasks in the new lane dialog and creates the lane with both", async ({ page }) => {
    const host = await mockHost(page);
    await page.goto(`/#/tasks/${signingKeys.id}`);
    await expect(page.locator("[data-slot=topbar]").getByRole("heading", { name: "API-13" })).toBeVisible();

    await page.keyboard.press("ControlOrMeta+n");
    const dialog = page.getByRole("dialog", { name: "New lane" });
    await expect(dialog.getByTestId("task-chip")).toHaveText(["API-13Rotate the token signing keys"]);
    await expect(dialog.getByLabel("Name", { exact: true })).toHaveValue("Rotate the token signing keys");
    await expect(dialog.getByTestId("new-lane-derived-branch")).toHaveText("lf/api-13-rotate-the-token-signing-keys");
    await dialog.getByRole("button", { name: "Remove task API-13" }).click();
    await expect(dialog.getByLabel("Name", { exact: true })).toHaveValue("");

    await page.keyboard.press("ControlOrMeta+t");
    const picker = page.locator("[data-slot=popover-content]");
    await expect(picker).toHaveAttribute("data-side", "top");
    await page.getByRole("combobox", { name: "Search tasks" }).fill("signing");
    await page.keyboard.press("Enter");
    await page.getByRole("combobox", { name: "Search tasks" }).fill("rate limit");
    await page.keyboard.press("Enter");
    await page.keyboard.press("Escape");
    await expect(picker).toBeHidden();
    await expect(dialog.getByTestId("task-chip")).toHaveText(["API-13Rotate the token signing keys", "API-15Rate limit per API key"]);
    const pickerLabel = await new SettledAxeBuilder({ page }).include("[data-testid=task-picker]").withRules(["label-content-name-mismatch"]).analyze();
    expect(pickerLabel.violations).toEqual([]);
    await expect(dialog.getByTestId("agent-model-picker")).toHaveCount(0);
    await page.keyboard.press("ControlOrMeta+Enter");

    await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-new/);
    expect(host.requests.find((request) => request.path === `/api/repos/${repository.id}/lanes`)).toBeUndefined();
    expect(host.requests.find((request) => request.path.endsWith("/start-lane"))?.body).toEqual({
      laneName: "Rotate the token signing keys",
      additionalTaskIds: [rateLimit.id],
      startAgent: false
    });
    expect(host.requests.filter((request) => request.path.endsWith("/start-lane"))).toHaveLength(1);
    expect(host.tasks.get(signingKeys.id)?.status).toBe("in-progress");
    expect(host.tasks.get(rateLimit.id)?.status).toBe("in-progress");
  });

  for (const theme of ["dark", "light"] as const) {
    test(`creates a task from the new lane picker with the task dialog in ${theme} mode`, async ({ page }, testInfo) => {
      await page.emulateMedia({ colorScheme: theme });
      const host = await mockHost(page);
      await page.goto(`/#/tasks/${signingKeys.id}`);
      await expect(page.locator("[data-slot=topbar]").getByRole("heading", { name: "API-13" })).toBeVisible();

      await page.keyboard.press("ControlOrMeta+n");
      const dialog = page.getByRole("dialog", { name: "New lane" });
      await expect(dialog.getByTestId("task-chip")).toHaveText(["API-13Rotate the token signing keys"]);
      await page.keyboard.press("ControlOrMeta+t");
      const list = page.getByRole("listbox", { name: "Tasks" });
      await expect(list.getByRole("option", { name: /Rotate the token signing keys/ })).toHaveAttribute("aria-selected", "true");
      await expect(list.getByRole("option", { name: /Rotate the token signing keys/ }).getByTestId("task-picker-checkbox")).toHaveAttribute("data-state", "checked");
      await expect(list.getByRole("option", { name: "New task" })).toBeVisible();
      await page.screenshot({ path: testInfo.outputPath(`picker-v2-${theme}.png`), animations: "disabled" });

      const search = page.getByRole("combobox", { name: "Search tasks" });
      await search.fill("Add retry metrics");
      await expect(list.getByRole("option")).toHaveText(["New task"]);
      await search.press("Enter");
      const create = page.getByRole("dialog", { name: "New task" });
      await expect(create.getByRole("textbox", { name: "Title" })).toHaveValue("Add retry metrics");
      await expect(create.getByRole("textbox", { name: "Title" })).toBeFocused();
      await expect(create.getByRole("combobox", { name: "Repository" })).toHaveText(repository.name);
      await expect(create.getByRole("combobox", { name: "Status" })).toHaveText("To do");
      await page.screenshot({ path: testInfo.outputPath(`create-from-picker-${theme}.png`), animations: "disabled" });

      await page.keyboard.press("Escape");
      await expect(create).toHaveCount(0);
      await expect(dialog).toBeVisible();
      await expect(search).toBeFocused();
      await expect(dialog.getByTestId("task-chip")).toHaveText(["API-13Rotate the token signing keys"]);

      await search.fill("Add retry metrics");
      await search.press("Enter");
      await create.getByRole("textbox", { name: "Description" }).fill("- [ ] Counter per route");
      await page.keyboard.press("ControlOrMeta+Enter");
      await expect(create).toHaveCount(0);
      await expect(list.getByRole("option", { name: /Add retry metrics/ })).toHaveAttribute("aria-selected", "true");
      await page.keyboard.press("Escape");
      await expect(list).toBeHidden();
      await expect(dialog).toBeVisible();
      await expect(dialog.getByTestId("task-chip")).toHaveText(["API-13Rotate the token signing keys", "API-20Add retry metrics"]);
      expect(host.requests.filter((request) => request.method === "POST" && request.path === "/api/tasks").map((request) => request.body)).toEqual([
        { repositoryId: repository.id, title: "Add retry metrics", status: "todo", priority: "none", description: "- [ ] Counter per route" }
      ]);
    });
  }

  test("puts the new lane dialog behind the stacked task dialog and keeps its shortcuts quiet", async ({ page }) => {
    await mockHost(page);
    await page.goto(`/#/tasks/${signingKeys.id}`);
    await expect(page.locator("[data-slot=topbar]").getByRole("heading", { name: "API-13" })).toBeVisible();

    await page.keyboard.press("ControlOrMeta+n");
    const lane = page.locator("[data-slot=dialog-content]").filter({ has: page.getByTestId("new-lane-branch-line") });
    await expect(lane).toBeVisible();
    await page.keyboard.press("ControlOrMeta+t");
    const search = page.getByRole("combobox", { name: "Search tasks" });
    await search.fill("Add retry metrics");
    await search.press("Enter");
    const create = page.getByRole("dialog", { name: "New task" });
    await expect(create).toBeVisible();

    await expect(lane).toHaveAttribute("data-behind", "true");
    await expect(create).not.toHaveAttribute("data-behind");
    await expect(page.locator("[data-slot=dialog-overlay]")).toHaveCount(2);
    await expect(page.locator("[data-slot=dialog-overlay]").last()).toHaveAttribute("data-stacked", "true");

    await page.keyboard.press("ControlOrMeta+f");
    await expect(create.getByRole("textbox", { name: "Title" })).toBeFocused();

    await page.keyboard.press("Escape");
    await expect(create).toHaveCount(0);
    await page.keyboard.press("Escape");
    await expect(lane).not.toHaveAttribute("data-behind");
    await page.keyboard.press("ControlOrMeta+t");
    await expect(page.getByRole("listbox", { name: "Tasks" })).toBeVisible();
  });

  test("focuses the task search with the find shortcut and fades out cards that no longer match", async ({ page }) => {
    await mockHost(page);
    await openBoard(page);
    await expect(card(page, "Fix OAuth token refresh")).toBeVisible();
    await waitForAnimations(page);
    const before = await card(page, "Rate limit per API key").boundingBox();
    await page.evaluate(() => {
      const seen = { ghosts: 0, boxes: [] as { x: number; y: number }[] };
      Object.assign(window, { flipGhosts: seen });
      new MutationObserver((records) => {
        seen.ghosts = Math.max(seen.ghosts, document.querySelectorAll("[data-flip-ghost]").length);
        for (const node of records.flatMap((record) => [...record.addedNodes])) {
          if (node instanceof HTMLElement && node.hasAttribute("data-flip-ghost") && node.textContent?.includes("Rate limit per API key")) {
            const box = node.getBoundingClientRect();
            seen.boxes.push({ x: box.x, y: box.y });
          }
        }
      }).observe(document.body, { childList: true, subtree: true });
    });

    await page.keyboard.press("ControlOrMeta+f");
    const search = page.getByRole("textbox", { name: "Search tasks" });
    await expect(search).toBeFocused();
    await page.keyboard.type("OAuth");

    await expect(card(page, "Fix OAuth token refresh")).toBeVisible();
    await expect(card(page, "Rate limit per API key")).toHaveCount(0);
    const seen = await page.evaluate(() => (window as unknown as { flipGhosts: { ghosts: number; boxes: { x: number; y: number }[] } }).flipGhosts);
    expect(seen.ghosts).toBeGreaterThanOrEqual(1);
    expect(seen.boxes[0].x).toBeCloseTo(before!.x, 0);
    expect(seen.boxes[0].y).toBeCloseTo(before!.y, 0);
    await expect(page.locator("[data-flip-ghost]")).toHaveCount(0);

    await page.keyboard.press("Escape");
    await expect(search).toHaveValue("");
    await expect(search).toBeFocused();
    await page.keyboard.press("Escape");
    await expect(search).not.toBeFocused();
  });

  test("focuses the repository tree search with the find shortcut", async ({ page }) => {
    await mockHost(page, { repositories: [repository, website] });
    await page.goto("/#/repositories");
    const tree = page.getByRole("navigation", { name: "Repositories" });
    await expect(tree.getByRole("button", { name: /^website/ })).toBeVisible();

    await page.keyboard.press("ControlOrMeta+f");
    await expect(page.getByRole("textbox", { name: "Search repositories and lanes" })).toBeFocused();
    await page.keyboard.type("gateway");

    await expect(tree.getByRole("button", { name: /^api-gateway/ })).toBeVisible();
    await expect(tree.getByRole("button", { name: /^website/ })).toHaveCount(0);
  });

  test("focuses the settings search with the find shortcut", async ({ page }) => {
    await mockHost(page);
    await page.goto("/#/settings");
    await expect(page.getByRole("heading", { level: 2, name: "General" })).toBeVisible();

    await page.keyboard.press("ControlOrMeta+f");
    const search = page.getByRole("textbox", { name: "Search settings" });
    await expect(search).toBeFocused();
    await page.keyboard.type("theme");

    await expect(page.getByRole("heading", { level: 2, name: /Appearance/ })).toBeVisible();
    await expect(page.getByRole("heading", { level: 2, name: "General" })).toHaveCount(0);
  });

  test("clears the label filter from its menu and the rest with Clear filters", async ({ page }) => {
    const auth = { id: "label-auth", name: "auth", color: "#9b7be0" };
    await mockHost(page, { tasks: [{ ...rateLimit, labels: [auth] }, signingKeys, oauth] });
    await openBoard(page);
    const clearFilters = page.getByRole("button", { name: "Clear filters" });
    await expect(clearFilters).toHaveAttribute("aria-disabled", "true");

    await page.getByRole("button", { name: "Labels" }).click();
    await page.getByRole("menuitemcheckbox", { name: "auth" }).click();
    await page.keyboard.press("Escape");
    await page.getByRole("button", { name: "Priority" }).click();
    await page.getByRole("menuitemcheckbox", { name: /High$/ }).click();
    await page.keyboard.press("Escape");

    await expect(card(page, "Rate limit per API key")).toHaveCount(0);
    await expect(card(page, "Rotate the token signing keys")).toHaveCount(0);
    await expect(page.getByText("No tasks match the filter")).toBeVisible();

    await page.getByRole("button", { name: "Label: auth" }).click();
    await page.getByRole("menuitem", { name: "Clear filter" }).click();
    await expect(page.getByRole("button", { name: "Labels" })).toBeVisible();
    await expect(card(page, "Rotate the token signing keys")).toBeVisible();
    await expect(card(page, "Rate limit per API key")).toHaveCount(0);
    await expect(clearFilters).not.toHaveAttribute("aria-disabled");

    await clearFilters.click();
    await expect(page.getByRole("button", { name: "Priority" })).toBeVisible();
    await expect(card(page, "Rate limit per API key")).toBeVisible();
    await expect(card(page, "Fix OAuth token refresh")).toBeVisible();
    await expect(clearFilters).toHaveAttribute("aria-disabled", "true");
  });

  for (const leave of [
    { way: "the sidebar", go: (page: Page) => page.getByRole("link", { name: "Home" }).or(page.getByRole("button", { name: "Home" })).first().click() },
    { way: "the back button", go: (page: Page) => page.locator("[data-slot=topbar]").getByRole("button", { name: "Back to tasks", exact: true }).click() },
    { way: "the back shortcut", go: (page: Page) => page.keyboard.press("ControlOrMeta+[") },
    { way: "the browser history", go: (page: Page) => page.goBack() },
    {
      way: "the command menu",
      go: async (page: Page) => {
        await page.getByRole("textbox", { name: "Description" }).blur();
        await page.keyboard.press("ControlOrMeta+k");
        await page.getByRole("dialog", { name: "Command launcher" }).getByRole("option", { name: /Home/ }).first().click();
      }
    }
  ]) {
    test(`keeps an unsaved description after leaving through ${leave.way}`, async ({ page }) => {
      const host = await mockHost(page);
      await openBoard(page);
      await card(page, "Fix OAuth token refresh").click();
      await page.getByRole("button", { name: "Edit description" }).click();
      const editor = page.getByRole("textbox", { name: "Description" });
      await editor.pressSequentially(" and a draft");

      await leave.go(page);
      await expect(page).not.toHaveURL(/#\/tasks\/task-12$/);
      await expect(editor).toHaveCount(0);
      await page.goto("/#/tasks/task-12");

      await expect(editor).toHaveValue(/ and a draft$/);
      await editor.press("Escape");
      await page.getByRole("alertdialog").getByRole("button", { name: "Discard" }).click();
      await expect(editor).toHaveCount(0);
      expect(host.requests.find((request) => request.method === "PATCH")).toBeUndefined();
    });
  }

  test("does not open a confirmation when the trash button is double-clicked", async ({ page }) => {
    await mockHost(page, { tasks: [rateLimit, ...Array.from({ length: 12 }, (_, at) => task({ id: `gone-${at}`, number: 40 + at, key: `API-${40 + at}`, title: `Gone ${at}`, deletedAt: "2026-12-18T11:00:00Z" }))] });
    for (const path of ["/#/tasks", `/#/repositories/${repository.id}/tasks`]) {
      await page.goto(path);
      await expect(card(page, "Rate limit per API key")).toBeVisible();
      await waitForAnimations(page);
      await page.getByRole("button", { name: "Trash", exact: true }).click();
      await expect(page.getByRole("list", { name: "Trash" }).getByText("Gone 11")).toBeVisible();
      await secondClickOfDoubleClick(page);
      await expect(page.getByRole("alertdialog")).toHaveCount(0);
      await expect(page).not.toHaveURL(/#\/tasks\/gone-/);
      await page.getByRole("button", { name: "Back to tasks" }).click();
      await expect(card(page, "Rate limit per API key")).toBeVisible();
    }
  });

  test("does not offer to delete for good when move to trash is double-clicked in the detail", async ({ page }) => {
    await mockHost(page, { tasks: [task({ id: "task-3", number: 3, key: "API-3", title: "Old work", archivedAt: "2026-12-18T11:00:00Z" })] });
    await page.goto("/#/tasks/task-3");
    await page.getByRole("button", { name: "Move to trash" }).click();
    await expect(page.getByText("This task is in the trash.")).toBeVisible();
    await secondClickOfDoubleClick(page);
    await expect(page.getByRole("alertdialog")).toHaveCount(0);
  });

  test("says that a task restored from the trash went back to the archive", async ({ page }) => {
    await mockHost(page, { tasks: [task({ id: "task-3", number: 3, key: "API-3", title: "Old work", archivedAt: "2026-12-10T11:00:00Z", deletedAt: "2026-12-18T11:00:00Z" })] });
    await page.goto("/#/tasks/trash");
    await page.getByRole("button", { name: "Restore API-3" }).click();
    await expect(page.getByText("API-3 restored to the archive")).toBeVisible();
  });

  test("keeps the canceled column while a filter hides its tasks", async ({ page }) => {
    await mockHost(page, { tasks: [rateLimit, task({ id: "task-9", number: 9, key: "API-9", title: "Dropped", status: "cancelled" })] });
    await openBoard(page);
    await expect(column(page, "Canceled")).toBeVisible();
    const before = await column(page, "Backlog").boundingBox();
    await page.getByRole("textbox", { name: "Search tasks" }).fill("Rate limit");
    await expect(card(page, "Dropped")).toHaveCount(0);
    await expect(column(page, "Canceled")).toBeVisible();
    expect(await column(page, "Backlog").boundingBox()).toEqual(before);
  });

  test("keeps long label names inside the label filter menu", async ({ page }) => {
    await mockHost(page, { tasks: longTasks() });
    await openBoard(page);
    await page.getByRole("button", { name: "Labels", exact: true }).click();
    await expect(page.getByRole("menuitemcheckbox", { name: "needs review" })).toBeVisible();
    await waitForMotionToSettle(page);
    expect(await cutOrOverflowing(page, "[role=menu]", "[role=menuitemcheckbox], [role=menuitemcheckbox] > *")).toEqual([]);
  });

  for (const theme of ["dark", "light"] as const) {
    for (const width of [800, 1200, 1720]) {
      test(`keeps long names inside their containers at ${width} px in ${theme} mode`, async ({ page }, testInfo) => {
        await page.emulateMedia({ colorScheme: theme, reducedMotion: "reduce" });
        await page.setViewportSize({ width, height: 800 });
        await mockHost(page, { tasks: longTasks() });
        await openBoard(page);
        await expect(card(page, "Short")).toBeVisible();
        await page.screenshot({ path: testInfo.outputPath("board.png"), animations: "disabled" });
        expect(await cutOrOverflowing(page, "[data-status]", "[data-task-card]")).toEqual([]);
        expect(await cutOrOverflowing(page, "[data-task-card]", "[data-slot=badge], [data-task-title], [data-lane-name]")).toEqual([]);

        await page.getByRole("radio", { name: "List" }).click();
        await expect(page.locator("[data-task-row]").first()).toBeVisible();
        await page.screenshot({ path: testInfo.outputPath("list.png"), animations: "disabled" });
        expect(await cutOrOverflowing(page, "[data-task-row]", "[data-slot=badge], [data-checklist-progress]")).toEqual([]);
        expect(await page.locator("[data-task-row]").evaluateAll((rows) => rows.flatMap((row) => {
          const labels = [...row.querySelectorAll("[data-task-labels] > *")].map((element) => element.getBoundingClientRect());
          const progress = row.querySelector("[data-checklist-progress]")?.getBoundingClientRect();
          return progress && labels.some((label) => label.right > progress.left - 4) ? [row.getAttribute("data-task-row")] : [];
        }))).toEqual([]);

        await page.goto("/#/tasks/long-1");
        const main = page.locator("[data-task-main]");
        await expect(page.getByRole("button", { name: /^Remove / })).toHaveCount(14);
        await page.screenshot({ path: testInfo.outputPath("detail.png"), animations: "disabled" });
        expect(await main.evaluate((element) => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(0);
        expect(await page.getByRole("complementary", { name: "Properties" }).evaluate((element) => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(0);
        const properties = (await page.getByRole("complementary", { name: "Properties" }).boundingBox())!;
        expect(properties.y + properties.height).toBeLessThanOrEqual(800);
        for (const remove of await page.getByRole("button", { name: /^Remove / }).all()) {
          await remove.click({ trial: true });
        }
      });
    }
  }

  test("cuts a long title to one line and shows it whole in a tooltip", async ({ page }) => {
    const long = "Add dark mode to the settings page and make sure that every single control stays readable in all palettes and window sizes";
    await mockHost(page, { tasks: [oauth, task({ id: "long-title", number: 90, key: "API-90", title: long, status: "todo" })] });
    await openBoard(page);
    const oneLine = async (title: Locator) => (await title.boundingBox())!.height;
    const cardTitle = card(page, long).locator("[data-full-text]");
    expect(await oneLine(cardTitle)).toBeLessThan(24);
    await cardTitle.hover();
    await expect(page.getByRole("tooltip")).toHaveText(long);

    await page.mouse.move(0, 0);
    await expect(page.getByRole("tooltip")).toHaveCount(0);
    await card(page, oauth.title).locator("[data-full-text]").hover();
    await page.waitForTimeout(1_000);
    await expect(page.getByRole("tooltip")).toHaveCount(0);

    await page.setViewportSize({ width: 800, height: 800 });
    await page.getByRole("radio", { name: "List" }).click();
    const rowTitle = page.locator("[data-task-row=long-title] [data-full-text]");
    expect(await oneLine(rowTitle)).toBeLessThan(24);
    await rowTitle.hover();
    await expect(page.getByRole("tooltip")).toHaveText(long);
  });

  test("shows the whole column title in the repository tab", async ({ page }) => {
    await mockHost(page, { tasks: [oauth, ...Array.from({ length: 120 }, (_, at) => task({ id: `busy-${at}`, number: 100 + at, key: `API-${100 + at}`, title: `Busy ${at}`, status: "in-progress", rank: `b${String(at).padStart(3, "0")}` }))] });
    for (const width of [800, 1000, 1200, 1720]) {
      await page.setViewportSize({ width, height: 800 });
      for (const path of ["/#/tasks", `/#/repositories/${repository.id}/tasks`]) {
        await page.goto(path);
        const title = column(page, "In progress").getByRole("heading", { name: "In progress" });
        await expect(title).toBeVisible();
        expect(await title.evaluate((element) => element.scrollWidth - element.clientWidth), `${path} at ${width}`).toBeLessThanOrEqual(0);
      }
    }
  });

  for (const theme of ["dark", "light"] as const) {
    test(`has no serious accessibility violations on the board and detail in ${theme} mode`, async ({ page }) => {
      await page.emulateMedia({ colorScheme: theme });
      await mockHost(page);
      await openBoard(page);
      await expect(card(page, "Fix OAuth token refresh")).toBeVisible();
      await waitForAnimations(page);

      const board = await new SettledAxeBuilder({ page }).analyze();
      expect(board.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);

      await card(page, "Fix OAuth token refresh").click();
      await expect(page.getByRole("heading", { name: "Fix OAuth token refresh" })).toBeVisible();
      await waitForAnimations(page);
      const detail = await new SettledAxeBuilder({ page }).analyze();
      expect(detail.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
      expect(detail.violations.map(({ id }) => id).filter((id) => id.startsWith("landmark-"))).toEqual([]);
    });
  }
});
