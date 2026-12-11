import { mkdirSync } from "node:fs";
import { resolve } from "node:path";
import { expect, test, type Locator, type Page } from "@playwright/test";
import * as demo from "./demoData";
import { macUserAgent, open, reportUnhandledRoutes, schemes, type Scheme } from "./harness";

const outputDirectory = resolve(process.env.SCREENSHOT_DIR ?? "../../docs/assets");

test.use({ userAgent: macUserAgent });
reportUnhandledRoutes();

interface Clip {
  x: number;
  y: number;
  width: number;
  height: number;
}

interface Region {
  // Elements the image must contain.
  around: Locator[];
  // Elements that only widen the image, such as a tall editor whose right edge matters but whose height does not.
  across?: Locator[];
  padding?: number;
}

async function boxesOf(locators: Locator[]) {
  return Promise.all(locators.map(async (locator) => (await locator.boundingBox())!));
}

// Crops to one feature so the README image stays readable when GitHub scales it to the page width.
async function clipOf(page: Page, region: Region): Promise<Clip> {
  const padding = region.padding ?? 24;
  const around = await boxesOf(region.around);
  const across = await boxesOf(region.across ?? []);
  const horizontal = [...around, ...across];
  const viewport = page.viewportSize()!;
  const left = Math.max(0, Math.min(...horizontal.map((box) => box.x)) - padding);
  const right = Math.min(viewport.width, Math.max(...horizontal.map((box) => box.x + box.width)) + padding);
  const top = Math.max(0, Math.min(...around.map((box) => box.y)) - padding);
  const bottom = Math.min(viewport.height, Math.max(...around.map((box) => box.y + box.height)) + padding);
  return { x: Math.round(left), y: Math.round(top), width: Math.round(right - left), height: Math.round(bottom - top) };
}

async function capture(page: Page, name: string, scheme: Scheme, region?: Region) {
  mkdirSync(outputDirectory, { recursive: true });
  await page.mouse.move(0, 0);
  await page.waitForTimeout(400);
  const clip = region ? await clipOf(page, region) : undefined;
  await page.screenshot({ path: resolve(outputDirectory, `${name}${scheme === "light" ? "-light" : ""}.png`), clip, animations: "disabled", caret: "hide" });
}


for (const scheme of schemes) {
  test.describe(`${scheme} screenshots`, () => {
    test("overview", async ({ page }) => {
      await open(page, scheme, "#/");
      await expect(page.getByRole("heading", { name: "Cockpit" })).toBeVisible();
      await expect(page.getByRole("article", { name: "Lane lf/checkout-redesign" })).toBeVisible();
      await capture(page, "overview", scheme);
    });

    test("conflict radar", async ({ page }) => {
      await open(page, scheme, "#/repositories/repo-api");
      await expect(page.getByRole("heading", { name: "api-gateway" })).toBeVisible();
      await page.locator("details > summary").filter({ hasText: "retry-policy" }).first().click();
      const conflict = page.locator("details").filter({ hasText: "retry-policy" }).first();
      await capture(page, "conflict-radar", scheme, { around: [page.getByLabel("Overlap summary"), conflict], padding: 12 });
    });

    test("needs you", async ({ page }) => {
      await open(page, scheme, "#/needs-you");
      await expect(page.getByRole("heading", { name: "Needs you" })).toBeVisible();
      await capture(page, "needs-you", scheme, {
        around: [page.getByText("lf/checkout-redesign", { exact: true }).first(), page.getByRole("button", { name: "Send answers" })]
      });
    });

    test("diff", async ({ page }) => {
      await open(page, scheme, `#/repositories/repo-api/lanes/${encodeURIComponent("branch:lf/oauth-refresh")}?path=${encodeURIComponent(demo.diffFile.path)}`);
      await expect(page.getByRole("heading", { name: "lf/oauth-refresh" }).first()).toBeVisible();
      await expect(page.locator(".view-lines").getByText("revokeFamily").first()).toBeVisible({ timeout: 20_000 });
      await expect(page.getByText("Opening the diff editor")).toHaveCount(0);
      await page.waitForTimeout(1_000);
      await capture(page, "diff", scheme, {
        around: [
          page.getByRole("heading", { name: "lf/oauth-refresh" }).last(),
          page.getByText("Changed files", { exact: true }),
          page.getByText("refresh.test.ts", { exact: true })
        ],
        across: [page.getByRole("button", { name: "Back to repository" }), page.locator(".view-lines").last()],
        padding: 12
      });
    });

    test("outputs", async ({ page }) => {
      await open(page, scheme, `#/repositories/repo-web/lanes/${encodeURIComponent("branch:lf/launch-brief")}`);
      await page.getByRole("button", { name: /^Outputs/ }).click();
      const dialog = page.getByRole("dialog", { name: "Outputs" });
      await expect(dialog).toBeVisible();
      await dialog.getByRole("button", { name: /launch-hero\.svg/ }).first().click();
      await expect(dialog.getByRole("img").first()).toBeVisible();
      await capture(page, "outputs", scheme, { around: [dialog], padding: 0 });
    });

    test("costs", async ({ page }) => {
      await open(page, scheme, "#/costs");
      await expect(page.getByRole("heading", { name: "Costs" })).toBeVisible();
      await capture(page, "costs", scheme, {
        around: [page.getByText("Spend", { exact: true }), page.getByText(/^Peak /), page.getByText("Fri", { exact: true })]
      });
    });
  });
}
