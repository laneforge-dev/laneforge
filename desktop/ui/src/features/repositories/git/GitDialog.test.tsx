import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import type { LaneGitStatus, LanePullRequest } from "../../../api/types/laneGit";
import { connectFakeHost } from "../../../test/fakeHost";
import { displayText, lane as radarLane, session } from "../../../test/fixtures";
import type { LaneEntry } from "../laneModel";
import { GitDialog, type GitDialogMode } from "./GitDialog";

const laneId = "lane-login";
const base = `/api/repos/repo-1/lanes/${encodeURIComponent(laneId)}`;

function status(overrides: Partial<LaneGitStatus> = {}): LaneGitStatus {
  return {
    branch: "lf/login",
    baseBranch: "main",
    aheadOfBase: 1,
    behindBase: 0,
    upstream: null,
    aheadOfUpstream: 0,
    behindUpstream: 0,
    hasRemote: true,
    uncommittedFiles: [
      { path: "src/login.ts", changeKind: "Modified" },
      { path: "src/new.ts", changeKind: "Added" }
    ],
    operation: "None",
    conflictedFiles: [],
    conflictMarkersRemain: false,
    agentRunning: false,
    localMergeBlocker: null,
    commitSubjects: ["Add login form"],
    ...overrides
  };
}

function entry(): LaneEntry {
  return {
    repositoryId: "repo-1",
    repositoryName: "app",
    id: laneId,
    name: "lf/login",
    branch: "lf/login",
    isMain: false,
    radarLane: radarLane({ id: laneId }),
    runs: [session({ title: "Build the login page" })],
    status: "idle",
    archived: false
  };
}

const openPullRequest: LanePullRequest = {
  number: 7,
  title: "Build the login page",
  url: "https://github.com/acme/app/pull/7",
  state: "Open",
  isDraft: false,
  checks: "Passing",
  review: "Approved",
  mergeable: true
};

function renderDialog(mode: GitDialogMode, gitStatus: LaneGitStatus, pullRequest: LanePullRequest | null = null) {
  return render(
    <GitDialog mode={mode} lane={{ entry: entry(), radarLaneId: laneId }} status={gitStatus} pullRequest={pullRequest} onClose={() => undefined} />
  );
}

const succeeded = { body: { outcome: "Succeeded", output: displayText(""), conflictedFiles: [], resolvePrompt: null } };

describe("GitDialog", () => {
  it("create_pull_request_should_commit_every_ticked_file_then_open_a_draft", async () => {
    const requests: { path: string; body: unknown }[] = [];
    const record = (path: string, response: unknown) => (init?: RequestInit) => {
      requests.push({ path, body: JSON.parse(String(init?.body)) });
      return response as { body: unknown };
    };
    connectFakeHost({
      [`POST ${base}/git/commit`]: record("commit", succeeded),
      [`POST ${base}/pull-request`]: record("pull-request", { body: { url: "https://github.com/acme/app/pull/8" } })
    });

    renderDialog("pullRequest", status());

    expect(screen.getByRole("checkbox", { name: "Commit src/login.ts" })).toBeChecked();
    expect(screen.getByRole("checkbox", { name: "Commit src/new.ts" })).toBeChecked();
    expect(screen.getByLabelText("Commit message")).toHaveValue("Build the login page");
    expect(screen.getByLabelText("Title")).toHaveValue("Build the login page");
    expect(String((screen.getByLabelText("Description") as HTMLTextAreaElement).value)).toContain("- Add login form");

    fireEvent.click(screen.getByRole("checkbox", { name: "Create as draft" }));
    fireEvent.click(screen.getByRole("button", { name: "Commit and create pull request" }));

    await waitFor(() => expect(requests).toHaveLength(2));
    expect(requests[0]).toEqual({ path: "commit", body: { message: "Build the login page", paths: ["src/login.ts", "src/new.ts"] } });
    expect(requests[1].path).toBe("pull-request");
    expect(requests[1].body).toMatchObject({ title: "Build the login page", confirmed: true, draft: true });
  });

  it("commit_should_show_hook_output_and_stop_when_the_hook_fails", async () => {
    let pullRequests = 0;
    connectFakeHost({
      [`POST ${base}/git/commit`]: { body: { outcome: "Failed", output: displayText("lint failed: missing semicolon"), conflictedFiles: [], resolvePrompt: null } },
      [`POST ${base}/pull-request`]: () => {
        pullRequests++;
        return { body: { url: "x" } };
      }
    });

    renderDialog("pullRequest", status());
    fireEvent.click(screen.getByRole("button", { name: "Commit and create pull request" }));

    expect(await screen.findByText("lint failed: missing semicolon")).toBeInTheDocument();
    expect(pullRequests).toBe(0);
  });

  it("dialog_should_be_blocked_while_the_lanes_agent_runs", () => {
    connectFakeHost({});
    renderDialog("mergeLocally", status({ agentRunning: true }));

    expect(screen.getByText(/The lane's agent is running/)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Commit and merge" })).toBeDisabled();
  });

  it("merge_locally_should_show_the_blocker_and_stay_disabled", () => {
    connectFakeHost({});
    renderDialog("mergeLocally", status({ uncommittedFiles: [], localMergeBlocker: displayText("The lane is behind 'main'. Update it from 'main' first.") }));

    expect(screen.getByText("The lane is behind 'main'. Update it from 'main' first.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Merge locally" })).toBeDisabled();
  });

  it("merge_locally_should_merge_without_a_commit_step_when_the_tree_is_clean", async () => {
    let merged = false;
    connectFakeHost({
      [`POST ${base}/git/merge-locally`]: () => {
        merged = true;
        return succeeded;
      }
    });

    renderDialog("mergeLocally", status({ uncommittedFiles: [] }));
    expect(screen.queryByLabelText("Commit message")).not.toBeInTheDocument();
    expect(screen.getByRole("checkbox", { name: /Delete the lane afterwards/ })).not.toBeChecked();
    fireEvent.click(screen.getByRole("button", { name: "Merge locally" }));

    await waitFor(() => expect(merged).toBe(true));
  });

  it("merge_locally_should_delete_the_lane_with_its_chats_afterwards_when_asked", async () => {
    const deleted: unknown[] = [];
    connectFakeHost({
      [`POST ${base}/git/merge-locally`]: () => succeeded,
      [`POST ${base}/deletion`]: (init) => {
        deleted.push(JSON.parse(String(init?.body)));
        return { body: { deletedRuns: 1, pendingRuns: 0, worktreeRemoved: true } };
      },
      "GET /api/agents": { body: { sessions: [], next: null } },
      "GET /api/repos/repo-1/radar": { body: { repositoryId: "repo-1", lanes: [] } }
    });

    renderDialog("mergeLocally", status({ uncommittedFiles: [] }));
    fireEvent.click(screen.getByRole("checkbox", { name: /Delete the lane afterwards/ }));
    fireEvent.click(screen.getByRole("button", { name: "Merge locally" }));

    await waitFor(() => expect(deleted).toEqual([{ mode: "Now", removeWorktree: true, removeAgentFiles: false }]));
  });

  it("merge_locally_should_keep_the_submitted_status_when_the_lane_refreshes_after_the_merge", async () => {
    const behindAfterMerge = status({ uncommittedFiles: [], aheadOfBase: 0, behindBase: 1, localMergeBlocker: displayText("The lane is behind 'main'. Update it from 'main' first.") });
    let merged = false;
    const view = renderDialog("mergeLocally", status());
    connectFakeHost({
      [`POST ${base}/git/commit`]: () => succeeded,
      [`POST ${base}/git/merge-locally`]: () => {
        merged = true;
        view.rerender(
          <GitDialog mode="mergeLocally" lane={{ entry: entry(), radarLaneId: laneId }} status={behindAfterMerge} pullRequest={null} onClose={() => undefined} />
        );
        return succeeded;
      }
    });

    fireEvent.click(screen.getByRole("button", { name: "Commit and merge" }));

    await waitFor(() => expect(merged).toBe(true));
    await waitFor(() => expect(screen.getByRole("button", { name: "Commit and merge" })).toBeEnabled());
    expect(screen.queryByText("The lane is behind 'main'. Update it from 'main' first.")).not.toBeInTheDocument();
    expect(screen.getByRole("checkbox", { name: "Commit src/login.ts" })).toBeChecked();
  });

  it("commit_file_tree_should_select_and_deselect_the_files_the_search_shows", async () => {
    connectFakeHost({ [`GET ${base}/file`]: { body: { path: "src/login.ts", original: "a", modified: "b", isBinary: false, isTooLarge: false } } });
    renderDialog("mergeLocally", status({ uncommittedFiles: [
      { path: "src/login.ts", changeKind: "Modified" },
      { path: "src/new.ts", changeKind: "Added" },
      { path: "README.md", changeKind: "Modified" }
    ] }));

    fireEvent.click(screen.getByRole("button", { name: "Deselect all" }));
    expect(screen.getByText("0 of 3 selected")).toBeInTheDocument();

    fireEvent.change(screen.getByRole("textbox", { name: "Search files" }), { target: { value: "src" } });
    fireEvent.click(screen.getByRole("button", { name: "Select all" }));

    expect(screen.getByRole("checkbox", { name: "Commit src/login.ts" })).toBeChecked();
    expect(screen.getByRole("checkbox", { name: "Commit src/new.ts" })).toBeChecked();
    fireEvent.change(screen.getByRole("textbox", { name: "Search files" }), { target: { value: "" } });
    expect(screen.getByRole("checkbox", { name: "Commit README.md" })).not.toBeChecked();
    expect(screen.getByText("2 of 3 selected")).toBeInTheDocument();
  });

  it("commit_file_tree_folder_checkbox_should_toggle_every_file_inside_and_show_a_partial_state", () => {
    connectFakeHost({ [`GET ${base}/file`]: { body: { path: "src/login.ts", original: "a", modified: "b", isBinary: false, isTooLarge: false } } });
    renderDialog("mergeLocally", status({ uncommittedFiles: [
      { path: "src/login.ts", changeKind: "Modified" },
      { path: "src/new.ts", changeKind: "Added" },
      { path: "README.md", changeKind: "Modified" }
    ] }));

    const folder = screen.getByRole("checkbox", { name: "Commit src/" });
    fireEvent.click(screen.getByRole("checkbox", { name: "Commit src/new.ts" }));
    expect(folder).toHaveAttribute("aria-checked", "mixed");

    fireEvent.click(folder);
    expect(screen.getByRole("checkbox", { name: "Commit src/login.ts" })).toBeChecked();
    expect(screen.getByRole("checkbox", { name: "Commit src/new.ts" })).toBeChecked();

    fireEvent.click(folder);
    expect(screen.getByRole("checkbox", { name: "Commit src/login.ts" })).not.toBeChecked();
    expect(screen.getByRole("checkbox", { name: "Commit README.md" })).toBeChecked();
  });

  it("commit_file_tree_should_load_the_focused_file_against_the_lane_head", async () => {
    const urls: string[] = [];
    connectFakeHost({
      [`GET ${base}/file`]: (_init?: RequestInit, url?: URL) => {
        urls.push(String(url));
        return { body: { path: "src/login.ts", original: "a", modified: "b", isBinary: false, isTooLarge: false } };
      }
    });
    renderDialog("mergeLocally", status());

    await waitFor(() => expect(urls).toHaveLength(1));
    expect(urls[0]).toContain("path=src%2Flogin.ts");
    expect(urls[0]).toContain("uncommittedOnly=true");
  });

  it("merge_pull_request_should_send_the_chosen_method_and_branch_deletion", async () => {
    const bodies: unknown[] = [];
    connectFakeHost({
      [`POST ${base}/pull-request/merge`]: (init) => {
        bodies.push(JSON.parse(String(init?.body)));
        return succeeded;
      }
    });

    renderDialog("mergePullRequest", status(), openPullRequest);
    expect(screen.queryByLabelText("Commit message")).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole("radio", { name: "Squash and merge" }));
    fireEvent.click(screen.getByRole("checkbox", { name: "Delete the remote branch" }));
    fireEvent.click(screen.getByRole("button", { name: "Merge pull request" }));

    await waitFor(() => expect(bodies).toEqual([{ method: "Squash", deleteBranch: false }]));
  });
});
