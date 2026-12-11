import { defineConfig } from "@playwright/test";
import base from "./playwright.screenshots.config";

// Captures the full-window slides for the laneforge.dev carousel: a 1104×621 window at 2× scale gives 2208×1242 PNGs,
// twice the 1102 px slot, so text stays sharp at DPR 1 and on retina screens.
// Run with `pnpm screenshots:website`; set SCREENSHOT_DIR to the website's src/assets folder.
export default defineConfig({
  ...base,
  testMatch: "website.spec.ts",
  use: {
    ...base.use,
    viewport: { width: 1104, height: 621 },
    deviceScaleFactor: 2
  }
});
