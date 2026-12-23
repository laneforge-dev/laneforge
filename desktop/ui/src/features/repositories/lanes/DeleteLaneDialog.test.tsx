import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { LaneDeletionPreview, LaneDeletionResult, LaneDeletionRun } from "../../../api/types/laneDeletions";
import { connectFakeHost, type FakeRoutes } from "../../../test/fakeHost";
import { DeleteLaneDialog } from "./DeleteLaneDialog";
import { hiddenLanesStore } from "../../../domain/lanes/hiddenLanes";
import { radarStore } from "../../../state/stores";
import { lane, snapshot } from "../../../test/fixtures";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn(), loading: vi.fn(() => "removal"), message: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const route = "/api/repos/repo-1/lanes/lane-oauth/deletion";

function run(overrides: Partial<LaneDeletionRun> = {}): LaneDeletionRun {
  return {
    id: "run-1",
    agentId: "claude-code",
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
    laneId: "lane-oauth",
    worktreePath: "/lanes/api/oauth",
    branch: "lf/oauth",
    canRemoveWorktree: true,
    pending: null,
    runs: [run()],
    ...overrides
  };
}

function open(body: LaneDeletionPreview, result: LaneDeletionResult = { deletionId: "deletion-1", status: "Deleting" }, extra: FakeRoutes = {}) {
  const posted: unknown[] = [];
  connectFakeHost({
    [`GET ${route}`]: { body },
    [`POST ${route}`]: (init) => {
      posted.push(JSON.parse(String(init?.body)));
      return { body: result };
    },
    "GET /api/agents": { body: { sessions: [], next: null } },
    "GET /api/repos/repo-1/radar": { body: { repositoryId: "repo-1", lanes: [] } },
    ...extra
  });
  render(<DeleteLaneDialog lane={{ repositoryId: "repo-1", id: "lane-oauth", label: "lf/oauth" }} onClose={vi.fn()} />);
  return posted;
}

describe("DeleteLaneDialog", () => {
  afterEach(() => {
    vi.clearAllMocks();
    radarStore.set({});
    hiddenLanesStore.set(new Set());
  });

  it("states_what_is_removed_from_laneforge_the_agent_and_git", async () => {
    const posted = open(preview());
    const dialog = screen.getByRole("alertdialog", { name: "Delete lf/oauth?" });

    await screen.findByText("1 session with its history and 2 attachments. Their recorded tokens still count in the limits.");
    expect(within(dialog).getByText("/home/.claude/projects/x/run-1.jsonl")).toBeInTheDocument();
    expect(within(dialog).getByRole("checkbox", { name: /Delete the worktree and branch lf\/oauth/ })).toBeChecked();
    expect(within(dialog).getByRole("checkbox", { name: /Also delete 1 other agent file/ })).not.toBeChecked();
    expect(within(dialog).queryByText("/home/.claude/file-history/run-1")).not.toBeInTheDocument();

    await userEvent.click(within(dialog).getByRole("checkbox", { name: /Also delete 1 other agent file/ }));
    expect(within(dialog).getByText("/home/.claude/file-history/run-1")).toBeInTheDocument();
    await userEvent.click(within(dialog).getByRole("button", { name: "Delete lane" }));

    await waitFor(() => expect(posted).toEqual([{ mode: "Now", removeWorktree: true, removeAgentFiles: true }]));
    await waitFor(() => expect(toast.loading).toHaveBeenCalledWith("Deleting lf/oauth…"));
    await waitFor(() => expect(toast.success).toHaveBeenCalledWith("lf/oauth deleted", { id: "removal" }));
  });

  it("leaves_the_lane_page_once_the_lane_is_deleted", async () => {
    window.location.hash = "#/repositories/repo-1/lanes/lane-oauth?view=diff";
    open(preview());

    await userEvent.click(await screen.findByRole("button", { name: "Delete lane" }));

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-1"));
    window.location.hash = "";
  });

  it("leaves_the_lane_page_before_the_host_answers", async () => {
    window.location.hash = "#/repositories/repo-1/lanes/lane-oauth?view=diff";
    let hashAtRequest = "";
    open(preview(), undefined, {
      [`POST ${route}`]: () => {
        hashAtRequest = window.location.hash;
        return { body: { deletionId: "deletion-1", status: "Deleting" } };
      }
    });

    await userEvent.click(await screen.findByRole("button", { name: "Delete lane" }));

    await waitFor(() => expect(toast.success).toHaveBeenCalled());
    expect(hashAtRequest).toBe("#/repositories/repo-1");
    window.location.hash = "";
  });

  it("returns_to_the_lane_page_when_the_deletion_fails", async () => {
    window.location.hash = "#/repositories/repo-1/lanes/lane-oauth?view=diff";
    open(preview(), undefined, {
      [`POST ${route}`]: { status: 409, body: { title: "Conflict", detail: "Codex still has the thread open." } }
    });

    await userEvent.click(await screen.findByRole("button", { name: "Delete lane" }));

    await waitFor(() => expect(toast.error).toHaveBeenCalled());
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-oauth?view=diff");
    window.location.hash = "";
  });

  it("hides_the_lane_until_it_is_gone", async () => {
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [lane({ id: "lane-oauth", repositoryId: "repo-1" })] }) });
    open(preview(), undefined, { "GET /api/repos/repo-1/radar": { body: snapshot({ repositoryId: "repo-1", lanes: [lane({ id: "lane-oauth", repositoryId: "repo-1" })] }) } });

    await userEvent.click(await screen.findByRole("button", { name: "Delete lane" }));

    await waitFor(() => expect(hiddenLanesStore.get().has("repo-1/lane-oauth")).toBe(true));
    expect(toast.success).not.toHaveBeenCalled();
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [] }) });

    await waitFor(() => expect(toast.success).toHaveBeenCalledWith("lf/oauth deleted", { id: "removal" }));
    expect(hiddenLanesStore.get().size).toBe(0);
  });

  it("leaves_out_attachments_when_there_are_none_and_uses_sentence_case_sections", async () => {
    open(preview({ runs: [run({ attachments: 0 })] }));

    await screen.findByText("1 session with its history. Their recorded tokens still count in the limits.");
    const heading = screen.getByRole("heading", { name: "Laneforge" });
    expect(heading).not.toHaveClass("uppercase");
  });

  it("keeps_git_unchanged_when_the_worktree_cannot_be_removed", async () => {
    const posted = open(preview({ canRemoveWorktree: false, worktreePath: null }));

    await screen.findByText("Nothing in Git changes.");
    expect(screen.queryByRole("checkbox", { name: /worktree/ })).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Delete lane" }));

    await waitFor(() => expect(posted).toEqual([{ mode: "Now", removeWorktree: false, removeAgentFiles: false }]));
  });

  it("deletes_running_lanes_when_their_agents_finish", async () => {
    const posted = open(preview({ runs: [run({ running: true })] }), { deletionId: "deletion-1", status: "Waiting" });
    const whenFinished = await screen.findByRole("checkbox", { name: /Delete when finished/ });
    expect(whenFinished).toBeChecked();

    await userEvent.click(whenFinished);
    expect(screen.getByRole("button", { name: "Delete lane when finished" })).toBeDisabled();
    await userEvent.click(whenFinished);
    await userEvent.click(screen.getByRole("button", { name: "Delete lane when finished" }));

    await waitFor(() => expect(posted).toEqual([{ mode: "WhenIdle", removeWorktree: true, removeAgentFiles: false }]));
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
