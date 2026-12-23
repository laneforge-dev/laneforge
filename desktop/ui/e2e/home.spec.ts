import { expect, test, type Locator, type Page, type Route } from "@playwright/test";
import { SettledAxeBuilder } from "./accessibility";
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
  laneOverrides?: Record<string, Record<string, unknown>>;
}

interface HostState {
  agents: Map<string, Agent>;
  continueCalls: { id: string; terminalClosed: boolean }[];
  messages: { id: string; prompt: string }[];
  answers: { id: string; decision: string }[];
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
    messages: [],
    answers: []
  };
  let pending = [...(options.pending ?? [])] as { id: string }[];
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
        deletionPending: false,
        ...options.laneOverrides?.[String(candidate.laneId)]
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
      await fulfillJson(route, pending);
      return;
    }
    const answer = /^\/api\/pending-inputs\/([^/]+)\/answer$/.exec(path);
    if (answer && request.method() === "POST") {
      const { decision } = request.postDataJSON() as { decision: string };
      state.answers.push({ id: answer[1], decision });
      const input = pending.find((candidate) => candidate.id === answer[1]);
      pending = pending.filter((candidate) => candidate.id !== answer[1]);
      await fulfillJson(route, { ...input, status: "Answered", decision, resolvedAt: "2026-11-27T10:07:00Z" });
      return;
    }
    await fulfillJson(route, { title: `Unhandled E2E route: ${request.method()} ${path}` }, 404);
  });

  return state;
}

function panel(page: Page, title: string): Locator {
  return page.getByRole("complementary", { name: `Lane ${title}` });
}

function row(page: Page, title: string): Locator {
  return page.getByRole("button", { name: new RegExp(`^${title} `) });
}

async function selectLane(page: Page, title: string): Promise<Locator> {
  await row(page, title).click();
  const selected = panel(page, title);
  await expect(selected).toBeVisible();
  await page.evaluate(() => Promise.all(document.getAnimations().filter((animation) => animation instanceof CSSTransition).map((animation) => animation.finished)));
  return selected;
}

async function openHomeFromScratch(page: Page) {
  await page.goto("/#/settings");
  const rail = page.getByRole("navigation", { name: "Main" });
  await rail.getByRole("button", { name: /^(Home|Cockpit)$/ }).click();
  await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
}

test.describe("home lanes", () => {
  test("disables Back on Home and enables it after navigating away", async ({ page }) => {
    await mockHost(page);
    await page.goto("/");
    await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
    const back = page.getByRole("button", { name: "Back", exact: true });
    await expect(back).toBeDisabled();

    await page.getByRole("navigation", { name: "Main" }).getByRole("button", { name: "Tasks", exact: true }).click();
    await expect(page.getByRole("heading", { name: "Tasks", exact: true })).toBeVisible();
    await expect(back).toBeEnabled();
    await back.click();
    await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
    await expect(back).toBeDisabled();
  });

  test("goes back and forward with the mouse side buttons", async ({ page }) => {
    await mockHost(page);
    await page.goto("/");
    await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
    const rail = page.getByRole("navigation", { name: "Main" });
    await rail.getByRole("button", { name: "Tasks", exact: true }).click();
    await expect(page.getByRole("heading", { name: "Tasks", exact: true })).toBeVisible();
    await rail.getByRole("button", { name: "Repositories", exact: true }).click();
    await expect(page.getByRole("heading", { name: "Repositories", exact: true })).toBeVisible();

    const browser = await page.context().newCDPSession(page);
    const pressSideButton = async (button: "back" | "forward") => {
      for (const type of ["mousePressed", "mouseReleased"] as const) {
        await browser.send("Input.dispatchMouseEvent", { type, x: 600, y: 400, button, clickCount: 1 });
      }
    };

    await page.getByRole("button", { name: "Back", exact: true }).click();
    await expect(page).toHaveURL(/#\/tasks$/);
    await expect(page.getByRole("heading", { name: "Tasks", exact: true })).toBeVisible();
    await expect(page.getByRole("heading", { name: "Repositories", exact: true })).toHaveCount(0);

    await pressSideButton("forward");
    await expect(page).toHaveURL(/#\/repositories$/);
    await expect(page.getByRole("heading", { name: "Repositories", exact: true })).toBeVisible();
    await expect(page.getByRole("heading", { name: "Tasks", exact: true })).toHaveCount(0);

    await pressSideButton("back");
    await expect(page).toHaveURL(/#\/tasks$/);
    await expect(page.getByRole("heading", { name: "Tasks", exact: true })).toBeVisible();
    await expect(page.getByRole("heading", { name: "Repositories", exact: true })).toHaveCount(0);

    await pressSideButton("back");
    await expect(page).toHaveURL(/#\/home$/);
    await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
    await expect(page.getByRole("button", { name: "Back", exact: true })).toBeDisabled();
  });

  test("keeps the rail highlight on the current page after shortcuts, the launcher and history", async ({ page }) => {
    await mockHost(page);
    await page.goto("/");
    await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
    const rail = page.getByRole("navigation", { name: "Main" });
    const item = (name: string) => rail.getByRole("button", { name, exact: true });
    const highlighted = () =>
      rail.evaluate((element) =>
        [...element.querySelectorAll("button")]
          .filter((button) => button.hasAttribute("aria-current") || button.matches(":focus-visible:not([data-quiet-focus])"))
          .map((button) => button.textContent?.trim())
      );

    await item("Repositories").click();
    await expect(page.getByRole("heading", { name: "Repositories", exact: true })).toBeVisible();

    await page.keyboard.press("g");
    await page.keyboard.press("t");
    await expect(page.getByRole("heading", { name: "Tasks", exact: true })).toBeVisible();
    await expect(item("Tasks")).toHaveAttribute("aria-current", "page");
    await expect.poll(highlighted).toEqual(["Tasks"]);

    await page.keyboard.press("ControlOrMeta+k");
    const launcher = page.getByRole("dialog", { name: "Command launcher" });
    await launcher.getByRole("combobox").fill("Settings");
    await page.keyboard.press("Enter");
    await expect(launcher).toBeHidden();
    await expect(item("Settings")).toHaveAttribute("aria-current", "page");
    await expect.poll(highlighted).toEqual(["Settings"]);

    await page.keyboard.press("ControlOrMeta+[");
    await expect(page.getByRole("heading", { name: "Tasks", exact: true })).toBeVisible();
    await expect.poll(highlighted).toEqual(["Tasks"]);
  });

  test("leaves Settings opened first to Home without history to go back to", async ({ page }) => {
    await mockHost(page);
    await page.goto("/#/settings");
    await page.getByRole("button", { name: "Leave settings", exact: true }).click();
    await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
    await expect(page.getByRole("button", { name: "Back", exact: true })).toBeDisabled();
  });

  test("takes over a terminal session from the lane panel and keeps working there", async ({ page }) => {
    const host = await mockHost(page);
    await openHomeFromScratch(page);

    const first = await selectLane(page, connected.title);
    await expect(first.getByText("Connected · running in your terminal")).toBeVisible();
    await first.getByRole("button", { name: "Continue in Laneforge" }).click();
    const composer = first.getByLabel(`Message ${connected.title}`);
    await expect(composer).toBeFocused();
    await expect(first.getByText(/running in your terminal/)).toHaveCount(0);
    await expect(page).toHaveURL(/#\/home$/);

    await composer.fill("Keep going from home");
    await composer.press("ControlOrMeta+Enter");
    await expect.poll(() => host.messages).toEqual([{ id: connected.id, prompt: "Keep going from home" }]);
    await expect(composer).toHaveValue("");

    const second = await selectLane(page, viewOnly.title);
    await second.getByRole("button", { name: "Continue in Laneforge" }).click();
    const dialog = page.getByRole("alertdialog");
    await expect(dialog.getByText("Take over this session?")).toBeVisible();
    await dialog.getByRole("button", { name: "Leave it in the terminal" }).click();
    await expect(second.getByText("View only · not connected")).toBeVisible();

    await second.getByRole("button", { name: "Continue in Laneforge" }).click();
    await page.getByRole("alertdialog").getByRole("button", { name: "Take over" }).click();
    await expect(second.getByLabel(`Message ${viewOnly.title}`)).toBeFocused();
    expect(host.continueCalls).toEqual([
      { id: connected.id, terminalClosed: false },
      { id: viewOnly.id, terminalClosed: true }
    ]);
  });

  test("asks before taking over when the host reports an active writer", async ({ page }) => {
    const host = await mockHost(page, {
      continueReplies: { [connected.id]: [{ status: 409, body: { title: "Agent session is still active", errorCode: "Agent.SessionActive" } }] }
    });
    await openHomeFromScratch(page);

    const first = await selectLane(page, connected.title);
    await first.getByRole("button", { name: "Continue in Laneforge" }).click();
    await page.getByRole("alertdialog").getByRole("button", { name: "Take over" }).click();

    await expect(first.getByLabel(`Message ${connected.title}`)).toBeVisible();
    expect(host.continueCalls).toEqual([
      { id: connected.id, terminalClosed: false },
      { id: connected.id, terminalClosed: true }
    ]);
  });

  test("tells the user to wait when the terminal turn is still running", async ({ page }) => {
    await mockHost(page, { continueReplies: { [connected.id]: [{ body: connected }] } });
    await openHomeFromScratch(page);

    const first = await selectLane(page, connected.title);
    await first.getByRole("button", { name: "Continue in Laneforge" }).click();

    await expect(page.getByText("Waiting for Claude to finish its reply in the terminal.")).toBeVisible();
    await expect(first.getByText("Connected · running in your terminal")).toBeVisible();
    await expect(first.getByRole("textbox")).toHaveCount(0);
  });

  test("shows an error and lets the user retry when the take-over fails", async ({ page }) => {
    await mockHost(page, { continueReplies: { [connected.id]: [{ status: 500, body: { title: "Host exploded" } }] } });
    await openHomeFromScratch(page);

    const first = await selectLane(page, connected.title);
    const button = first.getByRole("button", { name: "Continue in Laneforge" });
    await button.click();

    await expect(page.getByText("Host exploded")).toBeVisible();
    await expect(button).toBeEnabled();
    await expect(first.getByText("Connected · running in your terminal")).toBeVisible();
  });

  test("sends a single take-over request on a double click", async ({ page }) => {
    const host = await mockHost(page, { continueReplies: { [connected.id]: [{ delayMs: 500 }] } });
    await openHomeFromScratch(page);

    const first = await selectLane(page, connected.title);
    await first.getByRole("button", { name: "Continue in Laneforge" }).dblclick();

    await expect(first.getByLabel(`Message ${connected.title}`)).toBeVisible();
    expect(host.continueCalls).toHaveLength(1);
  });

  test("shows a waiting lane first and answers its approval from the lane attention button with the keyboard", async ({ page }) => {
    const host = await mockHost(page, { agents: [connected, managed], pending: [approval] });
    await openHomeFromScratch(page);

    const attention = page.locator("[data-lane-row]").filter({ has: row(page, managed.title) }).locator("[data-lane-attention]");
    await expect(attention).toHaveAccessibleName(`1 thing needs you: Approval: ${approval.title}`);
    await attention.click();
    const waiting = panel(page, managed.title);
    await expect(waiting.getByRole("heading", { name: approval.title })).toBeVisible();
    const allowOnce = waiting.getByRole("button", { name: /Allow once/ });
    await expect(allowOnce).toBeInViewport();
    await expect(allowOnce).not.toHaveAttribute("aria-disabled");

    await page.keyboard.press("a");

    await expect.poll(() => host.answers).toEqual([{ id: approval.id, decision: "Allow" }]);
    await expect(waiting.getByRole("heading", { name: approval.title })).toHaveCount(0);
    await expect(attention).toHaveCount(0);
  });

  test("closes the panel with Escape from another row's open button and returns focus to the panel's row", async ({ page }) => {
    await mockHost(page, { agents: [connected, managed] });
    await openHomeFromScratch(page);
    await selectLane(page, connected.title);

    const openManaged = page.getByRole("button", { name: `Open ${managed.title}`, exact: true });
    for (let step = 0; step < 20 && !(await openManaged.evaluate((element) => element === document.activeElement)); step++) {
      await page.keyboard.press("Tab");
    }
    await expect(openManaged).toBeFocused();
    const shown = page.getByRole("complementary", { name: /^Lane / });
    const origin = (await shown.getAttribute("aria-label"))!.replace(/^Lane /, "");

    await page.keyboard.press("Escape");

    await expect(shown).toHaveCount(0);
    await expect(row(page, origin)).toBeFocused();
  });

  test("closes the panel with one Escape while another row's attention chip shows its tooltip", async ({ page }) => {
    const checkout = agent("agent-checkout", "Checkout redesign", {}, 20);
    await mockHost(page, { agents: [connected, checkout], laneOverrides: { [String(checkout.laneId)]: { behindBy: 1, baseBranch: "main", baseConflictFiles: ["src/config.ts"] } } });
    await openHomeFromScratch(page);
    await selectLane(page, connected.title);

    const chip = page.locator("[data-lane-row]").filter({ has: row(page, checkout.title) }).locator("[data-lane-attention]");
    for (let step = 0; step < 30 && !(await chip.evaluate((element) => element === document.activeElement)); step++) {
      await page.keyboard.press("Tab");
    }
    await expect(chip).toBeFocused();
    const tip = page.locator("[data-slot=tooltip-content]:not([data-state=closed])");
    await expect(tip).toContainText("Conflicts with main");
    const shown = page.getByRole("complementary", { name: /^Lane / });
    const origin = (await shown.getAttribute("aria-label"))!.replace(/^Lane /, "");

    await page.keyboard.press("Escape");

    await expect(shown).toHaveCount(0);
    await expect(tip).toHaveCount(0);
    await expect(row(page, origin)).toBeFocused();
  });

  test("moves with J and K, jumps with the number shortcut and opens with Enter", async ({ page }) => {
    await mockHost(page, { agents: [connected, managed] });
    await openHomeFromScratch(page);
    await expect(page.getByRole("complementary", { name: /^Lane / })).toHaveCount(0);
    await expect(page.locator("[data-row-main][aria-current]")).toHaveCount(0);

    await page.keyboard.press("j");
    await expect(row(page, connected.title)).toBeFocused();
    await expect(page.getByRole("complementary", { name: /^Lane / })).toHaveCount(0);

    await page.keyboard.press("ControlOrMeta+2");
    await expect(row(page, managed.title)).toBeFocused();
    await page.keyboard.press("k");
    await expect(row(page, connected.title)).toBeFocused();

    await row(page, connected.title).click();
    await expect(panel(page, connected.title)).toBeVisible();
    await page.keyboard.press("j");
    await expect(row(page, managed.title)).toBeFocused();
    await expect(panel(page, managed.title)).toBeVisible();

    await page.keyboard.press("Enter");
    await expect(page).toHaveURL(/#\/repositories\/repo-1\/lanes\/lane-agent-managed$/);
  });

  test("keeps lane names whole next to a conflict at 1211 px", async ({ page }) => {
    await page.setViewportSize({ width: 1211, height: 760 });
    const checkout = agent("agent-checkout", "Checkout redesign", {}, 20);
    await mockHost(page, { agents: [checkout, managed], laneOverrides: { [String(checkout.laneId)]: { behindBy: 1, baseBranch: "main", baseConflictFiles: ["src/config.ts"] } } });
    await openHomeFromScratch(page);

    const name = row(page, checkout.title).locator("[data-lane-name]");
    await expect(name).toHaveText(checkout.title);
    expect(await name.evaluate((element) => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(0);
    await expect(row(page, checkout.title).locator("[data-lane-conflict]")).toBeVisible();
    await expect(row(page, checkout.title).locator("[data-row-conflict]")).toHaveText("Conflicts with main");
    await expect(page.locator("[data-lane-row]").filter({ has: row(page, checkout.title) }).locator("[data-lane-attention]")).toHaveAccessibleName("1 thing needs you: Conflict: Conflicts with main · 1 file");
  });

  test("draws the J and K focus ring around the whole row in the focus ring color", async ({ page }) => {
    await mockHost(page, { agents: [connected, managed] });
    await openHomeFromScratch(page);

    await page.keyboard.press("j");
    await page.keyboard.press("j");
    const item = page.locator("[data-lane-row]").filter({ has: row(page, managed.title) });
    await expect(row(page, managed.title)).toBeFocused();
    const ring = await item.evaluate((element) => {
      const style = getComputedStyle(element);
      const probe = document.createElement("i");
      probe.style.color = "var(--focus-ring)";
      element.appendChild(probe);
      const focusRing = getComputedStyle(probe).color;
      probe.remove();
      const margins = parseFloat(style.marginLeft) + parseFloat(style.marginRight);
      return { style: style.outlineStyle, color: style.outlineColor, focusRing, rowWidth: element.getBoundingClientRect().width + margins, listWidth: element.parentElement!.getBoundingClientRect().width };
    });
    expect(ring.style).toBe("solid");
    expect(ring.color).toBe(ring.focusRing);
    expect(ring.rowWidth).toBeCloseTo(ring.listWidth, 0);
    expect(await row(page, managed.title).evaluate((element) => getComputedStyle(element).outlineStyle)).toBe("none");
  });

  test("selects the launcher query with the select-all shortcut", async ({ page }) => {
    await mockHost(page);
    await page.goto("/");
    await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();

    await page.keyboard.press("ControlOrMeta+k");
    const input = page.getByRole("dialog", { name: "Command launcher" }).getByRole("combobox");
    await input.pressSequentially("auth");
    await page.keyboard.press("ControlOrMeta+a");
    await page.keyboard.type("WEB-1");

    await expect(input).toHaveValue("WEB-1");
  });

  test("filters lanes with the slash shortcut", async ({ page }) => {
    await mockHost(page, { agents: [connected, managed] });
    await openHomeFromScratch(page);

    await page.keyboard.press("/");
    const search = page.getByRole("searchbox", { name: "Filter lanes" });
    await expect(search).toBeFocused();
    await search.fill("managed");

    await expect(row(page, managed.title)).toBeVisible();
    await expect(row(page, connected.title)).toHaveCount(0);
  });

  test("filters lanes by status from the filter menu and removes the filter from its chip", async ({ page }) => {
    await mockHost(page, { agents: [connected, managed], pending: [approval] });
    await openHomeFromScratch(page);

    await page.getByRole("button", { name: "Filter", exact: true }).click();
    await page.getByRole("menuitem", { name: "Status" }).click();
    await page.getByRole("menuitemcheckbox", { name: /^Needs you/ }).click();
    await expect(page.getByRole("menuitemcheckbox", { name: /^Needs you/ })).toHaveAttribute("aria-checked", "true");
    await page.keyboard.press("Escape");
    await page.keyboard.press("Escape");

    await expect(row(page, managed.title)).toBeVisible();
    await expect(row(page, connected.title)).toHaveCount(0);
    await expect(page.getByRole("button", { name: "Filter, 1 filter active" })).toBeVisible();

    await page.getByRole("button", { name: "Remove filter Status: Needs you" }).click();
    await expect(row(page, connected.title)).toBeVisible();
    await expect(page.getByRole("button", { name: "Filter", exact: true })).toBeVisible();
  });

  test("keeps the panel buttons visible without page overflow in a narrow window", async ({ page }) => {
    await page.setViewportSize({ width: 800, height: 600 });
    await mockHost(page);
    await openHomeFromScratch(page);

    const first = await selectLane(page, connected.title);
    await expect(first.getByRole("button", { name: "Continue in Laneforge" })).toBeInViewport();
    await expect(first.getByRole("button", { name: "Open lane" })).toBeInViewport();
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
    expect(overflow).toBeLessThanOrEqual(0);
    expect(await first.evaluate((element) => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(0);
  });

  for (const theme of ["dark", "light"] as const) {
    test(`has no serious accessibility violations with a waiting lane in ${theme} mode`, async ({ page }) => {
      await page.emulateMedia({ colorScheme: theme });
      await mockHost(page, { agents: [connected, managed], pending: [approval] });
      await openHomeFromScratch(page);
      await expect(page.locator("[data-lane-attention]")).toBeVisible();
      await selectLane(page, managed.title);

      const results = await new SettledAxeBuilder({ page }).analyze();
      expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);
    });
  }
});
