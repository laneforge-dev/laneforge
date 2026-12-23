import { defineConfig, devices } from "@playwright/test";
import { benchHostPort, benchToken } from "./bench/mockHost";

const uiPort = 4183;

export default defineConfig({
  testDir: "./bench/scenarios",
  testMatch: "**/*.scenario.ts",
  fullyParallel: false,
  workers: 1,
  retries: 0,
  timeout: 600_000,
  reporter: "list",
  use: {
    ...devices["Desktop Chrome"],
    channel: "chromium",
    baseURL: `http://127.0.0.1:${uiPort}`,
    viewport: { width: 1440, height: 900 },
    trace: "off"
  },
  webServer: {
    command: `pnpm exec vite build --config vite.bench.config.ts && pnpm exec vite preview --config vite.bench.config.ts --host 127.0.0.1 --port ${uiPort} --strictPort`,
    env: { VITE_HOST_PORT: String(benchHostPort), VITE_HOST_TOKEN: benchToken },
    url: `http://127.0.0.1:${uiPort}`,
    reuseExistingServer: false,
    timeout: 300_000
  }
});
