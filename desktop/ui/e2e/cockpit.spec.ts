import { expect, test, type Locator, type Page, type Route } from "@playwright/test";
import AxeBuilder from "@axe-core/playwright";
import { agentCatalog, settings } from "../src/test/fixtures";

const apiBase = "http://127.0.0.1:4174";
const repository = { id: "repo-1", name: "laneforge", path: "/Users/test/laneforge", baseBranch: "main", mainLaneId: "lane-main", registeredAt: "2026-11-27T10:00:00Z" };

type Agent = Record<string, unknown> & { id: string; title: string };
type Reply = { status?: number; body?: unknown; delayMs?: number };

function agent(id: string, title: string, overrides: Record<string, unknown>, minute: number): Agent {
  return {
    id,
    kind: "Managed",
    agentId: "claude-code",
    repositoryId: repository.id,
    laneId: `lane-${id}`,
    externalSessionId: `external-${id}`,
    cwd: `/Users/test/lanes/${id}`,
    mode: "acceptEdits",
    status: "Idle",
    title,
    totalCostUsd: 0.1,
    costEstimated: false,
    conciseResponses: false,
    compactCommandOutput: false,
    isLive: false,
    createdAt: "2026-11-27T10:00:00Z",
    updatedAt: `2026-11-27T10:${String(minute).padStart(2, "0")}:00Z`,
    isConnected: false,
    queuedMessages: [],
    revision: 1,
    ...overrides
  };
}

const longText = Array.from({ length: 12 }, (_, line) => `Line ${line + 1} of a long terminal answer that wraps across the card.`).join("\n");
const connected = agent("agent-connected", "Connected terminal work", { kind: "Observed", status: "Running", isConnected: true }, 50);
const viewOnly = agent("agent-view-only", "View only terminal work", { kind: "Observed", status: "Running", isConnected: false }, 40);
const managed = agent("agent-managed", "Managed lane work", {}, 30);

function textEvent(sessionId: string, sequence: number, text: string) {
  return {
    sessionId,
    sequence,
    kind: "Text",
    createdAt: "2026-11-27T10:06:00Z",
    text,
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

const eventsFor: Record<string, unknown[]> = {
  [connected.id]: [textEvent(connected.id, 1, longText)],
  [viewOnly.id]: [textEvent(viewOnly.id, 1, "Short answer.")],
  [managed.id]: [textEvent(managed.id, 1, "Managed answer.")]
};

const approval = {
  id: "pending-1",
  sessionId: managed.id,
  kind: "Approval",
  source: "Managed",
  status: "Open",
  title: "Allow the verification command?",
  detail: null,
  reason: null,
  toolName: "Bash",
  toolUseId: "tool-1",
  toolInput: JSON.stringify({ command: "pnpm test" }),
  questions: [],
  laneId: managed.laneId,
  action: "RunCommand",
  workingDirectory: null,
  canAllowForSession: false,
  isSubagent: false,
  createdAt: "2026-11-27T10:06:00Z",
  resolvedAt: null
};

interface HostOptions {
  agents?: Agent[];
  pending?: unknown[];
  continueReplies?: Record<string, Reply[]>;
}

interface HostState {
  agents: Map<string, Agent>;
  continueCalls: { id: string; terminalClosed: boolean }[];
  messages: { id: string; prompt: string }[];
}

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

function takenOver(current: Agent): Agent {
  return { ...current, kind: "Managed", status: "Resumable", isConnected: false, revision: Number(current.revision) + 1 };
}

async function mockHost(page: Page, options: HostOptions = {}): Promise<HostState> {
  const state: HostState = {
    agents: new Map((options.agents ?? [connected, viewOnly]).map((candidate) => [candidate.id, candidate])),
    continueCalls: [],
    messages: []
  };
  const replies = options.continueReplies ?? {};

  await page.route(`${apiBase}/api/**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;

    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    if (path === "/api/repos") {
      await fulfillJson(route, [repository]);
      return;
    }
    if (path === `/api/repos/${repository.id}/radar`) {
      const lanes = [...state.agents.values()].map((candidate) => ({
        id: String(candidate.laneId),
        repositoryId: repository.id,
        name: candidate.title,
        kind: "Branch",
        branch: `lf/${candidate.id}`,
        worktreePath: String(candidate.cwd),
        headCommit: "c".repeat(40),
        aheadBy: 1,
        behindBy: 0,
        hasUncommittedChanges: false,
        changedFiles: [],
        error: null,
        createdAt: "2026-11-27T09:00:00Z",
        archivedAt: null,
        mergedAt: null,
        deletionPending: false
      }));
      await fulfillJson(route, { repositoryId: repository.id, baseBranch: "main", baseCommit: "b".repeat(40), analyzedAt: "2026-11-27T10:05:00Z", lanes, overlaps: [], error: null });
      return;
    }
    if (path === "/api/agents") {
      await fulfillJson(route, { sessions: [...state.agents.values()], next: null });
      return;
    }
    const match = /^\/api\/agents\/([^/]+)(\/[a-z-]+)?$/.exec(path);
    if (match) {
      const [, id, action] = match;
      const current = state.agents.get(id);
      if (!current) {
        await fulfillJson(route, { title: "Not found" }, 404);
        return;
      }
      if (action === "/events") {
        const after = Number(url.searchParams.get("after") ?? "0");
        await fulfillJson(route, (eventsFor[id] ?? []).filter((event) => (event as { sequence: number }).sequence > after));
        return;
      }
      if (action === "/continue" && request.method() === "POST") {
        const { terminalClosed } = request.postDataJSON() as { terminalClosed: boolean };
        state.continueCalls.push({ id, terminalClosed });
        const reply = replies[id]?.shift();
        if (reply?.delayMs) {
          await new Promise((resolve) => setTimeout(resolve, reply.delayMs));
        }
        if (reply?.status && reply.status >= 400) {
          await fulfillJson(route, reply.body, reply.status);
          return;
        }
        const next = (reply?.body as Agent | undefined) ?? takenOver(current);
        state.agents.set(id, next);
        await fulfillJson(route, next);
        return;
      }
      if (action === "/messages" && request.method() === "POST") {
        const { prompt } = request.postDataJSON() as { prompt: string };
        state.messages.push({ id, prompt });
        const next = { ...current, status: "Running", isLive: true, revision: Number(current.revision) + 1 };
        state.agents.set(id, next);
        await fulfillJson(route, next, 202);
        return;
      }
      if (!action) {
        await fulfillJson(route, current);
        return;
      }
    }
    if (path === "/api/settings" && request.method() === "GET") {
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
      await fulfillJson(route, options.pending ?? []);
      return;
    }
    await fulfillJson(route, { title: `Unhandled E2E route: ${request.method()} ${path}` }, 404);
  });

  return state;
}

function card(page: Page, title: string): Locator {
  return page.locator("article[data-lane-card]").filter({ has: page.getByRole("heading", { name: title }) });
}

async function openCockpitFromScratch(page: Page) {
  await page.goto("/#/settings");
  const rail = page.getByRole("navigation", { name: "Main" });
  await rail.getByRole("button", { name: "Cockpit", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Cockpit" })).toBeVisible();
}

async function box(locator: Locator) {
  const result = await locator.boundingBox();
  expect(result).not.toBeNull();
  return result!;
}

test.describe("cockpit take-over", () => {
  test("takes over terminal sessions from the cockpit and keeps working there", async ({ page }) => {
    const host = await mockHost(page);
    await openCockpitFromScratch(page);

    const first = card(page, connected.title);
    await expect(first.getByText("Connected · running in your terminal")).toBeVisible();
    await first.getByRole("button", { name: "Continue in Laneforge" }).click();
    await expect(page.getByText("Laneforge now manages this session.")).toBeVisible();
    const composer = first.getByLabel(`Message ${connected.title}`);
    await expect(composer).toBeFocused();
    await expect(first.getByText(/running in your terminal/)).toHaveCount(0);
    await expect(page).toHaveURL(/#\/cockpit$/);

    await composer.fill("Keep going from the cockpit");
    await composer.press("Enter");
    await expect.poll(() => host.messages).toEqual([{ id: connected.id, prompt: "Keep going from the cockpit" }]);
    await expect(composer).toHaveValue("");

    const second = card(page, viewOnly.title);
    await second.getByRole("button", { name: "Continue in Laneforge" }).click();
    const dialog = page.getByRole("alertdialog");
    await expect(dialog.getByText("Take ownership of this chat?")).toBeVisible();
    await dialog.getByRole("button", { name: "Keep current writer" }).click();
    await expect(second.getByText("View only · not connected")).toBeVisible();

    await second.getByRole("button", { name: "Continue in Laneforge" }).click();
    await page.getByRole("alertdialog").getByRole("button", { name: "Take ownership" }).click();
    await expect(second.getByLabel(`Message ${viewOnly.title}`)).toBeFocused();
    expect(host.continueCalls).toEqual([
      { id: connected.id, terminalClosed: false },
      { id: viewOnly.id, terminalClosed: true }
    ]);
  });

  test("turns a taken-over card into a managed composer", async ({ page }) => {
    await mockHost(page);
    await openCockpitFromScratch(page);

    await card(page, connected.title).getByRole("button", { name: "Continue in Laneforge" }).click();
    await expect(page.getByText("Laneforge now manages this session.")).toBeVisible();

    await expect(card(page, connected.title).getByLabel(`Message ${connected.title}`)).toBeVisible();
    await expect(card(page, viewOnly.title).getByText("View only · not connected")).toBeVisible();
  });

  test("keeps cards in a row the same height with aligned footers", async ({ page }) => {
    await mockHost(page);
    await openCockpitFromScratch(page);
    await expect(card(page, connected.title).getByText("Line 1 of a long")).toBeVisible();

    const [left, right] = await Promise.all([box(card(page, connected.title)), box(card(page, viewOnly.title))]);
    const [leftOpen, rightOpen] = await Promise.all([
      box(card(page, connected.title).getByRole("button", { name: "Open lane" })),
      box(card(page, viewOnly.title).getByRole("button", { name: "Open lane" }))
    ]);

    expect(Math.abs(left.y - right.y)).toBeLessThan(1);
    expect(Math.abs(left.height - right.height)).toBeLessThan(1);
    expect(Math.abs(leftOpen.y - rightOpen.y)).toBeLessThan(1);
  });

  test("keeps an observed card and a managed card in one row the same height", async ({ page }) => {
    await mockHost(page, { agents: [connected, managed] });
    await openCockpitFromScratch(page);
    await expect(card(page, managed.title).getByLabel(`Message ${managed.title}`)).toBeVisible();

    const [observedBox, managedBox] = await Promise.all([box(card(page, connected.title)), box(card(page, managed.title))]);

    expect(Math.abs(observedBox.height - managedBox.height)).toBeLessThan(1);
  });

  test("keeps approval buttons visible and the row even when a card waits for approval", async ({ page }) => {
    await mockHost(page, { agents: [connected, managed], pending: [approval] });
    await openCockpitFromScratch(page);

    const waiting = card(page, managed.title);
    await expect(waiting.getByRole("button", { name: "Allow once" })).toBeInViewport();
    const [observedBox, waitingBox] = await Promise.all([box(card(page, connected.title)), box(waiting)]);

    expect(Math.abs(observedBox.height - waitingBox.height)).toBeLessThan(1);
  });

  test("asks before taking over when the host reports an active writer", async ({ page }) => {
    const host = await mockHost(page, {
      continueReplies: { [connected.id]: [{ status: 409, body: { title: "Agent session is still active", errorCode: "Agent.SessionActive" } }] }
    });
    await openCockpitFromScratch(page);

    const first = card(page, connected.title);
    await first.getByRole("button", { name: "Continue in Laneforge" }).click();
    await page.getByRole("alertdialog").getByRole("button", { name: "Take ownership" }).click();

    await expect(first.getByLabel(`Message ${connected.title}`)).toBeVisible();
    expect(host.continueCalls).toEqual([
      { id: connected.id, terminalClosed: false },
      { id: connected.id, terminalClosed: true }
    ]);
  });

  test("tells the user to wait when the terminal turn is still running", async ({ page }) => {
    await mockHost(page, { continueReplies: { [connected.id]: [{ body: connected }] } });
    await openCockpitFromScratch(page);

    const first = card(page, connected.title);
    await first.getByRole("button", { name: "Continue in Laneforge" }).click();

    await expect(page.getByText("Waiting for Claude to finish its terminal turn.")).toBeVisible();
    await expect(first.getByText("Connected · running in your terminal")).toBeVisible();
    await expect(first.getByRole("textbox")).toHaveCount(0);
  });

  test("shows an error and lets the user retry when the take-over fails", async ({ page }) => {
    await mockHost(page, { continueReplies: { [connected.id]: [{ status: 500, body: { title: "Host exploded" } }] } });
    await openCockpitFromScratch(page);

    const button = card(page, connected.title).getByRole("button", { name: "Continue in Laneforge" });
    await button.click();

    await expect(page.getByText("Host exploded")).toBeVisible();
    await expect(button).toBeEnabled();
    await expect(card(page, connected.title).getByText("Connected · running in your terminal")).toBeVisible();
  });

  test("sends a single take-over request on a double click", async ({ page }) => {
    const host = await mockHost(page, { continueReplies: { [connected.id]: [{ delayMs: 500 }] } });
    await openCockpitFromScratch(page);

    await card(page, connected.title).getByRole("button", { name: "Continue in Laneforge" }).dblclick();

    await expect(card(page, connected.title).getByLabel(`Message ${connected.title}`)).toBeVisible();
    expect(host.continueCalls).toHaveLength(1);
  });

  for (const viewport of [
    { width: 1024, height: 600, expected: 620 },
    { width: 1600, height: 1400, expected: 620 }
  ]) {
    test(`expands a card to a clamped height at ${viewport.width}x${viewport.height}`, async ({ page }) => {
      await page.setViewportSize({ width: viewport.width, height: viewport.height });
      await mockHost(page);
      await openCockpitFromScratch(page);

      const first = card(page, connected.title);
      const collapsed = await box(first);
      await first.getByRole("button", { name: "Expand to full width" }).click();
      const expanded = await box(first);
      expect(Math.abs(expanded.height - viewport.expected)).toBeLessThan(1);

      await first.getByRole("button", { name: "Restore" }).click();
      expect(Math.abs((await box(first)).height - collapsed.height)).toBeLessThan(1);
    });
  }

  test("wraps the footer buttons without page overflow in a narrow window", async ({ page }) => {
    await page.setViewportSize({ width: 800, height: 600 });
    await mockHost(page);
    await openCockpitFromScratch(page);

    const first = card(page, connected.title);
    await expect(first.getByRole("button", { name: "Continue in Laneforge" })).toBeInViewport();
    await expect(first.getByRole("button", { name: "Open lane" })).toBeInViewport();
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
    expect(overflow).toBeLessThanOrEqual(0);
    expect(await first.evaluate((element) => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(0);
  });

  test("jumps to a session with the keyboard shortcut", async ({ page }) => {
    await mockHost(page, { agents: [connected, managed] });
    await openCockpitFromScratch(page);

    await page.keyboard.press("ControlOrMeta+2");

    await expect(card(page, managed.title).getByLabel(`Message ${managed.title}`)).toBeFocused();
  });

  for (const theme of ["dark", "light"] as const) {
    test(`has no serious accessibility violations after a take-over in ${theme} mode`, async ({ page }) => {
      await page.emulateMedia({ colorScheme: theme });
      await mockHost(page);
      await openCockpitFromScratch(page);
      await card(page, connected.title).getByRole("button", { name: "Continue in Laneforge" }).click();
      await expect(card(page, connected.title).getByLabel(`Message ${connected.title}`)).toBeVisible();

      const results = await new AxeBuilder({ page }).analyze();
      expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
    });
  }
});
