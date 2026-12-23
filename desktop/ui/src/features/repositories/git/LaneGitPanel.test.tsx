import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { runMenuCommand } from "../../../app/menuCommands";
import { Button } from "@/components/ui/button";
import { beforeEach, describe, expect, it } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { AppLanePanes } from "../../../app/AppLanePanes";
import { ResolveConflictsDialog } from "../../../components/lanes/ResolveConflictsDialog";
import type { LaneGitStatus, LanePullRequestStatus } from "../../../api/types/laneGit";
import { connectFakeHost } from "../../../test/fakeHost";
import { lane as radarLane, session } from "../../../test/fixtures";
import type { LaneEntry } from "../../../domain/lanes/laneModel";
import { useLaneGitPanel } from "./LaneGitPanel";
import { laneGitStore } from "../../../domain/laneGit/laneGitStore";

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
  name: "login",
  branch: "lf/login",
  isMain: false,
  radarLane: radarLane({ id: laneId }),
  runs: [],
  status: "idle",
  archived: false
};

function Harness({ lane = entry }: { lane?: LaneEntry }) {
  const panel = useLaneGitPanel({ lane, radarLaneId: laneId, revision: "r1" });
  return (
    <TooltipProvider>
      {panel.status}
      {panel.alerts}
      {panel.toolbar}
      {panel.actions}
      {panel.operation}
      {panel.dialogs}
      <ResolveConflictsDialog />
      <Button onClick={() => panel.run("abort")}>abort-command</Button>
    </TooltipProvider>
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

  it("commit_action_should_be_disabled_without_changes_and_open_the_commit_dialog_with_them", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ uncommittedFiles: [{ path: "src/app.ts", changeKind: "Modified" }] }) },
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });

    render(
      <AppLanePanes>
        <Harness />
      </AppLanePanes>
    );

    const commit = await screen.findByRole("button", { name: "Commit" });
    expect(screen.getByText("1 uncommitted")).toBeInTheDocument();
    expect(commit).toBeEnabled();
    fireEvent.click(commit);

    expect(await screen.findByRole("dialog", { name: "Commit" })).toBeInTheDocument();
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

    expect(await screen.findByRole("button", { name: "Merge pull request" })).toBeDisabled();
    expect(screen.getByText(/#7 · open · review required/)).toBeInTheDocument();
    expect(screen.getByRole("img", { name: "Checks are failing" })).toBeInTheDocument();
    expect(screen.getByLabelText("Merge pull request: Checks on GitHub are failing. Fix them before merging.")).toBeInTheDocument();
  });

  it("merge_pull_request_should_stay_enabled_while_checks_run_and_show_their_state", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ upstream: "origin/lf/login" }) },
      [`GET ${base}/pull-request`]: pullRequestStatus({
        pullRequest: { number: 7, title: "Login", url: "https://github.com/acme/app/pull/7", state: "Open", isDraft: false, checks: "Pending", review: "Approved", mergeable: true }
      })
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Merge pull request" })).toBeEnabled();
    expect(screen.getByRole("img", { name: "Checks are still running" })).toBeInTheDocument();
  });

  it("checks_icon_should_be_absent_without_checks", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ upstream: "origin/lf/login" }) },
      [`GET ${base}/pull-request`]: pullRequestStatus({
        pullRequest: { number: 7, title: "Login", url: "https://github.com/acme/app/pull/7", state: "Open", isDraft: false, checks: "None", review: "Approved", mergeable: true }
      })
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Merge pull request" })).toBeEnabled();
    expect(screen.queryByRole("img")).not.toBeInTheDocument();
  });

  it("update_from_base_conflict_should_say_nothing_changed_and_list_files_without_resolve_yourself", async () => {
    const updates: unknown[] = [];
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ behindBase: 1 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus(),
      [`GET /api/repos/repo-1/radar`]: { status: 404, body: {} },
      [`POST ${base}/git/update`]: (init) => {
        updates.push(init?.body ?? null);
        return { body: conflict };
      }
    });

    render(<Harness />);
    fireEvent.click(await screen.findByRole("button", { name: "Update from main" }));

    expect(await screen.findByText("src/app.ts")).toBeInTheDocument();
    expect(screen.getByText("Nothing was changed. These files would conflict:")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Resolve with agent" })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Resolve manually" })).not.toBeInTheDocument();
    expect(updates).toEqual([null]);
  });

  it("update_conflict_dialog_should_name_the_base_branch", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ behindBase: 1 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus(),
      [`GET /api/repos/repo-1/radar`]: { status: 404, body: {} },
      [`POST ${base}/git/update`]: { body: conflict }
    });

    render(<Harness />);
    fireEvent.click(await screen.findByRole("button", { name: "Update from main" }));

    expect(await screen.findByRole("alertdialog", { name: "Merge conflicts stopped “Update from main”" })).toBeInTheDocument();
  });

  it("status_bar_should_show_a_conflict_with_the_base_and_offer_resolve", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ behindBase: 1 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });

    render(<Harness lane={{ ...entry, radarLane: radarLane({ id: laneId, baseConflictFiles: ["src/config.ts"] }) }} />);

    expect(await screen.findByText("Conflicts with main · 1 file")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Resolve with agent" })).toBeEnabled();
  });

  it("resolve_in_the_header_should_name_the_model_before_the_agent_starts", async () => {
    const prompts: unknown[] = [];
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ behindBase: 1 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus(),
      "POST /api/agents/agent-1/messages": (init) => {
        prompts.push(JSON.parse(String(init?.body)));
        return { body: session() };
      }
    });
    render(<Harness lane={{ ...entry, runs: [session({ model: "claude-opus-4-1" })], radarLane: radarLane({ id: laneId, baseConflictFiles: ["src/config.ts"] }) }} />);

    fireEvent.click(await screen.findByRole("button", { name: "Resolve with agent" }));

    const confirm = await screen.findByRole("alertdialog", { name: "Resolve the conflicts with main?" });
    expect(confirm).toHaveTextContent("The agent is Claude with Opus 4.1.");
    expect(prompts).toEqual([]);
    fireEvent.click(within(confirm).getByRole("button", { name: "Resolve with agent" }));
    await waitFor(() => expect(prompts).toHaveLength(1));
  });

  it("ship_button_should_have_no_options_menu_without_a_remote", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ hasRemote: false }) },
      [`GET ${base}/pull-request`]: pullRequestStatus({ gitHub: "NoGitHubRemote" })
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Merge locally" })).toBeEnabled();
    expect(screen.queryByRole("button", { name: "More merge options" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Push" })).not.toBeInTheDocument();
  });

  it("pull_should_show_only_when_behind_origin", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ upstream: "origin/lf/login", behindUpstream: 0 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Create pull request" })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Pull" })).not.toBeInTheDocument();
  });

  it("ship_button_should_be_disabled_with_a_reason_when_nothing_is_ahead", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ aheadOfBase: 0 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Create pull request" })).toBeDisabled();
    expect(screen.getByLabelText("Create pull request: No commits to merge yet")).toBeInTheDocument();
  });

  it("merged_lane_should_hide_update_from_base", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ aheadOfBase: 0, behindBase: 1 }) },
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });

    const mergedEntry = { ...entry, radarLane: radarLane({ id: laneId, mergedAt: "2026-12-01T10:00:00Z" }) };
    function MergedHarness() {
      const panel = useLaneGitPanel({ lane: mergedEntry, radarLaneId: laneId, revision: "r1" });
      return <TooltipProvider>{panel.status}{panel.toolbar}</TooltipProvider>;
    }

    render(<MergedHarness />);

    expect(await screen.findByText("merged into main")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Update from main" })).not.toBeInTheDocument();
  });

  it("merge_pull_request_should_be_disabled_when_github_reports_conflicts", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ upstream: "origin/lf/login" }) },
      [`GET ${base}/pull-request`]: pullRequestStatus({
        pullRequest: { number: 7, title: "Login", url: "https://github.com/acme/app/pull/7", state: "Open", isDraft: false, checks: "Passing", review: "Approved", mergeable: false }
      })
    });

    render(<Harness />);

    expect(await screen.findByRole("button", { name: "Merge pull request" })).toBeDisabled();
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
      return <TooltipProvider>{panel.toolbar}{panel.dialogs}</TooltipProvider>;
    }

    render(<ManagedHarness />);
    fireEvent.click(await screen.findByRole("button", { name: "Update from main" }));
    fireEvent.click(await screen.findByRole("button", { name: "Resolve with agent" }));

    await waitFor(() => expect(prompt).toMatchObject({ prompt: conflict.resolvePrompt }));
  });

  it("merge_locally_dialog_should_follow_the_refreshed_status_after_updating_from_base", async () => {
    let current = status({ behindBase: 3, localMergeBlocker: { code: "LaneGit.BehindBase", text: "behind", values: {} } });
    const posts: string[] = [];
    connectFakeHost({
      [`GET ${base}/git`]: () => ({ body: current }),
      [`GET ${base}/pull-request`]: pullRequestStatus({ gitHub: "SignedOut", message: "Run gh auth login" }),
      [`GET /api/repos/repo-1/radar`]: { status: 404, body: {} },
      [`POST ${base}/git/update`]: () => {
        posts.push("update");
        current = status();
        return { body: { outcome: "Succeeded", output: { code: "", text: "", values: {} }, conflictedFiles: [], resolvePrompt: null } };
      },
      [`POST ${base}/git/merge-locally`]: () => {
        posts.push("merge");
        return { body: { outcome: "Succeeded", output: { code: "", text: "", values: {} }, conflictedFiles: [], resolvePrompt: null } };
      }
    });

    render(<Harness lane={{ ...entry, name: "login" }} />);
    fireEvent.click(await screen.findByRole("button", { name: "Merge locally" }));
    const dialog = await screen.findByRole("dialog", { name: "Merge locally" });
    expect(within(dialog).getByRole("status")).toHaveTextContent("login is 3 commits behind main.");
    fireEvent.click(within(dialog).getByRole("button", { name: "Update from main" }));

    await waitFor(() => expect(within(dialog).getByRole("status")).toHaveTextContent("Up to date with main."));
    fireEvent.click(within(dialog).getByRole("button", { name: "Merge locally" }));

    await waitFor(() => expect(posts).toEqual(["update", "merge"]));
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

    await waitFor(() => expect(started).toEqual({ agentId: "claude-code", laneId, purpose: "ResolveConflicts", prompt: conflict.resolvePrompt }));
  });

  it("merge_chip_should_block_other_actions_open_the_editor_and_keep_abort_reachable", async () => {
    let opened: unknown = null;
    connectFakeHost({
      [`GET ${base}/git`]: {
        body: status({ behindBase: 1, operation: "Merge", conflictedFiles: ["src/app.ts"], conflictMarkersRemain: true })
      },
      [`GET ${base}/pull-request`]: pullRequestStatus(),
      [`POST ${base}/open-in-editor`]: (init) => {
        opened = JSON.parse(String(init?.body));
        return { status: 204 };
      }
    });

    render(<Harness />);

    const chip = await screen.findByRole("button", { name: "Merging · 1 conflict" });
    await userEvent.hover(chip);
    expect(await screen.findByRole("tooltip")).toHaveTextContent(/Merge in progress\. Resolve the conflict markers in 1 file/);
    fireEvent.click(chip);
    await waitFor(() => expect(opened).toEqual({ path: "src/app.ts" }));
    fireEvent.click(screen.getByRole("button", { name: "abort-command" }));
    expect(await screen.findByRole("alertdialog", { name: "Abort the merge?" })).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("button", { name: "Finish merge" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Update from main" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Create pull request" })).toBeDisabled();
  });

  it("merge_options_shortcut_should_not_open_later_when_nothing_can_be_merged_yet", async () => {
    let ahead = 0;
    connectFakeHost({
      [`GET ${base}/git`]: () => ({ body: status({ aheadOfBase: ahead }) }),
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });
    function RevisionHarness({ revision }: { revision: string }) {
      const panel = useLaneGitPanel({ lane: entry, radarLaneId: laneId, revision });
      return <TooltipProvider>{panel.actions}{panel.toolbar}</TooltipProvider>;
    }
    const view = render(<RevisionHarness revision="r1" />);
    expect(await screen.findByRole("button", { name: "Create pull request" })).toBeDisabled();

    act(() => runMenuCommand("ship-options"));
    ahead = 1;
    view.rerender(<RevisionHarness revision="r2" />);

    await waitFor(() => expect(screen.getByRole("button", { name: "Create pull request" })).toBeEnabled());
    expect(screen.queryByRole("menu")).not.toBeInTheDocument();

    act(() => runMenuCommand("ship-options"));
    expect(await screen.findByRole("menu")).toBeInTheDocument();
  });

  it("lane_shortcuts_should_open_the_commit_dialog", async () => {
    connectFakeHost({
      [`GET ${base}/git`]: { body: status({ uncommittedFiles: [{ path: "src/app.ts", changeKind: "Modified" }] }) },
      [`GET ${base}/pull-request`]: pullRequestStatus()
    });
    render(
      <AppLanePanes>
        <Harness />
      </AppLanePanes>
    );
    await screen.findByRole("button", { name: "Commit" });

    act(() => runMenuCommand("commit-lane"));
    expect(await screen.findByRole("dialog", { name: "Commit" })).toBeInTheDocument();
  });
});
