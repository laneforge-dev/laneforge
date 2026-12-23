import { mkdirSync } from "node:fs";
import { resolve } from "node:path";
import { expect, test, type Page } from "@playwright/test";
import * as demo from "./demoData";
import { macUserAgent, open, reportUnhandledRoutes, schemes, type Scheme } from "./harness";

// Full-window slides for the laneforge.dev carousel, one per main feature.
const outputDirectory = resolve(process.env.SCREENSHOT_DIR ?? "website-screenshots");

test.use({ userAgent: macUserAgent });
reportUnhandledRoutes();

async function capture(page: Page, name: string, scheme: Scheme) {
  mkdirSync(outputDirectory, { recursive: true });
  await page.mouse.move(0, 0);
  await page.waitForTimeout(400);
  await page.screenshot({ path: resolve(outputDirectory, `${name}${scheme === "light" ? "-light" : ""}.png`), animations: "disabled", caret: "hide" });
}

for (const scheme of schemes) {
  test.describe(`${scheme} website slides`, () => {
    test("cockpit", async ({ page }) => {
      await open(page, scheme, "#/");
      await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
      await expect(page.getByRole("button", { name: /^lf\/checkout-redesign / })).toBeVisible();
      await capture(page, "overview", scheme);
    });

    test("needs you", async ({ page }) => {
      await open(page, scheme, "#/needs-you");
      await expect(page.getByRole("heading", { name: "Home" })).toBeVisible();
      await page.getByRole("button", { name: /^lf\/checkout-redesign / }).click();
      await expect(page.getByRole("complementary", { name: "Lane lf/checkout-redesign" }).getByRole("button", { name: "Send answers" })).toBeVisible();
      await capture(page, "needs-you", scheme);
    });

    test("repositories", async ({ page }) => {
      await open(page, scheme, "#/repositories/repo-api");
      await expect(page.getByRole("heading", { name: "api-gateway" })).toBeVisible();
      await page.locator("details > summary").filter({ hasText: "retry-policy" }).first().click();
      await capture(page, "repositories", scheme);
    });

    test("diff", async ({ page }) => {
      await open(page, scheme, `#/repositories/repo-api/lanes/${encodeURIComponent("branch:lf/oauth-refresh")}?path=${encodeURIComponent(demo.diffFile.path)}`);
      await expect(page.getByRole("heading", { name: "lf/oauth-refresh" }).first()).toBeVisible();
      await expect(page.locator(".view-lines").getByText("revokeFamily").first()).toBeVisible({ timeout: 20_000 });
      await expect(page.getByText("Opening the diff editor")).toHaveCount(0);
      await page.waitForTimeout(1_000);
      await capture(page, "diff", scheme);
    });

    test("limits", async ({ page }) => {
      await open(page, scheme, "#/home");
      await page.getByRole("navigation", { name: "Main" }).getByTestId("rail-limits").click();
      await expect(page.getByRole("dialog", { name: "Limits" }).getByTestId("limits-panel-lane").first()).toBeVisible();
      await capture(page, "limits", scheme);
    });
  });
}
