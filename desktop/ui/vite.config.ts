import { configDefaults, defineConfig } from "vitest/config";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import { storybookTest } from "@storybook/addon-vitest/vitest-plugin";
import { playwright } from "@vitest/browser-playwright";
import path from "node:path";

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: { "@": path.resolve(import.meta.dirname, "./src") }
  },
  clearScreen: false,
  server: {
    port: 1420,
    strictPort: true,
    host: "localhost",
    watch: { ignored: [path.resolve(import.meta.dirname, "../shell") + "/**"] },
    warmup: {
      clientFiles: [
        "./src/main.tsx",
        "./src/features/home/HomePage.tsx",
        "./src/features/tasks/TasksPage.tsx",
        "./src/app/RepositoriesRoute.tsx",
        "./src/features/settings/SettingsView.tsx",
        "./src/features/diff/MonacoDiff.tsx",
        "./src/features/diff/ExpandedMonacoDiff.tsx"
      ]
    }
  },
  build: {
    chunkSizeWarningLimit: 3000
  },
  test: {
    projects: [
      {
        extends: true,
        test: {
          name: "unit",
          environment: "jsdom",
          testTimeout: 15_000,
          sequence: { groupOrder: 0 },
          setupFiles: ["./src/test/setup.ts"],
          exclude: [...configDefaults.exclude, "e2e/**", "e2e-real/**", "screenshots/**"],
          css: false
        }
      },
      {
        extends: true,
        plugins: [storybookTest({ configDir: path.join(import.meta.dirname, ".storybook") })],
        test: {
          name: "storybook",
          sequence: { groupOrder: 1 },
          browser: {
            enabled: true,
            headless: true,
            provider: playwright({ contextOptions: { reducedMotion: "reduce" } }),
            instances: [{ browser: "chromium" }]
          }
        }
      }
    ]
  }
});
