import { expect, test, type Locator, type Page, type Route } from "@playwright/test";
import { SettledAxeBuilder } from "./accessibility";
import { agentCatalog, agentModels, displayText, settings } from "../src/test/fixtures";
import { expectTriggerTogglesMenu } from "./menuTrigger";
import { waitForMotionToSettle } from "./motion";

const apiBase = "http://127.0.0.1:4174";
const repository = {
  id: "repo-1",
  name: "laneforge-with-a-name-that-is-far-too-long-for-the-sidebar",
  path: "/Users/test/laneforge",
  baseBranch: "main",
  mainLaneId: "lane-main",
  registeredAt: "2026-11-27T10:00:00Z"
};
const agent = {
  id: "agent-1",
  kind: "Managed",
  agentId: "claude-code",
  repositoryId: repository.id,
  laneId: "lane-release",
  externalSessionId: "session-1",
  cwd: "/Users/test/laneforge/.laneforge/release",
  mode: "acceptEdits",
  status: "Running",
  title: "Prepare public release with a title that is far too long for the sidebar",
  totalCostUsd: 0.42,
  costEstimated: false,
  isLive: true,
  createdAt: "2026-11-27T10:00:00Z",
  updatedAt: "2026-11-27T10:05:00Z",
  isConnected: true,
  queuedMessages: [],
  revision: 0
};
const radar = {
  repositoryId: repository.id,
  baseBranch: "main",
  baseCommit: "b".repeat(40),
  analyzedAt: "2026-11-27T10:05:00Z",
  lanes: [
    {
      id: "lane-release",
      repositoryId: repository.id,
      name: "release",
      kind: "Branch",
      branch: "lf/release",
      worktreePath: "/Users/test/laneforge/.laneforge/release",
      headCommit: "a".repeat(40),
      aheadBy: 2,
      behindBy: 0,
      hasUncommittedChanges: true,
      changedFiles: [
        { path: "desktop/ui/src/app/App.tsx", changeKind: "Modified", committed: true, uncommitted: false },
        { path: "README.md", changeKind: "Modified", committed: false, uncommitted: true }
      ],
      error: null,
      createdAt: "2026-11-27T09:00:00Z",
      archivedAt: null,
      mergedAt: null,
      deletionPending: false
    },
    {
      id: "lane-main",
      repositoryId: repository.id,
      name: "main",
      kind: "Main",
      branch: "main",
      worktreePath: repository.path,
      headCommit: "b".repeat(40),
      aheadBy: 0,
      behindBy: 0,
      hasUncommittedChanges: false,
      changedFiles: [],
      error: null,
      createdAt: "2026-11-27T09:00:00Z",
      archivedAt: null,
      mergedAt: null,
      deletionPending: false
    }
  ],
  overlaps: [],
  error: null
};
const releaseLanePath = `/api/repos/${repository.id}/lanes/lane-release`;
const laneGitStatus = {
  branch: "lf/release",
  baseBranch: "main",
  aheadOfBase: 2,
  behindBase: 1,
  upstream: null,
  aheadOfUpstream: 0,
  behindUpstream: 0,
  hasRemote: true,
  uncommittedFiles: [{ path: "README.md", changeKind: "Modified" }],
  operation: "None",
  conflictedFiles: [],
  conflictMarkersRemain: false,
  agentRunning: false,
  localMergeBlocker: null,
  commitSubjects: ["Prepare public release"]
};
const laneGitPosts: { path: string; body: unknown }[] = [];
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
  laneId: "lane-release",
  action: "RunCommand",
  workingDirectory: null,
  canAllowForSession: true,
  isSubagent: false,
  createdAt: "2026-11-27T10:06:00Z",
  resolvedAt: null
};

const usageLimits = {
  agents: [
    {
      agentId: "claude-code",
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
      agentId: "codex",
      state: "SignedOut",
      plan: null,
      windows: [],
      credits: null,
      limitReached: false,
      fetchedAt: null,
      refreshedAt: "2026-11-27T10:05:00Z",
      message: displayText("Run codex login to see your limits.")
    }
  ]
};

const repositoryUsage = {
  from: "2099-01-01T07:00:00Z",
  to: "2099-01-01T08:00:00Z",
  totalTokens: 4500,
  lanes: [
    { laneId: "lane-release", repositoryId: repository.id, repositoryName: repository.name, laneName: "release", branch: "lf/release", kind: "Branch", removed: false, agentId: "claude-code", tokens: 3000, costUsd: 0.12, costEstimated: false },
    { laneId: "lane-main", repositoryId: repository.id, repositoryName: repository.name, laneName: "main", branch: "main", kind: "Main", removed: false, agentId: "claude-code", tokens: 1000, costUsd: 0.04, costEstimated: false },
    { laneId: "lane-spike", repositoryId: repository.id, repositoryName: repository.name, laneName: "spike", branch: null, kind: "Branch", removed: true, agentId: "codex", tokens: 500, costUsd: null, costEstimated: false }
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
    costSource: null,
    toolResultData: null
  };
}

async function mockUnreadResponse(page: Page) {
  let reviewed = false;
  await page.route(`${apiBase}/api/agents**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    if (url.pathname === "/api/agents") {
      await fulfillJson(route, { sessions: [agent, reviewed ? { ...finished, reviewedSequence: 2, revision: 2 } : finished], next: null });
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

async function openNeedsYou(page: Page) {
  await page.goto("/#/home");
}

async function keepEventStreamOpen(page: Page) {
  await page.addInitScript(() => {
    const realFetch = window.fetch.bind(window);
    const streams = new Set<ReadableStreamDefaultController<Uint8Array>>();
    let dropped = false;
    Object.assign(window, {
      dropEventStream: () => {
        dropped = true;
        streams.forEach((stream) => stream.error(new Error("dropped")));
        streams.clear();
      },
      restoreEventStream: () => {
        dropped = false;
      }
    });
    window.fetch = (input, init) => {
      if (!String(input instanceof Request ? input.url : input).endsWith("/api/events")) {
        return realFetch(input, init);
      }
      if (dropped) {
        return Promise.reject(new TypeError("Failed to fetch"));
      }
      const body = new ReadableStream<Uint8Array>({
        start: (controller) => {
          streams.add(controller);
          controller.enqueue(new TextEncoder().encode(": connected\n\n"));
        }
      });
      return Promise.resolve(new Response(body, { status: 200, headers: { "Content-Type": "text/event-stream" } }));
    };
  });
}

async function mockHost(page: Page, failingPath?: string) {
  await keepEventStreamOpen(page);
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
    if (url.pathname === `${releaseLanePath}/history`) {
      await fulfillJson(route, {
        repositoryId: repository.id,
        laneId: "lane-release",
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
    if (url.pathname === `${releaseLanePath}/file`) {
      await fulfillJson(route, {
        repositoryId: repository.id,
        laneId: "lane-release",
        path: url.searchParams.get("path"),
        mergeBaseCommit: "b".repeat(40),
        original: "# Laneforge\n",
        modified: "# Laneforge\n\nRelease notes.\n",
        isBinary: false,
        isTooLarge: false
      });
      return;
    }
    if (url.pathname === `${releaseLanePath}/diff`) {
      await fulfillJson(route, {
        repositoryId: repository.id,
        laneId: "lane-release",
        baseBranch: "main",
        mergeBaseCommit: "b".repeat(40),
        headCommit: "a".repeat(40),
        changedFiles: radar.lanes[0].changedFiles
      });
      return;
    }
    if (url.pathname === `${releaseLanePath}/git` && request.method() === "GET") {
      await fulfillJson(route, laneGitStatus);
      return;
    }
    if (url.pathname === `${releaseLanePath}/pull-request` && request.method() === "GET") {
      await fulfillJson(route, { gitHub: "Available", message: null, pullRequest: null });
      return;
    }
    if (url.pathname.startsWith(releaseLanePath) && request.method() === "POST") {
      laneGitPosts.push({ path: url.pathname.slice(releaseLanePath.length), body: request.postDataJSON() });
      await fulfillJson(
        route,
        url.pathname.endsWith("/pull-request")
          ? { url: "https://github.com/acme/laneforge/pull/12" }
          : { outcome: "Succeeded", output: displayText(""), conflictedFiles: [], resolvePrompt: null }
      );
      return;
    }
    if (url.pathname === "/api/agents") {
      await fulfillJson(route, { sessions: [agent], next: null });
      return;
    }
    if (url.pathname === `/api/agents/${agent.id}/events`) {
      await fulfillJson(route, []);
      return;
    }
    if (url.pathname === "/api/settings" && request.method() === "GET") {
      await fulfillJson(route, settings());
      return;
    }
    if (url.pathname === "/api/agent-catalog") {
      await fulfillJson(route, agentCatalog());
      return;
    }
    if (url.pathname === "/api/agent-catalog/models") {
      await fulfillJson(route, { agents: agentModels(), failedAgents: [] });
      return;
    }
    if (url.pathname === "/api/usage-limits") {
      await fulfillJson(route, usageLimits);
      return;
    }
    if (url.pathname === "/api/costs/lanes" && url.searchParams.get("repositoryId") === repository.id) {
      await fulfillJson(route, repositoryUsage);
      return;
    }
    if (url.pathname === "/api/usage-limits/refresh" && request.method() === "POST") {
      await fulfillJson(route, { agents: usageLimits.agents.filter((snapshot) => snapshot.agentId === url.searchParams.get("agentId")) });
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

async function enterFolderPath(page: Page, path: string) {
  await page.getByRole("textbox", { name: /^Absolute path of the/ }).fill(path);
  await page.getByRole("button", { name: "Continue" }).click();
}

test("navigates the primary release-critical views", async ({ page }) => {
  await mockHost(page);
  await page.goto("/");

  await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
  await expect(page.getByRole("button", { name: /^release / })).toContainText("2 files");
  await expect(page.getByRole("complementary", { name: "Lane release" })).toHaveCount(0);
  await page.getByRole("button", { name: /^release / }).click();
  await expect(page.getByRole("complementary", { name: "Lane release" }).getByRole("heading", { name: "release", exact: true })).toBeVisible();

  const rail = page.getByRole("navigation", { name: "Main" });
  await expect(rail.getByRole("button", { name: "Sessions", exact: true })).toHaveCount(0);
  await expect(rail.getByRole("button", { name: agent.title })).toHaveCount(0);

  await rail.getByRole("button", { name: "Repositories", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Repositories" })).toBeVisible();
  await expect(page.locator("[data-lane-list]").getByRole("row", { name: /^release/ })).toBeVisible();

  const repositories = page.getByRole("navigation", { name: "Repositories" });
  await expect(repositories.getByRole("group", { name: "Active" }).getByRole("button", { name: /^release/ })).toBeVisible();
  await repositories.getByRole("button", { name: new RegExp(`^${repository.name}`) }).click();
  await expect(page.getByRole("heading", { name: repository.name })).toBeVisible();
  await expect(page.getByRole("button", { name: /sessions? →/ })).toHaveCount(0);

  const lanes = repositories.getByRole("group", { name: repository.name });
  await lanes.getByRole("button", { name: /^release/ }).click();
  await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-release$/);
  await expect(page.getByRole("heading", { name: "release", exact: true })).toBeVisible();
  await expect(page.getByTestId("lane-title")).toHaveAttribute("data-session-title", agent.title);
  await expect(page.getByRole("button", { name: /Use (light|dark) theme/ })).toHaveCount(1);
  await expect(lanes.getByRole("button", { name: /^release/ })).toHaveAttribute("aria-current", "page");

  await page.getByRole("radio", { name: "Diff" }).click();
  await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-release\?view=diff$/);
  await expect(page.locator("[data-slot=topbar]")).toHaveCount(1);
  await expect(page.getByRole("button", { name: "Back to repository" })).toHaveCount(0);

  await page.goto(`/#/sessions/${agent.id}`);
  await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-release\?run=agent-1$/);

  await page.getByRole("button", { name: "Settings", exact: true }).click();
  await expect(page.getByRole("region", { name: "Settings" })).toBeVisible();
  await page.getByRole("button", { name: "Tools", exact: true }).click();
  await expect(page.getByRole("region", { name: "Tools" }).getByRole("heading", { name: "Git", exact: true })).toBeVisible();
});

test("shows a missing session with a header and a way back", async ({ page }) => {
  await mockHost(page);
  const requests: string[] = [];
  page.on("request", (request) => {
    if (new URL(request.url()).pathname === "/api/agents/nope") {
      requests.push(request.url());
    }
  });
  await page.goto("/#/sessions/nope");

  await expect(page.getByRole("heading", { name: "Session not found" })).toBeVisible();
  await expect(page.locator("[data-slot=topbar]")).toContainText("Session");
  await page.getByRole("button", { name: "Go to Home" }).click();
  await expect(page).toHaveURL(/#\/home$|#\/?$/);
  expect(requests).toHaveLength(1);
});

test("opens the limits panel from the rail meter and returns focus on Escape", async ({ page }) => {
  await mockHost(page);
  await page.goto("/");

  const rail = page.getByRole("navigation", { name: "Main" });
  await expect(rail.getByRole("button", { name: "Usage", exact: true })).toHaveCount(0);
  const meter = rail.getByTestId("rail-limits");
  await expect(meter).toHaveAccessibleName("Limits, 40% used");
  await meter.click();

  const panel = page.getByRole("dialog", { name: "Limits" });
  const claude = panel.getByRole("region", { name: "Claude" });
  await expect(claude.getByRole("group", { name: "5-hour window" })).toContainText("36% used");
  await expect(claude.getByRole("group", { name: "Weekly", exact: true })).toContainText("40% used");
  await expect(panel.getByRole("region", { name: "Codex" })).toContainText("Run codex login to see your limits.");
  const results = await new SettledAxeBuilder({ page }).analyze();
  expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);

  const refresh = page.waitForRequest((request) => {
    const url = new URL(request.url());
    return url.pathname === "/api/usage-limits/refresh" && url.searchParams.get("agentId") === "claude-code" && request.method() === "POST";
  });
  await claude.getByRole("button", { name: "Refresh Claude limits" }).click();
  await refresh;

  await page.keyboard.press("Escape");
  await expect(panel).toHaveCount(0);
  await expect(meter).toBeFocused();
});

test("opens the limits panel with G U and the usage details from the prompt indicator", async ({ page }) => {
  await mockHost(page);
  await page.goto("/#/tasks");
  await expect(page.getByRole("navigation", { name: "Main" }).getByTestId("rail-limits")).toBeVisible();

  await page.keyboard.press("g");
  await page.keyboard.press("u");
  const panel = page.getByRole("dialog", { name: "Limits" });
  await expect(panel).toBeVisible();
  await expect(page).toHaveURL(/#\/tasks$/);
  await page.keyboard.press("Escape");
  await expect(panel).toHaveCount(0);
  await expect(page.getByRole("navigation", { name: "Main" }).getByTestId("rail-limits")).toBeFocused();

  await page.goto(`/#/agent/${agent.id}`);
  await expect(page.getByTestId("usage-limits-indicator")).toContainText("5h 36% · W 40%");
  await page.getByTestId("usage-limits-indicator").click();
  await expect(page.getByRole("dialog", { name: /usage limits/i })).toBeVisible();
  await expect(page.getByRole("dialog", { name: "Limits", exact: true })).toHaveCount(0);
});

test("shows lane usage on the repository usage tab and opens a lane", async ({ page }, testInfo) => {
  await mockHost(page);
  await page.goto("/#/repositories/repo-1");

  await page.getByRole("tablist", { name: "Repository sections" }).getByRole("tab", { name: "Usage" }).click();
  await expect(page).toHaveURL(/#\/repositories\/repo-1\/usage$/);
  const table = page.getByRole("table", { name: "Usage by lane" });
  const rows = table.getByTestId("repository-usage-row");
  await expect(rows).toHaveCount(3);
  await expect(rows.nth(0)).toContainText("release");
  await expect(rows.nth(0)).toContainText("67%");
  await expect(rows.nth(2)).toContainText("deleted");
  await expect(page.getByTestId("repository-usage-total")).toHaveText("4.5K tokens · $0.16");
  await page.screenshot({ path: testInfo.outputPath("repository-usage.png"), animations: "disabled" });

  const request = page.waitForRequest((candidate) => candidate.url().includes("/api/costs/lanes") && new URL(candidate.url()).searchParams.get("agent") === "codex");
  await page.getByRole("combobox", { name: "Agent" }).click();
  await page.getByRole("option", { name: "Codex" }).click();
  await request;

  await table.getByRole("button", { name: "release" }).click();
  await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-release$/);
});

test("resolves a pending approval", async ({ page }) => {
  await mockHost(page);
  await openNeedsYou(page);

  await page.getByRole("button", { name: /^release / }).click();
  const lane = page.getByRole("complementary", { name: "Lane release" });
  await expect(lane.getByRole("heading", { name: pending.title })).toBeVisible();
  await lane.getByRole("button", { name: /^Allow once/ }).click();
  await expect(lane.getByRole("heading", { name: pending.title })).toHaveCount(0);
  await expect(page.locator("[data-lane-attention]")).toHaveCount(0);
});

for (const width of [800, 1280]) {
  test(`keeps the home lane list and lane panel apart without overflow at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 800 });
    await mockHost(page);
    await mockUnreadResponse(page);
    await page.goto("/#/home");

    const attention = page.locator("[data-lane-attention]");
    await expect(attention).toHaveCount(1);
    await expect(attention).toHaveAccessibleName(/^1 thing needs you: Approval: /);
    await page.getByRole("button", { name: /^release / }).click();
    const lane = page.getByRole("complementary", { name: "Lane release" });
    await expect(lane.getByRole("heading", { name: pending.title })).toBeVisible();

    const overlaps = async () => {
      const list = await page.getByRole("list", { name: `Lanes in ${repository.name}` }).boundingBox();
      const panel = await lane.boundingBox();
      expect(list).not.toBeNull();
      expect(panel).not.toBeNull();
      return list!.x < panel!.x + panel!.width && panel!.x < list!.x + list!.width && list!.y < panel!.y + panel!.height && panel!.y < list!.y + list!.height;
    };
    await expect.poll(overlaps).toBe(false);
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
    await page.screenshot({ path: test.info().outputPath(`home-${width}.png`), animations: "disabled" });
  });
}

test("opens an unread response from home and clears it", async ({ page }) => {
  await mockHost(page);
  await mockUnreadResponse(page);
  await openNeedsYou(page);

  await page.getByRole("button", { name: /^release/ }).first().click();
  const lane = page.getByRole("complementary", { name: "Lane release" });
  await lane.getByRole("button", { name: "Open response" }).click();
  await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-release\?run=agent-2&event=2$/);
  await expect(page.getByText("The release notes are ready for review.")).toBeVisible();

  await page.goto("/#/home");
  await expect(page.getByRole("complementary", { name: "Lane release" }).getByRole("button", { name: "Open response" })).toHaveCount(0);
});

test("marks an unread response as read from the lane panel", async ({ page }) => {
  await mockHost(page);
  await mockUnreadResponse(page);
  await page.goto("/#/home");

  await page.getByRole("button", { name: /^release / }).click();
  const lane = page.getByRole("complementary", { name: "Lane release" });
  await lane.getByRole("button", { name: "Mark as read" }).click();
  await expect(lane.getByRole("button", { name: "Mark as read" })).toHaveCount(0);
  await expect(page.locator("[data-lane-attention]")).not.toHaveAccessibleName(/response/i);
});

test("imports a terminal session from the repository tree", async ({ page }) => {
  await mockHost(page);
  const imported = {
    ...agent,
    id: "imported-1",
    kind: "Observed",
    laneId: "lane-main",
    externalSessionId: "terminal-1",
    cwd: repository.path,
    status: "Idle",
    title: "Fix the flaky login test",
    isLive: false,
    isConnected: false,
    revision: 1
  };
  const imports: unknown[] = [];
  await page.route(`${apiBase}/api/session-imports`, async (route) => {
    if (route.request().method() === "POST") {
      imports.push(route.request().postDataJSON());
      await fulfillJson(route, { imported: [imported], skipped: [] });
      return;
    }
    await fulfillJson(route, {
      folders: [
        {
          path: repository.path,
          state: "Registered",
          repositoryId: repository.id,
          laneId: "lane-main",
          repositoryPath: repository.path,
          sessions: [
            { agentId: "claude-code", externalSessionId: "terminal-1", title: imported.title, lastActivityAt: new Date().toISOString(), imported: false, sessionId: null }
          ]
        }
      ]
    });
  });
  await page.route(`${apiBase}/api/agents/${imported.id}/events*`, (route) => fulfillJson(route, []));
  await page.goto("/#/repositories");

  await page.getByRole("button", { name: "Import sessions…" }).click();
  const dialog = page.getByRole("dialog", { name: "Import sessions" });
  await expect(dialog.getByRole("region", { name: "Folder laneforge" })).toContainText(`${repository.name} · lane main`);
  const box = await dialog.boundingBox();
  expect(box?.width).toBeGreaterThanOrEqual(900);
  expect(await dialog.evaluate((element) => [...element.querySelectorAll("*")].some((node) => node.scrollWidth > node.clientWidth + 1 && getComputedStyle(node).overflowX !== "hidden" && getComputedStyle(node).overflowX !== "visible"))).toBe(false);
  await page.route(`${apiBase}/api/session-imports/claude-code/terminal-1`, (route) => fulfillJson(route, { agentId: "claude-code", externalSessionId: "terminal-1", title: imported.title, firstPrompt: "Fix the flaky login test in the auth suite; it fails one run in ten.", messageCount: 12, model: "claude-sonnet-5-5", cwd: repository.path, branch: "main", transcriptPath: "/Users/test/.claude/projects/laneforge/terminal-1.jsonl", lastActivityAt: new Date().toISOString(), truncated: false }));
  await dialog.getByRole("button", { name: /Show details for/ }).click();
  await expect(dialog.getByText("claude-sonnet-5-5")).toBeVisible();
  await dialog.getByRole("button", { name: /Hide details for/ }).click();
  await dialog.getByRole("searchbox", { name: "Search sessions" }).fill("flaky");
  await expect(dialog.getByRole("checkbox", { name: /Fix the flaky login test/ })).toBeVisible();
  const results = await new SettledAxeBuilder({ page }).include("[role=dialog]").analyze();
  expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
  await dialog.getByRole("checkbox", { name: /Fix the flaky login test/ }).check();
  await dialog.getByRole("button", { name: "Import 1 session" }).click();

  await expect(dialog).toHaveCount(0);
  await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-main\?run=imported-1$/);
  expect(imports).toEqual([{ sessions: [{ agentId: "claude-code", externalSessionId: "terminal-1" }] }]);
});

test("surfaces host startup failures", async ({ page }) => {
  await mockHost(page, "/api/settings");
  await page.goto("/");

  await expect(page.getByRole("alert")).toContainText("Host unavailable");
});

async function expectSideBySide(page: Page, tree: Locator, width: number) {
  const content = page.locator("[data-slot=two-pane-topbar] ~ div").last();
  const contentBox = (await content.boundingBox())!;
  expect(contentBox.height).toBeGreaterThan(400);
  if (width < 1000) {
    await expect(tree).toBeHidden();
    const strip = page.locator("[data-slot=pane-strip]");
    await expect(strip).toBeVisible();
    const stripBox = (await strip.boundingBox())!;
    expect(stripBox.width).toBeLessThanOrEqual(56);
    expect(stripBox.x + stripBox.width).toBeLessThanOrEqual(contentBox.x + 1);
    return;
  }

  const treeBox = (await tree.boundingBox())!;
  expect(treeBox.x + treeBox.width).toBeLessThanOrEqual(contentBox.x + 1);
  expect(Math.abs(treeBox.y - contentBox.y)).toBeLessThan(80);
}

for (const width of [800, 1024, 1280]) {
  test(`keeps two-pane pages side by side and full height at ${width}px`, async ({ page }, testInfo) => {
    await page.setViewportSize({ width, height: 700 });
    await mockHost(page);
    const tree = page.getByRole("navigation", { name: "Repositories" });

    await page.goto("/#/repositories/repo-1/lanes/lane-release");
    await expect(page.getByRole("heading", { name: "release", exact: true })).toBeVisible();
    const section = page.getByRole("navigation", { name: "Main" }).getByRole("button", { name: "Repositories" });
    await expect(section).toHaveAttribute("aria-current", "true");
    const stripe = page.getByRole("navigation", { name: "Main" }).locator('[data-slot="sliding-indicator"][data-variant="edge-bar"]');
    await expect.poll(() => stripe.evaluate((element) => element.getBoundingClientRect().width)).toBe(3);
    const stripeBox = await stripe.boundingBox();
    const sectionBox = await section.boundingBox();
    expect(stripeBox?.x).toBeGreaterThanOrEqual(0);
    expect(Math.abs((stripeBox?.y ?? 0) + (stripeBox?.height ?? 0) / 2 - ((sectionBox?.y ?? 0) + (sectionBox?.height ?? 0) / 2))).toBeLessThanOrEqual(1);
    await expectSideBySide(page, tree, width);
    await page.screenshot({ path: testInfo.outputPath(`lane-${width}.png`) });

    if (width < 1000) {
      await page.getByRole("button", { name: "Expand page sidebar" }).click();
      await expect(tree).toBeVisible();
      const treeBox = (await tree.boundingBox())!;
      const heading = (await page.getByRole("heading", { name: "release", exact: true }).boundingBox())!;
      expect(treeBox.y).toBeGreaterThan(heading.y);
      expect(treeBox.x + treeBox.width).toBeLessThan(width / 2);
      await page.screenshot({ path: testInfo.outputPath(`lane-${width}-sidebar.png`) });
      await page.keyboard.press("Escape");
      await expect(tree).toBeHidden();
    }

    await page.route(`${apiBase}/api/repos`, (route) => fulfillJson(route, []));
    await page.goto("/#/repositories");
    await page.reload();
    const empty = page.getByText("No repositories yet", { exact: true });
    await expect(empty).toBeVisible();
    await expectSideBySide(page, tree, width);
    const box = (await empty.boundingBox())!;
    expect(Math.abs(box.y + box.height / 2 - 390)).toBeLessThan(120);
    await page.screenshot({ path: testInfo.outputPath(`repositories-empty-${width}.png`) });

    await page.goto("/#/settings");
    await expect(page.getByRole("region", { name: "Settings" })).toBeVisible();
    await expectSideBySide(page, page.getByRole("navigation", { name: "Settings sections" }), width);
    await page.screenshot({ path: testInfo.outputPath(`settings-${width}.png`) });
  });
}

test("keeps the clicked main sidebar item highlighted during the page transition", async ({ page }) => {
  await page.emulateMedia({ reducedMotion: "no-preference" });
  await page.setViewportSize({ width: 1280, height: 800 });
  await mockHost(page);
  await page.goto("/#/home");
  const target = page.getByRole("navigation", { name: "Main" }).getByRole("button", { name: "Settings" });
  await target.hover();
  await waitForMotionToSettle(page);

  const recording = await target.evaluateHandle((element) => {
    const transitionRunning = () => document.documentElement.hasAttribute("data-nav-direction");
    const samples = { backgrounds: [getComputedStyle(element).backgroundColor], transitionFrames: 0 };
    const finished = new Promise<typeof samples>((resolve) => {
      const sample = () => {
        samples.backgrounds.push(getComputedStyle(element).backgroundColor);
        samples.transitionFrames += transitionRunning() ? 1 : 0;
        if (samples.transitionFrames > 0 && !transitionRunning()) {
          resolve(samples);
          return;
        }
        requestAnimationFrame(sample);
      };
      requestAnimationFrame(sample);
    });
    return { finished };
  });
  await target.click();
  const { backgrounds } = await recording.evaluate(({ finished }) => finished);

  await expect(target).toHaveAttribute("aria-current", "page");
  expect(backgrounds[0]).not.toBe("rgba(0, 0, 0, 0)");
  expect([...new Set(backgrounds)]).toEqual([backgrounds[0]]);
});

test("collapses the page sidebar to an icon strip and expands it again", async ({ page }, testInfo) => {
  await page.setViewportSize({ width: 1280, height: 800 });
  await mockHost(page);
  await page.goto("/#/repositories/repo-1/lanes/lane-release");
  const tree = page.getByRole("navigation", { name: "Repositories" });
  const strip = page.getByRole("group", { name: "Repositories, collapsed" });
  const content = page.locator("[data-slot=two-pane-topbar] ~ div").last();
  await expect(tree).toBeVisible();
  await expect(strip).toBeHidden();
  await page.screenshot({ path: testInfo.outputPath("repositories-expanded.png") });

  await page.getByRole("button", { name: "Collapse page sidebar" }).click();
  await page.waitForTimeout(100);
  await page.screenshot({ path: testInfo.outputPath("repositories-collapsing.png") });
  await expect(tree).toBeHidden();
  await expect(strip).toBeVisible();
  const stripBox = (await strip.boundingBox())!;
  expect(stripBox.width).toBeLessThanOrEqual(56);
  await expect.poll(async () => Math.round((await content.boundingBox())!.x - stripBox.x - stripBox.width)).toBe(0);
  await expect(strip.getByRole("button", { name: /^laneforge-with-a-name/ })).toHaveAttribute("aria-current", "true");
  await page.screenshot({ path: testInfo.outputPath("repositories-collapsed.png"), animations: "disabled" });

  await strip.getByRole("button", { name: "Search repositories and lanes" }).click();
  await expect(page.getByRole("combobox", { name: "Search repositories and lanes" })).toBeFocused();
  await expect(tree).toBeHidden();
  await page.keyboard.press("Escape");

  await page.getByRole("button", { name: "Expand page sidebar" }).click();
  await expect(tree).toBeVisible();
  await expect(strip).toBeHidden();

  await page.reload();
  await expect(tree).toBeVisible();
  await page.getByRole("button", { name: "Collapse page sidebar" }).click();
  await page.reload();
  await expect(strip).toBeVisible();

  await page.goto("/#/settings");
  const settingsStrip = page.getByRole("group", { name: "Settings sections, collapsed" });
  await expect(settingsStrip).toBeVisible();
  await settingsStrip.getByRole("button", { name: "Appearance" }).click();
  await expect(page.getByRole("heading", { level: 2, name: "Appearance" })).toBeVisible();
  await expect(settingsStrip.getByRole("button", { name: "Appearance" })).toHaveAttribute("aria-current", "page");
  await page.screenshot({ path: testInfo.outputPath("settings-collapsed.png"), animations: "disabled" });

  await page.setViewportSize({ width: 800, height: 700 });
  await page.getByRole("button", { name: "Expand page sidebar" }).click();
  await page.waitForTimeout(100);
  await page.screenshot({ path: testInfo.outputPath("settings-overlay-opening.png") });
  await expect(page.getByRole("navigation", { name: "Settings sections" })).toBeVisible();
  await page.screenshot({ path: testInfo.outputPath("settings-overlay.png") });
  await page.keyboard.press("Escape");
  await expect(page.getByRole("navigation", { name: "Settings sections" })).toBeHidden();
  await expect(settingsStrip).toBeVisible();
});

test("collapses the repositories tree and the overlap sidebar independently", async ({ page }, testInfo) => {
  await page.setViewportSize({ width: 1280, height: 800 });
  await mockHost(page);
  await page.goto("/#/repositories/repo-1/overlap");
  const tree = page.getByRole("navigation", { name: "Repositories" });
  const treeStrip = page.getByRole("group", { name: "Repositories, collapsed" });
  const nav = page.getByRole("navigation", { name: "Overlap pages" });
  const navStrip = page.getByRole("group", { name: "Overlap pages, collapsed" });
  await expect(tree).toBeVisible();
  await expect(nav).toBeVisible();

  await page.getByRole("button", { name: "Collapse page sidebar" }).click();
  await expect(treeStrip).toBeVisible();
  await expect(nav).toBeVisible();

  await page.getByRole("button", { name: "Collapse overlap sidebar" }).click();
  await expect(navStrip).toBeVisible();
  expect((await navStrip.boundingBox())!.width).toBeLessThanOrEqual(56);
  await expect(treeStrip).toBeVisible();
  await page.screenshot({ path: testInfo.outputPath("overlap-both-collapsed.png"), animations: "disabled" });

  await page.keyboard.press("ControlOrMeta+Alt+B");
  await expect(tree).toBeVisible();
  await expect(navStrip).toBeVisible();

  await page.reload();
  await expect(tree).toBeVisible();
  await expect(navStrip).toBeVisible();

  await navStrip.getByRole("button", { name: "Expand overlap sidebar" }).click();
  await expect(nav).toBeVisible();
  await expect(tree).toBeVisible();

  await page.getByRole("button", { name: "Collapse page sidebar" }).click();
  await expect(treeStrip).toBeVisible();
  await expect(nav).toBeVisible();
  await page.getByRole("button", { name: "Expand page sidebar" }).click();
  await expect(tree).toBeVisible();
  await expect(nav).toBeVisible();

  await page.keyboard.press("ControlOrMeta+K");
  await page.getByRole("option", { name: /^Collapse or expand the overlap sidebar/ }).click();
  await expect(navStrip).toBeVisible();
  await expect(tree).toBeVisible();

  await page.setViewportSize({ width: 800, height: 700 });
  await expect(tree).toBeHidden();
  await expect(navStrip).toBeVisible();
  await navStrip.getByRole("button", { name: "Expand overlap sidebar" }).click();
  await expect(nav).toBeVisible();
  await page.getByRole("button", { name: "Expand page sidebar" }).click();
  await expect(tree).toBeVisible();
  await expect(nav).toBeVisible();
  await page.screenshot({ path: testInfo.outputPath("overlap-both-overlays.png") });
  await page.getByRole("button", { name: "Collapse page sidebar" }).click();
  await expect(tree).toBeHidden();
  await expect(nav).toBeVisible();
  await page.getByRole("button", { name: "Collapse overlap sidebar" }).click();
  await expect(nav).toBeHidden();
  await expect(tree).toBeHidden();
});

for (const theme of ["Light", "Dark"]) {
  test(`picks the accent color by dragging and typing in ${theme.toLowerCase()} mode`, async ({ page }, testInfo) => {
    await mockHost(page);
    await page.goto("/#/settings");
    await page.getByRole("navigation", { name: "Settings sections" }).getByRole("button", { name: "Appearance" }).click();
    await page.getByRole("radio", { name: theme }).click();
    const chip = page.getByRole("button", { name: /^Accent color:/ });
    await page.screenshot({ path: testInfo.outputPath(`accent-row-${theme.toLowerCase()}.png`), animations: "disabled" });
    await chip.click();
    const picker = page.getByRole("dialog", { name: "Pick accent color" });
    await expect(picker).toBeVisible();

    await picker.getByRole("radio", { name: "#5b8def" }).click();
    await expect(chip).toHaveAccessibleName("Accent color: #5b8def");
    const area = picker.getByRole("slider", { name: "Saturation and brightness" });
    const box = (await area.boundingBox())!;
    await page.mouse.move(box.x + box.width * 0.5, box.y + box.height * 0.5);
    await page.mouse.down();
    await page.mouse.move(box.x + box.width + 40, box.y - 40, { steps: 4 });
    await page.mouse.up();
    await expect(area).toHaveAttribute("aria-valuetext", "Saturation 100%, brightness 100%");
    const accent = await page.evaluate(() => document.documentElement.style.getPropertyValue("--accent"));
    await expect(chip).toHaveAccessibleName(`Accent color: ${accent}`);
    await expect(picker.getByRole("textbox", { name: "Hex value" })).toHaveValue(accent);
    await expect(picker.getByRole("radio", { name: "#5b8def" })).toHaveAttribute("aria-checked", "false");
    await page.screenshot({ path: testInfo.outputPath(`accent-picker-hex-${theme.toLowerCase()}.png`), animations: "disabled" });

    await picker.getByRole("radio", { name: "RGB" }).click();
    const red = picker.getByRole("textbox", { name: "Red" });
    await red.fill("400");
    await red.press("Enter");
    await expect(picker.getByRole("alert")).toHaveText("Enter whole numbers from 0 to 255.");
    await page.screenshot({ path: testInfo.outputPath(`accent-picker-rgb-${theme.toLowerCase()}.png`), animations: "disabled" });
    await red.fill("34");
    await expect(picker.getByRole("alert")).toHaveCount(0);
    expect(await new SettledAxeBuilder({ page }).include("[role=dialog]").analyze().then((result) => result.violations.map((violation) => violation.id))).toEqual([]);

    await page.keyboard.press("Escape");
    await expect(picker).toHaveCount(0);
    await expect(chip).toBeFocused();
    await page.getByRole("button", { name: "Reset to default" }).click();
    await expect(page.getByRole("button", { name: "Reset to default" })).toBeDisabled();
    expect(await page.evaluate(() => document.documentElement.style.getPropertyValue("--accent"))).toBe("");
  });
}

test("keeps toasts off dialog buttons and clicks on them away from the dialog", async ({ page }, testInfo) => {
  await mockHost(page);
  await page.context().grantPermissions(["clipboard-read", "clipboard-write"]);
  await page.goto(`/#/repositories/${repository.id}`);
  await page.locator("[data-lane-row]").first().click({ button: "right" });
  await page.getByRole("menuitem", { name: /Copy branch name/ }).click();
  const toast = page.locator("[data-sonner-toast]").filter({ hasText: "Copied lf/release" });
  await expect(toast).toBeVisible();
  await expect(page.locator("[data-sonner-toaster]")).toHaveAttribute("data-y-position", "bottom");
  await expect(page.locator("[data-sonner-toaster]")).toHaveAttribute("data-x-position", "right");

  await page.keyboard.press("ControlOrMeta+n");
  const dialog = page.getByRole("dialog");
  await expect(dialog).toBeVisible();
  await expect(page.locator("[data-sonner-toaster]")).toHaveAttribute("data-y-position", "bottom");
  await expect(toast).toBeVisible();
  const toastBox = (await toast.boundingBox())!;
  for (const button of await dialog.getByRole("button").all()) {
    const box = await button.boundingBox();
    if (!box) {
      continue;
    }
    const overlaps = box.x < toastBox.x + toastBox.width && toastBox.x < box.x + box.width && box.y < toastBox.y + toastBox.height && toastBox.y < box.y + box.height;
    expect(overlaps).toBe(false);
  }
  await page.screenshot({ path: testInfo.outputPath("dialog-with-toast.png") });

  await toast.click();
  await expect(dialog).toBeVisible();
  await toast.getByRole("button", { name: "Dismiss" }).click();
  await expect(toast).toHaveCount(0);
  await expect(dialog).toBeVisible();
});

test("keeps the minimum supported window free of page-level overflow", async ({ page }) => {
  await page.setViewportSize({ width: 800, height: 500 });
  await mockHost(page);
  await page.goto("/#/radar/repo-1");
  await expect(page.getByRole("heading", { name: repository.name })).toBeVisible();

  const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  expect(overflow).toBeLessThanOrEqual(0);
});

for (const width of [1280, 800]) {
  test(`keeps radar cards one line high with many long overlapping lanes at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 900 });
    await mockHost(page);
    const names = [1, 2, 3, 4, 5, 6].map((index) => `${index}-tool-cards-with-a-very-long-generated-branch-name-e029bd`);
    const lanes = names.map((name, index) => ({
      ...radar.lanes[0],
      id: `lane-${index}`,
      name,
      branch: `lf/${name}`,
      worktreePath: `/Users/test/lanes/${index}`,
      changedFiles: [{ path: `src/shared-${index % 2}.ts`, changeKind: "Modified", committed: true, uncommitted: false }]
    }));
    const overlaps = [0, 1].map((group) => ({
      path: `src/shared-${group}.ts`,
      lanes: lanes.filter((_, index) => index % 2 === group || group === 0).map((lane) => ({ laneId: lane.id, laneName: lane.name, changeKind: "Modified", committed: true, uncommitted: false })),
      risk: group === 0 ? "High" : "Low",
      summary: displayText(`Lanes change src/shared-${group}.ts`)
    }));
    await page.route(`${apiBase}/api/repos/${repository.id}/radar`, (route) => fulfillJson(route, { ...radar, lanes, overlaps }));
    await page.goto(`/#/repositories/${repository.id}/overlap?overlap=conflicts`);

    const rows = page.getByRole("list", { name: "Same-line edits" }).getByRole("listitem");
    await expect(rows).toHaveCount(15);
    const compare = await rows.evaluateAll((elements) =>
      elements.map((element) => {
        const button = element.querySelector("button")!.getBoundingClientRect();
        const row = element.getBoundingClientRect();
        return button.right <= row.right && button.left >= row.left;
      })
    );
    expect(compare.every(Boolean)).toBe(true);
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);

    await page.getByRole("tab", { name: /^Lanes/ }).click();
    const laneRows = page.locator("[data-lane-row]");
    await expect(laneRows).toHaveCount(6);
    const rowHeights = await laneRows.evaluateAll((elements) => elements.map((element) => Math.round(element.getBoundingClientRect().height)));
    expect(new Set(rowHeights).size).toBe(1);
    expect(Math.max(...rowHeights)).toBeLessThan(64);
    await laneRows.first().hover();
    const actions = laneRows.first().locator("[data-lane-actions] button");
    await expect(actions).toHaveCount(3);
    const actionBoxes = await actions.evaluateAll((elements) => elements.map((element) => element.getBoundingClientRect()).map(({ width, height }) => `${width}x${height}`));
    expect(new Set(actionBoxes)).toEqual(new Set(["28x28"]));
    const actionsCover = await laneRows.evaluateAll((rows) =>
      rows.some((row) => {
        const actionsBox = row.querySelector("[data-lane-actions]")!.getBoundingClientRect();
        const texts = [...row.querySelectorAll("[data-lane-overlaps], strong")].map((element) => element.getBoundingClientRect());
        return texts.some((text) => text.right > actionsBox.left + 1 && text.bottom > actionsBox.top && text.top < actionsBox.bottom);
      })
    );
    expect(actionsCover).toBe(false);
    await page.screenshot({ path: test.info().outputPath(`radar-lanes-${width}.png`), animations: "disabled" });
    await laneRows.first().click({ button: "right" });
    await expect(page.getByRole("menuitem", { name: /Delete lane…/ })).toBeVisible();
    await page.keyboard.press("Escape");
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
  });
}

for (const width of [1280, 800]) {
  test(`keeps a conflict with many files compact at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 900 });
    await mockHost(page);
    const paths = Array.from({ length: 110 }, (_, index) => `desktop/ui/src/features/generated/deeply/nested/file-${index + 1}.ts`);
    const lanes = ["first", "second"].map((name, index) => ({
      ...radar.lanes[0],
      id: `lane-${name}`,
      name,
      branch: `lf/${name}`,
      worktreePath: `/Users/test/lanes/${index}`,
      changedFiles: paths.map((path) => ({ path, changeKind: "Modified", committed: true, uncommitted: false }))
    }));
    const overlaps = paths.map((path) => ({
      path,
      lanes: lanes.map((lane) => ({ laneId: lane.id, laneName: lane.name, changeKind: "Modified", committed: true, uncommitted: false })),
      risk: "High",
      summary: displayText(`Both lanes change ${path}`)
    }));
    await page.route(`${apiBase}/api/repos/${repository.id}/radar`, (route) => fulfillJson(route, { ...radar, lanes, overlaps }));
    await page.goto(`/#/repositories/${repository.id}/overlap?overlap=conflicts`);

    const row = page.getByRole("listitem", { name: "first and second" });
    await expect(row).toContainText("and 107 more files");
    const box = await row.boundingBox();
    expect(box!.height).toBeLessThan(320);
    await page.screenshot({ path: test.info().outputPath(`conflict-files-${width}.png`), animations: "disabled" });

    if (width < 1000) {
      const strip = page.getByRole("group", { name: "Overlap pages, collapsed" });
      await expect(page.getByRole("navigation", { name: "Overlap pages" })).toBeHidden();
      expect((await strip.boundingBox())!.width).toBeLessThanOrEqual(56);
      await strip.getByRole("button", { name: "Expand overlap sidebar" }).click();
      await expect(page.getByRole("navigation", { name: "Overlap pages" })).toBeVisible();
      await page.keyboard.press("Escape");
      await expect(page.getByRole("navigation", { name: "Overlap pages" })).toBeHidden();
      await strip.getByRole("button", { name: /^By file/ }).click();
    } else {
      await page.getByRole("navigation", { name: "Overlap pages" }).getByRole("button", { name: /^By file/ }).click();
    }
    await expect(page).toHaveURL(/overlap=files$/);
    const files = page.getByRole("list", { name: "By file" }).getByRole("listitem");
    await expect(files).toHaveCount(110);
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);

    await page.keyboard.press("ControlOrMeta+[");
    await expect(page).toHaveURL(/overlap=conflicts$/);
    await expect(page.getByRole("list", { name: "By file" })).toHaveCount(0);
    await page.getByRole("listitem", { name: "first and second" }).getByRole("button", { name: "Compare" }).click();
    await page.getByRole("menuitem", { name: /in first$/ }).click();
    await expect(page).toHaveURL(/#\/repositories\/[^/]+\/lanes\/lane-first\?view=diff&path=desktop%2Fui%2Fsrc%2Ffeatures%2Fgenerated%2Fdeeply%2Fnested%2Ffile-1\.ts$/);
  });

  test(`covers the window while the host connection is down at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 800 });
    await mockHost(page);
    await page.goto("/#/home");
    await expect(page.getByRole("navigation", { name: "Main" })).toBeVisible();
    await page.waitForTimeout(2000);
    await expect(page.getByRole("alertdialog")).toHaveCount(0);

    await page.evaluate(() => (window as unknown as { dropEventStream: () => void }).dropEventStream());
    const overlay = page.getByRole("alertdialog", { name: "Reconnecting to Laneforge" });
    await expect(overlay).toBeVisible({ timeout: 5000 });
    await expect(page.getByText("Reconnecting", { exact: false }).and(page.locator("nav *"))).toHaveCount(0);
    await page.screenshot({ path: test.info().outputPath(`reconnect-${width}.png`), animations: "disabled" });

    await expect(overlay.getByRole("button")).toHaveCount(0);
    const tasks = await page.getByRole("button", { name: "Tasks", exact: true }).boundingBox();
    await page.mouse.click(tasks!.x + tasks!.width / 2, tasks!.y + tasks!.height / 2);
    await page.keyboard.press("Tab");
    expect(new URL(page.url()).hash).toBe("#/home");

    await page.evaluate(() => (window as unknown as { restoreEventStream: () => void }).restoreEventStream());
    await expect(overlay).toBeHidden({ timeout: 15000 });
    await expect(page.getByText("Reconnected")).toBeVisible();
    await page.getByRole("button", { name: "Tasks", exact: true }).click();
    await expect(page).toHaveURL(/#\/tasks/);
  });
}

test("opens a long session at its newest messages and loads older ones while scrolling up", async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 800 });
  await mockHost(page);
  const history = Array.from({ length: 2000 }, (_, index) => ({ ...emptyEvent(index + 1, agent.id), createdAt: "2026-11-27T10:00:00Z", text: `Message ${index + 1}` }));
  const requests: string[] = [];
  await page.route(`${apiBase}/api/agents/${agent.id}/events*`, async (route) => {
    const url = new URL(route.request().url());
    requests.push(url.search);
    const limit = Number(url.searchParams.get("limit"));
    const before = url.searchParams.get("before");
    const after = url.searchParams.get("after");
    const body =
      after !== null
        ? history.filter((item) => item.sequence > Number(after)).slice(0, limit)
        : history.filter((item) => before === null || item.sequence < Number(before)).slice(-limit);
    await fulfillJson(route, body);
  });
  await page.goto(`/#/repositories/${repository.id}/lanes/lane-release`);

  const conversation = page.getByRole("list", { name: "Chat" });
  await expect(conversation.getByText("Message 2000", { exact: true })).toBeInViewport();
  await expect(conversation.getByRole("listitem")).toHaveCount(200);
  expect(requests).toEqual(["?limit=200"]);

  const scroller = page.locator("div:has(> div > ol[aria-label='Chat'])");
  const oldest = conversation.getByText("Message 1801", { exact: true });
  await scroller.evaluate((element) => (element.scrollTop = 120));
  const before = (await oldest.boundingBox())!.y;
  await scroller.evaluate((element) => (element.scrollTop = 20));
  await expect(conversation.getByRole("listitem")).toHaveCount(400);
  expect(requests.at(-1)).toBe("?before=1801&limit=200");
  expect(Math.abs((await oldest.boundingBox())!.y - before - 100)).toBeLessThan(4);
  await expect(conversation.getByText("Message 2000", { exact: true })).not.toBeInViewport();
});

for (const size of [
  { width: 1280, height: 800 },
  { width: 800, height: 500 },
  { width: 700, height: 500 }
]) {
  test(`shows every rail link at ${size.width}x${size.height}`, async ({ page }) => {
    await page.setViewportSize(size);
    await mockHost(page);
    await page.goto("/#/home");

    const rail = page.getByRole("navigation", { name: "Main" });
    for (const name of ["Home", "Tasks", "Repositories", "Limits", "Settings"]) {
      await expect(rail.getByRole("button", { name: new RegExp(`^${name}`) })).toBeInViewport({ ratio: 1 });
    }
  });
}

test("scrolls the rail instead of cutting links off in a very short window", async ({ page }) => {
  await page.setViewportSize({ width: 800, height: 200 });
  await mockHost(page);
  await page.goto("/#/home");

  const rail = page.getByRole("navigation", { name: "Main" });
  const settings = rail.getByRole("button", { name: "Settings", exact: true });
  await expect(settings).not.toBeInViewport({ ratio: 1 });

  await rail.getByRole("button", { name: "Tasks", exact: true }).hover();
  await page.mouse.wheel(0, 600);

  await expect(settings).toBeInViewport({ ratio: 1 });
  await expect(rail.getByTestId("rail-limits")).toBeInViewport({ ratio: 1 });
});

for (const width of [1280, 800]) {
  for (const kind of ["Managed", "Observed"] as const) {
    test(`keeps the ${kind === "Managed" ? "agent" : "terminal"} message box readable at ${width}px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 800 });
      await mockHost(page);
      const session = { ...agent, kind, status: "Idle", isConnected: true };
      await page.route(`${apiBase}/api/agents?**`, (route) => fulfillJson(route, { sessions: [session], next: null }));
      await page.route(`${apiBase}/api/agents/${agent.id}`, (route) => fulfillJson(route, session));
      await page.goto(`/#/repositories/${repository.id}/lanes/lane-release`);

      const box = page.locator("form:has(textarea)");
      const send = box.getByRole("button", { name: /^(Send|Deny and send)/ });
      await expect(send).toBeVisible();
      const formBox = (await box.boundingBox())!;
      const sendBox = (await send.boundingBox())!;
      expect(sendBox.x).toBeGreaterThanOrEqual(formBox.x);
      expect(sendBox.x + sendBox.width).toBeLessThanOrEqual(formBox.x + formBox.width);
      expect(await box.evaluate((element) => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(0);
      if (kind === "Observed") {
        const note = box.getByText(/runs in a terminal/);
        const lines = await note.evaluate((element) => element.getBoundingClientRect().height / parseFloat(getComputedStyle(element).lineHeight));
        expect(Math.round(lines)).toBeLessThanOrEqual(3);
      }
      expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
      await box.screenshot({ path: test.info().outputPath(`composer-${kind}-${width}.png`), animations: "disabled" });
    });
  }
}

for (const width of [1920, 2560]) {
  test(`fills every page at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 1000 });
    await mockHost(page);
    await page.goto("/#/home");
    const rail = page.getByRole("navigation", { name: "Main" });
    for (const name of ["Home", "Settings"]) {
      await rail.getByRole("button", { name: new RegExp(`^${name}`) }).click();
      const heading = name === "Settings" ? "General" : name;
      await expect(page.getByRole("heading", { name: new RegExp(`^(Back )?${heading}$`) }).first()).toBeVisible();
      if (name === "Home") {
        const list = await page.getByRole("list", { name: `Lanes in ${repository.name}` }).evaluate((element) => element.getBoundingClientRect().width);
        expect(list, name).toBeGreaterThan(width / 2);
      } else if (name === "Settings") {
        await expect(page.getByRole("region", { name: "Settings" })).toBeVisible();
      } else {
        const gap = await page.locator("main .overflow-y-auto").last().evaluate((scroller) => scroller.clientWidth - scroller.firstElementChild!.getBoundingClientRect().width);
        expect(gap, name).toBeLessThanOrEqual(1);
      }
      await page.screenshot({ path: test.info().outputPath(`${name.toLowerCase().replace(" ", "-")}-${width}.png`), animations: "disabled" });
    }
  });
}

for (const width of [1280, 800]) {
  test(`shows a busy overlay while a repository is added at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 800 });
    await mockHost(page);
    const added = { ...repository, id: "repo-2", name: "notes", path: "/Users/test/notes" };
    let release: () => void = () => {};
    const gate = new Promise<void>((resolve) => (release = resolve));
    await page.route(`${apiBase}/api/repos`, async (route) => {
      if (route.request().method() !== "POST") {
        await route.fallback();
        return;
      }
      await gate;
      await fulfillJson(route, added);
    });
    await page.route(`${apiBase}/api/repos/${added.id}/radar`, (route) => fulfillJson(route, { ...radar, repositoryId: added.id, lanes: [], overlaps: [] }));
    await page.goto("/#/repositories");

    await page.locator("main header[data-slot=topbar]").getByRole("button", { name: "Add repository…" }).click();
    await page.getByRole("menuitem", { name: "Choose a repository…" }).click();
    await enterFolderPath(page, added.path);

    const overlay = page.getByRole("alertdialog", { name: "Adding notes…" });
    await expect(overlay).toBeVisible();
    await expect(overlay).toHaveAccessibleDescription("Reading the repository and mapping its lanes.");
    const tasks = (await page.getByRole("navigation", { name: "Main" }).getByRole("button", { name: "Tasks", exact: true }).boundingBox())!;
    await page.mouse.click(tasks.x + tasks.width / 2, tasks.y + tasks.height / 2);
    expect(new URL(page.url()).hash).toBe("#/repositories");
    await page.screenshot({ path: test.info().outputPath(`adding-repository-${width}.png`), animations: "disabled" });

    release();
    await expect(overlay).toBeHidden();
    await expect(page).toHaveURL(/#\/repositories\/repo-2$/);
  });
}

test("scans a folder and adds the selected repositories", async ({ page }) => {
  await mockHost(page);
  const recent = new Date().toISOString();
  const added = { ...repository, id: "repo-2", name: "notes", path: "/Users/test/code/notes" };
  const posted: unknown[] = [];
  await page.route(`${apiBase}/api/repos/discover?**`, (route) =>
    fulfillJson(route, {
      path: "/Users/test/code",
      maxDepth: 3,
      repositories: [
        { path: repository.path, name: "laneforge", relativePath: "laneforge", branch: "main", lastCommitAt: recent, baseBranch: "main", repositoryId: repository.id },
        { path: added.path, name: "notes", relativePath: "notes", branch: "main", lastCommitAt: recent, baseBranch: "main", repositoryId: null },
        { path: "/Users/test/code/tools/empty", name: "empty", relativePath: "tools/empty", branch: "main", lastCommitAt: null, baseBranch: null, repositoryId: null }
      ]
    })
  );
  await page.route(`${apiBase}/api/repos`, async (route) => {
    if (route.request().method() !== "POST") {
      await route.fallback();
      return;
    }
    posted.push(route.request().postDataJSON());
    await fulfillJson(route, added, 201);
  });
  await page.route(`${apiBase}/api/repos/${added.id}/radar`, (route) => fulfillJson(route, { ...radar, repositoryId: added.id, lanes: [], overlaps: [] }));
  await page.goto("/#/repositories");

  await page.locator("main header[data-slot=topbar]").getByRole("button", { name: "Add repository…" }).click();
  await page.getByRole("menuitem", { name: "Scan a folder…" }).click();
  await enterFolderPath(page, "/Users/test/code");

  const dialog = page.getByRole("dialog", { name: "Scan a folder for repositories" });
  await expect(dialog.getByRole("checkbox", { name: "Select laneforge" })).toBeDisabled();
  await expect(dialog.getByRole("checkbox", { name: "Select laneforge" })).toBeChecked();
  await expect(dialog.getByRole("checkbox", { name: "Select empty" })).toBeDisabled();
  await expect(dialog.getByText("3 repositories · 1 already added")).toBeVisible();
  const results = await new SettledAxeBuilder({ page }).include("[role=dialog]").analyze();
  expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
  await page.screenshot({ path: test.info().outputPath("scan-folder.png"), animations: "disabled" });

  await expect(dialog.getByRole("searchbox", { name: "Search repositories" })).toBeFocused();
  await expect(dialog.getByRole("checkbox", { name: "Select all repositories" })).toBeChecked();
  await dialog.getByRole("button", { name: "Add 1 repository" }).click();

  await expect(page).toHaveURL(/#\/repositories\/repo-2$/);
  await expect(dialog).toBeHidden();
  expect(posted).toEqual([{ path: added.path, baseBranch: null }]);
});

test("cancels a folder scan without blocking the window", async ({ page }) => {
  await mockHost(page);
  await page.route(`${apiBase}/api/repos/discover?**`, () => new Promise<void>(() => {}));
  await page.goto("/#/repositories");

  await page.locator("main header[data-slot=topbar]").getByRole("button", { name: "Add repository…" }).click();
  await page.getByRole("menuitem", { name: "Scan a folder…" }).click();
  await enterFolderPath(page, "/Users/test");

  const dialog = page.getByRole("dialog", { name: "Scan a folder for repositories" });
  await expect(dialog.getByRole("status")).toHaveText("Scanning test…");
  await expect(page.getByRole("alertdialog")).toHaveCount(0);
  await dialog.getByRole("button", { name: "Cancel scan" }).click();
  await expect(dialog.getByRole("status")).toHaveText("Scan canceled.");
  await expect(dialog.getByRole("button", { name: "Scan again" })).toBeVisible();
});

test("creates a lane with a name and a custom branch from the lane list filter row and opens it", async ({ page }) => {
  await mockHost(page);
  const created = {
    ...radar.lanes[0],
    id: "lane-empty",
    name: "Empty lane: first try",
    branch: "feature/empty",
    worktreePath: "/Users/test/laneforge/.laneforge/empty-lane",
    aheadBy: 0,
    hasUncommittedChanges: false,
    changedFiles: []
  };
  let posted: unknown = null;
  await page.route(`${apiBase}/api/repos/${repository.id}/lanes`, async (route) => {
    if (route.request().method() !== "POST") {
      await route.fallback();
      return;
    }
    posted = route.request().postDataJSON();
    await fulfillJson(route, created, 201);
  });
  let listIsCurrent = false;
  await page.route(`${apiBase}/api/repos/${repository.id}/radar`, (route) =>
    fulfillJson(route, listIsCurrent ? { ...radar, lanes: [...radar.lanes, created] } : radar)
  );
  await page.goto(`/#/repositories/${repository.id}`);
  await expect(page.locator("[data-lane-list]")).toBeVisible();
  await expect(page.getByRole("button", { name: "More options…" })).toHaveCount(0);

  const newLane = page.getByRole("button", { name: "New lane…", exact: true }).and(page.locator("[data-header-primary]:not(header *)"));
  await newLane.hover();
  await expect(page.getByRole("tooltip")).toContainText("New lane");
  await newLane.click();
  const dialog = page.getByRole("dialog", { name: "New lane" });
  await expect(dialog.getByRole("combobox", { name: "Repository" })).toHaveText(repository.name);
  const name = dialog.getByLabel("Name", { exact: true });
  await expect(name).toBeFocused();
  await name.fill("Empty lane: first try");
  await expect(dialog.getByTestId("new-lane-derived-branch")).toHaveText("lf/empty-lane-first-try");
  await dialog.getByRole("button", { name: "Edit branch" }).click();
  const branch = dialog.getByLabel("Branch", { exact: true });
  await expect(branch).toBeFocused();
  await expect(branch).toHaveValue("lf/empty-lane-first-try");
  await branch.fill("feature/empty");
  await expect(dialog.getByRole("button", { name: "Reset to lf/empty-lane-first-try" })).toBeVisible();
  const results = await new SettledAxeBuilder({ page }).include("[role=dialog]").analyze();
  expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
  await dialog.getByRole("button", { name: "Create lane" }).click();

  await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-empty$/);
  await expect(page.getByRole("heading", { name: "No agent in this lane yet" })).toBeVisible();
  await expect(page.getByLabel("Start an agent in this lane")).toBeFocused();
  expect(posted).toEqual({ name: "Empty lane: first try", branch: "feature/empty" });
  listIsCurrent = true;
  await expect(page.getByRole("heading", { name: "Empty lane: first try" })).toBeVisible();
  await expect(page.getByTestId("lane-branch")).toHaveText("feature/empty");

  await page.goto(`/#/repositories/${repository.id}`);
  await expect(page.locator("[data-lane-list]").getByRole("row", { name: /^Empty lane: first try, No agent/ })).toBeVisible();
});

test("renames a lane from its menu and inline in the lane header without touching the branch", async ({ page }) => {
  await mockHost(page);
  let current = radar.lanes[0];
  const renames: unknown[] = [];
  await page.route(`${apiBase}${releaseLanePath}`, async (route) => {
    if (route.request().method() !== "PATCH") {
      await route.fallback();
      return;
    }
    const body = route.request().postDataJSON() as { name: string };
    renames.push(body);
    current = { ...current, name: body.name };
    await fulfillJson(route, current);
  });
  await page.route(`${apiBase}/api/repos/${repository.id}/radar`, (route) => fulfillJson(route, { ...radar, lanes: [current, ...radar.lanes.slice(1)] }));
  await page.goto(`/#/repositories/${repository.id}/lanes/lane-release`);
  const tree = page.getByRole("navigation", { name: "Repositories" });
  await expect(page.getByRole("heading", { name: "release", exact: true })).toBeVisible();

  await tree.getByRole("group", { name: repository.name }).getByRole("button", { name: /^release/ }).click({ button: "right" });
  await page.getByRole("menuitem", { name: "Rename lane…" }).click();
  const dialog = page.getByRole("dialog", { name: "Rename lane" });
  await expect(dialog).toContainText("lf/releasestays the same");
  await dialog.getByLabel("Name", { exact: true }).fill("Release prep");
  await dialog.getByRole("button", { name: "Rename" }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByRole("heading", { name: "Release prep" })).toBeVisible();
  await expect(tree.getByRole("button", { name: /^Release prep/ }).first()).toBeVisible();

  await page.getByTestId("lane-title").dblclick();
  const inline = page.getByRole("textbox", { name: "Lane name" });
  await expect(inline).toBeFocused();
  await inline.fill("Release: final checks");
  await page.keyboard.press("Enter");
  await expect(inline).toBeHidden();
  await expect(page.getByRole("heading", { name: "Release: final checks" })).toBeVisible();
  await expect(page.getByTestId("lane-branch")).toHaveText("lf/release");

  await page.getByTestId("lane-title").dblclick();
  await page.getByRole("textbox", { name: "Lane name" }).fill("Discarded");
  await page.keyboard.press("Escape");
  await expect(page.getByRole("heading", { name: "Release: final checks" })).toBeVisible();
  expect(renames).toEqual([{ name: "Release prep" }, { name: "Release: final checks" }]);
});

async function measureLaneHeader(page: Page) {
  return page.locator("[data-slot=topbar]").evaluate((header) => {
    const centerOf = (element: Element) => {
      const box = element.getBoundingClientRect();
      return box.top + box.height / 2;
    };
    const baselineOf = (element: Element) => {
      const probe = document.createElement("span");
      probe.style.cssText = "display:inline-block;width:0;height:0";
      element.prepend(probe);
      const baseline = probe.getBoundingClientRect().bottom;
      probe.remove();
      return baseline;
    };
    const title = header.querySelector("[data-lane-name]");
    return {
      title: title && baselineOf(title),
      titleCenter: centerOf(title ?? header.querySelector("h2 input")!),
      subtitle: baselineOf(header.querySelector("p [data-full-text]")!),
      dot: centerOf(header.querySelector("[data-lane-status-hint]")!),
      icon: centerOf(header.querySelector("[data-pane-toggle] svg")!)
    };
  });
}

test("aligns the lane header title, subtitle, status dot and icon, also while renaming", async ({ page }) => {
  const longName = "a lane name that keeps going until it cannot fit next to the branch in the lane header";
  const lanes = [radar.lanes[0], radar.lanes[1], { ...radar.lanes[0], id: "lane-long", name: longName, branch: "lf/long" }];
  await mockHost(page);
  await page.route(`${apiBase}/api/repos/${repository.id}/radar`, (route) => fulfillJson(route, { ...radar, lanes }));

  for (const lane of lanes) {
    await page.goto(`/#/repositories/${repository.id}/lanes/${lane.id}`);
    await expect(page.getByRole("heading", { name: lane.name, exact: true })).toBeVisible();
    await expect
      .poll(async () => {
        const { title, subtitle } = await measureLaneHeader(page);
        return Math.abs(title! - subtitle);
      }, { message: `${lane.name}: distance between the title and subtitle baselines` })
      .toBeLessThan(0.5);
    const { dot, icon, titleCenter } = await measureLaneHeader(page);
    expect(Math.abs(dot - icon), `${lane.name}: distance between the dot and icon centres`).toBeLessThan(0.5);
    expect(Math.abs(dot - titleCenter), `${lane.name}: distance between the dot and title centres`).toBeLessThan(0.5);
  }

  await page.goto(`/#/repositories/${repository.id}/lanes/lane-release`);
  await expect(page.getByRole("heading", { name: "release", exact: true })).toBeVisible();
  const before = await measureLaneHeader(page);
  await page.getByTestId("lane-title").dblclick();
  await expect(page.getByRole("textbox", { name: "Lane name" })).toBeFocused();
  const renaming = await measureLaneHeader(page);
  for (const part of ["titleCenter", "subtitle", "dot", "icon"] as const) {
    expect(Math.abs(renaming[part] - before[part]), `${part} shift when rename mode opens`).toBeLessThan(0.25);
  }
});

test("opens and closes the session mode menu from its chip at any time", async ({ page }) => {
  await mockHost(page);
  await page.goto(`/#/agent/${agent.id}`);

  await expectTriggerTogglesMenu(page, {
    trigger: page.getByRole("button", { name: "Accept edits" }),
    outside: page.getByTestId("lane-title"),
    closingItem: page.getByRole("menuitem", { name: /Accept edits/ })
  });
});

const emptyLane = { ...radar.lanes[0], id: "lane-model", name: "fix-login", branch: "lf/fix-login", aheadBy: 0, hasUncommittedChanges: false, changedFiles: [] };

async function openEmptyLane(page: Page) {
  await page.route(`${apiBase}/api/repos/${repository.id}/radar`, (route) => fulfillJson(route, { ...radar, lanes: [...radar.lanes, emptyLane] }));
  await page.goto(`/#/repositories/${repository.id}/lanes/${emptyLane.id}`);
  await expect(page.getByRole("heading", { name: "No agent in this lane yet" })).toBeVisible();
}

test("opens and closes the permission mode menu of the lane start box from its chip at any time", async ({ page }) => {
  await mockHost(page);
  await openEmptyLane(page);

  await expectTriggerTogglesMenu(page, {
    trigger: page.getByTestId("permission-mode-chip"),
    outside: page.getByRole("heading", { name: "No agent in this lane yet" }),
    closingItem: page.getByRole("menuitemradio", { name: /Accept edits/ })
  });
});

test("starts an agent in an empty lane with a model chosen in the picker", async ({ page }) => {
  await mockHost(page);
  let started: unknown = null;
  await page.route(`${apiBase}/api/agents`, async (route) => {
    if (route.request().method() !== "POST") {
      await route.fallback();
      return;
    }
    started = route.request().postDataJSON();
    await fulfillJson(route, { ...agent, id: "agent-model", agentId: "codex", laneId: emptyLane.id, model: "gpt-6-luna", effort: "high" }, 201);
  });
  await openEmptyLane(page);

  await page.getByLabel("Start an agent in this lane").fill("Fix login");
  await page.keyboard.press("ControlOrMeta+Shift+L");
  const picker = page.getByRole("dialog", { name: "Agents and models" });
  await expect(picker).toBeVisible();
  await expect(picker.getByRole("menuitemradio", { name: /^Default/ })).toBeFocused();
  const codexRow = picker.getByRole("menuitem", { name: "Codex" });
  const activeId = () => page.evaluate(() => document.activeElement?.id);
  for (let step = 0; step < 4 && !(await codexRow.evaluate((row) => row === document.activeElement)); step += 1) {
    const before = await activeId();
    await page.keyboard.press("ArrowDown");
    await expect.poll(activeId).not.toBe(before);
  }
  await expect(codexRow).toBeFocused();
  await page.keyboard.press("ArrowRight");
  const codex = page.getByRole("menu", { name: "Codex" });
  await codex.getByRole("menuitemradio", { name: "GPT-6-Luna" }).click();
  await expect(picker).toBeHidden();
  await expect(page.getByTestId("agent-model-picker")).toHaveAccessibleName("Agent and model: Codex · GPT-6-Luna");
  await page.getByTestId("agent-model-picker").click();
  const effort = picker.getByRole("slider", { name: "Reasoning effort" });
  await effort.focus();
  await page.keyboard.press("End");
  await page.keyboard.press("ArrowLeft");
  await expect(effort).toHaveAttribute("aria-valuetext", "High");
  await expect(picker).toBeVisible();
  const results = await new SettledAxeBuilder({ page }).include("[data-slot=dropdown-menu-content]").analyze();
  expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
  await page.keyboard.press("Escape");
  await expect(picker).toBeHidden();
  await page.getByRole("button", { name: /^Start agent/ }).click();

  await expect.poll(() => started).toMatchObject({ agentId: "codex", laneId: emptyLane.id, prompt: "Fix login", model: "gpt-6-luna", effort: "high" });
});

test("shows what deleting a lane removes and a busy overlay while it is deleted", async ({ page }) => {
  await mockHost(page);
  const longRoot = "/Users/test/.claude/projects/-Users-test--laneforge-worktrees-laneforge-68a3e2c3f2f04b6b8cef89e81dfe5e79-release";
  let release: () => void = () => {};
  const gate = new Promise<void>((resolve) => (release = resolve));
  let removed = false;
  let posted: unknown = null;
  await page.route(/\/lanes\/lane-release\/deletion$/, async (route) => {
    if (route.request().method() === "GET") {
      await fulfillJson(route, {
        laneId: "lane-release",
        worktreePath: `${longRoot}/worktree`,
        branch: "lf/release",
        canRemoveWorktree: true,
        pending: false,
        runs: [
          {
            id: "agent-1",
            agentId: "claude-code",
            title: "Release",
            running: false,
            transcripts: [`${longRoot}/agent-1.jsonl`],
            agentFiles: [`${longRoot}/file-history/agent-1`],
            attachments: 0
          }
        ]
      });
      return;
    }
    posted = route.request().postDataJSON();
    await gate;
    removed = true;
    await fulfillJson(route, { deletionId: "deletion-1", status: "Deleting" });
  });
  await page.route(`${apiBase}/api/repos/${repository.id}/radar`, (route) => fulfillJson(route, removed ? { ...radar, lanes: [] } : radar));
  await page.goto(`/#/repositories/${repository.id}`);

  await page.locator("[data-lane-row]").first().click({ button: "right" });
  await page.getByRole("menuitem", { name: /Delete lane…/ }).click();
  const dialog = page.getByRole("alertdialog", { name: "Delete release?" });
  await expect(dialog.getByText(`${longRoot}/agent-1.jsonl`)).toBeVisible();
  await expect(dialog.getByRole("checkbox", { name: /Delete the worktree and branch lf\/release/ })).toBeChecked();
  await expect(dialog.getByRole("checkbox", { name: /Also delete 1 other agent file/ })).not.toBeChecked();
  expect(await dialog.evaluate((element) => element.scrollWidth)).toBe(await dialog.evaluate((element) => element.clientWidth));
  await page.screenshot({ path: test.info().outputPath("delete-lane-dialog.png"), animations: "disabled" });
  await dialog.getByRole("button", { name: "Delete lane" }).click();

  const overlay = page.getByRole("alertdialog", { name: "Deleting release…" });
  await expect(overlay).toBeVisible();
  await expect(overlay).toHaveAccessibleDescription("Deleting its sessions, the worktree, and the branch.");
  expect(posted).toEqual({ mode: "Now", removeWorktree: true, removeAgentFiles: false });
  release();
  await expect(overlay).toBeHidden();
  await expect(page.locator("[data-lane-row]")).toHaveCount(0);
});

test("keeps the limits meter and settings visible while many lanes scroll", async ({ page }) => {
  await page.setViewportSize({ width: 800, height: 500 });
  await mockHost(page);
  const repositories = [1, 2, 3, 4].map((index) => ({ ...repository, id: `repo-${index}`, name: `repository-${index}`, path: `/Users/test/repository-${index}` }));
  await page.route(`${apiBase}/api/repos`, (route) => fulfillJson(route, repositories));
  await page.route(`${apiBase}/api/agents?**`, (route) => fulfillJson(route, { sessions: [], next: null }));
  await page.route(/\/api\/repos\/[^/]+\/radar$/, (route) => {
    const repositoryId = new URL(route.request().url()).pathname.split("/")[3];
    const lanes = [1, 2, 3, 4, 5, 6].map((index) => ({
      ...radar.lanes[0],
      id: `${repositoryId}-lane-${index}`,
      repositoryId,
      name: `${repositoryId} lane ${index}`,
      branch: `lf/${repositoryId}-${index}`,
      worktreePath: `/Users/test/lanes/${repositoryId}-${index}`
    }));
    return fulfillJson(route, { ...radar, repositoryId, lanes });
  });
  await page.goto("/#/repositories");
  await page.getByRole("button", { name: "Expand page sidebar" }).click();

  const rail = page.getByRole("navigation", { name: "Main" });
  const tree = page.getByRole("navigation", { name: "Repositories" });
  const lastLane = tree.getByRole("button", { name: /^repo-4 lane 6/ });
  await expect(lastLane).toBeAttached();
  await expect(rail.getByTestId("rail-limits")).toBeInViewport();
  await expect(rail.getByRole("button", { name: "Settings" })).toBeInViewport();
  await lastLane.scrollIntoViewIfNeeded();

  await expect(lastLane).toBeInViewport();
  await expect(rail.getByTestId("rail-limits")).toBeInViewport();
  await expect(rail.getByRole("button", { name: "Settings" })).toBeInViewport();
  await expect(rail.getByRole("button", { name: /^Home/ })).toBeInViewport();
});

test("truncates long lane names in the tree and shows them with the branch in a tooltip", async ({ page }) => {
  const longName = "Release with a lane name that is far too long for the sidebar";
  await mockHost(page);
  await page.route(`${apiBase}/api/repos/${repository.id}/radar`, (route) =>
    fulfillJson(route, { ...radar, lanes: [{ ...radar.lanes[0], name: longName, branch: "lf/release-long" }] })
  );
  await page.goto("/#/repositories");

  const tree = page.getByRole("navigation", { name: "Repositories" });
  const row = tree.getByRole("group", { name: repository.name }).getByRole("button", { name: new RegExp(`^${longName}`) });
  expect(await tree.evaluate((element) => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(0);
  expect(await row.locator("span.truncate").first().evaluate((element) => element.scrollWidth > element.clientWidth)).toBe(true);
  await row.hover();
  await expect(page.getByRole("tooltip")).toHaveText(`${longName}lf/release-long`, { timeout: 3_000 });
});

test("asks the lane agent to resolve a merge conflict from the lane menu", async ({ page }) => {
  await mockHost(page);
  const releaseLanePath = `/api/repos/${repository.id}/lanes/lane-release`;
  const idle = { ...agent, status: "Idle" };
  const merging = { ...radar, lanes: radar.lanes.map((lane) => (lane.id === "lane-release" ? { ...lane, baseBranch: "main", operation: "Merge", conflictCount: 1 } : lane)) };
  const sent: unknown[] = [];
  await page.route(`${apiBase}/api/pending-inputs**`, (route) => fulfillJson(route, []));
  await page.route(`${apiBase}/api/repos/${repository.id}/radar`, (route) => fulfillJson(route, merging));
  await page.route(`${apiBase}${releaseLanePath}/git`, (route) =>
    fulfillJson(route, { ...laneGitStatus, operation: "Merge", conflictedFiles: ["desktop/ui/src/app/App.tsx"], conflictMarkersRemain: true })
  );
  await page.route(`${apiBase}/api/agents**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    if (url.pathname === "/api/agents") {
      await fulfillJson(route, { sessions: [idle], next: null });
      return;
    }
    if (url.pathname === `/api/agents/${agent.id}/messages` && request.method() === "POST") {
      sent.push(request.postDataJSON());
      await fulfillJson(route, { ...idle, status: "Running", runPurpose: "ResolveConflicts", revision: idle.revision + 1 });
      return;
    }
    await route.fallback();
  });
  await page.goto(`/#/repositories/${repository.id}`);

  const row = page.locator("[data-lane-list]").getByRole("row", { name: /^release, Merge conflict · 1 file/ });
  await expect(row).toBeVisible();
  await row.click({ button: "right" });
  const menu = page.getByRole("menu");
  await expect(menu.getByRole("group", { name: "Agent" })).toBeVisible();
  await expect(menu.getByRole("group", { name: "Git" }).getByRole("menuitem", { name: /Abort merge/ })).toBeVisible();
  await expect(menu.getByRole("menuitem", { name: /Update from main/ })).toHaveCount(0);
  const results = await new SettledAxeBuilder({ page }).include("[role=menu]").analyze();
  expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
  await menu.getByRole("menuitem", { name: /Resolve conflicts/ }).click();

  const confirm = page.getByRole("alertdialog", { name: "Resolve the conflicts with main?" });
  await expect(confirm).toContainText(/The agent is .+ with .+\./);
  expect(sent).toEqual([]);
  await confirm.getByRole("button", { name: "Resolve with agent" }).click();

  await expect.poll(() => sent.length).toBe(1);
  expect(sent[0]).toMatchObject({ purpose: "ResolveConflicts", prompt: expect.stringContaining("desktop/ui/src/app/App.tsx") });
  const release = page.locator('[data-lane-row="lane-release"]');
  await expect(release).toHaveAttribute("data-status", "working");
  await expect(release).toContainText("Resolving 1 conflict");
  await expect(release).toBeFocused();
});

test("opens a lane menu beside the right-click position", async ({ page }) => {
  await mockHost(page);
  await page.goto("/#/repositories");

  const tree = page.getByRole("navigation", { name: "Repositories" });
  const lane = tree.getByRole("group", { name: repository.name }).getByRole("button", { name: /^release/ });
  const [laneBox, treeBox] = await Promise.all([lane.boundingBox(), tree.boundingBox()]);
  expect(laneBox).not.toBeNull();
  expect(treeBox).not.toBeNull();
  if (!laneBox || !treeBox) return;

  await page.mouse.click(laneBox.x + laneBox.width / 2, laneBox.y + laneBox.height / 2, { button: "right" });

  const menu = page.getByRole("menu");
  await expect(menu.getByRole("menuitem", { name: "Delete lane…" })).toBeVisible();
  const menuBox = await menu.boundingBox();
  expect(menuBox).not.toBeNull();
  if (!menuBox) return;

  expect(Math.abs(menuBox.x - (treeBox.x + treeBox.width + 4))).toBeLessThan(4);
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
  test(`has no serious accessibility violations on home in ${theme} mode`, async ({ page }) => {
    await page.emulateMedia({ colorScheme: theme });
    await mockHost(page);
    await page.goto("/");
    await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();

    const results = await new SettledAxeBuilder({ page }).analyze();
    expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
  });
}

for (const [name, path, heading] of [
  ["lane", "/#/repositories/repo-1/lanes/lane-release", "release"],
  ["repositories", "/#/repositories/repo-1", repository.name]
] as const) {
  test(`has no serious accessibility violations on the ${name} page`, async ({ page }) => {
    await mockHost(page);
    await page.goto(path);
    await expect(page.getByRole("heading", { name: heading, exact: true })).toBeVisible();

    const results = await new SettledAxeBuilder({ page }).exclude("[data-testid=\"usage-limits-indicator\"]").analyze();
    expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
  });
}

test("commits the lane's changes and opens a pull request from the lane Git panel", async ({ page }) => {
  laneGitPosts.length = 0;
  await mockHost(page);
  await page.goto("/#/repositories/repo-1/lanes/lane-release");

  const status = page.getByLabel("Lane Git status");
  await expect(status).toContainText("↑2 ↓1 main");
  await expect(status).toContainText("1 uncommitted");
  await expect(page.getByRole("button", { name: "Update from main" })).toBeVisible();

  await page.getByRole("button", { name: "Create pull request", exact: true }).click();
  const dialog = page.getByRole("dialog", { name: "Create pull request" });
  await expect(dialog.getByRole("checkbox", { name: "Commit README.md" })).toBeChecked();
  await expect(dialog.getByLabel("Commit message")).toHaveValue("release");
  await dialog.getByLabel("Commit message").fill("Prepare the release notes");
  await dialog.getByRole("checkbox", { name: "Create as draft" }).check();
  await dialog.getByRole("button", { name: "Commit and create pull request" }).click();

  await expect(page.getByText("Pull request created")).toBeVisible();
  expect(laneGitPosts.map((post) => post.path)).toEqual(["/git/commit", "/pull-request"]);
  expect(laneGitPosts[0].body).toEqual({ message: "Prepare the release notes", paths: ["README.md"] });
  expect(laneGitPosts[1].body).toMatchObject({ draft: true, confirmed: true });
});

test("updates a behind lane inside the Merge locally dialog, then merges it", async ({ page }) => {
  laneGitPosts.length = 0;
  await mockHost(page);
  let updated = false;
  const behindStatus = {
    ...laneGitStatus,
    uncommittedFiles: [],
    behindBase: 2,
    localMergeBlocker: { code: "LaneGit.BehindBase", text: "The lane is behind 'main'. Update it from 'main' first.", values: { baseBranch: "main" } }
  };
  await page.route(`${apiBase}${releaseLanePath}/git`, async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }
    await fulfillJson(route, updated ? { ...laneGitStatus, uncommittedFiles: [], behindBase: 0 } : behindStatus);
  });
  await page.route(`${apiBase}${releaseLanePath}/git/update`, async (route) => {
    updated = true;
    await route.fallback();
  });
  await page.route(`${apiBase}${releaseLanePath}/pull-request`, (route) =>
    fulfillJson(route, { gitHub: "SignedOut", message: "Run gh auth login", pullRequest: null })
  );
  await page.goto("/#/repositories/repo-1/lanes/lane-release");
  await expect(page.getByLabel("Lane Git status")).toContainText("↑2 ↓2 main");

  await page.keyboard.press("ControlOrMeta+Shift+M");
  const dialog = page.getByRole("dialog", { name: "Merge locally" });
  await expect(dialog).toContainText("Merge lf/release into main in the main checkout. Nothing is pushed.");
  const note = dialog.getByRole("status");
  await expect(note).toContainText("lf/release is 2 commits behind main.");
  await expect(dialog.getByRole("alert")).toHaveCount(0);
  await dialog.getByRole("button", { name: "Update from main" }).click();

  await expect(note).toContainText("Up to date with main.");
  await expect(dialog).toBeVisible();
  await dialog.evaluate((element: HTMLElement) => element.focus());
  await expect(dialog).toBeFocused();
  await page.keyboard.press("ControlOrMeta+Enter");

  await expect(page.getByText("release merged into main")).toBeVisible();
  expect(laneGitPosts.map((post) => post.path)).toEqual(["/git/update", "/git/merge-locally"]);
});

test("marks uncommitted files in the lane diff and discards one after confirmation", async ({ page }) => {
  laneGitPosts.length = 0;
  await mockHost(page);
  await page.goto("/#/repositories/repo-1/lanes/lane-release?view=diff&path=README.md");

  const files = page.getByRole("list", { name: "Changed files" });
  await expect(files.getByRole("button", { name: "README.md, uncommitted" })).toBeVisible();
  await files.getByRole("button", { name: "README.md, uncommitted" }).hover();
  await files.getByRole("button", { name: "Discard changes to README.md" }).click();
  await page.getByRole("alertdialog").getByRole("button", { name: "Discard" }).click();

  await expect(page.getByRole("alertdialog")).toBeHidden();
  await expect.poll(() => laneGitPosts).toEqual([{ path: "/git/discard", body: { paths: ["README.md"] } }]);
});

test("opens the expanded lane diff with the shortcut, switches layout, walks files and closes with Escape", async ({ page }) => {
  await mockHost(page);
  const laneRequests: string[] = [];
  page.on("request", (request) => {
    const url = new URL(request.url());
    if (url.pathname.startsWith(releaseLanePath)) {
      laneRequests.push(`${url.pathname.slice(releaseLanePath.length)}${url.searchParams.get("path") ? `:${url.searchParams.get("path")}` : ""}`);
    }
  });
  await page.goto("/#/repositories/repo-1/lanes/lane-release?view=diff&path=README.md");
  await expect(page.getByRole("region", { name: "Changes in README.md" }).locator(".monaco-diff-editor")).toBeVisible();
  const before = [...laneRequests];

  await page.keyboard.press("ControlOrMeta+Shift+Enter");

  const dialog = page.getByRole("dialog", { name: "release" });
  await expect(dialog).toBeVisible();
  await expect(dialog.getByText("lf/release against main")).toBeVisible();
  await expect(dialog.getByRole("radio", { name: "Side by side" })).toHaveAttribute("aria-checked", "true");
  const editor = dialog.getByRole("region", { name: "Expanded changes in README.md" }).locator(".monaco-diff-editor");
  await expect(editor).toHaveClass(/side-by-side/);
  await expect(dialog.getByTestId("expanded-diff-change-counter")).toHaveText("1 / 1");
  expect(laneRequests).toEqual(before);

  await dialog.getByRole("radio", { name: "Unified" }).click();
  await expect(editor).not.toHaveClass(/side-by-side/);
  expect(await page.evaluate(() => window.localStorage.getItem("laneforge.diff.expandedMode"))).toBe("unified");

  await dialog.getByRole("button", { name: "Collapse diff" }).focus();
  await page.keyboard.press("k");
  await expect(page).toHaveURL(/path=desktop%2Fui%2Fsrc%2Fapp%2FApp\.tsx$/);
  await expect(dialog.getByRole("region", { name: "Expanded changes in desktop/ui/src/app/App.tsx" })).toBeVisible();
  await expect(dialog.getByTestId("expanded-diff-file-counter")).toHaveText("1 / 2");
  await page.keyboard.press("j");
  await expect(page).toHaveURL(/path=README\.md$/);
  await expect(dialog.getByTestId("expanded-diff-file-counter")).toHaveText("2 / 2");

  await page.keyboard.press("Escape");
  await expect(dialog).toBeHidden();
  await expect(page.getByRole("region", { name: "Changes in README.md" })).toBeVisible();
  await expect(page.getByRole("button", { name: "README.md, uncommitted" })).toHaveAttribute("aria-current", "true");
});

for (const [legacy, hash] of [
  ["#/cockpit", "#/home"],
  ["#/needs-you", "#/home?filter=needs-you"]
]) {
  test(`redirects the old page ${legacy} to ${hash}`, async ({ page }) => {
    await mockHost(page);
    await page.goto(`/${legacy}`);

    await expect(page).toHaveURL(new RegExp(`${hash.replace(/[/?]/g, "\\$&")}$`));
  });
}

for (const legacy of ["#/usage", "#/usage/spend", "#/usage/savings", "#/usage/limits", "#/costs", "#/optimization", "#/limits"]) {
  test(`redirects the old usage link ${legacy} home and opens the limits panel`, async ({ page }) => {
    await mockHost(page);
    await page.goto(`/${legacy}`);

    await expect(page).toHaveURL(/#\/home$/);
    await expect(page.getByRole("dialog", { name: "Limits" })).toBeVisible();
  });
}

test("opens every main page without a loading placeholder once the app is idle", async ({ page }) => {
  await mockHost(page);
  await page.goto("/#/home");
  await expect(page.getByRole("heading", { name: "Home", level: 2 })).toBeVisible();
  await page.waitForLoadState("networkidle");
  await page.evaluate(() => {
    const placeholders: string[] = [];
    Object.assign(window, { pagePlaceholders: placeholders });
    new MutationObserver((records) => {
      for (const record of records) {
        for (const node of record.addedNodes) {
          if (node instanceof HTMLElement && node.matches("section[aria-busy=true]")) {
            placeholders.push(window.location.hash);
          }
        }
      }
    }).observe(document.querySelector("main")!, { childList: true });
  });

  const rail = page.getByRole("navigation", { name: "Main" });
  for (const [label, heading] of [
    ["Tasks", "Tasks"],
    ["Repositories", "Repositories"],
    ["Settings", "General"],
    ["Home", "Home"]
  ]) {
    await rail.getByRole("button", { name: new RegExp(`^${label}`) }).click();
    await expect(page.locator("[data-slot=topbar] h2")).toHaveText(heading);
  }

  expect(await page.evaluate(() => (window as unknown as { pagePlaceholders: string[] }).pagePlaceholders)).toEqual([]);
});

test("goes to pages with g sequences and opens the shortcuts with a question mark", async ({ page }) => {
  await mockHost(page);
  await page.goto("/#/home");
  await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
  await page.getByRole("heading", { name: "Home" }).click();

  for (const [key, hash] of [
    ["t", "#/tasks"],
    ["r", "#/repositories"],
    ["s", "#/settings"],
    ["h", "#/home"]
  ]) {
    await page.keyboard.press("g");
    await expect(page.getByRole("status").filter({ hasText: "then" })).toBeVisible();
    await page.keyboard.press(key);
    await expect(page).toHaveURL(new RegExp(`${hash.replace("/", "\\/")}$`));
  }

  await page.keyboard.press("Shift+?");
  const shortcuts = page.getByRole("dialog", { name: "Keyboard shortcuts" });
  await expect(shortcuts.getByRole("region", { name: "Go to" })).toBeVisible();
  await shortcuts.getByRole("textbox", { name: "Filter shortcuts" }).fill("light");
  await expect(shortcuts.getByText("Switch light and dark")).toBeVisible();
  await page.keyboard.press("Escape");
  await expect(shortcuts).toBeHidden();
});

test("opens pages and lanes from the command launcher", async ({ page }) => {
  await mockHost(page);
  await page.goto("/#/home");
  await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();

  await page.keyboard.press("ControlOrMeta+k");
  const launcher = page.getByRole("dialog", { name: "Command launcher" });
  await expect(launcher.getByRole("group", { name: "Create" })).toBeVisible();
  await launcher.getByRole("option", { name: /^Show limits/ }).click();
  await expect(page.getByRole("dialog", { name: "Limits" })).toBeVisible();
  await expect(page).toHaveURL(/#\/home$/);
  await page.keyboard.press("Escape");
  await expect(page.getByRole("dialog", { name: "Limits" })).toHaveCount(0);

  await page.keyboard.press("ControlOrMeta+k");
  await expect(launcher.getByRole("group", { name: "Recent" }).getByRole("option", { name: /^Show limits/ })).toBeVisible();
  await launcher.getByRole("option", { name: /Search lanes/ }).click();
  await launcher.getByRole("combobox").fill("release");
  await launcher.getByRole("option", { name: /^release/ }).click();
  await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-release$/);

  await page.keyboard.press("ControlOrMeta+k");
  await launcher.getByRole("button", { name: /All shortcuts/ }).click();
  await expect(page.getByRole("dialog", { name: "Keyboard shortcuts" })).toBeVisible();
  await expect(launcher).toBeHidden();
});

for (const width of [1280, 800]) {
  test(`spans the page header over the sidebar on two-pane pages at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 800 });
    await mockHost(page);
    for (const hash of ["#/repositories", "#/repositories/repo-1", "#/repositories/repo-1/lanes/lane-release", "#/settings"]) {
      await page.goto(`/${hash}`);
      const topbar = page.locator("main header[data-slot=topbar]").first();
      await expect(topbar).toBeVisible();
      if (width < 1000) {
        await expect(page.locator("[data-slot=pane-header]")).toBeHidden();
        await page.getByRole("button", { name: "Expand page sidebar" }).click();
      }
      const layout = async () => {
        const sidebar = await page.locator("[data-slot=pane-header]").evaluate((element) => element.getBoundingClientRect());
        const header = await topbar.evaluate((element) => element.getBoundingClientRect());
        return { below: sidebar.top - header.bottom, spans: sidebar.left - header.left };
      };
      await expect.poll(async () => (await layout()).below, { message: hash }).toBeGreaterThanOrEqual(-0.5);
      await expect.poll(async () => (await layout()).spans, { message: hash }).toBeGreaterThanOrEqual(-0.5);
    }
  });
}

test("toggles the launcher and keeps navigation shortcuts away from open dialogs", async ({ page }) => {
  await mockHost(page);
  await page.goto("/#/home");
  await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();

  const launcher = page.getByRole("dialog", { name: "Command launcher" });
  await page.keyboard.press("ControlOrMeta+k");
  await expect(launcher).toBeVisible();
  await page.keyboard.press("ControlOrMeta+k");
  await expect(launcher).toBeHidden();

  await page.keyboard.press("ControlOrMeta+n");
  const newLane = page.getByRole("dialog", { name: "New lane" });
  await expect(newLane).toBeVisible();
  await page.keyboard.press("ControlOrMeta+k");
  await page.keyboard.press("ControlOrMeta+,");
  await expect(launcher).toBeHidden();
  await expect(page).toHaveURL(/#\/home$/);
  await page.keyboard.press("Escape");
  await expect(newLane).toBeHidden();
});
