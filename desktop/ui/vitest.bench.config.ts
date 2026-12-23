import { defineConfig } from "vitest/config";
import path from "node:path";

export default defineConfig({
  resolve: {
    alias: { "@": path.resolve(import.meta.dirname, "./src") }
  },
  test: {
    environment: "node",
    include: ["bench/unit/**/*.measure.ts"],
    testTimeout: 300_000,
    fileParallelism: false
  }
});
