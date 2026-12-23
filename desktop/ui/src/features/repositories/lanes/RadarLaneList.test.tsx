import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { toast } from "sonner";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { PendingInput } from "../../../api/types/pendingInputs";
import type { Overlap } from "../../../api/types/radar";
import { pendingInputsStore } from "../../../domain/pendingInputs/pendingInputs";
import { closeRenameLane, renameLaneStore } from "../../../domain/lanes/renameLane";
import { task } from "../../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../../domain/tasks/taskStore";
import { agentsStore, radarStore, repositoriesStore } from "../../../state/stores";
import { connectFakeHost } from "../../../test/fakeHost";
import { changedFile, displayText, lane, session, snapshot } from "../../../test/fixtures";
import type { LaneGitRequest } from "../../../domain/laneGit/laneGitRequest";
import { ResolveConflictsDialog } from "../../../components/lanes/ResolveConflictsDialog";
import { closeResolveRequest } from "../../../domain/laneGit/resolveRequest";
import { RadarView } from "./RadarView";
import { LaneGitHostContext } from "./laneGitHost";

let gitRequests: LaneGitRequest[] = [];

function RecordingGitHost({ request }: { request: LaneGitRequest }) {
  if (!gitRequests.some((recorded) => recorded.id === request.id)) {
    gitRequests.push(request);
  }
  return null;
}

function renderLanes() {
  return render(
    <LaneGitHostContext.Provider value={RecordingGitHost}>
      <RadarView repositoryId="repo-1" />
      <ResolveConflictsDialog />
    </LaneGitHostContext.Provider>
  );
}

const repository = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" };

function lines(path: string, additions: number, deletions: number) {
  return { ...changedFile(path), additions, deletions };
}

function apiLane(id: string, overrides: Parameters<typeof lane>[0] = {}) {
  return lane({ id, repositoryId: "repo-1", name: `${id}`, branch: `lf/${id}`, worktreePath: `/lanes/api/${id}`, ...overrides });
}

function overlap(path: string, lanes: string[], risk: Overlap["risk"]): Overlap {
  return {
    path,
    risk,
    summary: displayText(`${lanes.join(" and ")} share ${path}`),
    lanes: lanes.map((id) => ({ laneId: id, laneName: `lf/${id}`, changeKind: "Modified", committed: true, uncommitted: false }))
  };
}

function waiting(sessionId: string, laneId: string): PendingInput {
  return {
    id: "input-1",
    sessionId,
    laneId,
    kind: "Approval",
    source: "Managed",
    status: "Open",
    title: "Run the tests?",
    detail: null,
    reason: null,
    toolName: "Bash",
    toolUseId: null,
    toolInput: null,
    questions: [],
    action: "RunCommand",
    workingDirectory: null,
    canAllowForSession: true,
    isSubagent: false,
    createdAt: new Date().toISOString(),
    resolvedAt: null,
    decision: null
  };
}

function row(name: RegExp | string) {
  return within(screen.getByRole("table", { name: "Lanes" })).getByRole("row", { name: typeof name === "string" ? new RegExp(`^${name},`) : name });
}

describe("RadarLaneList", () => {
  let sent: unknown[];

  beforeEach(() => {
    sent = [];
    gitRequests = [];
    repositoriesStore.set([repository]);
    agentsStore.set({
      "s-ask": session({ id: "s-ask", agentId: "codex", laneId: "ask", repositoryId: "repo-1", cwd: "/lanes/api/ask" }),
      "s-run": session({ id: "s-run", agentId: "claude-code", laneId: "run", repositoryId: "repo-1", cwd: "/lanes/api/run", status: "Running", runPurpose: "UpdateFromBase" }),
      "s-merge": session({ id: "s-merge", agentId: "claude-code", laneId: "merge", repositoryId: "repo-1", cwd: "/lanes/api/merge" }),
      "s-late": session({ id: "s-late", agentId: "claude-code", laneId: "late", repositoryId: "repo-1", cwd: "/lanes/api/late" }),
      "s-ship": session({ id: "s-ship", agentId: "claude-code", laneId: "ship", repositoryId: "repo-1", cwd: "/lanes/api/ship", isLive: false }),
      "s-clash": session({ id: "s-clash", agentId: "claude-code", laneId: "clash", repositoryId: "repo-1", cwd: "/lanes/api/clash" })
    });
    pendingInputsStore.set([waiting("s-ask", "ask")]);
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { "task-1": task({ id: "task-1", repositoryId: "repo-1", key: "LF-12", laneIds: ["ship"] }) } });
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: [
          apiLane("ask", { changedFiles: [lines("src/auth.ts", 12, 3), lines("src/http.ts", 4, 1)] }),
          apiLane("run", { changedFiles: [changedFile("src/http.ts")] }),
          apiLane("merge", { operation: "Merge", conflictCount: 2, changedFiles: [lines("src/auth.ts", 1, 1)] }),
          apiLane("late", { behindBy: 7, changedFiles: [lines("src/db.ts", 1, 0)] }),
          apiLane("ship", { behindBy: 0, changedFiles: [lines("src/ship.ts", 5, 0)] }),
          apiLane("fresh", { aheadBy: 0 }),
          apiLane("gone", { error: displayText("/lanes/api/gone is missing.") }),
          apiLane("clash", { behindBy: 2, aheadBy: 1, baseConflictFiles: ["src/app.ts", "README.md"], changedFiles: [lines("src/app.ts", 2, 1)] })
        ],
        overlaps: [overlap("src/auth.ts", ["ask", "merge"], "High"), overlap("src/http.ts", ["ask", "run"], "Low")]
      })
    });
    connectFakeHost({
      "GET /api/repos/repo-1/lanes/merge/git": {
        body: {
          branch: "lf/merge",
          baseBranch: "main",
          aheadOfBase: 1,
          behindBase: 0,
          upstream: null,
          aheadOfUpstream: 0,
          behindUpstream: 0,
          hasRemote: false,
          uncommittedFiles: [],
          operation: "Merge",
          conflictedFiles: ["src/auth.ts", "src/token.ts"],
          conflictMarkersRemain: true,
          agentRunning: false,
          localMergeBlocker: null,
          commitSubjects: []
        }
      },
      "POST /api/agents/s-merge/messages": (init) => {
        sent.push(JSON.parse(String(init?.body)));
        return { body: session({ id: "s-merge", laneId: "merge", status: "Running", runPurpose: "ResolveConflicts" }) };
      },
      "POST /api/agents/s-clash/messages": (init) => {
        sent.push(JSON.parse(String(init?.body)));
        return { body: session({ id: "s-clash", laneId: "clash", status: "Running", runPurpose: "ResolveConflicts" }) };
      },
      "POST /api/agents/s-ship/archive": () => {
        sent.push("archive s-ship");
        return { body: session({ id: "s-ship", laneId: "ship", archivedAt: "2026-12-20T00:00:00Z" }) };
      },
      "POST /api/agents/s-ship/unarchive": () => {
        sent.push("unarchive s-ship");
        return { body: session({ id: "s-ship", laneId: "ship" }) };
      },
      "POST /api/agents/s-late/messages": (init) => {
        sent.push(JSON.parse(String(init?.body)));
        return { body: session({ id: "s-late", laneId: "late", status: "Running", runPurpose: "UpdateFromBase" }) };
      }
    });
  });

  afterEach(() => {
    repositoriesStore.set([]);
    radarStore.set({});
    agentsStore.set({});
    pendingInputsStore.set([]);
    tasksStore.set(initialTasksState);
    closeResolveRequest();
    window.location.hash = "";
  });

  it("shows_each_lane_state_with_its_icon_and_text", () => {
    renderLanes();

    expect(row("ask")).toHaveAttribute("data-status", "needsYou");
    expect(row("ask")).toHaveTextContent("Codex · Needs you");
    expect(row("run")).toHaveAttribute("data-status", "working");
    expect(row("run")).toHaveTextContent("Updating from main");
    expect(row("merge")).toHaveAttribute("data-status", "conflict");
    expect(row("merge")).toHaveTextContent("Merge conflict · 2 files");
    expect(row("ship")).toHaveAttribute("data-status", "done");
    expect(within(row("ship")).getByText("LF-12")).toBeInTheDocument();
    expect(row("fresh")).toHaveAttribute("data-status", "noAgent");
    expect(row("fresh")).toHaveTextContent("No agent");
    expect(row("gone")).toHaveAttribute("data-status", "error");
    expect(row("gone")).toHaveTextContent("is missing");
  });

  it("puts_the_right_action_in_the_first_slot_for_each_state", () => {
    renderLanes();

    const first = (name: string) => within(row(name)).getAllByRole("button").filter((button) => !button.hasAttribute("data-lane-overlaps"))[0];
    expect(first("ask")).toHaveAccessibleName("Respond");
    expect(first("run")).toHaveAccessibleName("Stop agent");
    expect(first("merge")).toHaveAccessibleName("Resolve with agent");
    expect(first("late")).toHaveAccessibleName("Update with agent");
    expect(first("ship")).toHaveAccessibleName("Merge or create pull request");
    expect(first("fresh")).toHaveAccessibleName("Start agent");
    expect(first("gone")).toHaveAccessibleName("Open diff");
    for (const name of ["ask", "run", "merge", "late", "ship", "fresh"]) {
      expect(within(row(name)).getByRole("button", { name: "Open diff" })).toBeInTheDocument();
      expect(within(row(name)).getByRole("button", { name: `More actions for ${name}` })).toBeInTheDocument();
    }
  });

  it("lists_the_riskiest_overlap_first_with_a_count_of_the_rest", async () => {
    renderLanes();

    const overlaps = within(row("ask")).getByRole("button", { name: /ask overlaps with merge, run/ });
    expect(overlaps).toHaveTextContent("↔ merge");
    expect(overlaps).toHaveTextContent("+1");
    expect(within(row("late")).getByRole("img", { name: "No overlaps" })).toHaveTextContent("—");

    await userEvent.click(overlaps);

    const list = await screen.findByRole("list", { name: "Overlapping lanes" });
    expect(within(list).getAllByRole("listitem").map((item) => item.textContent)).toEqual([expect.stringMatching(/merge.*1 shared file/), expect.stringMatching(/run.*1 shared file/)]);
    expect(screen.getByRole("button", { name: "View overlap" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Ask agent to check" })).toBeInTheDocument();
  });

  it("shows_line_counts_or_falls_back_to_the_file_count", () => {
    renderLanes();

    expect(within(row("ask")).getByLabelText("16 lines added and 4 lines removed in 2 files")).toHaveTextContent("+16−4· 2");
    expect(row("run")).toHaveTextContent("1 file");
  });

  it("warns_when_a_lane_is_far_behind_its_base", () => {
    renderLanes();

    expect(row("late").querySelector("[data-behind-warning]")).toHaveTextContent("↓7");
    expect(row("ship").querySelector("[data-behind-warning]")).toBeNull();
    expect(row("merge")).toHaveTextContent("merging");
  });

  it("explains_ahead_and_behind_in_a_tooltip_and_suggests_updating_when_far_behind", async () => {
    renderLanes();

    await userEvent.hover(row("late").querySelector<HTMLElement>("[data-lane-base]")!);

    expect(await screen.findByRole("tooltip")).toHaveTextContent(/^\d+ commits? ahead of main, 7 behind · 5 or more behind, consider updating$/);
  });

  it("explains_line_counts_and_the_last_activity_in_tooltips", async () => {
    renderLanes();

    await userEvent.hover(row("ask").querySelector<HTMLElement>("[data-lane-changes]")!);
    expect(await screen.findByRole("tooltip")).toHaveTextContent("16 lines added and 4 lines removed in 2 files");

    await userEvent.unhover(row("ask").querySelector<HTMLElement>("[data-lane-changes]")!);
    await userEvent.hover(row("ask").querySelector<HTMLElement>("[data-lane-age]")!);
    await waitFor(() => expect(screen.getByRole("tooltip")).toHaveTextContent(/^Last activity .+ · .+\d{1,2}:\d{2}/));
  });

  it("moves_through_rows_with_the_arrow_keys_and_opens_them", async () => {
    renderLanes();

    row("ask").focus();
    await userEvent.keyboard("{ArrowDown}");
    expect(row("run")).toHaveFocus();
    expect(row("ask")).toHaveAttribute("tabindex", "-1");
    expect(row("run")).toHaveAttribute("tabindex", "0");

    await userEvent.keyboard("d");
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/run?view=diff");

    row("ask").focus();
    await userEvent.keyboard("{Enter}");
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/ask?run=s-ask");
  });

  it("offers_only_the_actions_that_fit_the_lane_in_its_menu", async () => {
    renderLanes();

    fireEvent.contextMenu(row("merge"));
    const menu = await screen.findByRole("menu");
    expect(within(menu).getByRole("menuitem", { name: /Open chat/ })).toBeInTheDocument();
    expect(within(menu).getByRole("menuitem", { name: /Copy path/ })).toBeInTheDocument();
    expect(within(menu).getByRole("menuitem", { name: /Resolve conflicts/ })).toBeInTheDocument();
    expect(within(menu).getByRole("menuitem", { name: /Abort merge/ })).toBeInTheDocument();
    expect(within(menu).queryByRole("menuitem", { name: /Update from main/ })).not.toBeInTheDocument();
    expect(within(menu).getByRole("menuitem", { name: /Delete lane/ })).toBeInTheDocument();
    await userEvent.keyboard("{Escape}");

    fireEvent.contextMenu(row("late"));
    const lateMenu = await screen.findByRole("menu");
    expect(within(lateMenu).getAllByRole("menuitem", { name: /Update from main/ })).toHaveLength(1);
    expect(within(lateMenu).queryByRole("menuitem", { name: /Abort merge/ })).not.toBeInTheDocument();
    expect(within(lateMenu).queryByRole("menuitem", { name: /Resolve conflicts/ })).not.toBeInTheDocument();
  });

  it("renames_a_lane_and_copies_its_branch_from_the_row_menu", async () => {
    const writeText = vi.fn(() => Promise.resolve());
    Object.defineProperty(navigator, "clipboard", { value: { writeText }, configurable: true });
    renderLanes();

    fireEvent.contextMenu(row("merge"));
    await userEvent.click(await screen.findByRole("menuitem", { name: /Copy branch name/ }));
    await waitFor(() => expect(writeText).toHaveBeenCalledWith("lf/merge"));

    fireEvent.contextMenu(row("merge"));
    await userEvent.click(await screen.findByRole("menuitem", { name: /Rename lane…/ }));
    expect(renameLaneStore.get()).toEqual({ repositoryId: "repo-1", laneId: "merge", name: "merge", branch: "lf/merge" });
    closeRenameLane();
  });

  it("runs_git_commands_from_the_menu_through_the_git_host", async () => {
    renderLanes();

    fireEvent.contextMenu(row("merge"));
    await userEvent.click(await screen.findByRole("menuitem", { name: /Abort merge/ }));

    await waitFor(() => expect(gitRequests).toEqual([expect.objectContaining({ laneId: "merge", command: "abort" })]));
  });

  it("asks_the_lane_agent_to_resolve_the_conflicts", async () => {
    renderLanes();

    await userEvent.click(within(row("merge")).getByRole("button", { name: "Resolve with agent" }));

    const confirm = await screen.findByRole("alertdialog", { name: "Resolve the conflicts with main?" });
    expect(confirm).toHaveTextContent(/The agent is .+ with .+\./);
    expect(sent).toEqual([]);
    await userEvent.click(within(confirm).getByRole("button", { name: "Resolve with agent" }));

    await waitFor(() => expect(sent).toHaveLength(1));
    expect(sent[0]).toMatchObject({ purpose: "ResolveConflicts", prompt: expect.stringContaining("src/token.ts") });
  });

  it("asks_the_lane_agent_to_update_from_the_base", async () => {
    renderLanes();

    await userEvent.click(within(row("late")).getByRole("button", { name: "Update with agent" }));

    await waitFor(() => expect(sent).toHaveLength(1));
    expect(sent[0]).toMatchObject({ purpose: "UpdateFromBase", prompt: expect.stringContaining("main") });
  });

  it("keeps_a_lane_that_would_conflict_with_its_base_flagged_with_resolve_as_its_action", async () => {
    renderLanes();

    expect(row("clash")).toHaveAttribute("data-status", "conflict");
    expect(row("clash")).toHaveTextContent("Conflicts with main · 2 files");
    expect(within(row("clash")).getAllByRole("button")[0]).toHaveAccessibleName("Resolve with agent");

    fireEvent.contextMenu(row("clash"));
    const menu = await screen.findByRole("menu");
    expect(within(menu).getByRole("menuitem", { name: /Resolve conflicts/ })).toBeInTheDocument();
    expect(within(menu).queryByRole("menuitem", { name: /Abort merge/ })).not.toBeInTheDocument();
  });

  it("asks_the_lane_agent_to_merge_the_base_and_resolve_the_files_it_would_conflict_on", async () => {
    renderLanes();

    await userEvent.click(within(row("clash")).getByRole("button", { name: "Resolve with agent" }));

    const confirm = await screen.findByRole("alertdialog", { name: "Resolve the conflicts with main?" });
    expect(confirm).toHaveTextContent(/The agent is .+ with .+\./);
    expect(sent).toEqual([]);
    await userEvent.click(within(confirm).getByRole("button", { name: "Resolve with agent" }));

    await waitFor(() => expect(sent).toHaveLength(1));
    expect(sent[0]).toMatchObject({ purpose: "ResolveConflicts", prompt: expect.stringContaining("- README.md") });
  });

  it("archives_a_lane_from_its_row_menu_with_an_undo_toast", async () => {
    const success = vi.spyOn(toast, "success");
    renderLanes();

    fireEvent.contextMenu(row("ship"));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Archive lane" }));

    await waitFor(() => expect(sent).toEqual(["archive s-ship"]));
    const options = success.mock.calls.find(([message]) => message === "Archived ship")?.[1] as { action: { label: string; onClick: () => void } };
    expect(options.action.label).toBe("Undo");
    options.action.onClick();
    await waitFor(() => expect(sent).toEqual(["archive s-ship", "unarchive s-ship"]));
    success.mockRestore();
  });

  it("shows_why_a_lane_with_a_running_agent_cannot_be_archived", async () => {
    renderLanes();

    fireEvent.contextMenu(row("run"));
    const archive = await screen.findByRole("menuitem", { name: /Archive lane/ });

    expect(archive).toHaveAttribute("aria-disabled", "true");
    expect(archive).toHaveTextContent("Stop the agent first.");
  });

  it("opens_the_delete_dialog_from_the_keyboard", async () => {
    renderLanes();

    row("fresh").focus();
    await userEvent.keyboard("{Backspace}");

    expect(await screen.findByRole("alertdialog", { name: "Delete fresh?" })).toBeInTheDocument();
  });
});
