import { expect, test, type Locator, type Page } from "@playwright/test";
import { agentCatalog, event, lane, repository, session, settings, snapshot } from "../src/test/fixtures";

const apiBase = "http://127.0.0.1:4174";
const agent = session({ status: "Running" });
const lanePage = "/#/repositories/repo-1/lanes/lane-1";

function request(id: string, overrides: object = {}) {
  return {
    id,
    sessionId: agent.id,
    laneId: "lane-1",
    kind: "Approval",
    source: "Managed",
    status: "Open",
    action: "RunCommand",
    title: `Run ${id}`,
    detail: null,
    reason: null,
    workingDirectory: null,
    toolName: "Bash",
    toolUseId: `tool-${id}`,
    toolInput: null,
    questions: [],
    canAllowForSession: false,
    isSubagent: false,
    createdAt: "2026-12-18T10:00:00Z",
    resolvedAt: null,
    ...overrides
  };
}

function question(multiSelect: boolean, text: string) {
  return { header: text, question: text, multiSelect, options: [{ label: `${text} yes`, description: null }, { label: `${text} no`, description: null }] };
}

async function openChat(page: Page, requests: ReturnType<typeof request>[]) {
  let pending = requests;
  const answered: string[] = [];
  const events = Array.from({ length: 30 }, (_, index) => event(index + 1, { kind: index % 2 === 0 ? "Prompt" : "Text", text: `Message ${index + 1}` }));
  const replies = (): Record<string, unknown> => ({
    "/api/repos": [repository()],
    "/api/repos/repo-1/radar": snapshot({ repositoryId: "repo-1", lanes: [lane()] }),
    "/api/agents": { sessions: [agent], next: null },
    "/api/agents/agent-1": agent,
    "/api/agents/agent-1/events": events,
    "/api/agent-catalog": agentCatalog(),
    "/api/usage-limits": { agents: [] },
    "/api/pending-inputs": pending,
    "/api/settings": settings(),
    "/api/tasks": []
  });
  await page.route(`${apiBase}/api/**`, async (route) => {
    const path = new URL(route.request().url()).pathname;
    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    const answer = /^\/api\/pending-inputs\/([^/]+)\/answer$/.exec(path);
    if (answer) {
      const input = pending.find((candidate) => candidate.id === answer[1]);
      pending = pending.filter((candidate) => candidate !== input);
      answered.push(answer[1]);
      await route.fulfill({ contentType: "application/json", body: JSON.stringify({ ...input, status: "Answered", decision: "Allow" }) });
      return;
    }
    const reply = replies()[path];
    await route.fulfill({ status: reply === undefined ? 404 : 200, contentType: "application/json", body: JSON.stringify(reply ?? { title: path }) });
  });
  await page.goto(lanePage);
  await expect(page.getByText("Message 30", { exact: true })).toBeVisible();
  return answered;
}

async function box(locator: Locator) {
  const bounds = await locator.boundingBox();
  expect(bounds).not.toBeNull();
  return bounds!;
}

test.use({ viewport: { width: 1100, height: 720 }, contextOptions: { reducedMotion: "reduce" } });

test("a double click answers only the request it was aimed at", async ({ page }) => {
  const answered = await openChat(page, [request("one"), request("two")]);
  const allow = page.locator("[data-pending-dock]").getByRole("button", { name: "Allow once" });
  await expect(allow).toHaveCount(2);
  await expect(allow.last()).toBeEnabled();
  const target = await box(allow.last());

  await page.mouse.dblclick(target.x + target.width / 2, target.y + target.height / 2);
  await expect(allow).toHaveCount(1);
  await page.mouse.click(target.x + target.width / 2, target.y + target.height / 2);
  expect(answered).toEqual(["two"]);

  await allow.click();
  await expect.poll(() => answered).toEqual(["two", "one"]);
});

test("a long command stays inside the window and says that it continues", async ({ page }) => {
  const command = [...Array.from({ length: 80 }, (_, index) => `echo step ${index}`), "rm -rf build"].join("\n");
  await openChat(page, [request("long", { title: "Run a command", detail: command })]);
  await page.getByRole("button", { name: "Show full command" }).click();

  const dock = page.locator("[data-pending-dock]");
  await expect(dock.getByText(/more lines below/)).toBeInViewport();
  await expect(dock.getByRole("button", { name: "Allow once" })).toBeInViewport();

  await dock.locator("pre").evaluate((element) => element.scrollTo(0, element.scrollHeight));
  await expect(dock.getByText("End of the text")).toBeInViewport();
});

test("a long reason leaves the title of the request readable", async ({ page }) => {
  await openChat(page, [request("reason", { title: "Run a command", detail: "pnpm test", reason: "Runs every test of the workspace to prove the change. ".repeat(6) })]);

  const title = page.getByRole("heading", { name: "Run a command" });
  await expect(title).toBeVisible();
  expect(await title.evaluate((element) => element.scrollWidth <= element.clientWidth)).toBe(true);
});

test("options line up and choosing Other moves the cursor into its field", async ({ page }) => {
  await openChat(page, [request("ask", { kind: "Question", action: "AnswerQuestions", title: "Two questions", questions: [question(false, "Single"), question(true, "Several")] })]);

  const radio = await box(page.getByRole("radio", { name: "Single yes" }));
  const checkbox = await box(page.getByRole("checkbox", { name: "Several yes" }));
  expect(Math.abs(radio.x - checkbox.x)).toBeLessThanOrEqual(0.5);

  await page.locator("label").filter({ hasText: "Other", has: page.getByRole("radio") }).getByText("Other").click();
  await expect(page.getByRole("textbox", { name: /Single/ })).toBeFocused();
  await page.getByRole("checkbox", { name: "Other" }).click();
  await expect(page.getByRole("textbox", { name: /Several/ })).toBeFocused();
});

test("the end of the chat stays above the pending requests", async ({ page }) => {
  await openChat(page, [request("one", { title: "Run a command", detail: "a\nb\nc\nd\ne\nf\ng\nh" })]);
  await page.getByRole("button", { name: "Show full command" }).click();

  const last = page.getByText("Message 30", { exact: true });
  const dock = page.locator("[data-pending-dock]");
  await expect.poll(async () => {
    const [message, cover] = [await box(last), await box(dock)];
    return message.y + message.height <= cover.y;
  }).toBe(true);
});

test("the composer controls share one height", async ({ page }) => {
  await openChat(page, []);
  const composer = page.locator("form").filter({ has: page.getByLabel("Message the agent") });
  await expect(composer.getByRole("button", { name: "Attach files" })).toBeVisible();
  const heights = await composer.getByRole("button").evaluateAll((buttons) => buttons.map((button) => Math.round(button.getBoundingClientRect().height)).filter((height) => height > 0));

  expect(new Set(heights)).toEqual(new Set([30]));
});
