import { defineConfig, devices } from "@playwright/test";

const uiBuild = "test-results/e2e-ui";

export default defineConfig({
  testDir: "./e2e",
  fullyParallel: true,
  forbidOnly: Boolean(process.env.CI),
  retries: process.env.CI ? 2 : 0,
  reporter: process.env.CI ? "github" : "list",
  use: {
    baseURL: "http://127.0.0.1:4173",
    trace: "on-first-retry"
  },
  projects: [
    {
      name: "chromium",
      use: { ...devices["Desktop Chrome"] }
    }
  ],
  webServer: {
    command: `pnpm exec vite build --outDir ${uiBuild} && pnpm exec vite preview --outDir ${uiBuild} --host 127.0.0.1 --port 4173 --strictPort`,
    env: { VITE_HOST_PORT: "4174", VITE_HOST_TOKEN: "e2e-token" },
    url: "http://127.0.0.1:4173",
    reuseExistingServer: !process.env.CI,
    timeout: 120_000
  }
});
