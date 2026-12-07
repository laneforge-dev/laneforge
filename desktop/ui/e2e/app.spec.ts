import { expect, test, type Page, type Route } from "@playwright/test";
import AxeBuilder from "@axe-core/playwright";

const apiBase = "http://127.0.0.1:4174";
const repository = {
  id: "repo-1",
  name: "laneforge-with-a-name-that-is-far-too-long-for-the-sidebar",
  path: "/Users/test/laneforge",
  baseBranch: "main",
  registeredAt: "2026-11-27T10:00:00Z"
};
const agent = {
  id: "agent-1",
  kind: "Managed",
  vendor: "ClaudeCode",
  repositoryId: repository.id,
  laneId: "branch:lf/release",
  externalSessionId: "session-1",
  cwd: "/Users/test/laneforge/.laneforge/release",
  mode: "acceptEdits",
  status: "Running",
  title: "Prepare public release with a title that is far too long for the sidebar",
  totalCostUsd: 0.42,
  costEstimated: false,
  conciseResponses: true,
  compactCommandOutput: true,
  isLive: true,
  createdAt: "2026-11-27T10:00:00Z",
  updatedAt: "2026-11-27T10:05:00Z",
  isConnected: true,
  queuedMessages: []
};
const radar = {
  repositoryId: repository.id,
  baseBranch: "main",
  baseCommit: "b".repeat(40),
  analyzedAt: "2026-11-27T10:05:00Z",
  lanes: [
    {
      id: "branch:lf/release",
      name: "lf/release",
      kind: "Worktree",
      branch: "lf/release",
      worktreePath: "/Users/test/laneforge/.laneforge/release",
      isMainWorktree: false,
      headCommit: "a".repeat(40),
      aheadBy: 2,
      behindBy: 0,
      hasUncommittedChanges: true,
      changedFiles: [
        { path: "desktop/ui/src/app/App.tsx", changeKind: "Modified", committed: true, uncommitted: false },
        { path: "README.md", changeKind: "Modified", committed: false, uncommitted: true }
      ],
      error: null
    }
  ],
  overlaps: [],
  error: null
};
const pending = {
  id: "pending-1",
  sessionId: agent.id,
  kind: "Approval",
  source: "Managed",
  status: "Open",
  title: "Allow the release verification command?",
  detail: "pnpm test:e2e",
  reason: null,
  toolName: "Bash",
  toolUseId: "tool-1",
  toolInput: JSON.stringify({ command: "pnpm test:e2e" }),
  questions: [],
  canAllowForSession: true,
  isSubagent: false,
  createdAt: "2026-11-27T10:06:00Z",
  resolvedAt: null
};

const usageLimits = {
  providers: [
    {
      provider: "ClaudeCode",
      state: "Available",
      plan: null,
      windows: [
        { id: "session", kind: "Session", label: "5-hour window", usedPercent: 36, resetsAt: "2099-01-01T12:00:00Z", windowMinutes: 300 },
        { id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 40, resetsAt: "2099-01-05T08:00:00Z", windowMinutes: 10080 }
      ],
      credits: null,
      limitReached: false,
      fetchedAt: "2026-11-27T10:05:00Z",
      refreshedAt: "2026-11-27T10:05:00Z",
      message: null
    },
    {
      provider: "Codex",
      state: "SignedOut",
      plan: null,
      windows: [],
      credits: null,
      limitReached: false,
      fetchedAt: null,
      refreshedAt: "2026-11-27T10:05:00Z",
      message: "Run codex login to see your limits."
    }
  ]
};

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

const finished = {
  ...agent,
  id: "agent-2",
  status: "Idle",
  title: "Write release notes",
  revision: 1,
  lastResponseSequence: 2,
  reviewedSequence: null
};
const finishedEvents = [
  { ...emptyEvent(1, finished.id), kind: "Prompt", text: "Draft the release notes" },
  { ...emptyEvent(2, finished.id), kind: "Text", text: "The release notes are ready for review." }
];

function emptyEvent(sequence: number, sessionId: string) {
  return {
    sessionId,
    sequence,
    kind: "Text",
    createdAt: "2026-11-27T10:06:00Z",
    text: null,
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
    costSource: null
  };
}

async function mockUnreadResponse(page: Page) {
  let reviewed = false;
  await page.route(`${apiBase}/api/agents**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    if (url.pathname === "/api/agents") {
      await fulfillJson(route, [agent, reviewed ? { ...finished, reviewedSequence: 2, revision: 2 } : finished]);
      return;
    }
    if (url.pathname === `/api/agents/${finished.id}`) {
      await fulfillJson(route, reviewed ? { ...finished, reviewedSequence: 2, revision: 2 } : finished);
      return;
    }
    if (url.pathname === `/api/agents/${finished.id}/events`) {
      const after = Number(url.searchParams.get("after") ?? "0");
      await fulfillJson(route, finishedEvents.filter((event) => event.sequence > after));
      return;
    }
    if (url.pathname === `/api/agents/${finished.id}/read` && request.method() === "POST") {
      reviewed = true;
      await fulfillJson(route, { ...finished, reviewedSequence: 2, revision: 2 });
      return;
    }
    await route.fallback();
  });
}

async function mockHost(page: Page, failingPath?: string) {
  await page.route(`${apiBase}/api/**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    expect(request.headers().authorization).toBe("Bearer e2e-token");

    if (url.pathname === failingPath) {
      await fulfillJson(route, { title: "Host unavailable" }, 503);
      return;
    }
    if (url.pathname === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    if (url.pathname === "/api/repos") {
      await fulfillJson(route, [repository]);
      return;
    }
    if (url.pathname === `/api/repos/${repository.id}/radar`) {
      await fulfillJson(route, radar);
      return;
    }
    if (url.pathname === `/api/repos/${repository.id}/lanes/branch%3Alf%2Frelease/history`) {
      await fulfillJson(route, {
        repositoryId: repository.id,
        laneId: "branch:lf/release",
        commits: [
          {
            sha: "a".repeat(40),
            subject: "Prepare public release",
            author: "Laneforge",
            committedAt: "2026-11-27T10:04:00Z",
            files: [{ path: "desktop/ui/src/app/App.tsx", changeKind: "Modified" }]
          }
        ],
        uncommitted: [{ path: "README.md", changeKind: "Modified" }],
        stashes: []
      });
      return;
    }
    if (url.pathname === "/api/agents") {
      await fulfillJson(route, [agent]);
      return;
    }
    if (url.pathname === `/api/agents/${agent.id}/events`) {
      await fulfillJson(route, []);
      return;
    }
    if (url.pathname === "/api/settings" && request.method() === "GET") {
      await fulfillJson(route, { defaultMode: "acceptEdits", claudePath: null, codexPath: null });
      return;
    }
    if (url.pathname === "/api/settings/tools") {
      await fulfillJson(route, { claudePath: "/usr/local/bin/claude", codexPath: "/usr/local/bin/codex", codexLogin: "LoggedIn" });
      return;
    }
    if (url.pathname === "/api/usage-limits") {
      await fulfillJson(route, usageLimits);
      return;
    }
    if (url.pathname === "/api/usage-limits/refresh" && request.method() === "POST") {
      await fulfillJson(route, { providers: usageLimits.providers.filter((snapshot) => snapshot.provider === url.searchParams.get("provider")) });
      return;
    }
    if (url.pathname === "/api/pending-inputs") {
      await fulfillJson(route, [pending]);
      return;
    }
    if (url.pathname === `/api/pending-inputs/${pending.id}/answer`) {
      await fulfillJson(route, { ...pending, status: "Answered", resolvedAt: "2026-11-27T10:07:00Z" });
      return;
    }
    await fulfillJson(route, { title: `Unhandled E2E route: ${request.method()} ${url.pathname}` }, 404);
  });
}

test("navigates the primary release-critical views", async ({ page }) => {
  await mockHost(page);
  await page.goto("/");

  await expect(page.getByRole("heading", { name: "Cockpit" })).toBeVisible();
  await expect(page.getByRole("heading", { name: agent.title })).toBeVisible();

  await page.getByRole("button", { name: "Agents", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Agents" })).toBeVisible();
  await expect(page.getByRole("main").getByRole("button", { name: agent.title }).first()).toBeVisible();

  await page.getByRole("button", { name: "Radar", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Radar" })).toBeVisible();
  await expect(page.getByRole("button", { name: /^release/ })).toBeVisible();

  await page.getByRole("button", { name: "Settings", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Settings" })).toBeVisible();
  await page.getByRole("button", { name: "Tools", exact: true }).click();
  await expect(page.getByText("Claude Code executable")).toBeVisible();
});

test("shows account usage limits and the composer indicator", async ({ page }) => {
  await mockHost(page);
  await page.goto("/");

  await page.getByRole("navigation", { name: "Main" }).getByRole("button", { name: "Limits", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Limits" })).toBeVisible();
  const claude = page.getByTestId("usage-limits-card-ClaudeCode");
  await expect(claude.getByRole("group", { name: "5-hour window" })).toContainText("36% used");
  await expect(claude.getByRole("group", { name: "Weekly" })).toContainText("40% used");
  await expect(page.getByTestId("usage-limits-card-Codex")).toContainText("Run codex login to see your limits.");
  const results = await new AxeBuilder({ page }).analyze();
  expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);

  const refresh = page.waitForRequest((request) => request.url().endsWith("/api/usage-limits/refresh?provider=ClaudeCode"));
  await claude.getByRole("button", { name: "Refresh Claude Code limits" }).click();
  await refresh;
  await expect(claude.getByRole("button", { name: "Refresh Claude Code limits" })).toBeEnabled();

  await page.goto(`/#/agent/${agent.id}`);
  await expect(page.getByTestId("usage-limits-indicator")).toHaveText("5h36%Week40%");
});

test("resolves a pending approval", async ({ page }) => {
  await mockHost(page);
  await page.goto("/#/needs-you");

  await expect(page.getByRole("heading", { name: pending.title })).toBeVisible();
  await page.getByRole("button", { name: "Allow once" }).click();
  await expect(page.getByRole("heading", { name: "You’re all caught up" })).toBeVisible();
});

test("opens an unread response from needs you and clears it", async ({ page }) => {
  await mockHost(page);
  await mockUnreadResponse(page);
  await page.goto("/#/needs-you");

  const responses = page.getByRole("list", { name: "Unread responses" });
  await expect(responses.getByText("The release notes are ready for review.")).toBeVisible();
  await expect(page.getByRole("button", { name: /Needs you\s*2\s*waiting/ })).toBeVisible();

  await responses.getByRole("link", { name: "Open response" }).click();
  await expect(page).toHaveURL(/#\/agent\/agent-2\?event=2$/);
  await expect(page.getByText("The release notes are ready for review.")).toBeVisible();
  await expect(page.getByRole("button", { name: /Needs you\s*1\s*waiting/ })).toBeVisible();

  await page.getByRole("button", { name: /Needs you/ }).click();
  await expect(page.getByRole("list", { name: "Unread responses" })).toHaveCount(0);
});

test("surfaces host startup failures", async ({ page }) => {
  await mockHost(page, "/api/settings");
  await page.goto("/");

  await expect(page.getByRole("alert")).toContainText("Host unavailable");
});

test("keeps the minimum supported window free of page-level overflow", async ({ page }) => {
  await page.setViewportSize({ width: 800, height: 500 });
  await mockHost(page);
  await page.goto("/#/radar/repo-1");
  await expect(page.getByRole("heading", { name: "Radar" })).toBeVisible();

  const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  expect(overflow).toBeLessThanOrEqual(0);
});

test("keeps usage and settings visible while many repositories scroll", async ({ page }) => {
  await page.setViewportSize({ width: 800, height: 500 });
  await mockHost(page);
  const repositories = [1, 2, 3, 4].map((index) => ({ ...repository, id: `repo-${index}`, name: `repository-${index}`, path: `/Users/test/repository-${index}` }));
  const agents = repositories.flatMap((candidate) =>
    [1, 2, 3, 4, 5, 6].map((index) => ({
      ...agent,
      id: `${candidate.id}-agent-${index}`,
      repositoryId: candidate.id,
      laneId: null,
      cwd: candidate.path,
      title: `${candidate.name} session ${index}`
    }))
  );
  await page.route(`${apiBase}/api/repos`, (route) => fulfillJson(route, repositories));
  await page.route(`${apiBase}/api/agents`, (route) => fulfillJson(route, agents));
  await page.route(/\/api\/repos\/[^/]+\/radar$/, (route) =>
    fulfillJson(route, { ...radar, repositoryId: new URL(route.request().url()).pathname.split("/")[3], lanes: [] })
  );
  await page.goto("/");

  const rail = page.getByRole("navigation", { name: "Main" });
  const lastSession = rail.getByRole("button", { name: "repository-4 session 6", exact: true });
  await expect(lastSession).toBeAttached();
  await expect(rail.getByRole("button", { name: "Costs" })).toBeInViewport();
  await expect(rail.getByRole("button", { name: "Settings" })).toBeInViewport();
  await lastSession.scrollIntoViewIfNeeded();

  await expect(lastSession).toBeInViewport();
  await expect(rail.getByRole("button", { name: "Costs" })).toBeInViewport();
  await expect(rail.getByRole("button", { name: "Settings" })).toBeInViewport();
  await expect(rail.getByRole("button", { name: "Cockpit" })).toBeInViewport();
});

test("opens a sidebar lane menu beside the right-click position", async ({ page }) => {
  await mockHost(page);
  await page.goto("/");

  const lane = page.getByRole("button", { name: agent.title, exact: true }).first();
  const rail = page.getByRole("navigation", { name: "Main" });
  const [laneBox, railBox] = await Promise.all([lane.boundingBox(), rail.boundingBox()]);
  expect(laneBox).not.toBeNull();
  expect(railBox).not.toBeNull();
  if (!laneBox || !railBox) return;

  expect(await rail.evaluate((element) => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(0);
  const laneLabel = lane.locator("span").last();
  expect(await laneLabel.evaluate((element) => element.scrollWidth > element.clientWidth)).toBe(true);
  await lane.hover();
  await expect(page.getByRole("tooltip")).toHaveText(agent.title, { timeout: 3_000 });

  const clickPosition = { x: laneBox.x + laneBox.width / 2, y: laneBox.y + laneBox.height / 2 };
  await page.mouse.click(clickPosition.x, clickPosition.y, { button: "right" });

  const menu = page.getByRole("menu");
  await expect(menu.getByRole("menuitem", { name: "Remove lane…" })).toBeVisible();
  const menuBox = await menu.boundingBox();
  expect(menuBox).not.toBeNull();
  if (!menuBox) return;

  expect(Math.abs(menuBox.x - (railBox.x + railBox.width + 4))).toBeLessThan(4);
  expect(Math.abs(menuBox.y - laneBox.y)).toBeLessThan(4);
});

const pixelPng = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8DwHwAFBQIAX8jx0gAAAABJRU5ErkJggg==",
  "base64"
);

test("attaches a screenshot and a file and sends their ids", async ({ page }) => {
  await mockHost(page);
  await mockUnreadResponse(page);
  const sent: unknown[] = [];
  const sentEvents: unknown[] = [];
  await page.route(`${apiBase}/api/attachments**`, async (route) => {
    const url = new URL(route.request().url());
    const name = url.searchParams.get("name") ?? "";
    const isImage = route.request().headers()["content-type"] === "image/png";
    await fulfillJson(
      route,
      { id: `id-${name}`, name, mediaType: isImage ? "image/png" : "text/plain", sizeBytes: route.request().postDataBuffer()?.length ?? 0, kind: isImage ? "Image" : "File" },
      201
    );
  });
  await page.route(`${apiBase}/api/agents/${finished.id}/**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    if (url.pathname === `/api/agents/${finished.id}/messages` && request.method() === "POST") {
      const body = request.postDataJSON() as { prompt: string; attachmentIds: string[] };
      sent.push(body);
      sentEvents.push({
        ...emptyEvent(3, finished.id),
        kind: "Prompt",
        text: body.prompt,
        attachments: [
          { id: "id-shot.png", name: "shot.png", mediaType: "image/png", sizeBytes: pixelPng.length, kind: "Image", delivery: "Native" },
          { id: "id-notes.txt", name: "notes.txt", mediaType: "text/plain", sizeBytes: 5, kind: "File", delivery: "Path" }
        ]
      });
      await fulfillJson(route, { ...finished, status: "Running" });
      return;
    }
    if (url.pathname === `/api/agents/${finished.id}/events`) {
      const after = Number(url.searchParams.get("after") ?? "0");
      await fulfillJson(route, [...finishedEvents, ...sentEvents].filter((event) => (event as { sequence: number }).sequence > after));
      return;
    }
    if (url.pathname === `/api/agents/${finished.id}/attachments/id-shot.png`) {
      await route.fulfill({ status: 200, contentType: "image/png", body: pixelPng });
      return;
    }
    await route.fallback();
  });
  await page.goto(`/#/agent/${finished.id}`);

  await page.locator('input[type="file"]').setInputFiles([
    { name: "shot.png", mimeType: "image/png", buffer: pixelPng },
    { name: "notes.txt", mimeType: "text/plain", buffer: Buffer.from("hello") }
  ]);
  const tray = page.getByRole("list", { name: "Attachments" });
  await expect(tray.getByRole("button", { name: "Preview shot.png" })).toBeVisible();
  await expect(tray.getByText("notes.txt")).toBeVisible();
  await page.getByLabel("Message the agent").fill("See the screenshot");
  await page.getByRole("button", { name: /Send/ }).click();

  await expect.poll(() => sent).toEqual([{ prompt: "See the screenshot", attachmentIds: ["id-shot.png", "id-notes.txt"] }]);
  await expect(tray).toHaveCount(0);
});

for (const theme of ["dark", "light"] as const) {
  test(`has no serious accessibility violations on the cockpit in ${theme} mode`, async ({ page }) => {
    await page.emulateMedia({ colorScheme: theme });
    await mockHost(page);
    await page.goto("/");
    await expect(page.getByRole("heading", { name: "Cockpit" })).toBeVisible();

    const results = await new AxeBuilder({ page }).analyze();
    expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
  });
}
