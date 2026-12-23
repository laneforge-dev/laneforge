import { useEffect, useState } from "react";
import { userEvent, within } from "storybook/test";
import { ApiError } from "../../../api/apiError";
import type { ApiClient } from "../../../api/apiClient";
import type { AgentEvent, AgentSession } from "../../../api/types/agents";
import type { PendingInput } from "../../../api/types/pendingInputs";
import type { RadarSnapshot } from "../../../api/types/radar";
import type { Repository } from "../../../api/types/repositories";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { pendingInputsStore } from "../../../domain/pendingInputs/pendingInputs";
import { agentEventsStore, agentHistoryStore, agentsLoadedStore, agentsStore, hostStore, radarStore, repositoriesStore } from "../../../state/stores";
import { agentCatalog, catalogAgent, changedFile, codexAgent, event, lane, repository, session, snapshot } from "../../../test/fixtures";
import { HomePage } from "../HomePage";

interface Scenario {
  repositories: Repository[];
  radar: Record<string, RadarSnapshot>;
  agents: AgentSession[];
  pending: PendingInput[];
  events: Record<string, AgentEvent[]>;
  answerError: ApiError | null;
}

const minute = 60_000;

function ago(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

export const api = repository({ id: "repo-api", name: "api-gateway", path: "/Users/dev/code/api-gateway", mainLaneId: "main-api" });

export const web = repository({ id: "repo-web", name: "website", path: "/Users/dev/code/website", mainLaneId: "main-web" });

function laneOf(repositoryId: string, name: string, files: string[] = []) {
  return lane({
    id: `lane-${name}`,
    repositoryId,
    name,
    branch: `lf/${name}`,
    worktreePath: `/Users/dev/lanes/${name}`,
    changedFiles: files.map((path, index) => ({ ...changedFile(path), additions: 12 * (index + 1), deletions: 3 }))
  });
}

function run(id: string, repositoryId: string, name: string, title: string, overrides: Partial<AgentSession> = {}): AgentSession {
  return session({ id, repositoryId, laneId: `lane-${name}`, cwd: `/Users/dev/lanes/${name}`, title, status: "Running", updatedAt: ago(2 * minute), ...overrides });
}

export function chat(sessionId: string, lines: Partial<AgentEvent>[]): AgentEvent[] {
  return lines.map((line, index) => event(index + 1, { sessionId, createdAt: ago((lines.length - index) * minute), ...line }));
}

export const approval: PendingInput = {
  id: "input-1",
  sessionId: "agent-oauth",
  kind: "Approval",
  source: "Managed",
  status: "Open",
  title: "Run the identity-provider integration tests?",
  detail: "dotnet test --filter OAuthRefresh",
  reason: null,
  toolName: "Bash",
  toolUseId: null,
  toolInput: JSON.stringify({ command: "dotnet test --filter OAuthRefresh" }),
  questions: [],
  laneId: "lane-oauth-refresh",
  action: "RunCommand",
  workingDirectory: "/Users/dev/lanes/oauth-refresh",
  canAllowForSession: true,
  isSubagent: false,
  createdAt: ago(minute),
  resolvedAt: null,
  decision: null
};

export const question: PendingInput = {
  ...approval,
  id: "input-2",
  sessionId: "agent-checkout",
  kind: "Question",
  title: "Keep the old coupon field or remove it?",
  detail: null,
  toolInput: null,
  action: "AnswerQuestions",
  workingDirectory: null,
  canAllowForSession: false,
  laneId: "lane-checkout-redesign",
  createdAt: ago(3 * minute),
  questions: [
    {
      header: "Coupon",
      question: "Keep the old coupon field or remove it?",
      multiSelect: false,
      options: [
        { label: "Keep it", description: "Leave the field below the summary." },
        { label: "Remove it", description: "Drop the field and its styles." }
      ]
    }
  ]
} as PendingInput;

export const loaded: Scenario = {
  repositories: [api, web],
  radar: {
    [api.id]: snapshot({
      repositoryId: api.id,
      lanes: [
        laneOf(api.id, "oauth-refresh", ["src/auth/tokenRefresh.ts", "src/auth/errors.ts", "src/http/client.ts"]),
        laneOf(api.id, "retry-policy", ["src/http/retry.ts", "src/http/client.ts"]),
        laneOf(api.id, "schema-v2", ["db/migrations/0042.sql"])
      ],
      overlaps: [
        {
          path: "src/http/client.ts",
          risk: "Low",
          summary: { code: "Overlap.Low", text: "Both lanes edit the HTTP client.", values: {} },
          lanes: [
            { laneId: "lane-oauth-refresh", laneName: "oauth-refresh", changeKind: "Modified", committed: true, uncommitted: false },
            { laneId: "lane-retry-policy", laneName: "retry-policy", changeKind: "Modified", committed: false, uncommitted: true }
          ]
        }
      ]
    }),
    [web.id]: snapshot({
      repositoryId: web.id,
      lanes: [laneOf(web.id, "checkout-redesign", ["src/checkout/Summary.tsx"]), laneOf(web.id, "docs-sync", ["docs/retry.md", "docs/limits.md"])]
    })
  },
  agents: [
    run("agent-oauth", api.id, "oauth-refresh", "Fix OAuth token refresh", { agentId: "codex", status: "Idle", updatedAt: ago(minute) }),
    run("agent-retry", api.id, "retry-policy", "Retry policy for provider calls"),
    run("agent-schema", api.id, "schema-v2", "Schema v2 migration", { status: "Idle", reviewedSequence: 1, lastResponseSequence: 2, updatedAt: ago(14 * minute) }),
    run("agent-checkout", web.id, "checkout-redesign", "Checkout redesign", { status: "Idle", updatedAt: ago(3 * minute) }),
    run("agent-docs", web.id, "docs-sync", "Docs sync", { kind: "Observed", isConnected: true, agentId: "codex" })
  ],
  pending: [approval, question],
  events: {
    "agent-oauth": chat("agent-oauth", [
      { kind: "Prompt", text: "Fix OAuth token refresh after provider timeouts. Start with the UTC bug." },
      { kind: "Text", text: "The UTC normalization fix is ready and the targeted tests pass. I want to run the identity-provider integration tests next." }
    ]),
    "agent-retry": chat("agent-retry", [
      { kind: "Prompt", text: "Add a retry policy for provider calls." },
      { kind: "ToolUse", toolName: "Bash", toolUseId: "use-1", toolInput: JSON.stringify({ command: "pnpm test provider" }) },
      { kind: "Text", text: "Running the provider test suite with the new backoff." }
    ]),
    "agent-schema": chat("agent-schema", [{ kind: "Text", text: "Pull request #88 is open. Both review comments are addressed." }, { kind: "Text", text: "Rebased on main, all 212 tests pass." }]),
    "agent-checkout": chat("agent-checkout", [{ kind: "Text", text: "The new layout is in. The old coupon field still renders below the summary." }]),
    "agent-docs": chat("agent-docs", [{ kind: "Text", text: "Updating the retry section in three docs pages." }])
  },
  answerError: null
};

export const quiet: Scenario = {
  ...loaded,
  pending: [],
  agents: loaded.agents.map((agent) => ({ ...agent, reviewedSequence: agent.lastResponseSequence ?? null })),
  radar: { ...loaded.radar, [api.id]: { ...loaded.radar[api.id], overlaps: [] } }
};

export const baseConflict: Scenario = {
  ...quiet,
  radar: {
    ...quiet.radar,
    [api.id]: {
      ...quiet.radar[api.id],
      lanes: quiet.radar[api.id].lanes.map((item) =>
        item.name === "schema-v2" ? { ...item, behindBy: 3, aheadBy: 2, baseConflictFiles: ["db/migrations/0042.sql", "src/db/schema.ts"] } : item
      )
    }
  }
};

function buildClient(scenario: Scenario): ApiClient {
  const eventsOf = (id: string) => scenario.events[id] ?? [];
  return {
    getAgentEventTail: async (id: string) => eventsOf(id),
    getAgentEvents: async (id: string, after: number) => eventsOf(id).filter((item) => item.sequence > after),
    getAgentEventsBefore: async () => [],
    sendMessage: async (id: string) => scenario.agents.find((agent) => agent.id === id),
    markAgentRead: async (id: string) => scenario.agents.find((agent) => agent.id === id),
    answerPendingInput: async (id: string) => {
      if (scenario.answerError) {
        throw scenario.answerError;
      }
      return { ...scenario.pending.find((input) => input.id === id), status: "Answered" };
    }
  } as unknown as ApiClient;
}

function seed(scenario: Scenario) {
  hostStore.set({ kind: "connected", client: buildClient(scenario), streamConnected: true });
  agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: [catalogAgent(), codexAgent()] }) });
  repositoriesStore.set(scenario.repositories);
  radarStore.set(scenario.radar);
  agentsStore.set(Object.fromEntries(scenario.agents.map((agent) => [agent.id, agent])));
  agentsLoadedStore.set(true);
  pendingInputsStore.set(scenario.pending);
  agentEventsStore.set({});
  agentHistoryStore.set({});
}

function reset() {
  hostStore.set({ kind: "starting" });
  agentCatalogStore.set(initialAgentCatalogState);
  repositoriesStore.set([]);
  radarStore.set({});
  agentsStore.set({});
  agentsLoadedStore.set(false);
  pendingInputsStore.set([]);
  agentEventsStore.set({});
  agentHistoryStore.set({});
}

export function Seeded({ scenario, width }: { scenario: Scenario; width?: number }) {
  useState(() => seed(scenario));
  useEffect(() => reset, []);
  return (
    <div className="h-[860px]" style={width ? { width } : undefined}>
      <HomePage />
    </div>
  );
}

export const markdownScenario: Scenario = {
  ...quiet,
  agents: quiet.agents.map((agent) => (agent.id === "agent-oauth" ? { ...agent, title: "Fix **OAuth** refresh in `tokenRefresh.ts`" } : agent)),
  events: {
    ...quiet.events,
    "agent-oauth": chat("agent-oauth", [
      { kind: "Prompt", text: "## Task\n\nFix the refresh for [API-12](https://github.com/acme/api/issues/131)." },
      { kind: "Text", text: "**Done.** The expiry is now normalized in `tokenRefresh.ts`:\n\n- UTC parsing\n- one retry on timeout" }
    ])
  }
};

export async function openStatusFilter(canvasElement: HTMLElement) {
  const body = within(canvasElement.ownerDocument.body);
  await userEvent.click(await within(canvasElement).findByRole("button", { name: /^Filter/ }));
  await userEvent.click(await body.findByRole("menuitem", { name: "Status" }));
  return body;
}

export async function filterByStatus(canvasElement: HTMLElement, status: string) {
  const body = await openStatusFilter(canvasElement);
  await userEvent.click(await body.findByRole("menuitemcheckbox", { name: new RegExp(`^${status}`) }));
  await userEvent.keyboard("{Escape}");
  await userEvent.keyboard("{Escape}");
}

export function laneRowNames(canvasElement: HTMLElement) {
  return [...canvasElement.querySelectorAll("[data-lane-row] [data-lane-name]")].map((name) => name.textContent);
}

export function laneRowCount(canvasElement: HTMLElement) {
  return within(canvasElement).getAllByRole("listitem").filter((item) => item.hasAttribute("data-lane-row")).length;
}

export const statesScenario: Scenario = {
  ...loaded,
  radar: {
    ...loaded.radar,
    [web.id]: snapshot({
      repositoryId: web.id,
      lanes: [
        laneOf(web.id, "checkout-redesign", ["src/checkout/Summary.tsx"]),
        laneOf(web.id, "docs-sync", ["docs/retry.md", "docs/limits.md"]),
        laneOf(web.id, "image-cdn", ["src/images/loader.ts"]),
        laneOf(web.id, "legacy-forms"),
        laneOf(web.id, "metrics-export")
      ]
    })
  },
  agents: [
    ...loaded.agents,
    run("agent-cdn", web.id, "image-cdn", "Move images to the CDN", { status: "Failed", updatedAt: ago(20 * minute) }),
    run("agent-forms", web.id, "legacy-forms", "Remove the legacy forms", { status: "Idle", deletionPending: true })
  ],
  events: {
    ...loaded.events,
    "agent-cdn": chat("agent-cdn", [
      { kind: "Prompt", text: "Move the product images to the CDN." },
      { kind: "Error", text: "The agent stopped: the usage limit was reached." }
    ])
  }
};

export function laneRow(canvasElement: HTMLElement, name: string) {
  return within(canvasElement).findByRole("button", { name: new RegExp(`^${name}`) });
}
