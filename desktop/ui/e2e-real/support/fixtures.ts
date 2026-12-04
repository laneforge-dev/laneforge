import { test as base, type Page } from "@playwright/test";
import { LaneforgeEnvironment } from "./laneforgeEnvironment";

export const test = base.extend<object, { laneforge: LaneforgeEnvironment; app: Page }>({
  laneforge: [
    async ({}, use) => {
      const keepFiles = Boolean(process.env.LANEFORGE_E2E_KEEP);
      const environment = await LaneforgeEnvironment.start();
      await use(environment);
      if (keepFiles) {
        console.log(`Kept E2E sandbox at ${environment.sandbox.root}`);
      }
      await environment.stop(keepFiles);
    },
    { scope: "worker", timeout: 180_000 }
  ],
  app: [
    async ({ browser, laneforge }, use) => {
      const context = await browser.newContext({ baseURL: laneforge.ui.url, viewport: { width: 1440, height: 900 } });
      const page = await context.newPage();
      await use(page);
      await context.close();
    },
    { scope: "worker" }
  ]
});

export { expect } from "@playwright/test";
