import { execFileSync } from "node:child_process";
import { test as base, expect } from "@playwright/test";
import type { ApiClient } from "../../src/api/apiClient";
import { pagesFor, type Pages } from "../pages";
import { PageGuards } from "./guards";
import { LaneforgeEnvironment } from "./laneforgeEnvironment";
import type { AgentInstall } from "./sandbox";
import { Seeder } from "./seed";

export type AgentSetup = AgentInstall | "real";

export interface LaneforgeTestOptions {
  agents: AgentSetup;
}

interface LaneforgeTestFixtures {
  resetState: void;
  api: ApiClient;
  seed: Seeder;
  guards: PageGuards;
  pages: Pages;
}

interface LaneforgeWorkerFixtures {
  laneforge: LaneforgeEnvironment;
}

function realExecutable(name: string): string {
  const finder = process.platform === "win32" ? "where.exe" : "/usr/bin/which";
  return execFileSync(finder, [name], { encoding: "utf8" }).split(/\r?\n/)[0].trim();
}

export const test = base.extend<LaneforgeTestFixtures & LaneforgeTestOptions, LaneforgeWorkerFixtures>({
  agents: ["fake", { option: true }],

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

  resetState: [
    async ({ laneforge, agents }, use, testInfo) => {
      const hostAtStart = laneforge.host;
      const logStart = hostAtStart.log.length;
      await laneforge.reset(agents === "missing" ? "missing" : "fake");
      if (agents === "real") {
        await laneforge.client().updateSettings({
          agents: [
            { agentId: "claude-code", executablePath: process.env.LANEFORGE_E2E_CLAUDE ?? realExecutable("claude") },
            { agentId: "codex", executablePath: process.env.LANEFORGE_E2E_CODEX ?? realExecutable("codex") }
          ]
        });
      }
      await use();
      if (testInfo.status !== testInfo.expectedStatus) {
        const host = laneforge.host;
        const hostLog = host.log.slice(host === hostAtStart ? logStart : 0).join("");
        await testInfo.attach("host.log", { body: hostLog, contentType: "text/plain" });
        console.log(`host log during the failed test:\n${hostLog.split(/\r?\n/).slice(-400).join("\n")}`);
      }
    },
    { auto: true }
  ],

  baseURL: async ({ laneforge }, use) => {
    await use(laneforge.ui.url);
  },

  api: async ({ laneforge, resetState }, use) => {
    void resetState;
    await use(laneforge.client());
  },

  seed: async ({ api, laneforge }, use) => {
    await use(new Seeder(api, laneforge.sandbox));
  },

  pages: async ({ page }, use) => {
    await use(pagesFor(page));
  },

  guards: [
    async ({ context, laneforge, resetState }, use) => {
      void resetState;
      const guards = new PageGuards(context, () => laneforge.hostUrl);
      await use(guards);
      expect(guards.problems, "console errors, unhandled rejections and duplicate GETs").toEqual([]);
    },
    { auto: true }
  ]
});

export { expect };
