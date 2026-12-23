import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { toast } from "sonner";
import { AppLanePanes } from "../../../app/AppLanePanes";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { agentEventsStore } from "../../../state/stores";
import { initialTasksState, tasksStore } from "../../../domain/tasks/taskStore";
import { task } from "../../../domain/tasks/taskFixtures";
import type { LaneGitStatus, LanePullRequest } from "../../../api/types/laneGit";
import { connectFakeHost } from "../../../test/fakeHost";
import { displayText, event, lane as radarLane, session } from "../../../test/fixtures";
import type { LaneEntry } from "../../../domain/lanes/laneModel";
import { GitDialog, wholeWords, type GitDialogMode } from "./GitDialog";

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

function entry(overrides: Partial<LaneEntry> = {}): LaneEntry {
  return {
    repositoryId: "repo-1",
    repositoryName: "app",
    id: laneId,
    name: "login",
    branch: "lf/login",
    isMain: false,
    radarLane: radarLane({ id: laneId }),
    runs: [session({ title: "Build the login page" })],
    status: "idle",
    archived: false,
    ...overrides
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

function renderDialog(mode: GitDialogMode, gitStatus: LaneGitStatus, pullRequest: LanePullRequest | null = null, laneEntry = entry(), onClose: () => void = () => undefined) {
  return render(
    <AppLanePanes>
      <GitDialog mode={mode} lane={{ entry: laneEntry, radarLaneId: laneId }} status={gitStatus} pullRequest={pullRequest} onClose={onClose} />
    </AppLanePanes>
  );
}

const behindBlocker = { code: "LaneGit.BehindBase", text: "The lane is behind 'main'. Update it from 'main' first.", values: { baseBranch: "main" } };

function behind(overrides: Partial<LaneGitStatus> = {}): LaneGitStatus {
  return status({ uncommittedFiles: [], behindBase: 2, localMergeBlocker: behindBlocker, ...overrides });
}

function loginLane(overrides: Partial<LaneEntry> = {}): LaneEntry {
  return entry({ name: "login", ...overrides });
}

function mergeNote() {
  return within(screen.getByRole("dialog", { name: "Merge locally" })).getByRole("status");
}

const succeeded = { body: { outcome: "Succeeded", output: displayText(""), conflictedFiles: [], resolvePrompt: null } };

describe("GitDialog", () => {
  beforeEach(() => agentEventsStore.set({ "agent-1": [event(1, { kind: "Prompt", text: "Create a login page. Then stop. Do" }), event(2, { kind: "Text", text: "**Build the login page**\n\nAdded the form and tests." })] }));

  afterEach(() => {
    agentEventsStore.set({});
    tasksStore.set(initialTasksState);
  });

  it("commit_message_should_default_to_the_linked_tasks", () => {
    tasksStore.set({
      ...initialTasksState,
      loaded: true,
      byId: {
        two: task({ id: "two", number: 2, key: "AL-2", title: "Add login tests", laneIds: [laneId] }),
        one: task({ id: "one", number: 1, key: "AL-1", title: "Add login form", laneIds: [laneId] }),
        other: task({ id: "other", number: 3, key: "AL-3", title: "Elsewhere", laneIds: ["lane-other"] })
      }
    });
    connectFakeHost({});

    renderDialog("commit", status());

    expect(screen.getByLabelText("Commit message")).toHaveValue("AL-1 Add login form\nAL-2 Add login tests");
  });

  it("commit_message_should_be_empty_with_a_placeholder_without_tasks_or_an_answer", () => {
    agentEventsStore.set({});
    connectFakeHost({});

    renderDialog("commit", status());

    const message = screen.getByLabelText("Commit message");
    expect(message).toHaveValue("");
    expect(message).toHaveAttribute("placeholder", "Describe what this commit changes");
  });

  it("merge_commit_message_should_use_the_lane_name_instead_of_the_agent_reply", () => {
    connectFakeHost({});

    renderDialog("mergeLocally", status());

    expect(screen.getByLabelText("Commit message")).toHaveValue("Merge login");
  });

  it("commit_message_should_not_be_the_agent_reply", () => {
    connectFakeHost({});

    renderDialog("commit", status());

    expect(screen.getByLabelText("Commit message")).toHaveValue("");
  });

  it("whole_words_should_drop_a_word_cut_by_the_title_limit", () => {
    const cut = "Refactor the settings page so every card saves on change and nothing else. Do nothing el";
    expect(cut.length).toBeGreaterThanOrEqual(80);
    expect(wholeWords(cut)).toBe("Refactor the settings page so every card saves on change and nothing else. Do nothing");
    expect(wholeWords("Short title")).toBe("Short title");
  });

  it("command_enter_in_the_commit_message_should_commit", async () => {
    let commits = 0;
    connectFakeHost({
      [`POST ${base}/git/commit`]: () => {
        commits++;
        return succeeded;
      },
      [`GET ${base}/git`]: { body: status({ uncommittedFiles: [] }) },
      [`GET ${base}/pull-request`]: { body: { gitHub: "Available", message: null, pullRequest: null } },
      [`GET /api/repos/repo-1/radar`]: { status: 404, body: {} }
    });

    renderDialog("commit", status());
    fireEvent.change(screen.getByLabelText("Commit message"), { target: { value: "Add the login form" } });
    fireEvent.keyDown(screen.getByLabelText("Commit message"), { key: "Enter", metaKey: true });

    await waitFor(() => expect(commits).toBe(1));
  });

  it("pull_request_should_be_blocked_while_a_file_is_unticked", () => {
    renderDialog("pullRequest", status());

    fireEvent.click(screen.getByRole("checkbox", { name: "Commit src/new.ts" }));

    expect(screen.getByText(/1 file is not selected/)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Commit and create pull request" })).toBeDisabled();
  });

  it("merge_locally_should_explain_that_unticked_files_stay_behind", () => {
    renderDialog("mergeLocally", status());

    fireEvent.click(screen.getByRole("checkbox", { name: "Commit src/new.ts" }));

    expect(screen.getByText("1 unselected file stays uncommitted in the lane and is not merged into main.")).toBeInTheDocument();
  });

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
    expect(screen.getByLabelText("Commit message")).toHaveValue("login");
    expect(screen.getByLabelText("Title")).toHaveValue("Build the login page");
    expect(String((screen.getByLabelText("Description") as HTMLTextAreaElement).value)).toContain("- Add login form");

    fireEvent.click(screen.getByRole("checkbox", { name: "Create as draft" }));
    fireEvent.click(screen.getByRole("button", { name: "Commit and create pull request" }));

    await waitFor(() => expect(requests).toHaveLength(2));
    expect(requests[0]).toEqual({ path: "commit", body: { message: "login", paths: ["src/login.ts", "src/new.ts"] } });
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

  it("merge_locally_should_describe_the_lane_by_branch_and_say_when_it_is_up_to_date", () => {
    connectFakeHost({});
    renderDialog("mergeLocally", status({ uncommittedFiles: [] }), null, loginLane());

    expect(screen.getByText(/in the main checkout/)).toHaveTextContent("Merge lf/login into main in the main checkout. Nothing is pushed.");
    expect(mergeNote()).toHaveTextContent("Up to date with main.");
    expect(screen.getByText("Removes its sessions, agent transcripts, worktree and local branch. Its recorded tokens still count in the limits.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Merge locally" })).toBeEnabled();
  });

  it("merge_locally_should_offer_an_update_first_when_the_lane_is_behind", () => {
    connectFakeHost({});
    renderDialog("mergeLocally", behind(), null, loginLane());

    expect(mergeNote()).toHaveTextContent("lf/login is 2 commits behind main.");
    expect(mergeNote()).toHaveTextContent("Update it first, then merge.");
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
    expect(screen.queryByText(/Update it from 'main' first/)).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Merge locally" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Update from main" })).toBeEnabled();
    expect(screen.getByRole("checkbox", { name: /Delete the lane afterwards/ })).toBeInTheDocument();
  });

  it("merge_locally_should_update_the_lane_in_place_and_then_merge", async () => {
    const posts: string[] = [];
    connectFakeHost({
      [`POST ${base}/git/update`]: () => {
        posts.push("update");
        return succeeded;
      },
      [`POST ${base}/git/merge-locally`]: () => {
        posts.push("merge");
        return succeeded;
      }
    });
    const onClose = vi.fn();
    renderDialog("mergeLocally", behind(), null, loginLane(), onClose);

    fireEvent.click(screen.getByRole("button", { name: "Update from main" }));

    expect(await screen.findByRole("button", { name: "Merge locally" })).toBeEnabled();
    expect(mergeNote()).toHaveTextContent("Up to date with main.");
    expect(onClose).not.toHaveBeenCalled();
    fireEvent.keyDown(screen.getByRole("button", { name: "Merge locally" }), { key: "Enter", metaKey: true });

    await waitFor(() => expect(posts).toEqual(["update", "merge"]));
    await waitFor(() => expect(onClose).toHaveBeenCalled());
  });

  it("merge_locally_should_switch_to_resolve_when_the_update_would_conflict", async () => {
    let prompt: unknown = null;
    connectFakeHost({
      [`POST ${base}/git/update`]: {
        body: {
          outcome: "Conflict",
          output: displayText("Nothing was changed: the merge would conflict."),
          conflictedFiles: ["src/a.ts", "src/b.ts", "src/c.ts", "src/d.ts", "src/e.ts"],
          resolvePrompt: "Merge main and resolve the conflicts"
        }
      },
      "POST /api/agents/agent-1/messages": (init) => {
        prompt = JSON.parse(String(init?.body));
        return { body: session({ id: "agent-1" }) };
      }
    });
    const onClose = vi.fn();
    renderDialog("mergeLocally", behind(), null, loginLane(), onClose);

    fireEvent.keyDown(screen.getByRole("button", { name: "Update from main" }), { key: "Enter", ctrlKey: true });

    const resolve = await screen.findByRole("button", { name: "Resolve with agent" });
    expect(mergeNote()).toHaveTextContent("Conflicts with main in 5 files");
    const listed = within(mergeNote()).getByRole("list", { name: "Conflicting files" });
    expect(within(listed).getAllByRole("listitem").map((item) => item.textContent)).toEqual(["src/a.ts", "src/b.ts", "src/c.ts", "+2 more"]);
    expect(screen.queryByText("Git stopped. Nothing else was changed.")).not.toBeInTheDocument();
    fireEvent.click(resolve);

    await waitFor(() => expect(prompt).toMatchObject({ prompt: "Merge main and resolve the conflicts", purpose: "ResolveConflicts" }));
    await waitFor(() => expect(onClose).toHaveBeenCalled());
  });

  it("merge_locally_should_offer_resolve_right_away_when_the_radar_already_sees_base_conflicts", async () => {
    let prompt: { prompt?: string } | null = null;
    connectFakeHost({
      "POST /api/agents/agent-1/messages": (init) => {
        prompt = JSON.parse(String(init?.body));
        return { body: session({ id: "agent-1" }) };
      }
    });
    renderDialog("mergeLocally", behind(), null, loginLane({ radarLane: radarLane({ id: laneId, behindBy: 2, baseConflictFiles: ["src/login.ts"] }) }));

    expect(mergeNote()).toHaveTextContent("Conflicts with main in 1 file");
    expect(within(mergeNote()).getByText("src/login.ts")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Resolve with agent" }));

    await waitFor(() => expect(prompt?.prompt).toContain("src/login.ts"));
  });

  it("merge_locally_should_show_a_failed_update_as_an_error_and_stay_behind", async () => {
    connectFakeHost({
      [`POST ${base}/git/update`]: { body: { outcome: "Failed", output: displayText("fatal: worktree is dirty"), conflictedFiles: [], resolvePrompt: null } }
    });
    renderDialog("mergeLocally", behind(), null, loginLane());

    fireEvent.click(screen.getByRole("button", { name: "Update from main" }));

    expect(await screen.findByText("fatal: worktree is dirty")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Update from main" })).toBeEnabled();
  });

  it("merge_locally_should_show_other_blockers_as_a_neutral_note_and_stay_disabled", () => {
    connectFakeHost({});
    renderDialog("mergeLocally", status({ uncommittedFiles: [], localMergeBlocker: displayText("The main checkout has uncommitted changes. Commit or stash them there first.") }));

    expect(mergeNote()).toHaveTextContent("The main checkout has uncommitted changes.");
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Merge locally" })).toBeDisabled();
  });

  it("merge_locally_should_still_show_host_errors_from_the_merge", async () => {
    connectFakeHost({
      [`POST ${base}/git/merge-locally`]: { body: { outcome: "Failed", output: displayText("fatal: refusing to merge"), conflictedFiles: [], resolvePrompt: null } }
    });
    renderDialog("mergeLocally", status({ uncommittedFiles: [] }));

    fireEvent.click(screen.getByRole("button", { name: "Merge locally" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("fatal: refusing to merge");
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
    const behindAfterMerge = status({ uncommittedFiles: [], aheadOfBase: 0, behindBase: 1, localMergeBlocker: behindBlocker });
    let merged = false;
    const view = renderDialog("mergeLocally", status());
    connectFakeHost({
      [`POST ${base}/git/commit`]: () => succeeded,
      [`POST ${base}/git/merge-locally`]: () => {
        merged = true;
        view.rerender(
          <AppLanePanes>
            <GitDialog mode="mergeLocally" lane={{ entry: entry(), radarLaneId: laneId }} status={behindAfterMerge} pullRequest={null} onClose={() => undefined} />
          </AppLanePanes>
        );
        return succeeded;
      }
    });

    fireEvent.click(screen.getByRole("button", { name: "Commit and merge" }));

    await waitFor(() => expect(merged).toBe(true));
    await waitFor(() => expect(screen.getByRole("button", { name: "Commit and merge" })).toBeEnabled());
    expect(screen.queryByRole("button", { name: "Update from main" })).not.toBeInTheDocument();
    expect(screen.getByRole("checkbox", { name: "Commit src/login.ts" })).toBeChecked();
  });

  it("commit_dialog_should_focus_the_commit_message_and_have_no_footer_divider", async () => {
    connectFakeHost({});

    renderDialog("commit", status());

    await waitFor(() => expect(screen.getByLabelText("Commit message")).toHaveFocus());
    expect(document.querySelector("[data-slot=dialog-footer]")).not.toHaveAttribute("data-divided");
  });

  it("commit_dialog_should_keep_its_wide_layout_while_it_closes_after_a_commit", async () => {
    const committed = status({ uncommittedFiles: [] });
    let view: ReturnType<typeof renderDialog> | null = null;
    const rerender = (mode: GitDialogMode | null, gitStatus: LaneGitStatus) =>
      view?.rerender(
        <AppLanePanes>
          <GitDialog mode={mode} lane={{ entry: entry(), radarLaneId: laneId }} status={gitStatus} pullRequest={null} onClose={() => rerender(null, committed)} />
        </AppLanePanes>
      );
    connectFakeHost({
      [`POST ${base}/git/commit`]: () => {
        rerender("commit", committed);
        return succeeded;
      },
      [`GET ${base}/git`]: { body: committed },
      [`GET ${base}/pull-request`]: { body: { gitHub: "Available", message: null, pullRequest: null } },
      [`GET /api/repos/repo-1/radar`]: { status: 404, body: {} }
    });
    view = renderDialog("commit", status(), null, entry(), () => rerender(null, committed));
    const content = document.querySelector<HTMLElement>("[data-slot=dialog-content]");
    const wideClass = content?.className ?? "";
    expect(wideClass).toContain("sm:max-w-[min(1200px,94vw)]");

    fireEvent.change(screen.getByLabelText("Commit message"), { target: { value: "Add the login form" } });
    fireEvent.click(screen.getByRole("button", { name: "Commit" }));

    await waitFor(() => expect(content).toHaveAttribute("data-state", "closed"));
    expect(content?.className).toContain("sm:max-w-[min(1200px,94vw)]");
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

  it("merge_pull_request_should_say_when_checks_are_still_running", () => {
    renderDialog("mergePullRequest", status(), { ...openPullRequest, checks: "Pending" });

    expect(screen.getByText("Merge #7 “Build the login page” on GitHub. Checks are still running.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Merge pull request" })).toBeEnabled();
  });

  it("merge_pull_request_should_not_mention_checks_once_they_passed", () => {
    renderDialog("mergePullRequest", status(), openPullRequest);

    expect(screen.getByText("Merge #7 “Build the login page” on GitHub.")).toBeInTheDocument();
  });

  it("escape_should_ask_before_dropping_a_typed_commit_message", async () => {
    connectFakeHost({});
    const onClose = vi.fn();
    renderDialog("commit", status(), null, entry(), onClose);
    const message = screen.getByLabelText("Commit message");
    await userEvent.type(message, "Fix the login redirect");

    await userEvent.keyboard("{Escape}");
    const confirm = await screen.findByRole("alertdialog", { name: "Discard the text you typed?" });
    expect(onClose).not.toHaveBeenCalled();
    await userEvent.click(within(confirm).getByRole("button", { name: "Keep editing" }));
    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(message).toHaveValue("Fix the login redirect");

    await userEvent.click(screen.getByRole("button", { name: "Cancel" }));
    await userEvent.click(within(await screen.findByRole("alertdialog")).getByRole("button", { name: "Discard" }));
    expect(onClose).toHaveBeenCalledOnce();
  });

  it("escape_should_close_the_dialog_at_once_when_nothing_was_typed", async () => {
    connectFakeHost({});
    const onClose = vi.fn();
    renderDialog("commit", status(), null, entry(), onClose);

    await userEvent.keyboard("{Escape}");

    expect(onClose).toHaveBeenCalledOnce();
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
  });

  it("escape_in_the_file_search_should_clear_it_and_keep_the_dialog_open", async () => {
    connectFakeHost({});
    const onClose = vi.fn();
    renderDialog("commit", status(), null, entry(), onClose);
    const search = screen.getByRole("textbox", { name: "Search files" });
    await userEvent.type(search, "login");

    await userEvent.keyboard("{Escape}");

    expect(search).toHaveValue("");
    expect(onClose).not.toHaveBeenCalled();
  });

  it("commit_should_confirm_with_a_toast", async () => {
    const success = vi.spyOn(toast, "success");
    connectFakeHost({ [`POST ${base}/git/commit`]: succeeded });
    const onClose = vi.fn();
    renderDialog("commit", status(), null, entry(), onClose);
    await userEvent.type(screen.getByLabelText("Commit message"), "Add login");

    await userEvent.click(screen.getByRole("button", { name: "Commit" }));

    await waitFor(() => expect(success).toHaveBeenCalledWith("2 files committed"));
    expect(onClose).toHaveBeenCalledOnce();
    success.mockRestore();
  });

  it("merge_conflicts_should_name_the_agent_and_model_that_would_resolve_them", () => {
    connectFakeHost({});
    renderDialog("mergeLocally", behind(), null, loginLane({ radarLane: radarLane({ id: laneId, behindBy: 2, baseConflictFiles: ["src/a.ts"] }), runs: [session({ model: "claude-opus-4-1" })] }));

    expect(mergeNote()).toHaveTextContent("The agent is Claude with Opus 4.1.");
  });
});
