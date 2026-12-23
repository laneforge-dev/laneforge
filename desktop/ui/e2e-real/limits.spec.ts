import { covers } from "./actions/covers";
import { test, expect } from "./support/fixtures";
import { rows } from "./support/rows";

test(
  "both agents report their account limits without a model turn",
  covers("shell.rail.limits", "limits.refresh", "composer.usageIndicator.open"),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo();
    const lane = await seed.lane(repo);
    await page.goto("/");
    await pages.limits.open();
    await pages.limits.refresh("Claude");
    await pages.limits.refresh("Codex");

    await expect(pages.limits.window("Claude", "5-hour window")).toContainText("25% used");
    await expect(pages.limits.window("Claude", "Weekly")).toContainText("60% used");
    await expect(pages.limits.agent("Claude").getByText("Max 5x", { exact: true })).toBeVisible();
    await expect(pages.limits.window("Codex", "Weekly")).toContainText("95% used");
    await expect(pages.limits.window("Codex", "Weekly")).toHaveAttribute("data-severity", "danger");
    expect(rows(laneforge.sandbox).query("select agent_id from usage_limit_snapshots")).toHaveLength(2);
    await pages.limits.close();

    await pages.lane.goto(repo.id, lane.id);
    await expect(page.getByTestId("usage-limits-indicator")).toContainText("25%");
    await page.getByTestId("usage-limits-indicator").click();
    await expect(page.getByRole("dialog", { name: /usage limits/i })).toContainText("25%");
  }
);

test("the shortcut and the palette open the limits panel", covers("shortcut.showLimits", "palette.showLimits"), async ({ page, pages }) => {
  await page.goto("/#/tasks");
  await expect(pages.limits.meter).toBeVisible();

  await page.getByRole("heading", { name: "Tasks", level: 2 }).click();
  await page.keyboard.press("g");
  await page.keyboard.press("u");
  await expect(pages.limits.root).toBeVisible();
  await pages.limits.close();

  await pages.palette.open();
  await pages.palette.run(/^Show limits/, "limits");
  await expect(pages.limits.root).toBeVisible();
});

test("old usage links open home with the limits panel", covers("limits.legacyLink"), async ({ page, pages }) => {
  await page.goto("/#/usage/spend");

  await expect(page).toHaveURL(/#\/home$/);
  await expect(pages.limits.root).toBeVisible();
});
