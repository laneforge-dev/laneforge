import { expect, test, type Locator, type Page, type Route } from "@playwright/test";
import { task } from "../src/domain/tasks/taskFixtures";
import { agentCatalog, lane, mainLane, repository as repositoryFixture, settings, snapshot } from "../src/test/fixtures";

const apiBase = "http://127.0.0.1:4174";
const longName = "org.company.service.payments-and-invoicing-backend-with-a-long-name";
const repository = repositoryFixture({ name: longName, path: `/Users/test/${longName}`, taskPrefix: "MEGA" });
const longLaneName = "A lane name that uses exactly the eighty characters that are allowed for a name";

const lanes = [
  lane({ id: "lane-long", name: longLaneName }),
  lane({ id: "lane-conflict", name: "Unbreakable conflict", baseConflictFiles: ["src/a.ts"] }),
  lane({ id: "lane-idle", name: "Unbreakable idle" }),
  mainLane()
];

function longTask(number: number) {
  return task({ id: `task-${number}`, number, key: `MEGA-${number}`, title: "x".repeat(500), status: "todo" });
}

const replies: Record<string, unknown> = {
  "/api/repos": [repository],
  [`/api/repos/${repository.id}/radar`]: snapshot({ lanes }),
  [`/api/repos/${repository.id}/labels`]: [],
  "/api/agents": { sessions: [], next: null },
  "/api/agent-catalog": agentCatalog(),
  "/api/usage-limits": { agents: [] },
  "/api/pending-inputs": [],
  "/api/settings": settings(),
  "/api/tasks": Array.from({ length: 20 }, (_, index) => longTask(320 + index)).concat(longTask(32)),
  "/api/tasks/archived": { items: [], nextCursor: null },
  "/api/tasks/trash": { items: [], nextCursor: null }
};

async function mockHost(page: Page) {
  await page.route(`${apiBase}/api/**`, async (route: Route) => {
    const path = new URL(route.request().url()).pathname;
    if (path === "/api/events") {
      await route.fulfill({ status: 200, contentType: "text/event-stream", body: ": connected\n\n" });
      return;
    }
    const known = path in replies;
    await route.fulfill({ status: known ? 200 : 404, contentType: "application/json", body: JSON.stringify(known ? replies[path] : { title: path }) });
  });
}

async function box(locator: Locator) {
  const bounds = await locator.boundingBox();
  expect(bounds).not.toBeNull();
  return bounds!;
}

async function openCommandMenu(page: Page, query: string) {
  await page.getByRole("button", { name: "Search or run a command" }).click();
  const dialog = page.getByRole("dialog", { name: "Command launcher" });
  await dialog.getByRole("combobox").fill(query);
  await page.waitForTimeout(300);
  return dialog;
}

test.describe("shell layout with long names", () => {
  test.beforeEach(async ({ page }) => {
    await mockHost(page);
  });

  test("every repository tab stays reachable at 800 px", async ({ page }) => {
    await page.setViewportSize({ width: 800, height: 500 });
    await page.goto(`/#/repositories/${repository.id}`);
    const header = page.locator("[data-slot=topbar]");
    const tabs = header.getByRole("tab");
    await expect(tabs).toHaveCount(5);
    const actions = await box(header.locator("[data-slot=topbar-actions]"));
    const title = await box(header.getByRole("heading", { level: 2 }));
    expect(title.x + title.width).toBeLessThanOrEqual((await box(tabs.first())).x);
    for (const tab of await tabs.all()) {
      const bounds = await box(tab);
      expect(bounds.x + bounds.width).toBeLessThanOrEqual(actions.x);
    }

    await tabs.last().click();
    await expect(page).toHaveURL(/\/settings$/);
  });

  test("a subtitle without room leaves no fragment beside a long lane name", async ({ page }) => {
    await page.goto(`/#/repositories/${repository.id}/lanes/lane-long`);
    const subtitle = page.locator("[data-slot=topbar] p").first();
    const cramped: boolean[] = [];
    for (let width = 1400; width >= 1000; width -= 25) {
      await page.setViewportSize({ width, height: 800 });
      await page.waitForTimeout(60);
      const state = await subtitle.evaluate((element) => ({
        fragment: element.clientWidth < 48 && element.scrollWidth > element.clientWidth,
        visible: getComputedStyle(element).visibility === "visible"
      }));
      expect(state.fragment && state.visible, `${width} px`).toBe(false);
      cramped.push(state.fragment);
    }
    expect(cramped).toContain(true);
  });

  test("the command menu stays inside its dialog and the smallest window", async ({ page }) => {
    await page.setViewportSize({ width: 800, height: 500 });
    await page.goto("/#/home");
    const dialog = await openCommandMenu(page, "MEGA-32");
    const frame = await box(dialog);
    expect(frame.y + frame.height).toBeLessThanOrEqual(500);

    const options = dialog.getByRole("option");
    await expect(options.first()).toContainText("MEGA-32 x");
    for (const option of [options.first(), options.nth(1)]) {
      const bounds = await box(option);
      expect(bounds.x + bounds.width).toBeLessThanOrEqual(frame.x + frame.width);
      const hint = await box(option.locator("small"));
      expect(hint.x + hint.width).toBeLessThanOrEqual(bounds.x + bounds.width);
    }

    const footer = await box(dialog.getByRole("button", { name: /All shortcuts/ }));
    expect(footer.y + footer.height).toBeLessThanOrEqual(frame.y + frame.height);
    const list = dialog.getByRole("listbox");
    expect(await list.evaluate((element) => element.scrollHeight > element.clientHeight)).toBe(true);
  });

  test("the shortcuts dialog fits the smallest window", async ({ page }) => {
    await page.setViewportSize({ width: 800, height: 500 });
    await page.goto("/#/home");
    await page.getByRole("button", { name: "Keyboard shortcuts" }).click();
    const dialog = page.getByRole("dialog", { name: "Keyboard shortcuts" });
    await page.waitForTimeout(300);
    const frame = await box(dialog);
    const footer = await box(dialog.getByText("Esc").last());
    expect(frame.y + frame.height).toBeLessThanOrEqual(500);
    expect(footer.y + footer.height).toBeLessThanOrEqual(frame.y + frame.height);
  });

  test("lanes with and without a conflict start at the same place", async ({ page }) => {
    await page.goto("/#/home");
    const dialog = await openCommandMenu(page, "Unbreakable");
    const conflict = await box(dialog.getByText("Unbreakable conflict"));
    const idle = await box(dialog.getByText("Unbreakable idle"));
    expect(conflict.x).toBe(idle.x);
  });

  test("the command menu highlights one row", async ({ page }) => {
    await page.goto("/#/home");
    const dialog = await openCommandMenu(page, "");
    const options = dialog.getByRole("option");
    await options.nth(2).hover();
    await page.keyboard.press("ArrowDown");
    await page.waitForTimeout(300);
    const highlighted = await options.evaluateAll((rows) => rows.filter((row) => getComputedStyle(row).backgroundColor !== "rgba(0, 0, 0, 0)").length);
    expect(highlighted).toBe(1);
  });
});
