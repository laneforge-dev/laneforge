import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, fireEvent, userEvent, waitFor, within } from "storybook/test";
import type { ApiClient } from "../../../api/apiClient";
import type { AgentSession } from "../../../api/types/agents";
import type { PendingInput } from "../../../api/types/pendingInputs";
import type { Overlap, RadarSnapshot } from "../../../api/types/radar";
import type { TaskContract } from "../../../api/types/tasks";
import { agentCatalogStore, initialAgentCatalogState } from "../../../domain/agentCatalog/agentCatalogStore";
import { pendingInputsStore } from "../../../domain/pendingInputs/pendingInputs";
import { task } from "../../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../../domain/tasks/taskStore";
import { agentsStore, hostStore, radarStore, repositoriesStore } from "../../../state/stores";
import { agentCatalog, catalogAgent, changedFile, codexAgent, displayText, lane, mainLane, repository, session, snapshot } from "../../../test/fixtures";
import { RadarView } from "../lanes/RadarView";
import { LaneGitHostContext } from "../lanes/laneGitHost";

const minute = 60_000;

function ago(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

const api = repository({ id: "api", name: "api-gateway", path: "~/code/api-gateway", baseBranch: "main", mainLaneId: "api-main", taskPrefix: "API" });

function lineFiles(...entries: [string, number, number][]) {
  return entries.map(([path, additions, deletions]) => ({ ...changedFile(path), additions, deletions }));
}

function apiLane(name: string, overrides: Parameters<typeof lane>[0] = {}) {
  return lane({ id: name, repositoryId: "api", name: `${name}`, branch: `lf/${name}`, worktreePath: `~/code/api-gateway/.lanes/${name}`, ...overrides });
}

function overlap(path: string, lanes: string[], risk: Overlap["risk"]): Overlap {
  return {
    path,
    risk,
    summary: displayText(`${lanes.join(" and ")} change ${path}`),
    lanes: lanes.map((name) => ({ laneId: name, laneName: `lf/${name}`, changeKind: "Modified", committed: true, uncommitted: false }))
  };
}

const lanes = [
  mainLane({ id: "api-main", repositoryId: "api" }),
  apiLane("oauth-refresh", { changedFiles: lineFiles(["src/auth/errors.ts", 42, 8], ["src/http/client.ts", 12, 3], ["src/auth/tokens.ts", 30, 11]), aheadBy: 2 }),
  apiLane("retry-policy", { behindBy: 2, changedFiles: lineFiles(["src/auth/errors.ts", 7, 2], ["src/http/client.ts", 18, 4], ["src/http/retry.ts", 64, 0]) }),
  apiLane("rate-limit-headers", { aheadBy: 3, hasUncommittedChanges: true, changedFiles: lineFiles(["src/http/headers.ts", 22, 6]) }),
  apiLane("schema-v2", { operation: "Merge", conflictCount: 2, behindBy: 3, changedFiles: lineFiles(["src/auth/tokens.ts", 9, 4], ["db/migrations/index.ts", 31, 0], ["src/db/schema.ts", 14, 2]) }),
  apiLane("audit-log", { operation: "Merge", conflictCount: 3, behindBy: 4, changedFiles: lineFiles(["db/migrations/index.ts", 5, 1], ["src/db/schema.ts", 9, 2]) }),
  apiLane("billing-export", { behindBy: 2, aheadBy: 1, baseConflictFiles: ["src/billing/export.ts", "src/db/schema.ts"], changedFiles: lineFiles(["src/billing/export.ts", 21, 5]) }),
  apiLane("webhook-retries", { behindBy: 1, changedFiles: lineFiles(["src/webhooks/deliver.ts", 48, 12]) }),
  apiLane("session-cleanup", { behindBy: 9, aheadBy: 4, changedFiles: lineFiles(["src/auth/session.ts", 16, 20]), createdAt: ago(3 * 24 * 60 * minute) }),
  apiLane("metrics-export", { aheadBy: 0, createdAt: ago(20 * minute) }),
  apiLane("cache-warmup", { changedFiles: lineFiles(["src/cache/warm.ts", 12, 0]) }),
  apiLane("retry-policy-2", { aheadBy: 0, error: displayText("~/code/api-gateway/.lanes/retry-policy-2 was moved or deleted outside Laneforge.") })
];

const overlaps = [
  overlap("src/auth/errors.ts", ["oauth-refresh", "retry-policy"], "High"),
  overlap("src/http/client.ts", ["oauth-refresh", "retry-policy"], "High"),
  overlap("src/auth/tokens.ts", ["oauth-refresh", "schema-v2"], "High"),
  overlap("src/http/headers.ts", ["oauth-refresh", "rate-limit-headers"], "Low"),
  overlap("db/migrations/index.ts", ["schema-v2", "audit-log"], "Low"),
  overlap("src/db/schema.ts", ["schema-v2", "audit-log"], "Low")
];

const radar: RadarSnapshot = snapshot({ repositoryId: "api", analyzedAt: ago(2 * minute), lanes, overlaps });

function agentOn(id: string, laneId: string, overrides: Partial<AgentSession> = {}) {
  return session({ id, agentId: "claude-code", laneId, repositoryId: "api", cwd: `~/code/api-gateway/.lanes/${laneId}`, updatedAt: ago(5 * minute), ...overrides });
}

const agents = [
  agentOn("s-oauth", "oauth-refresh", { agentId: "codex", status: "Running", updatedAt: ago(minute) }),
  agentOn("s-retry", "retry-policy", { status: "Running", runPurpose: "UpdateFromBase", updatedAt: ago(0) }),
  agentOn("s-headers", "rate-limit-headers", { updatedAt: ago(90 * minute) }),
  agentOn("s-schema", "schema-v2", { updatedAt: ago(6 * minute) }),
  agentOn("s-audit", "audit-log", { agentId: "codex", status: "Running", runPurpose: "ResolveConflicts", updatedAt: ago(2 * minute) }),
  agentOn("s-billing", "billing-export", { updatedAt: ago(8 * minute) }),
  agentOn("s-webhook", "webhook-retries", { updatedAt: ago(12 * minute) }),
  agentOn("s-session", "session-cleanup", { agentId: "codex", updatedAt: ago(3 * 60 * minute) }),
  agentOn("s-cache", "cache-warmup", { status: "Failed", updatedAt: ago(25 * minute) })
];

const approval: PendingInput = {
  id: "input-webhook",
  sessionId: "s-webhook",
  laneId: "webhook-retries",
  kind: "Approval",
  source: "Managed",
  status: "Open",
  action: "RunCommand",
  title: "Run the webhook integration tests?",
  detail: "pnpm test webhooks",
  reason: null,
  workingDirectory: "~/code/api-gateway/.lanes/webhook-retries",
  toolName: "Bash",
  toolUseId: null,
  toolInput: null,
  questions: [],
  canAllowForSession: true,
  isSubagent: false,
  createdAt: ago(minute),
  resolvedAt: null,
  decision: null
};

const tasks: TaskContract[] = [
  task({ id: "t-12", repositoryId: "api", number: 12, key: "API-12", title: "Refresh OAuth tokens after provider timeouts", status: "in-progress", laneIds: ["oauth-refresh"] }),
  task({ id: "t-14", repositoryId: "api", number: 14, key: "API-14", title: "Map provider errors to retryable codes", status: "in-progress", laneIds: ["oauth-refresh"] }),
  task({ id: "t-21", repositoryId: "api", number: 21, key: "API-21", title: "Back off retries with jitter", status: "in-progress", laneIds: ["retry-policy"] }),
  task({ id: "t-30", repositoryId: "api", number: 30, key: "API-30", title: "Version the database schema", status: "review", laneIds: ["schema-v2"] }),
  task({ id: "t-33", repositoryId: "api", number: 33, key: "API-33", title: "Retry failed webhook deliveries", status: "in-progress", laneIds: ["webhook-retries"] }),
  task({ id: "t-40", repositoryId: "api", number: 40, key: "API-40", title: "Export request metrics", status: "todo" }),
  task({ id: "t-41", repositoryId: "api", number: 41, key: "API-41", title: "Warm the cache after deploys", status: "backlog" })
];

function buildClient(): ApiClient {
  const methods: Record<string, (...args: never[]) => Promise<unknown>> = {
    getRadar: async () => radar,
    getTasks: async () => tasks,
    getRepositoryLabels: async () => []
  };
  return new Proxy({} as ApiClient, { get: (_, name: string) => methods[name] ?? (async () => []) });
}

function seed() {
  hostStore.set({ kind: "connected", client: buildClient(), streamConnected: true });
  agentCatalogStore.set({ ...initialAgentCatalogState, loaded: true, catalog: agentCatalog({ agents: [catalogAgent(), codexAgent()] }) });
  repositoriesStore.set([api]);
  radarStore.set({ api: radar });
  agentsStore.set(Object.fromEntries(agents.map((agent) => [agent.id, agent])));
  pendingInputsStore.set([approval]);
  tasksStore.set({ byId: Object.fromEntries(tasks.map((entry) => [entry.id, entry])), loaded: true, loading: false, error: null });
}

function reset() {
  hostStore.set({ kind: "starting" });
  agentCatalogStore.set(initialAgentCatalogState);
  repositoriesStore.set([]);
  radarStore.set({});
  agentsStore.set({});
  pendingInputsStore.set([]);
  tasksStore.set(initialTasksState);
}

function NoGitHost() {
  return null;
}

function SeededLanes({ width }: { width?: number }) {
  useState(seed);
  useEffect(() => reset, []);
  return (
    <div className="flex h-[820px] flex-col" style={width ? { width } : undefined}>
      <LaneGitHostContext.Provider value={NoGitHost}>
        <RadarView repositoryId="api" section="lanes" />
      </LaneGitHostContext.Provider>
    </div>
  );
}

function table(canvasElement: HTMLElement) {
  return within(canvasElement).findByRole("table", { name: "Lanes" });
}

async function laneRow(canvasElement: HTMLElement, name: string) {
  return within(await table(canvasElement)).findByRole("row", { name: new RegExp(`^${name},`) });
}

const meta = {
  title: "App/Repository/Lane list",
  component: RadarView,
  args: { repositoryId: "api", section: "lanes" },
  render: () => <SeededLanes />,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Lane list of one repository: one row per lane with status, linked tasks, overlap partners, changes, ahead/behind against the base branch, last activity and row actions. Rows open the chat on click, support arrow keys, and open a context menu on right-click, the Menu key or Shift+F10. Stores and the host client are mocked."
      }
    }
  }
} satisfies Meta<typeof RadarView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const RowStates: Story = {
  play: async ({ canvasElement }) => {
    const rows = within(await table(canvasElement));
    await expect(await rows.findByRole("row", { name: /^webhook-retries, Needs you/ })).toBeVisible();
    await expect(rows.getByRole("row", { name: /^oauth-refresh, Running/ })).toBeVisible();
    await expect(rows.getByRole("row", { name: /^retry-policy, Updating from main/ })).toBeVisible();
    await expect(rows.getByRole("row", { name: /^audit-log, Resolving 3 conflicts/ })).toBeVisible();
    await expect(rows.getByRole("row", { name: /^schema-v2, Merge conflict · 2 files/ })).toBeVisible();
    const clash = rows.getByRole("row", { name: /^billing-export, Conflicts with main · 2 files/ });
    await expect(clash).toHaveAttribute("data-status", "conflict");
    await expect(within(clash).getByRole("button", { name: "Resolve with agent" })).toBeVisible();
    await expect(rows.getByRole("row", { name: /^rate-limit-headers, Idle/ })).toBeVisible();
    await expect(rows.getByRole("row", { name: /^cache-warmup, Failed/ })).toBeVisible();
    await expect(rows.getByRole("row", { name: /^metrics-export, No agent/ })).toBeVisible();
    await expect(rows.getByRole("row", { name: /^retry-policy-2, Lane error/ })).toBeVisible();
    const behind = rows.getByRole("row", { name: /^session-cleanup, Idle/ });
    await expect(behind.querySelector("[data-behind-warning]")).toHaveTextContent("↓9");
    const oauth = rows.getByRole("row", { name: /^oauth-refresh,/ });
    await expect(oauth).toHaveTextContent("API-12");
    await expect(oauth).toHaveTextContent("API-14");
  }
};

export const RowStatesLight: Story = { ...RowStates, globals: { theme: "light" } };

export const BehindTooltip: Story = {
  play: async ({ canvasElement }) => {
    const row = await laneRow(canvasElement, "session-cleanup");
    await userEvent.hover(row.querySelector<HTMLElement>("[data-lane-base]")!);
    const body = within(canvasElement.ownerDocument.body);
    await expect(await body.findByRole("tooltip")).toHaveTextContent(/ahead of main, 9 behind · 5 or more behind, consider updating$/);
  }
};

export const BehindTooltipLight: Story = { ...BehindTooltip, globals: { theme: "light" } };

export const OverlapPartners: Story = {
  play: async ({ canvasElement }) => {
    const row = await laneRow(canvasElement, "oauth-refresh");
    const trigger = within(row).getByRole("button", { name: /oauth-refresh overlaps with/ });
    await expect(trigger).toHaveTextContent("+2");
    await userEvent.click(trigger);
    const list = await within(canvasElement.ownerDocument.body).findByRole("list", { name: "Overlapping lanes" });
    await expect(within(list).getAllByRole("listitem")).toHaveLength(3);
    await waitFor(() => expect(within(canvasElement.ownerDocument.body).getByRole("button", { name: "View overlap" })).toBeVisible());
  }
};

export const OverlapPartnersLight: Story = { ...OverlapPartners, globals: { theme: "light" } };

export const ContextMenu: Story = {
  play: async ({ canvasElement }) => {
    const row = await laneRow(canvasElement, "rate-limit-headers");
    const box = row.getBoundingClientRect();
    fireEvent.contextMenu(row, { clientX: box.left + 160, clientY: box.top + 26 });
    const menu = await within(canvasElement.ownerDocument.body).findByRole("menu");
    await waitFor(() => expect(within(menu).getByRole("menuitem", { name: /Open chat/ })).toBeVisible());
    await expect(within(menu).getByRole("menuitem", { name: /Commit…/ })).toBeInTheDocument();
    await expect(within(menu).getByRole("menuitem", { name: /Push/ })).toBeInTheDocument();
    await expect(within(menu).getByRole("menuitem", { name: /Delete lane…/ })).toBeInTheDocument();
  }
};

export const ContextMenuLight: Story = { ...ContextMenu, globals: { theme: "light" } };

export const ConflictMenu: Story = {
  play: async ({ canvasElement }) => {
    const row = await laneRow(canvasElement, "schema-v2");
    await userEvent.click(within(row).getByRole("button", { name: "More actions for schema-v2" }));
    const menu = await within(canvasElement.ownerDocument.body).findByRole("menu");
    await waitFor(() => expect(within(menu).getByRole("menuitem", { name: /Resolve conflicts/ })).toBeVisible());
    await expect(within(menu).getByRole("menuitem", { name: /Abort merge/ })).toBeInTheDocument();
  }
};

export const ConflictMenuLight: Story = { ...ConflictMenu, globals: { theme: "light" } };

export const KeyboardFocus: Story = {
  play: async ({ canvasElement }) => {
    const rows = within(await table(canvasElement));
    await rows.findByRole("row", { name: /^oauth-refresh,/ });
    const first = canvasElement.querySelector<HTMLElement>("[data-lane-row][tabindex='0']")!;
    first.focus();
    await userEvent.keyboard("{ArrowDown}");
    await waitFor(() => expect(canvasElement.ownerDocument.activeElement).not.toBe(first));
    const second = canvasElement.ownerDocument.activeElement as HTMLElement;
    await expect(second).toHaveAttribute("data-lane-row");
    await expect(second).toHaveAttribute("tabindex", "0");
    await expect(first).toHaveAttribute("tabindex", "-1");
  }
};

export const KeyboardFocusLight: Story = { ...KeyboardFocus, globals: { theme: "light" } };

export const LinkTask: Story = {
  play: async ({ canvasElement }) => {
    const row = await laneRow(canvasElement, "metrics-export");
    await userEvent.click(within(row).getByRole("button", { name: "More actions for metrics-export" }));
    const body = within(canvasElement.ownerDocument.body);
    await userEvent.click(await body.findByRole("menuitem", { name: /Link task…/ }));
    await expect(await body.findByRole("dialog", { name: "Link a task to metrics-export" })).toBeVisible();
  }
};

export const LinkTaskLight: Story = { ...LinkTask, globals: { theme: "light" } };

export const MediumWidth: Story = {
  render: () => <SeededLanes width={640} />,
  play: async ({ canvasElement }) => {
    const lanes = within(await table(canvasElement));
    await expect(lanes.getByRole("columnheader", { name: "Changes" })).toBeVisible();
    await expect(lanes.queryByRole("columnheader", { name: "Overlaps with" })).not.toBeInTheDocument();
  }
};

export const MediumWidthLight: Story = { ...MediumWidth, globals: { theme: "light" } };
