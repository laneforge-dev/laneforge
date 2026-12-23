import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import type { ApiClient } from "../../../api/apiClient";
import type { AgentSession } from "../../../api/types/agents";
import type { Overlap, RadarSnapshot } from "../../../api/types/radar";
import type { Repository } from "../../../api/types/repositories";
import { agentsStore, hostStore, radarStore, repositoriesStore } from "../../../state/stores";
import { overlapNavHiddenStore } from "../../../state/sidebar";
import { changedFile, displayText, lane, mainLane, repository, session, snapshot } from "../../../test/fixtures";
import type { OverlapPage } from "../../../router/route";
import { RadarView } from "../lanes/RadarView";

interface Scenario {
  repositoryId: string | null;
  repositories: Repository[];
  radar: Record<string, RadarSnapshot>;
  agents: AgentSession[];
  section?: "lanes" | "overlap";
  overlapPage?: OverlapPage;
}

const minute = 60_000;

function ago(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

const api = repository({ id: "api", name: "api-gateway", path: "~/code/api-gateway", baseBranch: "main", mainLaneId: "api-main" });
const web = repository({ id: "web", name: "web-app", path: "~/code/web-app", baseBranch: "main", mainLaneId: "web-main" });

function files(...paths: string[]) {
  return paths.map((path) => changedFile(path));
}

function apiLane(name: string, paths: string[], overrides: Parameters<typeof lane>[0] = {}) {
  return lane({ id: name, repositoryId: "api", name: `${name}`, branch: `lf/${name}`, worktreePath: `~/code/api-gateway/.lanes/${name}`, changedFiles: files(...paths), ...overrides });
}

function overlap(path: string, lanes: string[], risk: Overlap["risk"], summary: string, code = "Overlap.SeparateEdits", values: Record<string, string> = {}): Overlap {
  return {
    path,
    risk,
    summary: { ...displayText(summary, code), values },
    lanes: lanes.map((name) => ({ laneId: name, laneName: `lf/${name}`, changeKind: "Modified", committed: true, uncommitted: false }))
  };
}

const apiLanes = [
  mainLane({ id: "api-main", repositoryId: "api" }),
  apiLane("oauth-refresh", ["src/auth/errors.ts", "src/http/client.ts", "src/auth/tokens.ts", "src/auth/tokenRefresh.ts"]),
  apiLane("retry-policy", ["src/auth/errors.ts", "src/http/client.ts", "src/http/retry.ts"]),
  apiLane("schema-v2", ["src/auth/tokens.ts", "db/migrations/index.ts", "src/db/schema.ts"]),
  apiLane("audit-log", ["db/migrations/index.ts", "src/db/schema.ts", "src/audit/log.ts"]),
  apiLane("rate-limit-headers", ["src/http/headers.ts"])
];

const apiOverlaps = [
  overlap("src/auth/errors.ts", ["oauth-refresh", "retry-policy"], "High", "oauth-refresh and retry-policy edit lines 12–30", "Overlap.SameLines", { start: "12", end: "30" }),
  overlap("src/http/client.ts", ["oauth-refresh", "retry-policy"], "High", "oauth-refresh and retry-policy insert after line 88", "Overlap.SameInsertion", { start: "88" }),
  overlap("src/auth/tokens.ts", ["oauth-refresh", "schema-v2"], "High", "Deleted in schema-v2, changed in oauth-refresh", "Overlap.Deleted", { lane: "schema-v2" }),
  overlap("db/migrations/index.ts", ["schema-v2", "audit-log"], "Low", "Different parts of the same file. Git usually merges these cleanly."),
  overlap("src/db/schema.ts", ["schema-v2", "audit-log"], "Low", "Different parts of the same file. Git usually merges these cleanly.")
];

const apiSnapshot = snapshot({ repositoryId: "api", analyzedAt: ago(2 * minute), lanes: apiLanes, overlaps: apiOverlaps });

const webSnapshot = snapshot({
  repositoryId: "web",
  analyzedAt: ago(3 * minute),
  lanes: [
    mainLane({ id: "web-main", repositoryId: "web" }),
    lane({ id: "dark-mode", repositoryId: "web", name: "dark-mode", branch: "lf/dark-mode", worktreePath: "~/code/web-app/.lanes/dark-mode", changedFiles: files("src/theme.css") })
  ]
});

const agents = [
  session({ id: "s1", agentId: "codex", laneId: "oauth-refresh", repositoryId: "api", cwd: "~/code/api-gateway/.lanes/oauth-refresh", updatedAt: ago(minute) }),
  session({ id: "s2", agentId: "claude-code", laneId: "retry-policy", repositoryId: "api", cwd: "~/code/api-gateway/.lanes/retry-policy", updatedAt: ago(0) })
];

const baseScenario: Scenario = { repositoryId: "api", repositories: [api, web], radar: { api: apiSnapshot, web: webSnapshot }, agents };

function buildClient(scenario: Scenario): ApiClient {
  return {
    getRadar: async (repositoryId: string) => scenario.radar[repositoryId] ?? snapshot({ repositoryId })
  } as unknown as ApiClient;
}

function seed(scenario: Scenario) {
  hostStore.set({ kind: "connected", client: buildClient(scenario), streamConnected: true });
  repositoriesStore.set(scenario.repositories);
  radarStore.set(scenario.radar);
  agentsStore.set(Object.fromEntries(scenario.agents.map((agent) => [agent.id, agent])));
}

function reset() {
  hostStore.set({ kind: "starting" });
  repositoriesStore.set([]);
  radarStore.set({});
  agentsStore.set({});
}

function Seeded({ scenario }: { scenario: Scenario }) {
  useState(() => seed(scenario));
  useEffect(() => reset, []);
  return (
    <div className="flex h-[900px] flex-col">
      <RadarView repositoryId={scenario.repositoryId} section={scenario.section} overlapPage={scenario.overlapPage} />
    </div>
  );
}

function renderScenario(overrides: Partial<Scenario>) {
  return <Seeded scenario={{ ...baseScenario, ...overrides }} />;
}

const meta = {
  title: "App/Repository/Overlap/Pages",
  component: RadarView,
  args: { repositoryId: "api" },
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Repository lanes and the Overlap tab with its sub pages: Overview, Same-line edits, Shared files, By file and Unchecked lanes. Stores and the host client are mocked, so nothing touches the network."
      }
    }
  }
} satisfies Meta<typeof RadarView>;

export default meta;
type Story = StoryObj<typeof meta>;

const overlapTab: Partial<Scenario> = { section: "overlap" };

export const Overview: Story = {
  render: () => renderScenario(overlapTab),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { name: "Overview" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Same-line edits: 2 lane pairs" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Shared files: 1 lane pair" })).toBeVisible();
    await expect(canvas.getByRole("list", { name: "What this means" })).toHaveTextContent("Merge oauth-refresh or retry-policy first");
    await expect(canvas.getByRole("list", { name: "What this means" })).toHaveTextContent("rate-limit-headers doesn't overlap with another lane and can be merged at any time.");
  }
};

export const OverviewLight: Story = { ...Overview, globals: { theme: "light" } };

export const OverviewAllClear: Story = {
  render: () => renderScenario({ ...overlapTab, radar: { api: snapshot({ ...apiSnapshot, overlaps: [] }), web: webSnapshot } }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("group", { name: "No overlap: 10 lane pairs" })).toBeVisible();
    await expect(canvas.getByText(/Your 5 lanes can be merged in any order/)).toBeVisible();
  }
};

export const OverviewAllClearLight: Story = { ...OverviewAllClear, globals: { theme: "light" } };

export const MergeConflicts: Story = {
  render: () => renderScenario({ ...overlapTab, overlapPage: "conflicts" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const row = await canvas.findByRole("listitem", { name: "oauth-refresh and retry-policy" });
    await expect(row).toHaveTextContent("Both change lines 12–30 of src/auth/errors.ts.");
    await expect(row).toHaveTextContent("Both add lines after line 88 of src/http/client.ts.");
    await expect(canvas.getByRole("listitem", { name: "oauth-refresh and schema-v2" })).toHaveTextContent("One lane deletes src/auth/tokens.ts, the other edits it.");
  }
};

export const MergeConflictsLight: Story = { ...MergeConflicts, globals: { theme: "light" } };

export const SharedFiles: Story = {
  render: () => renderScenario({ ...overlapTab, overlapPage: "shared" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("listitem", { name: "audit-log and schema-v2" })).toHaveTextContent("Both change db/migrations/index.ts and src/db/schema.ts.");
  }
};

export const SharedFilesLight: Story = { ...SharedFiles, globals: { theme: "light" } };

export const ByFile: Story = {
  render: () => renderScenario({ ...overlapTab, overlapPage: "files" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("listitem", { name: "src/auth/errors.ts" })).toHaveTextContent("oauth-refresh, retry-policy · same lines");
    await expect(canvas.getByRole("listitem", { name: "src/db/schema.ts" })).toHaveTextContent("audit-log, schema-v2 · different places");
  }
};

export const ByFileLight: Story = { ...ByFile, globals: { theme: "light" } };

export const EmptySubPage: Story = {
  render: () => renderScenario({ ...overlapTab, overlapPage: "conflicts", radar: { api: snapshot({ ...apiSnapshot, overlaps: [] }), web: webSnapshot } }),
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("heading", { name: "No same-line edits" })).toBeVisible();
  }
};

export const NarrowWindow: Story = {
  render: () => (
    <div className="w-[560px]">
      {renderScenario(overlapTab)}
    </div>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const strip = await canvas.findByRole("group", { name: "Overlap pages, collapsed" });
    await expect(strip.getBoundingClientRect().width).toBeLessThanOrEqual(56);
    await expect(canvas.queryByRole("navigation", { name: "Overlap pages" })).not.toBeInTheDocument();
    await waitFor(() => expect(within(strip).getByRole("button", { name: "Same-line edits, 2 lane pairs" })).toBeVisible());

    await userEvent.click(within(strip).getByRole("button", { name: "Expand overlap sidebar" }));
    const nav = await canvas.findByRole("navigation", { name: "Overlap pages" });
    await waitFor(() => expect(nav.closest("[data-slot=pane-panel]")!.getBoundingClientRect().width).toBeGreaterThan(200));
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(canvas.queryByRole("navigation", { name: "Overlap pages" })).not.toBeInTheDocument());

    await userEvent.click(within(strip).getByRole("button", { name: "Expand overlap sidebar" }));
    await userEvent.click(await canvas.findByRole("button", { name: "Collapse overlap sidebar" }));
    await waitFor(() => expect(canvas.queryByRole("navigation", { name: "Overlap pages" })).not.toBeInTheDocument());
    await expect(overlapNavHiddenStore.get()).toBe(false);
  }
};

export const NavCollapsed: Story = {
  beforeEach: () => overlapNavHiddenStore.set(true),
  render: () => renderScenario(overlapTab),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const strip = await canvas.findByRole("group", { name: "Overlap pages, collapsed" });
    await waitFor(() => expect(strip.getBoundingClientRect().width).toBeLessThanOrEqual(56));
    await expect(canvas.queryByRole("navigation", { name: "Overlap pages" })).not.toBeInTheDocument();
    await expect(within(strip).getByRole("button", { name: "Overview" })).toHaveAttribute("aria-current", "page");
    await expect(within(strip).getByRole("button", { name: "Expand overlap sidebar" })).toHaveAttribute("aria-expanded", "false");
  }
};

export const NavCollapsedLight: Story = { ...NavCollapsed, globals: { theme: "light" } };

export const NavToggle: Story = {
  render: () => renderScenario(overlapTab),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const nav = await canvas.findByRole("navigation", { name: "Overlap pages" });
    await waitFor(() => expect(nav.closest("[data-slot=pane-panel]")!.getBoundingClientRect().width).toBeGreaterThan(200));

    await userEvent.click(canvas.getByRole("button", { name: "Collapse overlap sidebar" }));
    const strip = await canvas.findByRole("group", { name: "Overlap pages, collapsed" });
    await waitFor(() => expect(strip.closest("[data-slot=pane-panel]")!.getBoundingClientRect().width).toBeLessThanOrEqual(56));
    await expect(overlapNavHiddenStore.get()).toBe(true);

    await userEvent.click(within(strip).getByRole("button", { name: "Expand overlap sidebar" }));
    await expect(await canvas.findByRole("navigation", { name: "Overlap pages" })).toBeInTheDocument();
    await expect(overlapNavHiddenStore.get()).toBe(false);
  }
};

export const AllRepositories: Story = {
  render: () => renderScenario({ repositoryId: null }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { name: "Repositories" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: /api-gateway/, expanded: true })).toBeVisible();
    await expect(canvas.getByRole("button", { name: /web-app/, expanded: true })).toBeVisible();
  }
};

export const UncheckedLanes: Story = {
  render: () =>
    renderScenario({
      ...overlapTab,
      overlapPage: "unchecked",
      radar: {
        api: snapshot({
          ...apiSnapshot,
          lanes: [
            ...apiLanes,
            apiLane("retry-policy-2", [], {
              worktreePath: null,
              error: displayText("~/code/api-gateway/.lanes/retry-policy-2 was moved or deleted outside Laneforge.")
            })
          ]
        }),
        web: webSnapshot
      }
    }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const row = await canvas.findByRole("listitem", { name: "retry-policy-2" });
    await expect(row).toHaveTextContent("was moved or deleted outside Laneforge");
    await expect(within(row).getByRole("button", { name: "Delete retry-policy-2" })).toBeVisible();
  }
};

export const CheckFailed: Story = {
  render: () =>
    renderScenario({
      ...overlapTab,
      radar: {
        api: snapshot({ ...apiSnapshot, analyzedAt: ago(12 * minute), error: displayText("git diff failed in lf/metrics-export: index.lock exists.") }),
        web: webSnapshot
      }
    }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const alert = await canvas.findByRole("alert");
    await expect(alert).toHaveTextContent("Couldn't check overlap");
    await expect(alert).toHaveTextContent("index.lock exists");
  }
};

export const Loading: Story = {
  render: () => renderScenario({ radar: {} }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("status")).toHaveTextContent("Checking lanes…");
  }
};

export const NoLanes: Story = {
  render: () => renderScenario({ radar: { api: snapshot({ repositoryId: "api", analyzedAt: ago(minute), lanes: [mainLane({ repositoryId: "api" })] }) } }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { name: "No lanes yet" })).toBeVisible();
    await expect(canvas.getByText("Start one to see its changes against main here.")).toBeVisible();
  }
};

export const Empty: Story = {
  render: () => renderScenario({ repositoryId: null, repositories: [], radar: {} }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("No repositories yet")).toBeVisible();
  }
};

export const NotFound: Story = {
  render: () => renderScenario({ repositoryId: "gone" }),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Repository not found")).toBeVisible();
  }
};
