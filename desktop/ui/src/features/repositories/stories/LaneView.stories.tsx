import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, userEvent, waitFor, within } from "storybook/test";
import type { AgentEvent, AgentSession } from "../../../api/types/agents";
import type { PendingInput } from "../../../api/types/pendingInputs";
import { event } from "../../../test/fixtures";
import { agentsStore } from "../../../state/stores";
import { RepositoriesPage } from "../RepositoriesPage";
import { useEffect, useState } from "react";
import type { Lane } from "../../../api/types/radar";
import { task } from "../../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../../domain/tasks/taskStore";
import { api, cleanGit, loadedRadar, loadedScenario, oauthEvents, oauthRun, SeededRepositories, type RepositoryScenario } from "./repositoryStoryData";

const laneHash = `#/repositories/${api.id}/lanes/lane-oauth-refresh`;

const chatScenario: RepositoryScenario = { ...loadedScenario, hash: laneHash };

const openPullRequest: RepositoryScenario = {
  ...chatScenario,
  git: { ...cleanGit, uncommittedFiles: [], behindBase: 0 },
  pullRequest: {
    gitHub: "Available",
    message: null,
    pullRequest: {
      number: 42,
      title: "Fix OAuth token refresh",
      url: "https://github.com/acme/api-gateway/pull/42",
      state: "Open",
      isDraft: false,
      checks: "Passing",
      review: "Approved",
      mergeable: true
    }
  }
};

const emptyLane: RepositoryScenario = { ...chatScenario, hash: `#/repositories/${api.id}/lanes/lane-retry-policy`, agents: [] };

const longName: RepositoryScenario = {
  ...chatScenario,
  hash: `#/repositories/${api.id}/lanes/lane-edit-the-webhook-signature-verification`,
  agents: [{ ...oauthRun, id: "agent-webhook", laneId: "lane-edit-the-webhook-signature-verification", cwd: "/Users/dev/lanes/edit-the-webhook-signature-verification" }],
  events: { "agent-webhook": loadedScenario.events[oauthRun.id] }
};

const loading: RepositoryScenario = { ...chatScenario, radar: {} };

const minute = 60_000;

function ago(ms: number): string {
  return new Date(Date.now() - ms).toISOString();
}

const runningRun: AgentSession = { ...oauthRun, status: "Running", updatedAt: ago(0) };

const runningEvents: AgentEvent[] = [
  ...oauthEvents,
  event(3, { sessionId: oauthRun.id, kind: "Prompt", text: "Also cover the refresh path when the provider returns 503.", createdAt: ago(2 * minute) }),
  event(4, { sessionId: oauthRun.id, kind: "Status", status: "Running", createdAt: ago(2 * minute) }),
  event(5, { sessionId: oauthRun.id, kind: "ToolUse", toolName: "commandExecution", toolUseId: "run-1", toolInput: JSON.stringify({ command: "pnpm vitest run src/auth" }), createdAt: ago(minute) })
];

const running: RepositoryScenario = {
  ...chatScenario,
  agents: [runningRun],
  events: { [oauthRun.id]: runningEvents },
  git: { ...cleanGit, agentRunning: true }
};

const approval: PendingInput = {
  id: "input-oauth",
  sessionId: oauthRun.id,
  laneId: "lane-oauth-refresh",
  kind: "Approval",
  source: "Managed",
  status: "Open",
  action: "RunCommand",
  title: "Run the identity-provider integration tests?",
  detail: "pnpm vitest run test/integration/oauth",
  reason: null,
  workingDirectory: "/Users/dev/lanes/oauth-refresh",
  toolName: "commandExecution",
  toolUseId: "run-2",
  toolInput: JSON.stringify({ command: "pnpm vitest run test/integration/oauth" }),
  questions: [],
  canAllowForSession: true,
  isSubagent: false,
  createdAt: ago(minute),
  resolvedAt: null,
  decision: null
};

const pendingApproval: RepositoryScenario = {
  ...running,
  events: {
    [oauthRun.id]: [
      ...runningEvents,
      event(6, { sessionId: oauthRun.id, kind: "ToolResult", toolUseId: "run-1", text: "12 passed", createdAt: ago(minute) }),
      event(7, { sessionId: oauthRun.id, kind: "ToolUse", toolName: "commandExecution", toolUseId: "run-2", toolInput: JSON.stringify({ command: "pnpm vitest run test/integration/oauth" }), createdAt: ago(minute) })
    ]
  },
  pendingInputs: [approval]
};

const firstRun: AgentSession = {
  ...oauthRun,
  id: "agent-oauth-first",
  title: "Reproduce the refresh timeout",
  agentId: "claude-code",
  status: "Stopped",
  isLive: false,
  createdAt: ago(5 * 60 * minute),
  updatedAt: ago(4 * 60 * minute)
};

const earlierRuns: RepositoryScenario = {
  ...chatScenario,
  agents: [firstRun, { ...oauthRun, createdAt: ago(45 * minute) }],
  events: {
    ...chatScenario.events,
    [firstRun.id]: [
      event(1, { sessionId: firstRun.id, kind: "Prompt", text: "Reproduce the token refresh timeout against the sandbox provider.", createdAt: ago(5 * 60 * minute) }),
      event(2, { sessionId: firstRun.id, kind: "Text", text: "Reproduced it: refresh #14 times out after 30 s once the token is within the last minute.", createdAt: ago(5 * 60 * minute - minute) })
    ]
  }
};

const mergeConflict: RepositoryScenario = {
  ...chatScenario,
  git: { ...cleanGit, operation: "Merge", conflictedFiles: ["src/http/client.ts", "src/auth/errors.ts"], conflictMarkersRemain: true }
};

const terminalRun: AgentSession = { ...oauthRun, kind: "Observed", status: "Running", isConnected: true, agentId: "claude-code" };

const terminalSession: RepositoryScenario = { ...chatScenario, agents: [terminalRun] };

function withOauthLane(overrides: Partial<Lane>): RepositoryScenario["radar"] {
  return {
    [api.id]: { ...loadedRadar, lanes: loadedRadar.lanes.map((candidate) => (candidate.id === "lane-oauth-refresh" ? { ...candidate, ...overrides } : candidate)) }
  };
}

const mergedLane: RepositoryScenario = {
  ...chatScenario,
  radar: withOauthLane({ mergedAt: ago(minute), aheadBy: 0, behindBy: 0, hasUncommittedChanges: false, changedFiles: [] }),
  git: { ...cleanGit, aheadOfBase: 0, behindBase: 0, uncommittedFiles: [] }
};

const archivedLane: RepositoryScenario = {
  ...chatScenario,
  agents: [{ ...oauthRun, archivedAt: ago(minute) }]
};

const conflictLane: RepositoryScenario = {
  ...chatScenario,
  radar: withOauthLane({ baseConflictFiles: ["src/http/client.ts"] })
};

const busyGit: RepositoryScenario = {
  ...chatScenario,
  git: {
    ...cleanGit,
    aheadOfBase: 1,
    behindBase: 4,
    uncommittedFiles: [
      { path: "src/auth/errors.ts", changeKind: "Modified" },
      { path: "src/auth/refresh.ts", changeKind: "Modified" },
      { path: "src/auth/session.ts", changeKind: "Added" }
    ]
  }
};

function shownVariant(part: Element | null): "full" | "compact" | null {
  const full = part?.querySelector("[data-fit-full]");
  const compact = part?.querySelector("[data-fit-compact]");
  if (!full || !compact) {
    return null;
  }
  return full.getBoundingClientRect().width > 0 ? "full" : compact.getBoundingClientRect().width > 0 ? "compact" : null;
}

function clipped(element: Element | null): boolean {
  return element !== null && [element, ...element.querySelectorAll("[data-fit-full], [data-fit-compact]")].some((node) => node.getBoundingClientRect().width > 0 && node.scrollWidth > Math.ceil(node.getBoundingClientRect().width));
}

const longLaneId = "lane-edit-the-webhook-signature-verification";

function reviewedPullRequest(number: number): RepositoryScenario["pullRequest"] {
  return {
    gitHub: "Available",
    message: null,
    pullRequest: {
      number,
      title: "Verify webhook signatures",
      url: `https://github.com/acme/api-gateway/pull/${number}`,
      state: "Open",
      isDraft: false,
      checks: "Passing",
      review: "ChangesRequested",
      mergeable: true
    }
  };
}

const crowdedHeader: RepositoryScenario = {
  ...longName,
  radar: {
    [api.id]: {
      ...loadedRadar,
      lanes: loadedRadar.lanes.map((candidate) =>
        candidate.id === longLaneId ? { ...candidate, name: "Unbreakablelanenamewithoutanyspaceswhichcannotwrapanywhere", behindBy: 4, baseConflictFiles: ["src/http/client.ts"] } : candidate
      )
    }
  },
  git: { ...cleanGit, behindBase: 4 },
  pullRequest: reviewedPullRequest(10004)
};

function FramedHeader({ width, scenario }: { width: number; scenario: RepositoryScenario }) {
  return (
    <div style={{ width, height: 820, display: "grid" }}>
      <SeededRepositories scenario={scenario} />
    </div>
  );
}

async function expectWithinHeader(canvasElement: HTMLElement, elements: Element[]) {
  const topbar = canvasElement.querySelector("[data-slot=topbar]")?.getBoundingClientRect();
  const heading = canvasElement.querySelector("[data-slot=topbar] h2")?.getBoundingClientRect();
  for (const element of elements) {
    const box = element.getBoundingClientRect();
    await expect(box.width).toBeGreaterThan(0);
    await expect(box.left).toBeGreaterThanOrEqual(heading?.right ?? 0);
    await expect(box.right).toBeLessThanOrEqual(topbar?.right ?? 0);
    await expect(element.scrollWidth).toBeLessThanOrEqual(Math.ceil(box.width));
  }
}

async function expectAlertsVisible(canvasElement: HTMLElement) {
  const canvas = within(canvasElement);
  const badge = await canvas.findByRole("button", { name: "#10004 · open · changes requested" });
  const conflict = canvas.getByRole("img", { name: "Conflicts with main · 1 file" });
  await canvas.findByRole("button", { name: /^Outputs/ });
  await expectWithinHeader(canvasElement, [conflict, badge, canvas.getByRole("button", { name: "More lane actions" })]);
  await expect(within(badge).getByText("open")).toBeVisible();
}

const missing: RepositoryScenario = { ...chatScenario, hash: `#/repositories/${api.id}/lanes/lane-gone` };

const meta = {
  title: "App/Lane/Page",
  component: RepositoriesPage,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Lane view: lane name and state in the header with commit, push and pull request or merge actions as icon buttons, the Git status row, and the chat with the agent mode chip in the composer. Stores and the host client are mocked."
      }
    }
  },
  args: { route: { name: "lane", repositoryId: api.id, laneId: "lane-oauth-refresh", view: "chat", path: null } }
} satisfies Meta<typeof RepositoriesPage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Chat: Story = {
  render: () => <SeededRepositories scenario={chatScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("heading", { name: "oauth-refresh" })).toBeVisible();
    await expect(await canvas.findByRole("button", { name: "Commit" })).toBeEnabled();
    await expect(canvas.getByRole("button", { name: "Create pull request" })).toBeVisible();
    await expect(await canvas.findByRole("button", { name: /Accept edits$/ })).toBeVisible();
    await expect(canvas.getByRole("button", { name: /^Outputs/ })).toBeVisible();
    await expect(canvas.getByLabelText("Lane Git status")).toBeVisible();
  }
};

export const ChatLight: Story = { ...Chat, globals: { theme: "light" } };

export const OpenPullRequest: Story = {
  render: () => <SeededRepositories scenario={openPullRequest} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("button", { name: "Merge pull request" })).toBeVisible();
  }
};

export const OpenPullRequestLight: Story = { ...OpenPullRequest, globals: { theme: "light" } };

export const LongName: Story = {
  render: () => <SeededRepositories scenario={longName} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("heading", { name: "edit-the-webhook-signature-verification" })).toBeVisible();
  }
};

export const LongNameLight: Story = { ...LongName, globals: { theme: "light" } };

export const Empty: Story = {
  render: () => <SeededRepositories scenario={emptyLane} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("heading", { name: "No agent in this lane yet" })).toBeVisible();
  }
};

export const EmptyLight: Story = { ...Empty, globals: { theme: "light" } };

export const EmptyWithTaskContext: Story = {
  render: () => <SeededEmptyLaneTask />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const context = await canvas.findByRole("list", { name: "Task context" });
    await expect(context).toHaveTextContent("API-14Add retry policy");
    await expect(canvas.getByLabelText("Start an agent in this lane")).toHaveValue("");
    await expect(canvas.getByRole("button", { name: /^Start agent/ })).toBeEnabled();
  }
};

export const EmptyWithTaskContextLight: Story = { ...EmptyWithTaskContext, globals: { theme: "light" } };

function SeededEmptyLaneTask() {
  useState(() =>
    tasksStore.set({
      ...initialTasksState,
      loaded: true,
      byId: { "task-14": task({ id: "task-14", repositoryId: api.id, number: 14, key: "API-14", title: "Add retry policy", status: "in-progress", laneIds: ["lane-retry-policy"] }) }
    })
  );
  useEffect(() => () => tasksStore.set(initialTasksState), []);
  return <SeededRepositories scenario={emptyLane} />;
}

const gitGate = { release: () => {} };

function gatedEmptyLane(): RepositoryScenario {
  return { ...emptyLane, gitReady: new Promise<void>((resolve) => (gitGate.release = resolve)) };
}

export const EmptyWhileGitLoads: Story = {
  render: () => <SeededRepositories scenario={gatedEmptyLane()} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const heading = await canvas.findByRole("heading", { name: "No agent in this lane yet" });
    const prompt = canvas.getByRole("textbox", { name: "Start an agent in this lane" });
    const before = { heading: heading.getBoundingClientRect().top, prompt: prompt.getBoundingClientRect().top };
    gitGate.release();
    await expect(await canvas.findByRole("button", { name: "Commit" })).toBeVisible();
    await expect(canvas.getByLabelText("Lane Git status")).toHaveTextContent(/main/);
    await expect(heading.getBoundingClientRect().top).toBe(before.heading);
    await expect(prompt.getBoundingClientRect().top).toBe(before.prompt);
  }
};

export const EmptyWhileGitLoadsLight: Story = { ...EmptyWhileGitLoads, globals: { theme: "light" } };

export const Loading: Story = {
  render: () => <SeededRepositories scenario={loading} />
};

export const LoadingLight: Story = { ...Loading, globals: { theme: "light" } };

export const NotFound: Story = {
  render: () => <SeededRepositories scenario={missing} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByText("Lane not found")).toBeVisible();
  }
};

export const NotFoundLight: Story = { ...NotFound, globals: { theme: "light" } };

export const RunningAgent: Story = {
  render: () => <SeededRepositories scenario={running} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const status = await canvas.findByRole("status");
    await expect(status).toHaveTextContent("Working…");
    await expect(canvas.getByRole("button", { name: /^Stop/ })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Commit" })).toBeDisabled();
  }
};

export const RunningAgentLight: Story = { ...RunningAgent, globals: { theme: "light" } };

export const PendingApproval: Story = {
  render: () => <SeededRepositories scenario={pendingApproval} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const requests = await canvas.findByLabelText("Pending requests");
    await expect(requests).toHaveTextContent("Run the identity-provider integration tests?");
    await expect(within(requests).getByRole("button", { name: /Allow once/ })).toBeVisible();
    await expect(canvas.getByRole("list", { name: "Chat" }).parentElement).toContainElement(requests);
    await expect(canvas.getByRole("button", { name: "Deny and send" })).toBeVisible();
    await expect(within(requests).queryByText("Approval")).toBeNull();
    await expect(canvas.getByRole("img", { name: "Waiting for your approval" })).toBeVisible();
  }
};

export const PendingApprovalLight: Story = { ...PendingApproval, globals: { theme: "light" } };

export const EarlierRuns: Story = {
  render: () => <SeededRepositories scenario={earlierRuns} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("button", { name: /^Session 1 · Claude/ })).toHaveAttribute("aria-expanded", "false");
    await expect(canvas.getByRole("separator", { name: /^Session 2 · Codex/ })).toBeVisible();
  }
};

export const EarlierRunsLight: Story = { ...EarlierRuns, globals: { theme: "light" } };

export const MergeConflict: Story = {
  render: () => <SeededRepositories scenario={mergeConflict} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const chip = await canvas.findByRole("button", { name: "Merging · 2 conflicts" });
    await expect(chip).toBeVisible();
    await expect(clipped(chip)).toBe(false);
    await expect(canvas.queryByText("Merge in progress.")).toBeNull();
    await userEvent.hover(chip);
    await expect(await within(canvasElement.ownerDocument.body).findByRole("tooltip")).toHaveTextContent(/Resolve the conflict markers in 2 files/);
  }
};

export const MergeConflictLight: Story = { ...MergeConflict, globals: { theme: "light" } };

export const MergeConflictNarrow: Story = {
  render: () => (
    <div style={{ width: 700, height: 700, display: "flex" }}>
      <SeededRepositories scenario={mergeConflict} />
    </div>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const chip = await canvas.findByRole("button", { name: "Merging · 2 conflicts" });
    const branch = await canvas.findByTestId("lane-branch");
    const subtitle = branch.closest("p")?.getBoundingClientRect();
    const visibleWidth = (element: Element) => {
      const box = element.getBoundingClientRect();
      return Math.max(0, Math.min(box.right, subtitle?.right ?? box.right) - Math.max(box.left, subtitle?.left ?? box.left));
    };
    await expect(visibleWidth(branch)).toBeGreaterThanOrEqual(40);
    await expect(chip.getBoundingClientRect().right).toBeLessThanOrEqual((subtitle?.right ?? 0) + 0.5);
    await waitFor(() => expect(shownVariant(chip)).toBe("compact"));
    await expect(chip.querySelector("[data-fit-compact]")).toHaveTextContent(/^2$/);
    await expect(chip.querySelector("[data-fit-full]")).toHaveTextContent("Merging · 2 conflicts");
    await expect(clipped(chip)).toBe(false);
    await expect(visibleWidth(chip.querySelector("[data-fit-compact] svg") as Element)).toBeGreaterThan(0);
  }
};

export const TerminalSession: Story = {
  render: () => <SeededRepositories scenario={terminalSession} />,
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByPlaceholderText("Message the agent in its terminal")).toBeVisible();
  }
};

export const TerminalSessionLight: Story = { ...TerminalSession, globals: { theme: "light" } };

export const ActionsMenu: Story = {
  render: () => <SeededRepositories scenario={chatScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("button", { name: "Commit" })).toBeEnabled();
    await userEvent.click(canvas.getByRole("button", { name: "More lane actions" }));
    const menu = within(await within(canvasElement.ownerDocument.body).findByRole("menu"));
    await waitFor(() => expect(menu.getByRole("menuitem", { name: /^Open in editor/ })).toBeVisible());
    await expect(menu.getByRole("menuitem", { name: /^Copy path/ })).toBeVisible();
    await expect(menu.getByRole("menuitem", { name: /^Discard changes/ })).toBeVisible();
    await expect(menu.getByRole("menuitem", { name: "Link task…" })).toBeVisible();
    await expect(menu.getByRole("menuitem", { name: /^Archive lane/ })).toBeVisible();
    await expect(menu.getByRole("menuitem", { name: /^Delete lane/ })).toBeVisible();
    await expect(menu.queryByRole("menuitem", { name: /^Open chat/ })).toBeNull();
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(within(canvasElement.ownerDocument.body).queryByRole("menu")).toBeNull());
  }
};

export const ActionsMenuLight: Story = { ...ActionsMenu, globals: { theme: "light" } };

export const Merged: Story = {
  render: () => <SeededRepositories scenario={mergedLane} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Merged into main.")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Archive lane" })).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Delete lane…" })).toBeVisible();
    await expect(canvas.queryByRole("textbox", { name: /message/i })).not.toBeInTheDocument();
  }
};

export const Archived: Story = {
  render: () => <SeededRepositories scenario={archivedLane} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Archived.")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Restore lane" })).toBeVisible();
  }
};

export const ConflictWithMain: Story = {
  render: () => <SeededRepositories scenario={conflictLane} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByText("Conflicts with main · 1 file")).toBeVisible();
    await expect(canvas.getByRole("button", { name: "Resolve with agent" })).toBeVisible();
    await expect(canvasElement.querySelector("[data-lane-conflict]")).not.toBeNull();
  }
};

export const ConflictWithMainNarrow: Story = {
  render: () => (
    <div style={{ width: 640, height: 600, display: "flex" }}>
      <SeededRepositories scenario={conflictLane} />
    </div>
  ),
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const resolve = await canvas.findByRole("button", { name: "Resolve with agent" });
    const topbar = canvasElement.querySelector("[data-slot=topbar]");
    await expect(topbar).not.toBeNull();
    await expect(resolve.getBoundingClientRect().right).toBeLessThanOrEqual(topbar?.getBoundingClientRect().right ?? 0);
  }
};

export const GitStatusWide: Story = {
  render: () => <SeededRepositories scenario={busyGit} />,
  play: async ({ canvasElement }) => {
    const status = await within(canvasElement).findByLabelText("Lane Git status");
    await waitFor(() => expect(shownVariant(status.querySelector("[data-git-uncommitted]"))).toBe("full"));
    await expect(shownVariant(status.querySelector("[data-git-base]"))).toBe("full");
    await expect(status).toHaveTextContent("3 uncommitted");
    await expect(clipped(status)).toBe(false);
  }
};

export const GitStatusNarrow: Story = {
  render: () => (
    <div style={{ width: 860, display: "flex" }}>
      <SeededRepositories scenario={busyGit} />
    </div>
  ),
  play: async ({ canvasElement }) => {
    const status = await within(canvasElement).findByLabelText("Lane Git status");
    await waitFor(() => expect(shownVariant(status.querySelector("[data-git-uncommitted]"))).toBe("compact"));
    await expect(shownVariant(status.querySelector("[data-git-base]"))).toBe("compact");
    await expect(status.querySelector("[data-git-uncommitted] [data-fit-compact]")).toHaveTextContent(/^3$/);
    await expect(status.querySelector("[data-git-base] [data-fit-compact]")).toHaveTextContent("↑1 ↓4");
    await expect(status.querySelector("[data-git-uncommitted] [data-fit-full]")).toHaveTextContent("3 uncommitted");
    await expect(clipped(status)).toBe(false);
  }
};

export const LinkedTask: Story = {
  render: () => <SeededTasks />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(await canvas.findByRole("button", { name: "API-12" })).toBeVisible();
  }
};

function SeededTasks() {
  useState(() => tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-12": task({ id: "task-12", repositoryId: api.id, number: 12, key: "API-12", title: "Fix OAuth token refresh", laneIds: ["lane-oauth-refresh"] }) } }));
  useEffect(() => () => tasksStore.set(initialTasksState), []);
  return <SeededRepositories scenario={chatScenario} />;
}

export const CrowdedHeaderAt800: Story = {
  render: () => <FramedHeader width={735} scenario={crowdedHeader} />,
  play: ({ canvasElement }) => expectAlertsVisible(canvasElement)
};

export const CrowdedHeaderAt1200: Story = {
  render: () => <FramedHeader width={990} scenario={crowdedHeader} />,
  play: ({ canvasElement }) => expectAlertsVisible(canvasElement)
};

export const BranchAlignsWithCounts: Story = {
  render: () => <FramedHeader width={1300} scenario={chatScenario} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const branch = await canvas.findByTestId("lane-branch");
    const counts = (await canvas.findByLabelText("Lane Git status")).querySelector("[data-git-base] [data-fit-full] > span");
    await expect(counts).not.toBeNull();
    const line = (element: Element) => {
      const { fontSize, lineHeight } = getComputedStyle(element);
      return { fontSize, lineHeight };
    };
    await expect(line(branch)).toEqual(line(counts as Element));
    await expect(line(branch.parentElement as Element)).toEqual(line(counts as Element));
  }
};

export const HeaderButtonsStayWhenCostArrives: Story = {
  render: () => <SeededRepositories scenario={{ ...chatScenario, agents: [{ ...oauthRun, totalCostUsd: null }] }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const buttons = [await canvas.findByRole("button", { name: "Commit" }), await canvas.findByRole("button", { name: /^Outputs/ }), canvas.getByRole("radio", { name: "Chat" })];
    const before = buttons.map((element) => element.getBoundingClientRect().left);
    agentsStore.set({ [oauthRun.id]: { ...oauthRun, totalCostUsd: 1234.56 } });
    await waitFor(() => expect(canvasElement.querySelector("[data-session-cost]")).not.toBeNull());
    await expect(buttons.map((element) => element.getBoundingClientRect().left)).toEqual(before);
  }
};

export const HeaderButtonsStayWhenGitArrives: Story = {
  render: () => <SeededRepositories scenario={{ ...gatedEmptyLane(), hash: laneHash, agents: chatScenario.agents, pullRequest: reviewedPullRequest(42) }} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    const outputs = await canvas.findByRole("button", { name: /^Outputs/ });
    const chat = canvas.getByRole("radio", { name: "Chat" });
    const before = [outputs, chat].map((element) => element.getBoundingClientRect().left);
    gitGate.release();
    await expect(await canvas.findByRole("button", { name: "Commit" })).toBeVisible();
    await canvas.findByRole("button", { name: /^#42/ });
    await expect([outputs, chat].map((element) => element.getBoundingClientRect().left)).toEqual(before);
  }
};
