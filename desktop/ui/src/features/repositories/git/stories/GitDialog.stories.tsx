import type { Meta, StoryObj } from "@storybook/react-vite";
import { useEffect, useState } from "react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import type { ApiClient } from "../../../../api/apiClient";
import type { LaneGitStatus, LanePullRequest } from "../../../../api/types/laneGit";
import type { DiffFileContent } from "../../../../api/types/radar";
import { AppLanePanes } from "../../../../app/AppLanePanes";
import type { LaneEntry } from "../../../../domain/lanes/laneModel";
import { hostStore } from "../../../../state/stores";
import { displayText, lane, session } from "../../../../test/fixtures";
import { GitDialog, type GitDialogMode } from "../GitDialog";
import { initialTasksState, tasksStore } from "../../../../domain/tasks/taskStore";
import { task } from "../../../../domain/tasks/taskFixtures";

const laneId = "lane-oauth-refresh";

const status: LaneGitStatus = {
  branch: "lf/oauth-refresh",
  baseBranch: "main",
  aheadOfBase: 2,
  behindBase: 0,
  upstream: "origin/lf/oauth-refresh",
  aheadOfUpstream: 0,
  behindUpstream: 0,
  hasRemote: true,
  uncommittedFiles: [
    { path: "src/auth/tokenRefresh.ts", changeKind: "Modified" },
    { path: "src/auth/errors.ts", changeKind: "Modified" },
    { path: "src/auth/retry.test.ts", changeKind: "Added" }
  ],
  operation: "None",
  conflictedFiles: [],
  conflictMarkersRemain: false,
  agentRunning: false,
  localMergeBlocker: null,
  commitSubjects: ["Normalize token expiry to UTC", "Retry once on provider timeout"]
};

const entry: LaneEntry = {
  repositoryId: "repo-api",
  repositoryName: "api-gateway",
  id: laneId,
  name: "oauth-refresh",
  branch: "lf/oauth-refresh",
  isMain: false,
  radarLane: lane({ id: laneId, repositoryId: "repo-api", name: "oauth-refresh", branch: "lf/oauth-refresh" }),
  runs: [session({ id: "agent-oauth", title: "Fix OAuth token refresh after provider timeouts" })],
  status: "idle",
  archived: false
};

const openPullRequest: LanePullRequest = {
  number: 42,
  title: "Fix OAuth token refresh after provider timeouts",
  url: "https://github.com/acme/api-gateway/pull/42",
  state: "Open",
  isDraft: false,
  checks: "Passing",
  review: "Approved",
  mergeable: true
};

const original = `export async function refreshToken(token: Token) {
  const expiresAt = new Date(token.expiresAt);
  if (expiresAt.getTime() - Date.now() < 60_000) {
    return provider.refresh(token);
  }
  return token;
}
`;

const modified = `export async function refreshToken(token: Token) {
  const expiresAt = new Date(\`\${token.expiresAt}Z\`);
  if (expiresAt.getTime() - Date.now() < 60_000) {
    return withRetry(() => provider.refresh(token), { attempts: 2 });
  }
  return token;
}
`;

function seed() {
  const client = {
    getLaneFile: async (_repositoryId: string, _laneId: string, path: string): Promise<DiffFileContent> => ({
      path,
      original: path.endsWith(".test.ts") ? null : original,
      modified,
      isBinary: false,
      isTooLarge: false
    })
  } as unknown as ApiClient;
  hostStore.set({ kind: "connected", client, streamConnected: true });
  tasksStore.set({
    ...initialTasksState,
    loaded: true,
    byId: { "task-7": task({ id: "task-7", repositoryId: "repo-api", number: 7, key: "API-7", title: "Fix OAuth token refresh after provider timeouts", laneIds: [laneId] }) }
  });
}

function Seeded({
  mode,
  gitStatus = status,
  pullRequest = null,
  laneEntry = entry
}: {
  mode: GitDialogMode;
  gitStatus?: LaneGitStatus;
  pullRequest?: LanePullRequest | null;
  laneEntry?: LaneEntry;
}) {
  useState(seed);
  useEffect(
    () => () => {
      hostStore.set({ kind: "starting" });
      tasksStore.set(initialTasksState);
    },
    []
  );
  return (
    <AppLanePanes>
      <GitDialog mode={mode} lane={{ entry: laneEntry, radarLaneId: laneId }} status={gitStatus} pullRequest={pullRequest} onClose={() => undefined} />
    </AppLanePanes>
  );
}

const meta = {
  title: "App/Lane/Git/Dialog",
  component: GitDialog,
  parameters: {
    layout: "fullscreen",
    docs: {
      description: {
        component:
          "Git dialog of a lane: commit, create pull request, merge locally and merge pull request. With uncommitted files it shows the file picker with a diff of the focused file, so the commit can come first. The host client is mocked."
      }
    }
  },
  args: { mode: "commit", lane: { entry, radarLaneId: laneId }, status, pullRequest: null, onClose: () => undefined }
} satisfies Meta<typeof GitDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

function dialog(canvasElement: HTMLElement, name: string) {
  return within(canvasElement.ownerDocument.body).findByRole("dialog", { name });
}

export const Commit: Story = {
  render: () => <Seeded mode="commit" />,
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement, "Commit"));
    await expect(view.getByRole("checkbox", { name: "Commit src/auth/tokenRefresh.ts" })).toBeChecked();
    await expect(view.getByLabelText("Commit message")).toHaveValue("API-7 Fix OAuth token refresh after provider timeouts");
  }
};

export const CommitLight: Story = { ...Commit, globals: { theme: "light" } };

export const CommitPartial: Story = {
  render: () => <Seeded mode="commit" />,
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement, "Commit"));
    await userEvent.click(view.getByRole("checkbox", { name: "Commit src/auth/retry.test.ts" }));
    await expect(view.getByRole("checkbox", { name: "Commit src/auth/retry.test.ts" })).not.toBeChecked();
  }
};

export const PullRequest: Story = {
  render: () => <Seeded mode="pullRequest" />,
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement, "Create pull request"));
    await expect(view.getByLabelText("Title")).toHaveValue("Fix OAuth token refresh after provider timeouts");
    await expect(view.getByRole("button", { name: "Commit and create pull request" })).toBeEnabled();
  }
};

export const PullRequestLight: Story = { ...PullRequest, globals: { theme: "light" } };

export const PullRequestUnticked: Story = {
  render: () => <Seeded mode="pullRequest" />,
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement, "Create pull request"));
    await userEvent.click(view.getByRole("checkbox", { name: "Commit src/auth/errors.ts" }));
    await waitFor(() => expect(view.getByRole("button", { name: "Commit and create pull request" })).toBeDisabled());
  }
};

export const PullRequestNothingToCommit: Story = {
  render: () => <Seeded mode="pullRequest" gitStatus={{ ...status, uncommittedFiles: [] }} />,
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement, "Create pull request"));
    await expect(view.queryByRole("checkbox", { name: /^Commit / })).not.toBeInTheDocument();
  }
};

export const MergeLocally: Story = {
  render: () => <Seeded mode="mergeLocally" gitStatus={{ ...status, uncommittedFiles: [] }} />,
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement, "Merge locally"));
    await expect(view.getByRole("status")).toHaveTextContent("Up to date with main.");
    await expect(view.getByRole("button", { name: "Merge locally" })).toBeEnabled();
  }
};

export const MergeLocallyLight: Story = { ...MergeLocally, globals: { theme: "light" } };

const behindStatus: LaneGitStatus = {
  ...status,
  uncommittedFiles: [],
  behindBase: 3,
  localMergeBlocker: { code: "LaneGit.BehindBase", text: "The lane is behind 'main'. Update it from 'main' first.", values: { baseBranch: "main" } }
};

export const MergeLocallyBehind: Story = {
  render: () => <Seeded mode="mergeLocally" gitStatus={behindStatus} />,
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement, "Merge locally"));
    await expect(view.getByRole("status")).toHaveTextContent("oauth-refresh is 3 commits behind main.");
    await expect(view.getByRole("button", { name: "Update from main" })).toBeEnabled();
    await expect(view.queryByRole("alert")).not.toBeInTheDocument();
  }
};

export const MergeLocallyBehindLight: Story = { ...MergeLocallyBehind, globals: { theme: "light" } };

const conflictingEntry: LaneEntry = {
  ...entry,
  radarLane: lane({
    id: laneId,
    repositoryId: "repo-api",
    name: "oauth-refresh",
    branch: "lf/oauth-refresh",
    behindBy: 3,
    baseConflictFiles: ["src/auth/tokenRefresh.ts", "src/auth/errors.ts", "src/db/schema.ts", "src/db/migrations/0042.sql", "README.md"]
  })
};

export const MergeLocallyConflicts: Story = {
  render: () => <Seeded mode="mergeLocally" gitStatus={behindStatus} laneEntry={conflictingEntry} />,
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement, "Merge locally"));
    await expect(view.getByRole("status")).toHaveTextContent("Conflicts with main in 5 files");
    await expect(view.getByText("+2 more")).toBeVisible();
    await expect(view.getByRole("button", { name: "Resolve with agent" })).toBeEnabled();
  }
};

export const MergeLocallyConflictsLight: Story = { ...MergeLocallyConflicts, globals: { theme: "light" } };

export const MergeLocallyBlocked: Story = {
  render: () => (
    <Seeded
      mode="mergeLocally"
      gitStatus={{ ...status, uncommittedFiles: [], localMergeBlocker: displayText("main has uncommitted changes in the main worktree. Commit or stash them first.") }}
    />
  ),
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement, "Merge locally"));
    await expect(view.getByRole("status")).toHaveTextContent(/main has uncommitted changes/);
    await expect(view.getByRole("button", { name: "Merge locally" })).toBeDisabled();
  }
};

export const MergeLocallyBlockedLight: Story = { ...MergeLocallyBlocked, globals: { theme: "light" } };

export const MergePullRequest: Story = {
  render: () => <Seeded mode="mergePullRequest" gitStatus={{ ...status, uncommittedFiles: [] }} pullRequest={openPullRequest} />,
  play: async ({ canvasElement }) => {
    const view = within(await dialog(canvasElement, "Merge pull request"));
    await expect(view.getByText(/#42/)).toBeVisible();
  }
};

export const MergePullRequestLight: Story = { ...MergePullRequest, globals: { theme: "light" } };

export const MergePullRequestChecksRunning: Story = {
  render: () => <Seeded mode="mergePullRequest" gitStatus={{ ...status, uncommittedFiles: [] }} pullRequest={{ ...openPullRequest, checks: "Pending", review: "None" }} />,
  play: async ({ canvasElement }) => {
    await expect(await dialog(canvasElement, "Merge pull request")).toBeVisible();
  }
};
