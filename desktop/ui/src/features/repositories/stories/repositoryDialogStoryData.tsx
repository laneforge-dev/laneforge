import { useEffect, useState, type ReactNode } from "react";
import { within } from "storybook/test";
import type { ApiClient } from "../../../api/apiClient";
import type { LaneDeletionPreview } from "../../../api/types/laneDeletions";
import type { DiscoverRepositoriesResponse } from "../../../api/types/repositories";
import type { ScanSessionsResponse } from "../../../api/types/sessionImports";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { initialTasksState, tasksStore } from "../../../domain/tasks/taskStore";
import { hostStore, radarStore, repositoriesStore, uiStore, type UiState } from "../../../state/stores";
import { agentCatalog, catalogAgent, codexAgent, lane, mainLane, repository, snapshot } from "../../../test/fixtures";

export const minute = 60_000;
const day = 24 * 60 * minute;

export function ago(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

export function never<T>(): Promise<T> {
  return new Promise<T>(() => undefined);
}

export const dialogApi = repository({ id: "repo-api", name: "api-gateway", path: "/Users/dev/code/api-gateway", mainLaneId: "main-api", taskPrefix: "API" });
const web = repository({ id: "repo-web", name: "web-app", path: "/Users/dev/code/web-app", mainLaneId: "main-web" });

const apiSnapshot = snapshot({
  repositoryId: dialogApi.id,
  lanes: [
    mainLane({ id: "main-api", repositoryId: dialogApi.id }),
    lane({ id: "lane-oauth-refresh", repositoryId: dialogApi.id, name: "oauth-refresh", branch: "lf/oauth-refresh", worktreePath: "/Users/dev/lanes/oauth-refresh" })
  ]
});

export const deletion: LaneDeletionPreview = {
  laneId: "lane-oauth-refresh",
  worktreePath: "/Users/dev/lanes/oauth-refresh",
  branch: "lf/oauth-refresh",
  canRemoveWorktree: true,
  pending: null,
  runs: [
    {
      id: "agent-oauth",
      agentId: "claude-code",
      title: "Fix OAuth token refresh",
      running: false,
      transcripts: ["~/.claude/projects/-Users-dev-lanes-oauth-refresh/5f2c1a.jsonl"],
      agentFiles: ["~/.claude/todos/5f2c1a.json"],
      attachments: 2
    },
    { id: "agent-oauth-2", agentId: "codex", title: "Add a retry on timeout", running: false, transcripts: ["~/.codex/sessions/2026/12/19/rollout-9a1e.jsonl"], agentFiles: [], attachments: 0 }
  ]
};

export const discovered: DiscoverRepositoriesResponse = {
  path: "/Users/dev/code",
  maxDepth: 3,
  repositories: [
    { path: "/Users/dev/code/api-gateway", name: "api-gateway", relativePath: "api-gateway", branch: "main", lastCommitAt: ago(2 * 60 * minute), baseBranch: "main", repositoryId: dialogApi.id },
    { path: "/Users/dev/code/billing", name: "billing", relativePath: "billing", branch: "main", lastCommitAt: ago(day), baseBranch: "main", repositoryId: null },
    { path: "/Users/dev/code/clients/ios-app", name: "ios-app", relativePath: "clients/ios-app", branch: "develop", lastCommitAt: ago(3 * day), baseBranch: "develop", repositoryId: null },
    { path: "/Users/dev/code/clients/docs-site", name: "docs-site", relativePath: "clients/docs-site", branch: "gh-pages", lastCommitAt: ago(40 * day), baseBranch: null, repositoryId: null },
    { path: "/Users/dev/code/sandbox", name: "sandbox", relativePath: "sandbox", branch: null, lastCommitAt: null, baseBranch: null, repositoryId: null }
  ]
};

export const sessionsScan: ScanSessionsResponse = {
  folders: [
    {
      path: "/Users/dev/code/api-gateway",
      state: "Registered",
      repositoryId: dialogApi.id,
      laneId: "main-api",
      repositoryPath: dialogApi.path,
      sessions: [
        { agentId: "claude-code", externalSessionId: "c-1", title: "Rate limit headers for public routes", lastActivityAt: ago(35 * minute), imported: false, sessionId: null, branch: "main" },
        { agentId: "codex", externalSessionId: "x-1", title: null, firstPrompt: "Why does the webhook test time out on CI?", lastActivityAt: ago(5 * 60 * minute), imported: false, sessionId: null, branch: "main" }
      ]
    },
    {
      path: "/Users/dev/code/billing",
      state: "GitRepository",
      repositoryId: null,
      laneId: null,
      repositoryPath: "/Users/dev/code/billing",
      sessions: [{ agentId: "claude-code", externalSessionId: "c-2", title: "Stripe invoice export", lastActivityAt: ago(2 * day), imported: false, sessionId: null, branch: "lf/invoices" }]
    },
    {
      path: "/Users/dev/notes",
      state: "NotGit",
      repositoryId: null,
      laneId: null,
      repositoryPath: null,
      sessions: [{ agentId: "claude-code", externalSessionId: "c-3", title: "Summarize the Q4 planning notes", lastActivityAt: ago(4 * day), imported: false, sessionId: null }]
    }
  ]
};

interface DialogScenario {
  ui?: Partial<UiState>;
  client?: Record<string, (...args: never[]) => Promise<unknown>>;
}

function seed(scenario: DialogScenario) {
  const methods = scenario.client ?? {};
  const client = new Proxy({} as ApiClient, { get: (_, name: string) => methods[name] ?? (async () => []) });
  hostStore.set({ kind: "connected", client, streamConnected: true });
  agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: [catalogAgent(), codexAgent()] }) });
  repositoriesStore.set([dialogApi, web]);
  radarStore.set({ [dialogApi.id]: apiSnapshot });
  tasksStore.set(initialTasksState);
  uiStore.set((current) => ({ ...current, ...scenario.ui }));
}

function reset() {
  uiStore.set((current) => ({ ...current, importSessions: null, scanFolder: null, initializeGit: null }));
  hostStore.set({ kind: "starting" });
  agentCatalogStore.set(initialAgentCatalogState);
  repositoriesStore.set([]);
  radarStore.set({});
  tasksStore.set(initialTasksState);
}

export function SeededDialog({ scenario, children }: { scenario: DialogScenario; children: ReactNode }) {
  useState(() => seed(scenario));
  useEffect(() => reset, []);
  return <>{children}</>;
}

export function dialogIn(canvasElement: HTMLElement, name: string | RegExp) {
  return within(canvasElement.ownerDocument.body).findByRole("dialog", { name });
}

export async function alertDialog(canvasElement: HTMLElement, name: string) {
  return within(await within(canvasElement.ownerDocument.body).findByRole("alertdialog", { name }));
}

export function dialogParameters(description: string) {
  return { layout: "fullscreen", docs: { description: { component: `${description} Stores and the host client are mocked.` } } };
}
