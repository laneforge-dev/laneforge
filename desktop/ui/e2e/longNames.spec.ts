import { expect, test, type Locator, type Page, type Route } from "@playwright/test";
import { agentCatalog, changedFile, lane, session, settings, snapshot } from "../src/test/fixtures";

const apiBase = "http://127.0.0.1:4174";
const unbroken = "Unbreakablelanenamewithoutanyspaceswhichcannotwrapanywhereintheinterface12345678";
const longFolder = "a-repository-folder-with-a-really-long-name-that-does-not-fit-into-any-settings-column-at-all-0123456789-0123456789";
const repository = {
  id: "repo-1",
  name: "a-repository-with-a-really-long-name-to-check-truncation",
  path: `/Users/test/Development/customers/${longFolder}`,
  baseBranch: "main",
  mainLaneId: "lane-main",
  registeredAt: "2026-11-27T10:00:00Z"
};

const names = ["Conflicting readme", unbroken, "Failed run", `${unbroken}-free`, ...Array.from({ length: 30 }, (_, index) => `Fix login ${index + 1}`)];
const lanes = names.map((name, index) =>
  lane({
    id: `lane-${index}`,
    name,
    branch: `lf/lane-${index}`,
    worktreePath: `/lanes/${index}`,
    changedFiles: index < 2 ? [changedFile("README.md")] : [],
    baseConflictFiles: index === 0 ? ["README.md"] : undefined
  })
);
const agents = lanes.slice(0, 4).map((entry, index) =>
  session({ id: `agent-${index}`, laneId: entry.id, cwd: `/lanes/${index}`, title: `Task of lane ${index}`, isLive: false, lastResponseSequence: 3, reviewedSequence: index === 1 ? 1 : 3 })
);
const overlaps = [
  {
    path: "README.md",
    risk: "High" as const,
    summary: { code: "Overlap.High", text: "Same lines.", values: {} },
    lanes: lanes.slice(0, 2).map((entry) => ({ laneId: entry.id, laneName: entry.name, changeKind: "Modified" as const, committed: true, uncommitted: false }))
  }
];
const usage = {
  from: null,
  lanes: [{ repositoryId: "repo-1", laneId: "lane-1", laneName: unbroken, branch: "lf/lane-1", agentId: "claude-code", tokens: 1200, costUsd: 1.2, costEstimated: false, removed: false }]
};

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) });
}

async function open(page: Page, hash: string, width: number, colorScheme: "light" | "dark" = "dark") {
  const answers: Record<string, unknown> = {
    "/api/repos": [repository],
    "/api/repos/repo-1/radar": snapshot({ lanes, overlaps }),
    "/api/repos/repo-1/task-prefixes": [],
    "/api/agents": { sessions: agents, next: null },
    "/api/settings": settings(),
    "/api/agent-catalog": agentCatalog(),
    "/api/usage-limits": { agents: [] },
    "/api/pending-inputs": [],
    "/api/tasks": [],
    "/api/costs/lanes": usage
  };
  await page.route(`${apiBase}/api/**`, async (route) => {
    const path = new URL(route.request().url()).pathname;
    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    await (path in answers ? fulfillJson(route, answers[path]) : fulfillJson(route, { title: "Not found" }, 404));
  });
  await page.emulateMedia({ colorScheme, reducedMotion: "reduce" });
  await page.setViewportSize({ width, height: 700 });
  await page.goto(`/${hash}`);
}

async function lefts(elements: Locator): Promise<number[]> {
  return elements.evaluateAll((nodes) => [...new Set(nodes.filter((node) => node.getClientRects().length > 0).map((node) => Math.round(node.getBoundingClientRect().left * 2) / 2))]);
}

async function sidewaysOverflow(page: Page): Promise<string[]> {
  return page.evaluate(() =>
    [...document.querySelectorAll<HTMLElement>("*")]
      .filter((element) => ["auto", "scroll"].includes(getComputedStyle(element).overflowX) && element.scrollWidth > element.clientWidth + 1)
      .map((element) => `${element.tagName}.${element.className}: ${element.scrollWidth} > ${element.clientWidth}`)
  );
}

for (const width of [800, 1200, 1720]) {
  for (const colorScheme of ["dark", "light"] as const) {
    test.describe(`long names at ${width} px, ${colorScheme}`, () => {
      test("home keeps its columns aligned and leaves room for lane names", async ({ page }) => {
        await open(page, "", width, colorScheme);
        const rows = page.locator("[data-lane-row]");
        await expect(rows).toHaveCount(names.length);

        for (const cell of ["[data-lane-status-mark]", "[data-lane-name]", "[data-run-title]", "[data-attention-slot]"]) {
          expect((await lefts(rows.locator(cell))).length, cell).toBeLessThanOrEqual(1);
        }
        const name = rows.filter({ hasText: `${unbroken}-free` }).locator("[data-lane-name]");
        expect((await name.boundingBox())!.width).toBeGreaterThan(180);
        expect(await sidewaysOverflow(page)).toEqual([]);
      });

      test("repository settings keep a long path inside its column", async ({ page }) => {
        await open(page, "#/settings/repositories", width, colorScheme);
        const path = page.locator("[data-slot=path-text]");
        await expect(path).toBeVisible();
        const column = await path.locator("xpath=ancestor::small/..").boundingBox();
        const box = (await path.boundingBox())!;
        expect(box.x + box.width).toBeLessThanOrEqual(column!.x + column!.width + 0.5);
        expect(await sidewaysOverflow(page)).toEqual([]);
      });

      test("the overlap overview wraps its advice and lines up its numbers", async ({ page }) => {
        await open(page, "#/repositories/repo-1/overlap", width, colorScheme);
        const advice = page.getByRole("list", { name: "What this means" }).getByRole("listitem");
        await expect(advice.first()).toBeVisible();
        const card = (await page.getByRole("list", { name: "What this means" }).boundingBox())!;
        for (const text of await advice.locator("> span:last-child").all()) {
          const box = (await text.boundingBox())!;
          expect(box.x + box.width).toBeLessThanOrEqual(card.x + card.width + 0.5);
        }
        const counts = await page.getByRole("group", { name: "Lane pairs by overlap" }).locator("strong").evaluateAll((nodes) => nodes.map((node) => node.getBoundingClientRect()).map(({ x, y }) => ({ x, y: Math.round(y) })));
        if (new Set(counts.map(({ x }) => x)).size > 1) {
          expect(new Set(counts.map(({ y }) => y)).size).toBe(1);
        }
        expect(await sidewaysOverflow(page)).toEqual([]);
      });
    });
  }
}

test("the sidebar starts every lane name at the same position and scrolls to the open lane", async ({ page }) => {
  await open(page, "#/repositories/repo-1/lanes/lane-30", 1200);
  const tree = page.getByRole("navigation", { name: "Repositories" });
  const current = tree.locator('[data-sidebar-item][aria-current="page"]');
  await expect(current).toBeInViewport({ ratio: 1 });
  expect(await tree.evaluate((element) => element.scrollTop)).toBeGreaterThan(0);

  const labels = tree.getByRole("group", { name: repository.name }).locator("[data-sidebar-item] > .truncate");
  await expect(labels).toHaveCount(names.length);
  expect(await lefts(labels)).toHaveLength(1);
});

test("the usage filters share one height", async ({ page }) => {
  await open(page, "#/repositories/repo-1/usage", 1200);
  const range = page.getByRole("radiogroup", { name: "Time range" });
  await expect(range).toBeVisible();
  const agent = page.locator("[data-slot=select-trigger]");
  expect((await range.boundingBox())!.height).toBe((await agent.boundingBox())!.height);
});

for (const place of ["sidebar", "flyout"] as const) {
  test(`the repository search has the default control height in the ${place}`, async ({ page }) => {
    await open(page, "#/repositories", place === "sidebar" ? 1200 : 800);
    if (place === "flyout") {
      await page.getByRole("button", { name: "Search repositories and lanes" }).click();
    }
    const field = page.locator("label:visible").filter({ has: page.locator('input[placeholder="Search"]') });
    await expect(field).toHaveCount(1);
    await expect.poll(async () => (await field.boundingBox())!.height).toBe(36);
  });
}
