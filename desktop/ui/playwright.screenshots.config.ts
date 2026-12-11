import { defineConfig, devices } from "@playwright/test";

// Captures the README screenshots in docs/assets from the real UI against a mocked host with demo data.
// Run with `pnpm screenshots`.
export default defineConfig({
  testDir: "./screenshots",
  testMatch: "readme.spec.ts",
  fullyParallel: false,
  workers: 1,
  reporter: "list",
  use: {
    ...devices["Desktop Chrome"],
    baseURL: "http://127.0.0.1:4175",
    viewport: { width: 1200, height: 675 },
    deviceScaleFactor: 2
  },
  webServer: {
    command: "pnpm dev --host 127.0.0.1 --port 4175 --strictPort",
    env: { VITE_HOST_PORT: "4176", VITE_HOST_TOKEN: "screenshot-token" },
    url: "http://127.0.0.1:4175",
    reuseExistingServer: false,
    timeout: 120_000
  }
});
