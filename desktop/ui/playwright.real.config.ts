import { defineConfig, devices, type PlaywrightTestConfig, type ReporterDescription } from "@playwright/test";
import type { LaneforgeTestOptions } from "./e2e-real/support/fixtures";


const slowRunner = process.platform === "win32";

const wide = { width: 1360, height: 860 };
const narrow = { width: 800, height: 700 };

const reporters: ReporterDescription[] = [
  ...(process.env.CI ? ([["github"]] as ReporterDescription[]) : []),
  ["list"],
  ["./e2e-real/actions/coverageReporter.ts"]
];

export const baseConfig: PlaywrightTestConfig<LaneforgeTestOptions> = {
  testDir: "./e2e-real",
  globalSetup: "./e2e-real/globalSetup.ts",
  fullyParallel: true,
  workers: process.env.CI ? 2 : "50%",
  forbidOnly: Boolean(process.env.CI),
  retries: 0,
  timeout: slowRunner ? 120_000 : 60_000,
  expect: { timeout: slowRunner ? 30_000 : 15_000 },
  reporter: reporters,
  outputDir: "./test-results/e2e-real",
  use: {
    ...devices["Desktop Chrome"],
    trace: "retain-on-failure",
    video: "retain-on-failure",
    screenshot: "only-on-failure",
    actionTimeout: slowRunner ? 30_000 : 15_000
  }
};

const narrowSpecs = ["home.spec.ts", "chat.spec.ts", "needsYou.spec.ts", "ship.spec.ts", "limits.spec.ts"];

export default defineConfig<LaneforgeTestOptions>({
  ...baseConfig,
  grepInvert: /@real-agents/,
  projects: [
    { name: "light-wide", use: { colorScheme: "light", viewport: wide } },
    { name: "dark-wide", use: { colorScheme: "dark", viewport: wide } },
    { name: "light-narrow", testMatch: narrowSpecs, use: { colorScheme: "light", viewport: narrow } },
    { name: "dark-narrow", testMatch: narrowSpecs, use: { colorScheme: "dark", viewport: narrow } }
  ]
});
