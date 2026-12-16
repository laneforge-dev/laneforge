import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it } from "vitest";
import type { LaneGitStatus, LanePullRequestStatus } from "../../../api/types/laneGit";
import { connectFakeHost } from "../../../test/fakeHost";
import { lane as radarLane, session } from "../../../test/fixtures";
import type { LaneEntry } from "../laneModel";
import { useLaneGitPanel } from "./LaneGitPanel";
import { laneGitStore } from "./laneGitStore";

const laneId = "lane-1";
const conflict = {
  outcome: "Conflict",
  output: { code: "LaneGit.MergeWouldConflict", text: "The merge has conflicts.", values: {} },
  conflictedFiles: ["src/app.ts"],
  resolvePrompt: "Merge main into this branch and resolve the merge conflicts in these files:\n- src/app.ts\n"
};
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

  it("update_from_base_conflict_should_list_files_and_resolve_them_in_the_editor", async () => {
    const updates: unknown[] = [];
    let opened: unknown = null;
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ behindBase: 1 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus(),
      [`GET /api/repos/repo-1/radar`]: { status: 404, body: {} },
      [`POST ${base}/git/update`]: (init) => {
        updates.push(init?.body ?? null);
        return { body: conflict };
      },
      [`POST ${base}/open-in-editor`]: (init) => {
        opened = JSON.parse(String(init?.body));
        return { status: 204 };
      }
    });

    render(<Harness />);
    fireEvent.click(await screen.findByRole("button", { name: "Update from main" }));

    expect(await screen.findByText("src/app.ts")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Resolve with agent" })).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Resolve yourself" }));

    await waitFor(() => expect(opened).toEqual({ path: "src/app.ts" }));
    expect(updates).toEqual([null]);
  });

  it("resolve_with_agent_should_send_the_backend_prompt_to_the_latest_session", async () => {
    let prompt: unknown = null;
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ behindBase: 1 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus(),
      [`GET /api/repos/repo-1/radar`]: { status: 404, body: {} },
      [`POST ${base}/git/update`]: { body: conflict },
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
    fireEvent.click(await screen.findByRole("button", { name: "Resolve with agent" }));

    await waitFor(() => expect(prompt).toMatchObject({ prompt: conflict.resolvePrompt }));
  });

  it("resolve_with_agent_should_start_a_new_session_in_the_lane_without_a_managed_one", async () => {
    let started: unknown = null;
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ behindBase: 1 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus(),
      [`GET /api/repos/repo-1/radar`]: { status: 404, body: {} },
      [`POST ${base}/git/update`]: { body: conflict },
      "POST /api/agents": (init) => {
        started = JSON.parse(String(init?.body));
        return { status: 201, body: session({ id: "agent-2", laneId }) };
      }
    });

    render(<Harness />);
    fireEvent.click(await screen.findByRole("button", { name: "Update from main" }));
    fireEvent.click(await screen.findByRole("button", { name: "Resolve with agent" }));

    await waitFor(() => expect(started).toEqual({ laneId, prompt: conflict.resolvePrompt }));
  });

  it("merge_banner_should_block_other_actions_and_offer_editor_and_abort", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: {
        body: status({ behindBase: 1, operation: "Merge", conflictedFiles: ["src/app.ts"], conflictMarkersRemain: false })
      },
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Abort merge" })).toBeEnabled();
    expect(screen.getByText(/Commit the merge in your editor or terminal/)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Finish merge" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Update from main" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Create pull request" })).toBeDisabled();
  });
});
