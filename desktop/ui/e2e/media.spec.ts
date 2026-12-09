import { expect, test, type Page, type Route } from "@playwright/test";
import AxeBuilder from "@axe-core/playwright";

const apiBase = "http://127.0.0.1:4174";
const sessionId = "agent-media";
const agent = {
  id: sessionId,
  kind: "Managed",
  vendor: "Codex",
  repositoryId: null,
  laneId: null,
  externalSessionId: "thread-1",
  cwd: "/Users/test/reports",
  mode: "acceptEdits",
  status: "Idle",
  title: "Prepare the quarterly report",
  totalCostUsd: 0.12,
  costEstimated: false,
  conciseResponses: false,
  compactCommandOutput: false,
  isLive: true,
  createdAt: "2026-12-09T10:00:00Z",
  updatedAt: "2026-12-09T10:05:00Z",
  isConnected: false,
  queuedMessages: [],
  revision: 1
};

function media(id: string, name: string, overrides: Record<string, unknown> = {}) {
  return {
    id,
    sessionId,
    kind: "Image",
    sources: ["Generated"],
    name,
    mediaType: "image/svg+xml",
    sizeBytes: 48_000,
    path: null,
    caption: null,
    eventSequence: 1,
    createdAt: "2026-12-09T10:01:00Z",
    missing: false,
    ...overrides
  };
}

const library = [
  media("chart", "revenue-chart.svg", { sources: ["Sent"], caption: "Revenue by quarter", eventSequence: 9 }),
  media("report", "report.pdf", {
    kind: "File",
    mediaType: "application/pdf",
    sources: ["Written", "Mentioned"],
    path: "/Users/test/Desktop/report.pdf",
    sizeBytes: 1_200_000,
    eventSequence: 8
  }),
  media("fox", "red-fox.svg", { eventSequence: 5 }),
  media("notes", "notes.md", {
    kind: "File",
    mediaType: "text/markdown",
    sources: ["Mentioned"],
    path: "/Users/test/notes.md",
    sizeBytes: 900,
    eventSequence: 8
  }),
  media("screenshot", "screenshot.svg", { sources: ["Tool"], eventSequence: 3 })
];

function reference(item: (typeof library)[number], line: number | null = null) {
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

const byId = Object.fromEntries(library.map((item) => [item.id, item]));
const events = [
  event(1, { kind: "Prompt", text: "Prepare the quarterly report with a chart." }),
  event(2, { kind: "ToolUse", toolName: "imageView", toolUseId: "view", toolInput: JSON.stringify({ path: "/tmp/screenshot.png" }) }),
  event(3, { kind: "ToolResult", toolUseId: "view", text: "Viewed image", media: [reference(byId.screenshot)] }),
  event(4, { kind: "ToolUse", toolName: "imageGeneration", toolUseId: "gen" }),
  event(5, {
    kind: "ToolResult",
    toolUseId: "gen",
    toolResultData: JSON.stringify({ status: "completed", revisedPrompt: "A red fox in a snowy forest, watercolor", failure: null }),
    media: [reference(byId.fox)]
  }),
  event(6, { kind: "ToolUse", toolName: "fileChange", toolUseId: "write", toolInput: "[]" }),
  event(7, { kind: "ToolResult", toolUseId: "write", text: "Saved", media: [reference(byId.report)] }),
  event(8, {
    kind: "Text",
    text: "The report is at `/Users/test/Desktop/report.pdf` and my notes are in /Users/test/notes.md.",
    media: [reference(byId.report), reference(byId.notes)]
  }),
  event(9, { kind: "ToolUse", toolName: "mcp__laneforge__share_file", toolUseId: "share", media: [reference(byId.chart)] })
];

function svg(label: string, from: string, to: string): string {
  return `<svg xmlns="http://www.w3.org/2000/svg" width="640" height="400" viewBox="0 0 640 400"><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="${from}"/><stop offset="1" stop-color="${to}"/></linearGradient></defs><rect width="640" height="400" fill="url(#g)"/><text x="40" y="360" font-family="sans-serif" font-size="36" fill="white">${label}</text></svg>`;
}

const images: Record<string, string> = {
  chart: svg("Revenue by quarter", "#1f6feb", "#7ee787"),
  fox: svg("Red fox", "#d1495b", "#edae49"),
  screenshot: svg("Screenshot", "#30363d", "#8b949e")
};

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

async function mockHost(page: Page) {
  const opened: string[] = [];
  await page.route(`${apiBase}/api/**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;
    const mediaMatch = /^\/api\/agents\/[^/]+\/media\/([^/]+)\/(content|open|reveal)$/.exec(path);

    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
    } else if (path === "/api/repos" || path === "/api/pending-inputs") {
      await fulfillJson(route, []);
    } else if (path === "/api/agents") {
      await fulfillJson(route, [agent]);
    } else if (path === `/api/agents/${sessionId}`) {
      await fulfillJson(route, agent);
    } else if (path === `/api/agents/${sessionId}/events`) {
      const after = Number(url.searchParams.get("after") ?? "0");
      await fulfillJson(route, events.filter((entry) => entry.sequence > after));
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
    } else if (mediaMatch?.[2] === "content" && images[mediaMatch[1]]) {
      await route.fulfill({ status: 200, contentType: "image/svg+xml", headers: { "X-Content-Type-Options": "nosniff" }, body: images[mediaMatch[1]] });
    } else if (mediaMatch?.[2] === "open" && mediaMatch[1] === "notes") {
      await fulfillJson(route, { title: "File no longer exists", errorCode: "Media.FileMissing" }, 410);
    } else if (mediaMatch && request.method() === "POST") {
      opened.push(`${mediaMatch[2]} ${mediaMatch[1]}`);
      await route.fulfill({ status: 204 });
    } else if (path === "/api/settings") {
      await fulfillJson(route, { defaultMode: "acceptEdits", claudePath: null, codexPath: null });
    } else if (path === "/api/usage-limits") {
      await fulfillJson(route, { providers: [] });
    } else {
      await fulfillJson(route, { title: `Unhandled E2E route: ${request.method()} ${path}` }, 404);
    }
  });
  return opened;
}

test("renders agent media in the timeline", async ({ page }) => {
  const opened = await mockHost(page);
  await page.goto(`/#/agent/${sessionId}`);

  const conversation = page.getByRole("list", { name: "Conversation" });
  await conversation.getByRole("figure", { name: "Generated image" }).scrollIntoViewIfNeeded();
  await expect(conversation.getByRole("img", { name: "red-fox.svg" })).toBeVisible();
  await conversation.getByRole("button", { name: "Show prompt" }).click();
  await expect(conversation.getByText("A red fox in a snowy forest, watercolor")).toBeVisible();
  await expect(conversation.getByRole("img", { name: "revenue-chart.svg" })).toBeVisible();
  await expect(conversation.getByText("Revenue by quarter")).toBeVisible();
  await page.getByRole("list", { name: "Tool images" }).scrollIntoViewIfNeeded();
  await expect(page.getByRole("list", { name: "Tool images" }).getByRole("img", { name: "screenshot.svg" })).toBeVisible();

  await conversation.getByRole("button", { name: "Open /Users/test/Desktop/report.pdf" }).click();
  await expect.poll(() => opened).toContain("open report");
  await conversation.getByRole("button", { name: "Open /Users/test/notes.md" }).click();
  await expect(page.getByText("File no longer exists")).toBeVisible();

  await conversation.getByRole("button", { name: "More actions for /Users/test/notes.md" }).click();
  await page.getByRole("menuitem", { name: "Show in folder" }).click();
  await expect.poll(() => opened).toContain("reveal notes");
});

test("browses outputs in the media dialog", async ({ page }, testInfo) => {
  await mockHost(page);
  await page.goto(`/#/agent/${sessionId}`);

  await page.getByRole("button", { name: "Outputs (4)" }).click();
  const dialog = page.getByRole("dialog", { name: "Outputs" });
  const list = dialog.getByRole("list", { name: "Media" });
  await expect(list.getByRole("button")).toHaveCount(4);
  await expect(dialog.getByText("1 / 4")).toBeVisible();
  await expect(dialog.getByRole("region", { name: "Preview" }).getByRole("img", { name: "revenue-chart.svg" })).toBeVisible();
  await page.screenshot({ path: testInfo.outputPath("media-dialog.png") });

  const results = await new AxeBuilder({ page }).include("[role=dialog]").analyze();
  expect(results.violations.filter(({ impact }) => impact === "serious" || impact === "critical")).toEqual([]);

  await page.keyboard.press("ArrowRight");
  await expect(dialog.getByText("2 / 4")).toBeVisible();
  await expect(dialog.getByRole("region", { name: "Preview" }).getByText("/Users/test/Desktop/report.pdf")).toBeVisible();
  await dialog.getByRole("button", { name: "Next item" }).click();
  await expect(dialog.getByText("3 / 4")).toBeVisible();
  await page.keyboard.press("ArrowLeft");
  await expect(dialog.getByText("2 / 4")).toBeVisible();

  await dialog.getByRole("button", { name: "Files" }).click();
  await expect(list.getByRole("button")).toHaveCount(2);
  await dialog.getByRole("searchbox", { name: "Search media" }).fill("desktop");
  await expect(list.getByRole("button")).toHaveCount(1);
  await expect(dialog.getByText("1 / 1")).toBeVisible();

  await dialog.getByRole("button", { name: "Show in timeline" }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByRole("button", { name: "Open /Users/test/Desktop/report.pdf" })).toBeInViewport();
});

test("opens the media dialog at a clicked timeline thumbnail", async ({ page }) => {
  await mockHost(page);
  await page.goto(`/#/agent/${sessionId}`);

  const around = page.waitForRequest((request) => request.url().includes("around=screenshot"));
  await page.getByRole("list", { name: "Tool images" }).getByRole("button", { name: "Open screenshot.svg" }).click();
  await around;
  const dialog = page.getByRole("dialog", { name: "Media" });
  await expect(dialog.getByRole("list", { name: "Media" }).getByRole("button", { name: /screenshot.svg/ })).toHaveAttribute("aria-current", "true");
  await expect(dialog.getByText("5 / 5")).toBeVisible();
  await page.keyboard.press("Escape");
  await expect(dialog).toBeHidden();
});
