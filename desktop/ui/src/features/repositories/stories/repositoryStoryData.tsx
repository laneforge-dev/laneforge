import { useEffect, useState } from "react";
import type { ApiClient } from "../../../api/apiClient";
import type { AgentEvent, AgentSession } from "../../../api/types/agents";
import type { GetLaneTokensResponse, LaneTokens } from "../../../api/types/laneTokens";
import type { LaneGitStatus, LanePullRequestStatus } from "../../../api/types/laneGit";
import type { PendingInput } from "../../../api/types/pendingInputs";
import type { RadarSnapshot } from "../../../api/types/radar";
import type { Repository } from "../../../api/types/repositories";
import { AppLanePanes } from "../../../app/AppLanePanes";
import { TooltipProvider } from "@/components/ui/tooltip";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { pendingInputsStore } from "../../../domain/pendingInputs/pendingInputs";
import { isRepositoriesRoute } from "../../../router/route";
import { useRoute } from "../../../router/useRoute";
import { agentEventsStore, agentHistoryStore, agentsLoadedStore, agentsStore, hostStore, radarStore, repositoriesStore } from "../../../state/stores";
import { agentCatalog, catalogAgent, changedFile, codexAgent, event, lane, repository, session, snapshot } from "../../../test/fixtures";
import { laneGitStore } from "../../../domain/laneGit/laneGitStore";
import { RepositoriesPage } from "../RepositoriesPage";

export interface RepositoryScenario {
  hash: string;
  repositories: Repository[];
  radar: Record<string, RadarSnapshot>;
  agents: AgentSession[];
  events: Record<string, AgentEvent[]>;
  git: LaneGitStatus | null;
  pullRequest: LanePullRequestStatus;
  pendingInputs?: PendingInput[];
  gitReady?: Promise<void>;
  laneTokens?: GetLaneTokensResponse;
}

const minute = 60_000;

function ago(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

export const api = repository({ id: "repo-api", name: "api-gateway", path: "/Users/dev/code/api-gateway", mainLaneId: "main-api", taskPrefix: "API", taskPrefixes: ["API", "UI", "OPS"] });

function laneOf(name: string, files: string[], overrides: Parameters<typeof lane>[0] = {}) {
  return lane({
    id: `lane-${name}`,
    repositoryId: api.id,
    name,
    branch: `lf/${name}`,
    worktreePath: `/Users/dev/lanes/${name}`,
    changedFiles: files.map((path, index) => ({ ...changedFile(path), additions: 14 * (index + 1), deletions: 3 })),
    ...overrides
  });
}

const lanes = [
  lane({ id: "main-api", repositoryId: api.id, name: "main", branch: "main", kind: "Main", worktreePath: api.path, changedFiles: [] }),
  laneOf("oauth-refresh", ["src/auth/tokenRefresh.ts", "src/auth/errors.ts", "src/http/client.ts"]),
  laneOf("retry-policy", ["src/http/client.ts", "src/http/retry.ts"]),
  laneOf("edit-the-webhook-signature-verification", ["src/webhooks/verify.ts"])
];

export const loadedRadar: RadarSnapshot = snapshot({
  repositoryId: api.id,
  baseBranch: "main",
  analyzedAt: ago(2 * minute),
  lanes,
  overlaps: [
    {
      path: "src/http/client.ts",
      lanes: [lanes[1], lanes[2]].map((entry) => ({ laneId: entry.id, laneName: entry.name, changeKind: "Modified", committed: true, uncommitted: false })),
      risk: "High",
      summary: { code: "Overlap.SameLines", text: "oauth-refresh and retry-policy edit lines 36–48", values: { lanes: "oauth-refresh, retry-policy", start: "36", end: "48" } }
    }
  ]
} as Partial<RadarSnapshot>);

export const oauthRun = session({
  id: "agent-oauth",
  repositoryId: api.id,
  laneId: "lane-oauth-refresh",
  cwd: "/Users/dev/lanes/oauth-refresh",
  title: "Fix OAuth token refresh after provider timeouts",
  agentId: "codex",
  status: "Idle",
  mode: "acceptEdits",
  totalCostUsd: 0.42,
  updatedAt: ago(3 * minute)
});

export const oauthEvents: AgentEvent[] = [
  event(1, { sessionId: oauthRun.id, kind: "Prompt", text: "API-12: Fix OAuth token refresh after provider timeouts. Start with the UTC bug.", createdAt: ago(40 * minute) }),
  event(2, {
    sessionId: oauthRun.id,
    kind: "Text",
    text: "The expiry comes back in local time from the provider, so the refresh window is off by the UTC offset. I normalized it and added one retry on timeout.",
    createdAt: ago(38 * minute)
  })
];

export const cleanGit: LaneGitStatus = {
  branch: "lf/oauth-refresh",
  baseBranch: "main",
  aheadOfBase: 3,
  behindBase: 1,
  upstream: "origin/lf/oauth-refresh",
  aheadOfUpstream: 1,
  behindUpstream: 0,
  hasRemote: true,
  uncommittedFiles: [{ path: "src/auth/errors.ts", changeKind: "Modified" }],
  operation: "None",
  conflictedFiles: [],
  conflictMarkersRemain: false,
  agentRunning: false,
  localMergeBlocker: null,
  commitSubjects: ["Normalize token expiry to UTC", "Retry once on provider timeout"]
};

export const loadedScenario: RepositoryScenario = {
  hash: `#/repositories/${api.id}`,
  repositories: [api],
  radar: { [api.id]: loadedRadar },
  agents: [oauthRun],
  events: { [oauthRun.id]: oauthEvents },
  git: cleanGit,
  pullRequest: { gitHub: "Available", message: null, pullRequest: null }
};

function usageLane(laneId: string, laneName: string, agentId: string, tokens: number, costUsd: number | null, removed = false): LaneTokens {
  return { laneId, repositoryId: api.id, repositoryName: api.name, laneName, branch: removed ? null : `lf/${laneName}`, kind: "Branch", removed, agentId, tokens, costUsd, costEstimated: false };
}

const usageLanes = [
  usageLane("lane-oauth-refresh", "oauth-refresh", "codex", 48_200, 0.38),
  usageLane("lane-retry-policy", "retry-policy", "claude-code", 3_100, 0.02),
  usageLane("lane-old-spike", "old-spike", "claude-code", 1_000, 0.01, true)
];

export const usageScenario: RepositoryScenario = {
  ...loadedScenario,
  hash: `#/repositories/${api.id}/usage`,
  laneTokens: { from: ago(5 * 60 * minute), to: ago(0), totalTokens: usageLanes.reduce((sum, entry) => sum + entry.tokens, 0), lanes: usageLanes }
};

function buildClient(scenario: RepositoryScenario): ApiClient {
  const methods: Record<string, (...args: never[]) => Promise<unknown>> = {
    getAgent: async (id: string) => scenario.agents.find((agent) => agent.id === id),
    getAgentEventTail: async (id: string) => scenario.events[id] ?? [],
    getAgentEvents: async () => [],
    getAgentMedia: async () => ({ items: [], total: 2 }),
    getLaneGitStatus: async () => {
      await scenario.gitReady;
      return scenario.git;
    },
    getLanePullRequest: async () => {
      await scenario.gitReady;
      return scenario.pullRequest;
    },
    getTasks: async () => [],
    getRepositoryLabels: async () => [],
    getTaskPrefixes: async () => [
      { prefix: "API", isDefault: true, taskCount: 12, firstNumber: 1, lastNumber: 12 },
      { prefix: "UI", isDefault: false, taskCount: 3, firstNumber: 1, lastNumber: 3 },
      { prefix: "OPS", isDefault: false, taskCount: 0, firstNumber: null, lastNumber: null }
    ],
    addTaskPrefix: async (_: string, prefix: string) => ({ ...api, taskPrefixes: [...(api.taskPrefixes ?? []), prefix] }),
    makeDefaultTaskPrefix: async (_: string, prefix: string) => ({ ...api, taskPrefix: prefix }),
    removeTaskPrefix: async (_: string, prefix: string) => ({ ...api, taskPrefixes: (api.taskPrefixes ?? []).filter((candidate) => candidate !== prefix) }),
    getUsageLimits: async () => ({ agents: [] }),
    getLaneTokens: async () => scenario.laneTokens ?? { from: ago(5 * 60 * minute), to: ago(0), totalTokens: 0, lanes: [] }
  };
  return new Proxy({} as ApiClient, {
    get: (_, name: string) => methods[name] ?? (async () => [])
  });
}

function seed(scenario: RepositoryScenario) {
  window.location.hash = scenario.hash;
  hostStore.set({ kind: "connected", client: buildClient(scenario), streamConnected: true });
  agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: [catalogAgent(), codexAgent()] }) });
  repositoriesStore.set(scenario.repositories);
  radarStore.set(scenario.radar);
  agentsStore.set(Object.fromEntries(scenario.agents.map((agent) => [agent.id, agent])));
  agentsLoadedStore.set(true);
  pendingInputsStore.set(scenario.pendingInputs ?? []);
  agentEventsStore.set({});
  agentHistoryStore.set({});
  laneGitStore.set({});
}

function reset() {
  hostStore.set({ kind: "starting" });
  agentCatalogStore.set(initialAgentCatalogState);
  repositoriesStore.set([]);
  radarStore.set({});
  agentsStore.set({});
  agentsLoadedStore.set(false);
  agentEventsStore.set({});
  agentHistoryStore.set({});
  laneGitStore.set({});
  window.location.hash = "";
}

function RoutedPage() {
  const route = useRoute();
  return isRepositoriesRoute(route) ? <RepositoriesPage route={route} /> : null;
}

export function SeededRepositories({ scenario }: { scenario: RepositoryScenario }) {
  useState(() => seed(scenario));
  useEffect(() => reset, []);
  return (
    <AppLanePanes>
      <TooltipProvider>
        <div className="h-[820px]">
          <RoutedPage />
        </div>
      </TooltipProvider>
    </AppLanePanes>
  );
}

export function repositoryPageParameters(description: string) {
  return { layout: "fullscreen", docs: { description: { component: `${description} Stores and the host client are mocked.` } } };
}
