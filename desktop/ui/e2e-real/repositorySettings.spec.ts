import { covers } from "./actions/covers";
import { test, expect } from "./support/fixtures";
import { rows } from "./support/rows";

test(
  "repository settings: add a task prefix, make it the default and remove the old one",
  covers(
    "repositories.page.tab.settings",
    "repositories.settings.prefix.add",
    "repositories.settings.prefix.cancel",
    "repositories.settings.prefix.makeDefault",
    "repositories.settings.prefix.remove",
    "repositories.settings.prefix.removeConfirm"
  ),
  async ({ page, pages, seed, laneforge }) => {
    const repo = await seed.repo({ name: "demo-app", prefix: "DEMO" });
    await seed.task(repo, { title: "Write the changelog" });
    await seed.task(repo, { title: "Tag the release" });
    await page.goto("/");
    await pages.repositories.gotoRepository(repo.id, "settings");

    const prefixes = pages.repositories.taskPrefixes();
    await expect(prefixes.root).toContainText("2 tasks");
    await prefixes.discardPrefix("ops", "cancel");
    await expect(prefixes.add).toBeFocused();
    await prefixes.discardPrefix("ops", "escape");
    await expect(prefixes.add).toBeFocused();
    await expect(prefixes.remove("OPS")).toHaveCount(0);
    await prefixes.addPrefix("web");
    await expect(prefixes.makeDefault("WEB")).toBeVisible();
    await expect(prefixes.add).toBeFocused();

    await prefixes.makeDefault("WEB").click();
    await expect(prefixes.makeDefault("DEMO")).toBeVisible();

    await prefixes.remove("DEMO").click();
    const dialog = prefixes.removeDialog("DEMO");
    await expect(dialog).toContainText("2 tasks use it (DEMO-1 to DEMO-2). They move to WEB and get new keys.");
    await dialog.getByRole("button", { name: "Remove prefix" }).click();
    await expect(dialog).toHaveCount(0);
    await expect(prefixes.remove("DEMO")).toHaveCount(0);
    await expect(prefixes.root).toContainText("2 tasks");

    expect(rows(laneforge.sandbox).query("select prefix, is_default, next_number from repository_task_prefixes")).toEqual([{ prefix: "WEB", is_default: 1, next_number: 3 }]);
    expect(rows(laneforge.sandbox).query("select prefix, number from tasks order by number")).toEqual([
      { prefix: "WEB", number: 1 },
      { prefix: "WEB", number: 2 }
    ]);
  }
);
