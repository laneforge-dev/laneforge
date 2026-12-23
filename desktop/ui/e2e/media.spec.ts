import { expect, test, type Locator, type Page, type Route, type TestInfo } from "@playwright/test";
import { SettledAxeBuilder } from "./accessibility";
import { agentCatalog, mainLane, settings } from "../src/test/fixtures";
import { expectTriggerTogglesMenu } from "./menuTrigger";

const apiBase = "http://127.0.0.1:4174";
const sessionId = "agent-media";
const repository = {
  id: "repo-reports",
  name: "reports",
  path: "/Users/test/reports",
  baseBranch: "main",
  mainLaneId: "lane-reports-main",
  registeredAt: "2026-12-09T09:00:00Z"
};
const radar = {
  repositoryId: repository.id,
  baseBranch: "main",
  baseCommit: "b".repeat(40),
  analyzedAt: "2026-12-09T10:05:00Z",
  lanes: [mainLane({ id: repository.mainLaneId, repositoryId: repository.id, worktreePath: repository.path })],
  overlaps: [],
  error: null
};
const agent = {
  id: sessionId,
  kind: "Managed",
  agentId: "codex",
  repositoryId: repository.id,
  laneId: repository.mainLaneId,
  externalSessionId: "thread-1",
  cwd: "/Users/test/reports",
  mode: "acceptEdits",
  status: "Idle",
  title: "Prepare the quarterly report",
  totalCostUsd: 0.12,
  costEstimated: false,
  isLive: true,
  createdAt: "2026-12-09T10:00:00Z",
  updatedAt: "2026-12-09T10:05:00Z",
  isConnected: false,
  queuedMessages: [],
  revision: 1
};

type Media = ReturnType<typeof media>;

function media(id: string, name: string, overrides: Record<string, unknown> = {}) {
  return {
    id,
    sessionId,
    kind: "Image",
    sources: ["Generated"] as string[],
    name,
    mediaType: "image/svg+xml",
    sizeBytes: 48_000 as number | null,
    path: null as string | null,
    caption: null as string | null,
    eventSequence: 1,
    createdAt: "2026-12-09T10:01:00Z",
    missing: false,
    ...overrides
  };
}

function reference(item: Media, line: number | null = null) {
  return { id: item.id, kind: item.kind, sources: item.sources, name: item.name, mediaType: item.mediaType, sizeBytes: item.sizeBytes, path: item.path, caption: item.caption, line };
}

function event(sequence: number, overrides: Record<string, unknown>) {
  return {
    sessionId,
    sequence,
    kind: "Text",
    createdAt: "2026-12-09T10:01:00Z",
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
    toolResultData: null,
    ...overrides
  };
}

const chart = media("chart", "revenue-chart.svg", { sources: ["Sent"], caption: "Revenue by quarter", eventSequence: 9 });
const report = media("report", "report.pdf", {
  kind: "File",
  mediaType: "application/pdf",
  sources: ["Written", "Mentioned"],
  path: "/Users/test/Desktop/report.pdf",
  sizeBytes: 1_200_000,
  eventSequence: 8
});
const fox = media("fox", "red-fox.svg", { eventSequence: 5 });
const notes = media("notes", "notes.md", {
  kind: "File",
  mediaType: "text/markdown",
  sources: ["Mentioned"],
  path: "/Users/test/notes.md",
  sizeBytes: 900,
  eventSequence: 8
});
const screenshot = media("screenshot", "screenshot.svg", { sources: ["Tool"], eventSequence: 3 });
const dataset = media("dataset", "data.csv", {
  kind: "File",
  mediaType: "text/csv",
  sources: ["Mentioned"],
  path: "C:\\Users\\test\\data.csv",
  sizeBytes: 4_096,
  eventSequence: 2
});

function defaultLibrary(): Media[] {
  return [chart, report, fox, notes, screenshot];
}

const defaultEvents = [
  event(1, { kind: "Prompt", text: "Prepare the quarterly report with a chart." }),
  event(2, { kind: "ToolUse", toolName: "imageView", toolUseId: "view", toolInput: JSON.stringify({ path: "/tmp/screenshot.png" }) }),
  event(3, { kind: "ToolResult", toolUseId: "view", text: "Viewed image", media: [reference(screenshot)] }),
  event(4, { kind: "ToolUse", toolName: "imageGeneration", toolUseId: "gen" }),
  event(5, {
    kind: "ToolResult",
    toolUseId: "gen",
    toolResultData: JSON.stringify({ status: "completed", revisedPrompt: "A red fox in a snowy forest, watercolor", failure: null }),
    media: [reference(fox)]
  }),
  event(6, { kind: "ToolUse", toolName: "fileChange", toolUseId: "write", toolInput: "[]" }),
  event(7, { kind: "ToolResult", toolUseId: "write", text: "Saved", media: [reference(report)] }),
  event(8, {
    kind: "Text",
    text: "The report is at `/Users/test/Desktop/report.pdf` and my notes are in /Users/test/notes.md.",
    media: [reference(report), reference(notes)]
  }),
  event(9, { kind: "ToolUse", toolName: "mcp__laneforge__share_file", toolUseId: "share", media: [reference(chart)] })
];

const palettes = [
  ["#1f6feb", "#7ee787"],
  ["#d1495b", "#edae49"],
  ["#30363d", "#8b949e"],
  ["#8250df", "#f778ba"]
];

function svg(label: string): string {
  const [from, to] = palettes[label.length % palettes.length];
  return `<svg xmlns="http://www.w3.org/2000/svg" width="640" height="400" viewBox="0 0 640 400"><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="${from}"/><stop offset="1" stop-color="${to}"/></linearGradient></defs><rect width="640" height="400" fill="url(#g)"/><text x="40" y="360" font-family="sans-serif" font-size="36" fill="white">${label}</text></svg>`;
}

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

interface Scenario {
  events?: unknown[];
  library?: Media[];
  missing?: string[];
}

async function mockHost(page: Page, scenario: Scenario = {}) {
  const events = scenario.events ?? defaultEvents;
  const library = scenario.library ?? defaultLibrary();
  const missing = new Set(scenario.missing ?? ["notes"]);
  const opened: string[] = [];
  const pushed: string[] = [];

  await page.route(`${apiBase}/api/**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;
    const mediaMatch = /^\/api\/agents\/[^/]+\/media\/([^/]+)\/(content|open|reveal)$/.exec(path);

    if (path === "/api/events") {
      const body = pushed.splice(0).join("") + ": connected\n\n";
      await route.fulfill({ status: 200, contentType: "text/event-stream", body });
    } else if (path === "/api/repos") {
      await fulfillJson(route, [repository]);
    } else if (path === `/api/repos/${repository.id}/radar`) {
      await fulfillJson(route, radar);
    } else if (path === "/api/pending-inputs") {
      await fulfillJson(route, []);
    } else if (path === "/api/agents") {
      await fulfillJson(route, { sessions: [agent], next: null });
    } else if (path === `/api/agents/${sessionId}`) {
      await fulfillJson(route, agent);
    } else if (path === `/api/agents/${sessionId}/events`) {
      const after = Number(url.searchParams.get("after") ?? "0");
      await fulfillJson(route, events.filter((entry) => (entry as { sequence: number }).sequence > after));
    } else if (path === `/api/agents/${sessionId}/media`) {
      const sources = url.searchParams.getAll("source");
      const kind = url.searchParams.get("kind");
      const q = url.searchParams.get("q")?.toLowerCase();
      const matching = library
        .filter((item) => (sources.length === 0 || item.sources.some((source) => sources.includes(source))) && (!kind || item.kind === kind))
        .filter((item) => !q || item.name.toLowerCase().includes(q) || (item.path ?? "").toLowerCase().includes(q))
        .sort((left, right) => right.eventSequence - left.eventSequence);
      const limit = Number(url.searchParams.get("limit") ?? "50");
      const start = Number(url.searchParams.get("before") ?? "0");
      const end = Math.min(matching.length, start + limit);
      await fulfillJson(route, { items: matching.slice(start, end), nextCursor: end < matching.length ? String(end) : null, total: matching.length });
    } else if (mediaMatch?.[2] === "content") {
      const item = library.find((candidate) => candidate.id === mediaMatch[1]);
      if (item?.kind === "File") {
        await route.fulfill({ status: 200, contentType: item.mediaType, body: fileContent(item.name) });
      } else {
        await route.fulfill({ status: 200, contentType: "image/svg+xml", headers: { "X-Content-Type-Options": "nosniff" }, body: svg(item?.name ?? mediaMatch[1]) });
      }
    } else if (mediaMatch && missing.has(mediaMatch[1])) {
      await fulfillJson(route, { title: "File no longer exists", errorCode: "Media.FileMissing" }, 410);
    } else if (mediaMatch && request.method() === "POST") {
      opened.push(`${mediaMatch[2]} ${mediaMatch[1]}`);
      await route.fulfill({ status: 204 });
    } else if (path === "/api/settings") {
      await fulfillJson(route, settings());
    } else if (path === "/api/agent-catalog") {
      await fulfillJson(route, agentCatalog());
    } else if (path === "/api/usage-limits") {
      await fulfillJson(route, { agents: [] });
    } else {
      await fulfillJson(route, { title: `Unhandled E2E route: ${request.method()} ${path}` }, 404);
    }
  });

  return {
    opened,
    library,
    pushMediaUpdate: (item: Media) => pushed.push(`id: ${pushed.length + 1}\nevent: agent.media-updated\ndata: ${JSON.stringify({ sessionId, laneId: repository.mainLaneId, media: item })}\n\n`)
  };
}

function fileContent(name: string): string {
  if (name.endsWith(".md")) {
    return "# Quarterly notes\n\nRevenue grew in **Q3**.\n\n- Chart is in the outputs\n- Report is on the desktop\n";
  }
  if (name.endsWith(".csv")) {
    return "quarter,revenue\nQ1,120\nQ2,135\nQ3,162\n";
  }
  if (name.endsWith(".json")) {
    return JSON.stringify({ quarter: "Q3", revenue: 162, growth: [0.12, 0.2] });
  }
  return "%PDF-1.4\n%%EOF\n";
}

async function capture(target: Locator, testInfo: TestInfo, name: string) {
  await target.scrollIntoViewIfNeeded();
  await target.screenshot({ path: testInfo.outputPath(`${name}.png`), animations: "disabled" });
}

async function openAgent(page: Page) {
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.goto(`/#/agent/${sessionId}`);
  return page.getByRole("list", { name: "Chat" });
}

function entry(conversation: Locator, text: string | RegExp) {
  return conversation.getByRole("listitem").filter({ hasText: text }).last();
}

function generation(data: unknown, withImage = true) {
  return [
    event(1, { kind: "Prompt", text: "Draw a red fox." }),
    event(2, { kind: "ToolUse", toolName: "imageGeneration", toolUseId: "gen" }),
    ...(data === null
      ? []
      : [event(3, { kind: "ToolResult", toolUseId: "gen", toolResultData: JSON.stringify(data), media: withImage ? [reference(fox)] : [] })])
  ];
}

test.describe("timeline media", () => {
  test("tool card shows a thumbnail strip that opens the dialog at the item", async ({ page }, testInfo) => {
    await mockHost(page);
    await openAgent(page);

    const strip = page.getByRole("list", { name: "Tool images" });
    await strip.scrollIntoViewIfNeeded();
    await expect(strip.getByRole("img", { name: "screenshot.svg" })).toBeVisible();
    await capture(page.getByRole("listitem").filter({ has: strip }), testInfo, "01-tool-thumbnails");

    const around = page.waitForRequest((request) => request.url().includes("around=screenshot"));
    await strip.getByRole("button", { name: "Open screenshot.svg" }).click();
    await around;
    const dialog = page.getByRole("dialog", { name: "Outputs" });
    await expect(dialog.getByRole("list", { name: "Outputs" }).getByRole("button", { name: /screenshot.svg/ })).toHaveAttribute("aria-current", "true");
    await expect(dialog.getByText("5 / 5")).toBeVisible();
    await page.keyboard.press("Escape");
    await expect(dialog).toBeHidden();
  });

  test("generated image in progress shows a spinner", async ({ page }, testInfo) => {
    await mockHost(page, { events: generation(null) });
    const conversation = await openAgent(page);

    const card = conversation.getByRole("figure", { name: "Generated image" });
    await expect(card.getByRole("status")).toHaveText("Generating image…");
    await capture(card, testInfo, "02-generated-in-progress");
  });

  test("generated image shows the image with a collapsible prompt", async ({ page }, testInfo) => {
    await mockHost(page, { events: generation({ status: "completed", revisedPrompt: "A red fox in a snowy forest, watercolor", failure: null }) });
    const conversation = await openAgent(page);

    const card = conversation.getByRole("figure", { name: "Generated image" });
    await expect(card.getByRole("img", { name: "red-fox.svg" })).toBeVisible();
    await expect(card.getByText("A red fox in a snowy forest, watercolor")).toBeHidden();
    await card.getByRole("button", { name: "Show prompt" }).click();
    await expect(card.getByText("A red fox in a snowy forest, watercolor")).toBeVisible();
    await capture(card, testInfo, "03-generated-done");
    await card.getByRole("button", { name: "Hide prompt" }).click();
    await expect(card.getByText("A red fox in a snowy forest, watercolor")).toBeHidden();
  });

  test("generated image failure is explained", async ({ page }, testInfo) => {
    await mockHost(page, { events: generation({ status: "failed", revisedPrompt: null, failure: null }) });
    const conversation = await openAgent(page);

    const card = conversation.getByRole("figure", { name: "Generated image" });
    await expect(card).toHaveText("Image generation failed");
    await capture(card, testInfo, "04-generated-failed");
  });

  test("generated image usage limit shows the reset time", async ({ page }, testInfo) => {
    const resetsAt = Date.UTC(2099, 0, 1, 12, 30) / 1000;
    await mockHost(page, { events: generation({ status: "failed", revisedPrompt: null, failure: { type: "usageLimitExceeded", resetsAt } }) });
    const conversation = await openAgent(page);

    const card = conversation.getByRole("figure", { name: "Generated image" });
    const expected = await page.evaluate(
      (seconds) => new Date(seconds * 1000).toLocaleString([], { month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" }),
      resetsAt
    );
    await expect(card).toHaveText(`Usage limit reached, resets at ${expected}`);
    await capture(card, testInfo, "05-generated-usage-limit");
  });

  test("generated image without a saved file says so", async ({ page }, testInfo) => {
    await mockHost(page, { events: generation({ status: "completed", revisedPrompt: null, failure: null }, false) });
    const conversation = await openAgent(page);

    const card = conversation.getByRole("figure", { name: "Generated image" });
    await expect(card).toHaveText("No image saved");
    await capture(card, testInfo, "06-generated-no-image");
  });

  test("shared image renders a large card with caption", async ({ page }, testInfo) => {
    await mockHost(page, {
      events: [
        event(1, { kind: "Prompt", text: "Share the chart." }),
        event(2, { kind: "ToolUse", toolName: "mcp__laneforge__share_file", toolUseId: "share", media: [reference(chart)] })
      ]
    });
    const conversation = await openAgent(page);

    const card = conversation.getByRole("figure", { name: "Shared revenue-chart.svg" });
    await expect(card.getByRole("img", { name: "revenue-chart.svg" })).toBeVisible();
    await expect(card.getByText("Revenue by quarter")).toBeVisible();
    await expect(conversation.getByRole("button", { name: /share_file/ })).toHaveCount(0);
    await capture(card, testInfo, "07-shared-image");

    await card.getByRole("button", { name: "Open revenue-chart.svg" }).click();
    await expect(page.getByRole("dialog", { name: "Outputs" })).toBeVisible();
  });

  test("shared file renders a file chip with caption", async ({ page }, testInfo) => {
    const shared = { ...report, sources: ["Sent"], caption: "Final report for Q4" };
    const host = await mockHost(page, {
      library: [shared],
      events: [
        event(1, { kind: "Prompt", text: "Share the report." }),
        event(2, { kind: "ToolUse", toolName: "mcp__laneforge__share_file", toolUseId: "share", media: [reference(shared)] })
      ]
    });
    const conversation = await openAgent(page);

    const card = conversation.getByRole("figure", { name: "Shared report.pdf" });
    await expect(card.getByText("Final report for Q4")).toBeVisible();
    await expect(card.getByText("Shared file · 1.1 MB")).toBeVisible();
    await capture(card, testInfo, "08-shared-file");

    await card.getByRole("button", { name: "Open report.pdf" }).click();
    await expect.poll(() => host.opened).toContain("open report");
  });

  test("mentioned paths become inline chips", async ({ page }, testInfo) => {
    const host = await mockHost(page, {
      library: [report, notes, dataset],
      missing: [],
      events: [
        event(1, { kind: "Prompt", text: "Where are the results?" }),
        event(2, {
          kind: "Text",
          text: "The report is at `/Users/test/Desktop/report.pdf`, details in /Users/test/notes.md:12 and the raw data in C:\\Users\\test\\data.csv.",
          media: [reference(report), reference(notes, 12), reference(dataset)]
        })
      ]
    });
    const conversation = await openAgent(page);

    const message = entry(conversation, "The report is at");
    await expect(message.getByRole("button", { name: "Open /Users/test/Desktop/report.pdf" })).toBeVisible();
    await expect(message.getByRole("button", { name: "Open /Users/test/notes.md:12" })).toBeVisible();
    await expect(message.getByRole("button", { name: "Open C:\\Users\\test\\data.csv" })).toBeVisible();
    await expect(message).toContainText("and the raw data in");
    await capture(message, testInfo, "09-mentioned-chips");

    await message.getByRole("button", { name: "Open C:\\Users\\test\\data.csv" }).click();
    await expect.poll(() => host.opened).toContain("open dataset");
  });

  test("written files outside the worktree become chips", async ({ page }, testInfo) => {
    const outside = media("outside", "summary.txt", { kind: "File", mediaType: "text/plain", sources: ["Written"], path: "/Users/test/Desktop/summary.txt" });
    const host = await mockHost(page, {
      library: [report, outside],
      missing: [],
      events: [
        event(1, { kind: "Prompt", text: "Write the files." }),
        event(2, { kind: "ToolUse", toolName: "fileChange", toolUseId: "write", toolInput: "[]" }),
        event(3, { kind: "ToolResult", toolUseId: "write", text: "Saved", media: [reference(report)] }),
        event(4, { kind: "FileChange", filePath: "/Users/test/Desktop/summary.txt", media: [reference(outside)] })
      ]
    });
    const conversation = await openAgent(page);

    const written = conversation.getByRole("list", { name: "Written files" });
    await expect(written.getByRole("button", { name: "Open report.pdf" })).toBeVisible();
    const changed = conversation.getByRole("list", { name: "Changed files" });
    await expect(changed.getByRole("button", { name: "Open /Users/test/Desktop/summary.txt" })).toBeVisible();
    await capture(conversation, testInfo, "10-written-chips");

    await changed.getByRole("button", { name: "Open /Users/test/Desktop/summary.txt" }).click();
    await expect.poll(() => host.opened).toContain("open outside");
  });

  test("opening a missing file reports it", async ({ page }, testInfo) => {
    await mockHost(page, {
      library: [notes],
      events: [event(1, { kind: "Text", text: "Notes are in /Users/test/notes.md.", media: [reference(notes)] })]
    });
    const conversation = await openAgent(page);

    await conversation.getByRole("button", { name: "Open /Users/test/notes.md" }).click();
    const toast = page.getByText("File no longer exists");
    await expect(toast).toBeVisible();
    await page.screenshot({ path: testInfo.outputPath("11-missing-file-toast.png") });
  });

  test("chip menu offers open, show in folder and copy path", async ({ page, context }, testInfo) => {
    await context.grantPermissions(["clipboard-read", "clipboard-write"]);
    const host = await mockHost(page, {
      library: [report],
      missing: [],
      events: [event(1, { kind: "Text", text: "The report is at `/Users/test/Desktop/report.pdf`.", media: [reference(report)] })]
    });
    const conversation = await openAgent(page);
    const more = conversation.getByRole("button", { name: "More actions for /Users/test/Desktop/report.pdf" });

    await more.click();
    const menu = page.getByRole("menu");
    await expect(menu.getByRole("menuitem")).toHaveText(["Open", "Show in folder", "Copy path"]);
    await page.screenshot({ path: testInfo.outputPath("12-chip-menu.png") });
    await menu.getByRole("menuitem", { name: "Open" }).click();
    await expect.poll(() => host.opened).toContain("open report");

    await more.click();
    await page.getByRole("menuitem", { name: "Show in folder" }).click();
    await expect.poll(() => host.opened).toContain("reveal report");

    await conversation.getByText("/Users/test/Desktop/report.pdf").click({ button: "right" });
    await page.getByRole("menuitem", { name: "Copy path" }).click();
    await expect(page.getByText("Path copied")).toBeVisible();
    expect(await page.evaluate(() => navigator.clipboard.readText())).toBe("/Users/test/Desktop/report.pdf");
  });

  test("chip menu opens and closes from its trigger at any time", async ({ page }) => {
    await mockHost(page, {
      library: [report],
      missing: [],
      events: [event(1, { kind: "Text", text: "The report is at `/Users/test/Desktop/report.pdf`.", media: [reference(report)] })]
    });
    const conversation = await openAgent(page);

    await expectTriggerTogglesMenu(page, {
      trigger: conversation.getByRole("button", { name: "More actions for /Users/test/Desktop/report.pdf" }),
      outside: page.locator('[data-session-title="Prepare the quarterly report"]'),
      closingItem: page.getByRole("menuitem", { name: "Show in folder" })
    });
  });
});

test.describe("outputs and media dialog", () => {
  test("outputs count follows live media events", async ({ page }, testInfo) => {
    const host = await mockHost(page);
    await openAgent(page);

    const button = page.getByRole("button", { name: "Outputs (4)" });
    await expect(button).toBeVisible();
    const added = media("live", "live-chart.svg", { eventSequence: 10 });
    host.library.push(added);
    host.pushMediaUpdate(added);

    await expect(page.getByRole("button", { name: "Outputs (5)" })).toBeVisible({ timeout: 10_000 });
    await capture(page.getByRole("button", { name: "Outputs (5)" }), testInfo, "13-outputs-count");
  });

  test("browses outputs with keys, filters, search and jump", async ({ page }, testInfo) => {
    await mockHost(page);
    await openAgent(page);

    await page.getByRole("button", { name: "Outputs (4)" }).click();
    const dialog = page.getByRole("dialog", { name: "Outputs" });
    const list = dialog.getByRole("list", { name: "Outputs" });
    await expect(list.getByRole("button")).toHaveCount(4);
    await expect(dialog.getByText("1 / 4")).toBeVisible();
    await expect(dialog.getByRole("region", { name: "Preview" }).getByRole("img", { name: "revenue-chart.svg" })).toBeVisible();
    await page.screenshot({ path: testInfo.outputPath("14-media-dialog.png") });

    const results = await new SettledAxeBuilder({ page }).include("[role=dialog]").analyze();
    expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);

    await page.keyboard.press("ArrowRight");
    await expect(dialog.getByText("2 / 4")).toBeVisible();
    await expect(dialog.getByRole("region", { name: "Preview" }).getByText(/\/Users\/test\/Desktop\/report\.pdf/)).toBeVisible();
    await dialog.getByRole("button", { name: "Next item" }).click();
    await expect(dialog.getByText("3 / 4")).toBeVisible();
    await page.keyboard.press("ArrowLeft");
    await expect(dialog.getByText("2 / 4")).toBeVisible();

    await dialog.getByRole("button", { name: "Filter (active)" }).click();
    await page.getByRole("menuitemradio", { name: "Files" }).click();
    await page.keyboard.press("Escape");
    await expect(list.getByRole("button")).toHaveCount(2);
    await dialog.getByRole("searchbox", { name: "Search outputs" }).fill("desktop");
    await expect(list.getByRole("button")).toHaveCount(1);
    await expect(dialog.getByText("1 / 1")).toBeVisible();

    await dialog.getByRole("button", { name: "Show in timeline" }).click();
    await expect(dialog).toBeHidden();
    await expect(page.getByRole("button", { name: "Open /Users/test/Desktop/report.pdf" })).toBeInViewport();
  });

  test("source filter narrows the list", async ({ page }, testInfo) => {
    await mockHost(page);
    await openAgent(page);
    await page.getByRole("button", { name: "Outputs (4)" }).click();
    const dialog = page.getByRole("dialog", { name: "Outputs" });
    const list = dialog.getByRole("list", { name: "Outputs" });
    await expect(list.getByRole("button")).toHaveCount(4);

    await dialog.getByRole("button", { name: "Filter (active)" }).click();
    const menu = page.getByRole("menu");
    await menu.getByRole("menuitem", { name: "Clear filters" }).click();
    await expect(list.getByRole("button")).toHaveCount(5);
    await expect(dialog.getByRole("button", { name: "Filter", exact: true })).toBeVisible();

    await dialog.getByRole("button", { name: "Filter", exact: true }).click();
    const items = page.getByRole("list", { name: "Outputs", includeHidden: true }).getByRole("button", { includeHidden: true });
    await menu.getByRole("menuitemcheckbox", { name: "Tool" }).click();
    await expect(items).toHaveCount(1);
    await expect(items).toContainText("screenshot.svg");
    await menu.getByRole("menuitemcheckbox", { name: "Shared" }).click();
    await expect(items).toHaveCount(2);
    await expect(menu.getByRole("menuitemcheckbox", { name: "Shared" })).toHaveAttribute("aria-checked", "true");
    await page.screenshot({ path: testInfo.outputPath("15-source-filter.png") });
  });

  test("filter menu opens and closes from its trigger at any time", async ({ page }) => {
    await mockHost(page);
    await openAgent(page);
    await page.getByRole("button", { name: "Outputs (4)" }).click();
    const dialog = page.getByRole("dialog", { name: "Outputs" });

    await expectTriggerTogglesMenu(page, {
      trigger: dialog.getByRole("button", { name: /^Filter/ }),
      outside: dialog.getByRole("searchbox", { name: "Search outputs" }),
      closingItem: page.getByRole("menuitem", { name: "Clear filters" })
    });
  });

  test("scrolling the list loads the next page", async ({ page }, testInfo) => {
    const library = Array.from({ length: 60 }, (_, index) => media(`gen-${index}`, `image-${String(index + 1).padStart(2, "0")}.svg`, { eventSequence: 100 - index }));
    await mockHost(page, { library, events: [event(1, { kind: "Prompt", text: "Make many images." })] });
    await openAgent(page);

    await page.getByRole("button", { name: "Outputs (60)" }).click();
    const dialog = page.getByRole("dialog", { name: "Outputs" });
    const list = dialog.getByRole("list", { name: "Outputs" });
    await expect(list.getByRole("button")).toHaveCount(50);
    await expect(dialog.getByText("1 / 60")).toBeVisible();

    const next = page.waitForRequest((request) => request.url().includes("before=50"));
    await list.getByRole("button").last().scrollIntoViewIfNeeded();
    await next;
    await expect(list.getByRole("button")).toHaveCount(60);
    await expect(dialog.getByRole("button", { name: "Load more" })).toHaveCount(0);
    await page.screenshot({ path: testInfo.outputPath("16-infinite-scroll.png") });

    await list.getByRole("button", { name: /image-60.svg/ }).click();
    await expect(dialog.getByText("60 / 60")).toBeVisible();
  });

  test("file preview offers open, show in folder and copy path", async ({ page, context }, testInfo) => {
    await context.grantPermissions(["clipboard-read", "clipboard-write"]);
    const host = await mockHost(page);
    await openAgent(page);
    await page.getByRole("button", { name: "Outputs (4)" }).click();
    const dialog = page.getByRole("dialog", { name: "Outputs" });
    await dialog.getByRole("list", { name: "Outputs" }).getByRole("button", { name: /report.pdf/ }).click();
    const preview = dialog.getByRole("region", { name: "Preview" });

    await expect(preview.getByText("application/pdf · 1.1 MB · /Users/test/Desktop/report.pdf")).toBeVisible();
    await expect(preview.locator("iframe[title='report.pdf']")).toBeVisible();
    await page.screenshot({ path: testInfo.outputPath("17-file-preview.png") });

    await preview.getByRole("button", { name: "Open" }).click();
    await preview.getByRole("button", { name: "Show in folder" }).click();
    await expect.poll(() => host.opened).toEqual(["open report", "reveal report"]);
    await preview.getByRole("button", { name: "Copy path" }).click();
    await expect(page.getByText("Path copied")).toBeVisible();
    expect(await page.evaluate(() => navigator.clipboard.readText())).toBe("/Users/test/Desktop/report.pdf");
  });

  test("text outputs preview as markdown, table and source", async ({ page }, testInfo) => {
    const metrics = media("metrics", "metrics.json", { kind: "File", mediaType: "application/json", sources: ["Written"], path: "/Users/test/reports/out/metrics.json", sizeBytes: 64, eventSequence: 1 });
    await mockHost(page, { library: [notes, dataset, metrics], events: [event(1, { kind: "Prompt", text: "Summarize the quarter." })] });
    await openAgent(page);
    await page.getByRole("button", { name: "Outputs (3)" }).click();
    const dialog = page.getByRole("dialog", { name: "Outputs" });
    const preview = dialog.getByRole("region", { name: "Preview" });

    await expect(preview.getByRole("heading", { name: "Quarterly notes" })).toBeVisible();
    await page.screenshot({ path: testInfo.outputPath("20-markdown-preview.png") });
    await preview.getByRole("radio", { name: "Source" }).click();
    await expect(preview.getByRole("region", { name: "Source of notes.md" })).toContainText("# Quarterly notes");
    await page.screenshot({ path: testInfo.outputPath("21-markdown-source.png") });

    await page.keyboard.press("ArrowRight");
    await preview.getByRole("radio", { name: "Table" }).click();
    await expect(preview.getByRole("table", { name: "data.csv" }).getByRole("cell", { name: "162" })).toBeVisible();
    await page.screenshot({ path: testInfo.outputPath("22-csv-table.png") });

    await page.keyboard.press("ArrowRight");
    await expect(preview.getByRole("region", { name: "Source of metrics.json" })).toContainText('"revenue": 162');
    await expect(preview.getByText("application/json · 64 B · out/metrics.json")).toBeVisible();
    await page.screenshot({ path: testInfo.outputPath("23-json-source.png") });
  });

  test("header shortcuts open the file and copy its path", async ({ page, context }) => {
    await context.grantPermissions(["clipboard-read", "clipboard-write"]);
    const host = await mockHost(page);
    await openAgent(page);
    await page.getByRole("button", { name: "Outputs (4)" }).click();
    const dialog = page.getByRole("dialog", { name: "Outputs" });
    await dialog.getByRole("list", { name: "Outputs" }).getByRole("button", { name: /report.pdf/ }).click();

    await page.keyboard.press("ControlOrMeta+o");
    await expect.poll(() => host.opened).toEqual(["open report"]);
    await page.keyboard.press("ControlOrMeta+Alt+c");
    await expect(page.getByText("Path copied")).toBeVisible();
    expect(await page.evaluate(() => navigator.clipboard.readText())).toBe("/Users/test/Desktop/report.pdf");
  });

  test("missing file shows a note in the preview", async ({ page }, testInfo) => {
    await mockHost(page, { library: [{ ...notes, missing: true }], events: [event(1, { kind: "Prompt", text: "Where are the notes?" })] });
    await openAgent(page);
    await page.getByRole("button", { name: "Outputs (1)" }).click();
    const dialog = page.getByRole("dialog", { name: "Outputs" });

    await expect(dialog.getByRole("note")).toHaveText("The file no longer exists.");
    await expect(dialog.getByRole("list", { name: "Outputs" }).getByRole("button")).toContainText("Missing");
    await page.screenshot({ path: testInfo.outputPath("18-missing-file-preview.png") });

    await dialog.getByRole("region", { name: "Preview" }).getByRole("button", { name: "Open" }).click();
    await expect(page.getByText("File no longer exists").last()).toBeVisible();
  });

  test("live media events add matching items to the open dialog", async ({ page }, testInfo) => {
    const host = await mockHost(page);
    await openAgent(page);
    await page.getByRole("button", { name: "Outputs (4)" }).click();
    const dialog = page.getByRole("dialog", { name: "Outputs" });
    const list = dialog.getByRole("list", { name: "Outputs" });
    await expect(list.getByRole("button")).toHaveCount(4);

    const tool = media("tool-live", "tool-live.svg", { sources: ["Tool"], eventSequence: 11 });
    const added = media("live", "live-chart.svg", { eventSequence: 12 });
    host.library.push(tool, added);
    host.pushMediaUpdate(tool);
    host.pushMediaUpdate(added);

    await expect(list.getByRole("button")).toHaveCount(5, { timeout: 10_000 });
    await expect(list.getByRole("button").first()).toContainText("live-chart.svg");
    await expect(list.getByText("tool-live.svg")).toHaveCount(0);
    await expect(dialog.getByText("2 / 5")).toBeVisible();
    await page.screenshot({ path: testInfo.outputPath("19-live-update.png") });
  });
});
