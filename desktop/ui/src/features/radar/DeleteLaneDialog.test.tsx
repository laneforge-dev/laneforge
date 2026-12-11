import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { LaneDeletionPreview, LaneDeletionRun } from "../../api/types/laneDeletions";
import { connectFakeHost, type FakeRoutes } from "../../test/fakeHost";
import { DeleteLaneDialog } from "./DeleteLaneDialog";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const route = "/api/repos/repo-1/lanes/branch%3Alf%2Foauth/deletion";

function run(overrides: Partial<LaneDeletionRun> = {}): LaneDeletionRun {
  return {
    id: "run-1",
    vendor: "ClaudeCode",
    title: "Fix login",
    running: false,
    transcripts: ["/home/.claude/projects/x/run-1.jsonl"],
    agentFiles: ["/home/.claude/file-history/run-1"],
    attachments: 2,
    ...overrides
  };
}

function preview(overrides: Partial<LaneDeletionPreview> = {}): LaneDeletionPreview {
  return {
    laneId: "branch:lf/oauth",
    isMain: false,
    worktreePath: "/lanes/api/oauth",
    branch: "lf/oauth",
    canRemoveWorktree: true,
    pending: false,
    runs: [run()],
    ...overrides
  };
}

function open(body: LaneDeletionPreview, result = { deletedRuns: 1, pendingRuns: 0, worktreeRemoved: true }, extra: FakeRoutes = {}) {
  const posted: unknown[] = [];
  connectFakeHost({
    [`GET ${route}`]: { body },
    [`POST ${route}`]: (init) => {
      posted.push(JSON.parse(String(init?.body)));
      return { body: result };
    },
    "GET /api/agents": { body: [] },
    "GET /api/repos/repo-1/radar": { body: { repositoryId: "repo-1", lanes: [] } },
    ...extra
  });
  render(<DeleteLaneDialog lane={{ repositoryId: "repo-1", id: "branch:lf/oauth", label: "lf/oauth" }} onClose={vi.fn()} />);
  return posted;
}

describe("DeleteLaneDialog", () => {
  afterEach(() => vi.clearAllMocks());

  it("states_what_is_removed_from_laneforge_the_agent_and_git", async () => {
    const posted = open(preview());
    const dialog = screen.getByRole("alertdialog", { name: "Delete lf/oauth?" });

    await screen.findByText("1 chat with its history and 2 attachments. Their spend stays in Costs and budgets as deleted lanes.");
    expect(within(dialog).getByText("/home/.claude/projects/x/run-1.jsonl")).toBeInTheDocument();
    expect(within(dialog).getByRole("checkbox", { name: /Delete the worktree and branch lf\/oauth/ })).toBeChecked();
    expect(within(dialog).getByRole("checkbox", { name: /Also delete 1 other agent file/ })).not.toBeChecked();
    expect(within(dialog).queryByText("/home/.claude/file-history/run-1")).not.toBeInTheDocument();

    await userEvent.click(within(dialog).getByRole("checkbox", { name: /Also delete 1 other agent file/ }));
    expect(within(dialog).getByText("/home/.claude/file-history/run-1")).toBeInTheDocument();
    await userEvent.click(within(dialog).getByRole("button", { name: "Delete lane" }));

    await waitFor(() => expect(posted).toEqual([{ removeWorktree: true, removeAgentFiles: true, whenFinished: false }]));
    await waitFor(() => expect(toast.success).toHaveBeenCalledWith("lf/oauth deleted"));
  });

  it("deletes_only_the_chat_of_the_main_lane", async () => {
    const posted = open(preview({ isMain: true, canRemoveWorktree: false, worktreePath: "/code/api", branch: "main" }));

    await screen.findByText("Nothing in Git changes.");
    expect(screen.queryByRole("checkbox", { name: /worktree/ })).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Delete chat" }));

    await waitFor(() => expect(posted).toEqual([{ removeWorktree: false, removeAgentFiles: false, whenFinished: false }]));
  });

  it("deletes_running_lanes_when_their_agents_finish", async () => {
    const posted = open(preview({ runs: [run({ running: true })] }), { deletedRuns: 0, pendingRuns: 1, worktreeRemoved: false });
    const whenFinished = await screen.findByRole("checkbox", { name: /Delete when finished/ });
    expect(whenFinished).toBeChecked();

    await userEvent.click(whenFinished);
    expect(screen.getByRole("button", { name: "Delete lane when finished" })).toBeDisabled();
    await userEvent.click(whenFinished);
    await userEvent.click(screen.getByRole("button", { name: "Delete lane when finished" }));

    await waitFor(() => expect(posted).toEqual([{ removeWorktree: true, removeAgentFiles: false, whenFinished: true }]));
    await waitFor(() => expect(toast.success).toHaveBeenCalledWith("lf/oauth is deleted when 1 agent finishes"));
  });

  it("reports_a_failed_deletion", async () => {
    open(preview(), undefined, {
      [`POST ${route}`]: { status: 409, body: { title: "Conflict", detail: "Codex still has the thread open." } }
    });
    await userEvent.click(await screen.findByRole("button", { name: "Delete lane" }));

    await waitFor(() => expect(toast.error).toHaveBeenCalledWith("Codex still has the thread open."));
  });
});
