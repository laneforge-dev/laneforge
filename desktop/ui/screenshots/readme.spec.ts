import { mkdirSync } from "node:fs";
import { resolve } from "node:path";
import { expect, test, type Page } from "@playwright/test";
import * as demo from "./demoData";
import { macUserAgent, open, reportUnhandledRoutes, schemes, type Scheme } from "./harness";

const outputDirectory = resolve(process.env.SCREENSHOT_DIR ?? "../../docs/assets");

test.use({ userAgent: macUserAgent });
reportUnhandledRoutes();

function lanePath(repositoryId: string, slug: string) {
  return `#/repositories/${repositoryId}/lanes/${encodeURIComponent(demo.laneId(slug))}`;
}

async function settle(page: Page) {
  await page.mouse.move(0, 0);
  await page.evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
  await page.evaluate(() => Promise.all(document.getAnimations().map((animation) => animation.finished.catch(() => undefined))));
  await page.waitForTimeout(500);
}

async function capture(page: Page, name: string, scheme: Scheme) {
  mkdirSync(outputDirectory, { recursive: true });
  await settle(page);
  await page.screenshot({ path: resolve(outputDirectory, `${name}-${scheme}.png`), animations: "disabled", caret: "hide" });
}

for (const scheme of schemes) {
  test.describe(`${scheme} screenshots`, () => {
    test("home", async ({ page }) => {
      await open(page, scheme, "#/home");
      await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
      await capture(page, "home", scheme);
    });

    test("lane chat", async ({ page }) => {
      await open(page, scheme, lanePath("repo-api", "retry-policy"));
      await page.getByRole("button", { name: /^Ran 1 command/ }).click();
      await capture(page, "lane-chat", scheme);
    });

    test("tasks", async ({ page }) => {
      await open(page, scheme, "#/tasks");
      await capture(page, "tasks", scheme);
    });

    test("overlap", async ({ page }) => {
      await open(page, scheme, "#/repositories/repo-api/overlap?overlap=files");
      await capture(page, "overlap", scheme);
    });

    test("diff", async ({ page }) => {
      await open(page, scheme, `${lanePath("repo-api", "oauth-refresh")}?view=diff&path=${encodeURIComponent(demo.diffFile.path)}`);
      await expect(page.locator(".view-lines").getByText("revokeFamily").first()).toBeVisible({ timeout: 20_000 });
      await capture(page, "diff", scheme);
    });
  });
}
