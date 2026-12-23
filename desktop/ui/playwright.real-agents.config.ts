import { defineConfig } from "@playwright/test";
import type { LaneforgeTestOptions } from "./e2e-real/support/fixtures";
import { baseConfig } from "./playwright.real.config";

export default defineConfig<LaneforgeTestOptions>({
  ...baseConfig,
  workers: 1,
  timeout: 300_000,
  expect: { timeout: 120_000 },
  reporter: [["list"]],
  outputDir: "./test-results/e2e-real-agents",
  grep: /@real-agents/,
  projects: [{ name: "real-agents", use: { colorScheme: "light", viewport: { width: 1360, height: 860 }, agents: "real" } }]
});
