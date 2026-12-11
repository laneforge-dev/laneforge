import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import type { LaneGitStatus, LanePullRequestStatus } from "../../../api/types/laneGit";
import { connectFakeHost } from "../../../test/fakeHost";
import { lane as radarLane, session } from "../../../test/fixtures";
import type { LaneEntry } from "../laneModel";
import { useLaneGitPanel } from "./LaneGitPanel";
import { laneGitStore } from "./laneGitStore";

const laneId = "branch:lf/login";
const base = `/api/repos/repo-1/lanes/${encodeURIComponent(laneId)}`;

function status(overrides: Partial<LaneGitStatus> = {}): LaneGitStatus {
  return {
    branch: "lf/login",
    baseBranch: "main",
    aheadOfBase: 2,
    behindBase: 0,
    upstream: null,
    aheadOfUpstream: 0,
    behindUpstream: 0,
    hasRemote: true,
    uncommittedFiles: [],
    operation: "None",
    conflictedFiles: [],
    conflictMarkersRemain: false,
    agentRunning: false,
    localMergeBlocker: null,
    commitSubjects: [],
    ...overrides
  };
}

const entry: LaneEntry = {
  repositoryId: "repo-1",
  repositoryName: "app",
  id: laneId,
  name: "lf/login",
  branch: "lf/login",
  isMain: false,
  radarLane: radarLane({ id: laneId }),
  runs: [],
  status: "idle",
  archived: false
};

function Harness() {
  const panel = useLaneGitPanel({ lane: entry, radarLaneId: laneId, revision: "r1" });
  return (
    <div>
      {panel.toolbar}
      {panel.banner}
      {panel.dialogs}
    </div>
  );
}

function pullRequestStatus(overrides: Partial<LanePullRequestStatus> = {}): { body: LanePullRequestStatus } {
  return { body: { gitHub: "Available", message: null, pullRequest: null, ...overrides } };
}

describe("lane Git panel", () => {
  beforeEach(() => laneGitStore.set({}));

  it("split_button_should_offer_create_pull_request_when_github_is_ready", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status() },
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Create pull request" })).toBeEnabled();
    expect(screen.getByText("↑2 ↓0 main")).toBeInTheDocument();
  });

  it("split_button_should_fall_back_to_merge_locally_and_show_the_gh_fix", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status() },
      [`GET ${base}/pull-request`]: pullRequestStatus({ gitHub: "SignedOut", message: "Run gh auth login" })
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Merge locally" })).toBeEnabled();
  });

  it("split_button_should_become_merge_pull_request_once_one_is_open", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ upstream: "origin/lf/login" }) },
      [`GET ${base}/pull-request`]: pullRequestStatus({
        pullRequest: {
          number: 7,
          title: "Login",
          url: "https://github.com/acme/app/pull/7",
          state: "Open",
          isDraft: false,
          checks: "Failing",
          review: "ReviewRequired",
          mergeable: true
        }
      })
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Merge pull request" })).toBeInTheDocument();
    expect(screen.getByText(/#7 · open · checks failing · review required/)).toBeInTheDocument();
  });

  it("update_from_base_conflict_should_list_files_and_open_them_in_the_editor", async () => {
    const updates: unknown[] = [];
    let opened: unknown = null;
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ behindBase: 1 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus(),
      [`GET /api/repos/repo-1/radar`]: { status: 404, body: {} },
      [`POST ${base}/git/update`]: (init) => {
        const body = JSON.parse(String(init?.body));
        updates.push(body);
        return {
          body: { outcome: "Conflict", output: "CONFLICT", conflictedFiles: ["src/app.ts"], conflictsKept: body.keepConflicts }
        };
      },
      [`POST ${base}/open-in-editor`]: (init) => {
        opened = JSON.parse(String(init?.body));
        return { status: 204 };
      }
    });

    render(<Harness />);
    fireEvent.click(await screen.findByRole("button", { name: "Update from main" }));

    expect(await screen.findByText("src/app.ts")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Ask the agent" })).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Open in editor" }));

    await waitFor(() => expect(opened).toEqual({ path: "src/app.ts" }));
    expect(updates).toEqual([{ keepConflicts: false }, { keepConflicts: true }]);
  });

  it("ask_agent_should_restart_the_merge_with_conflicts_kept_before_sending_the_prompt", async () => {
    const updates: unknown[] = [];
    let prompt: unknown = null;
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ behindBase: 1 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus(),
      [`GET /api/repos/repo-1/radar`]: { status: 404, body: {} },
      [`POST ${base}/git/update`]: (init) => {
        const body = JSON.parse(String(init?.body));
        updates.push(body);
        return { body: { outcome: "Conflict", output: "CONFLICT", conflictedFiles: ["src/app.ts"], conflictsKept: body.keepConflicts } };
      },
      "POST /api/agents/agent-1/messages": (init) => {
        prompt = JSON.parse(String(init?.body));
        return { body: session({ id: "agent-1" }) };
      }
    });

    const managedEntry = { ...entry, runs: [session({ id: "agent-1" })] };
    function ManagedHarness() {
      const panel = useLaneGitPanel({ lane: managedEntry, radarLaneId: laneId, revision: "r1" });
      return <div>{panel.toolbar}{panel.dialogs}</div>;
    }

    render(<ManagedHarness />);
    fireEvent.click(await screen.findByRole("button", { name: "Update from main" }));
    fireEvent.click(await screen.findByRole("button", { name: "Ask the agent" }));

    await waitFor(() => expect(prompt).not.toBeNull());
    expect(updates).toEqual([{ keepConflicts: false }, { keepConflicts: true }]);
    expect(prompt).toMatchObject({ prompt: expect.stringContaining("src/app.ts") });
  });

  it("merge_banner_should_block_other_actions_and_enable_finish_once_markers_are_gone", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: {
        body: status({ behindBase: 1, operation: "Merge", conflictedFiles: ["src/app.ts"], conflictMarkersRemain: false })
      },
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Finish merge" })).toBeEnabled();
    expect(screen.getByRole("button", { name: "Abort merge" })).toBeEnabled();
    expect(screen.getByRole("button", { name: "Update from main" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Create pull request" })).toBeDisabled();
  });

  it("merge_banner_should_keep_finish_disabled_while_conflict_markers_remain", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ operation: "Merge", conflictedFiles: ["src/app.ts"], conflictMarkersRemain: true }) },
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Finish merge" })).toBeDisabled();
  });
});
