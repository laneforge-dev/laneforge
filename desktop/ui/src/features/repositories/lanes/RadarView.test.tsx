import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { agentsStore, radarStore, repositoriesStore, uiStore } from "../../../state/stores";
import { changedFile, displayText, lane, session, snapshot } from "../../../test/fixtures";
import { RadarView } from "./RadarView";

const repositories = [
  { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" },
  { id: "repo-2", name: "web", path: "/code/web", baseBranch: "main", mainLaneId: "main-repo-2", registeredAt: "" }
];

function overlapLane(laneId: string, laneName: string) {
  return { laneId, laneName, changeKind: "Modified" as const, committed: true, uncommitted: false };
}

function filterRowNewLane(): HTMLElement {
  const button = screen.getAllByRole("button", { name: "New lane…" }).find((candidate) => !candidate.closest("header"));
  expect(button).toBeDefined();
  return button!;
}

describe("RadarView", () => {
  beforeEach(() => {
    repositoriesStore.set(repositories);
    agentsStore.set({ "agent-1": session({ id: "agent-1", cwd: "/lanes/api/oauth", agentId: "codex", laneId: "a" }) });
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: [
          lane({ id: "a", name: "oauth", branch: "lf/oauth", worktreePath: "/lanes/api/oauth", changedFiles: [changedFile("api/token.ts"), changedFile("api/client.ts")] }),
          lane({ id: "b", name: "retry", branch: "lf/retry", worktreePath: "/lanes/api/retry", changedFiles: [changedFile("api/token.ts")] })
        ],
        overlaps: [
          {
            path: "api/token.ts",
            lanes: [overlapLane("a", "lf/oauth"), overlapLane("b", "lf/retry")],
            risk: "High",
            summary: displayText("Both lanes edit lines 36–48 of api/token.ts.")
          }
        ]
      }),
      "repo-2": snapshot({
        repositoryId: "repo-2",
        lanes: [lane({ id: "c", name: "site", branch: "lf/site", worktreePath: "/lanes/web/site", changedFiles: [changedFile("index.html")] })]
      })
    });
  });

  afterEach(() => {
    repositoriesStore.set([]);
    radarStore.set({});
    agentsStore.set({});
    uiStore.set((current) => ({ ...current, newLane: null }));
    window.location.hash = "";
  });

  it("summarizes_overlaps_inline_in_the_repository_header", () => {
    render(<RadarView repositoryId={null} />);

    expect(screen.getByText("2 lanes overlap in 1 file")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /api.*2 lanes · from main/, expanded: true })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /web/, expanded: true })).toBeInTheDocument();
    expect(screen.getByText("Codex · Idle")).toBeInTheDocument();
    expect(screen.getAllByText(/lanes? overlaps? in/)).toHaveLength(1);
  });

  it("opens_the_merge_conflicts_page_from_the_repository_header", () => {
    render(<RadarView repositoryId={null} />);

    fireEvent.click(screen.getByText("2 lanes overlap in 1 file"));

    expect(window.location.hash).toBe("#/repositories/repo-1/overlap?overlap=conflicts");
  });

  it("leaves_archived_lanes_out_of_the_table_the_counts_and_the_overlap_warning", () => {
    agentsStore.set({ "agent-1": session({ id: "agent-1", cwd: "/lanes/api/oauth", laneId: "a", archivedAt: "2026-12-01T00:00:00Z" }) });
    render(<RadarView repositoryId={null} />);

    expect(screen.queryByText("oauth")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: /api.*1 lane · from main/ })).toBeInTheDocument();
    expect(screen.queryByText(/lanes? overlaps? in/)).not.toBeInTheDocument();
    expect(screen.queryByText(/^↔/)).not.toBeInTheDocument();
  });

  it("shows_an_unread_reply_like_the_sidebar_does", () => {
    agentsStore.set({ "agent-1": session({ id: "agent-1", cwd: "/lanes/api/oauth", agentId: "codex", laneId: "a", lastResponseSequence: 4, reviewedSequence: 1 }) });
    render(<RadarView repositoryId={null} />);

    expect(screen.getByText("Codex · Response ready")).toBeInTheDocument();
    expect(screen.getByRole("img", { name: "Response ready" }).querySelector("[data-tone]")).toHaveAttribute("data-tone", "observed");
  });

  it("filter_should_show_only_lanes_with_the_chosen_status_and_clear_again", async () => {
    render(<RadarView repositoryId="repo-1" />);
    const laneRows = () => within(screen.getByRole("table", { name: "Lanes" })).getAllByRole("row").slice(1);
    expect(laneRows()).toHaveLength(2);

    await userEvent.click(screen.getByRole("button", { name: "Filter" }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Status" }));
    await userEvent.click(await screen.findByRole("menuitemcheckbox", { name: "No agent" }));
    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(laneRows()).toHaveLength(1));
    expect(laneRows()[0]).toHaveTextContent("retry");

    await userEvent.click(screen.getByRole("button", { name: "Remove filter Status: No agent" }));
    expect(laneRows()).toHaveLength(2);
  });

  it("needs_you_filter_counts_conflicts_like_home_and_hides_the_overlap_hint_without_lanes", async () => {
    radarStore.set((current) => ({
      ...current,
      "repo-1": { ...current["repo-1"], lanes: current["repo-1"].lanes.map((candidate) => (candidate.id === "b" ? { ...candidate, baseConflictFiles: ["api/token.ts"] } : candidate)) }
    }));
    render(<RadarView repositoryId="repo-1" />);
    const laneRows = () => within(screen.getByRole("table", { name: "Lanes" })).getAllByRole("row").slice(1);

    await userEvent.click(screen.getByRole("button", { name: "Filter" }));
    expect(screen.queryByRole("menuitem", { name: "Clear filters" })).not.toBeInTheDocument();
    await userEvent.click(await screen.findByRole("menuitem", { name: "Status" }));
    await userEvent.click(await screen.findByRole("menuitemcheckbox", { name: "Needs you" }));
    await userEvent.keyboard("{Escape}");
    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(laneRows()).toHaveLength(1));
    expect(laneRows()[0]).toHaveTextContent("retry");

    await userEvent.click(screen.getByRole("button", { name: /^Filter, 1 filter active/ }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Status" }));
    await userEvent.click(await screen.findByRole("menuitemcheckbox", { name: "Needs you" }));
    await userEvent.click(await screen.findByRole("menuitemcheckbox", { name: "Running" }));
    await userEvent.keyboard("{Escape}");
    await userEvent.keyboard("{Escape}");

    await waitFor(() => expect(screen.queryByRole("table", { name: "Lanes" })).not.toBeInTheDocument());
    expect(screen.queryByText("2 lanes overlap in 1 file")).not.toBeInTheDocument();
  });

  it("filter_should_clear_one_dimension_from_its_menu_and_all_with_clear_filters", async () => {
    render(<RadarView repositoryId="repo-1" />);
    const laneRows = () => within(screen.getByRole("table", { name: "Lanes" })).getAllByRole("row").slice(1);
    const clearAll = screen.getByRole("button", { name: "Clear filters" });
    expect(clearAll).toHaveAttribute("aria-disabled", "true");

    await userEvent.click(screen.getByRole("button", { name: "Filter" }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Status" }));
    expect(await screen.findByRole("menuitem", { name: "Clear filter" })).toHaveAttribute("aria-disabled", "true");
    await userEvent.click(await screen.findByRole("menuitemcheckbox", { name: "No agent" }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Clear filter" }));
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(laneRows()).toHaveLength(2));
    expect(screen.queryByRole("button", { name: /^Remove filter/ })).not.toBeInTheDocument();

    await userEvent.click(screen.getByRole("button", { name: "Filter" }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Status" }));
    await userEvent.click(await screen.findByRole("menuitemcheckbox", { name: "No agent" }));
    await userEvent.keyboard("{Escape}");
    await userEvent.keyboard("{Escape}");
    await waitFor(() => expect(laneRows()).toHaveLength(1));
    expect(clearAll).not.toHaveAttribute("aria-disabled");

    await userEvent.click(clearAll);
    expect(laneRows()).toHaveLength(2);
    expect(clearAll).toHaveAttribute("aria-disabled", "true");
  });

  it("lane_rows_should_open_with_the_keyboard", async () => {
    render(<RadarView repositoryId="repo-1" />);

    const row = within(screen.getByRole("table", { name: "Lanes" })).getByRole("row", { name: /^retry/ });
    row.focus();
    await userEvent.keyboard("{Enter}");

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/b");
  });

  it("shows_one_lane_list_without_a_layout_toggle", () => {
    render(<RadarView repositoryId={null} />);

    expect(screen.getAllByRole("columnheader", { name: "Overlaps with" }).length).toBeGreaterThan(0);
    expect(screen.queryByRole("radio", { name: "List" })).not.toBeInTheDocument();
    expect(screen.queryByRole("radio", { name: "Map" })).not.toBeInTheDocument();
  });

  it("opens_the_lane_chat_from_its_row", () => {
    render(<RadarView repositoryId={null} />);

    fireEvent.click(screen.getByRole("row", { name: /^oauth/ }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/a");
  });

  it("titles_the_page_repositories_when_showing_every_repository", () => {
    render(<RadarView repositoryId={null} />);

    expect(screen.getByRole("heading", { name: "Repositories" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Collapse all" })).toBeInTheDocument();
  });

  it("shows_only_the_selected_repository_with_its_header", () => {
    render(<RadarView repositoryId="repo-2" />);

    expect(screen.getByRole("heading", { name: "web" })).toBeInTheDocument();
    expect(screen.getByText(/\/code\/web · based on main · 1 lane/)).toBeInTheDocument();
    expect(screen.queryByText("Both lanes edit lines 36–48 of api/token.ts.")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Expand all" })).not.toBeInTheDocument();
    expect(screen.getByRole("heading", { name: /web.*1 lane · from main/ })).toBeInTheDocument();
  });

  it("does_not_link_to_a_session_list_from_the_repository_header", () => {
    agentsStore.set({ "agent-1": session({ id: "agent-1", repositoryId: "repo-1", cwd: "/code/api" }) });
    render(<RadarView repositoryId="repo-1" />);

    expect(screen.queryByRole("button", { name: /sessions? →/ })).not.toBeInTheDocument();
  });

  it("explains_when_the_selected_repository_is_unknown", () => {
    render(<RadarView repositoryId="gone" />);

    expect(screen.getByRole("heading", { name: "Repository not found" })).toBeInTheDocument();
  });
  it("asks_before_removing_a_lane_from_its_row", async () => {
    render(<RadarView repositoryId="repo-1" />);

    screen.getByRole("row", { name: /^oauth/ }).focus();
    await userEvent.keyboard("{Backspace}");

    expect(await screen.findByRole("alertdialog", { name: "Delete oauth?" })).toBeInTheDocument();
  });

  it("shows_lanes_without_changes_as_no_changes_yet", () => {
    radarStore.set({
      "repo-2": snapshot({
        repositoryId: "repo-2",
        lanes: [
          lane({ id: "main", name: "main", branch: "main", kind: "Main", worktreePath: "/code/web" }),
          lane({ id: "e", name: "empty", branch: "lf/empty", worktreePath: "/lanes/web/empty" })
        ]
      })
    });
    render(<RadarView repositoryId="repo-2" />);

    const row = screen.getByRole("row", { name: /^empty, No agent/ });
    expect(within(row).getAllByText("—").length).toBeGreaterThan(0);
    expect(screen.queryByRole("row", { name: /, Main/ })).not.toBeInTheDocument();
  });

  it("keeps_a_lane_with_a_missing_worktree_visible_with_its_error", () => {
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: [
          lane({ id: "a", name: "oauth", branch: "lf/oauth", worktreePath: "/lanes/api/oauth", changedFiles: [changedFile("api/token.ts")] }),
          lane({ id: "gone", name: "retry-2", branch: "lf/retry-2", worktreePath: null, error: displayText("The worktree at /lanes/api/retry-2 is missing.") })
        ]
      })
    });
    render(<RadarView repositoryId="repo-1" section="lanes" />);

    expect(screen.getByRole("row", { name: /^retry-2, Lane error/ })).toHaveTextContent("is missing");
  });

  it("shows_the_snapshot_error_above_the_last_results", () => {
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        error: displayText("git diff failed in lf/oauth: index.lock exists."),
        lanes: [lane({ id: "a", name: "oauth", branch: "lf/oauth", worktreePath: "/lanes/api/oauth", changedFiles: [changedFile("api/token.ts")] })]
      })
    });
    render(<RadarView repositoryId="repo-1" />);

    const alert = screen.getByRole("alert");
    expect(alert).toHaveTextContent("Couldn't check overlap");
    expect(alert).toHaveTextContent("git diff failed in lf/oauth: index.lock exists.");
    expect(screen.getByRole("row", { name: /^oauth/ })).toBeInTheDocument();
  });

  it("shows_a_loading_state_until_the_first_snapshot_arrives", () => {
    radarStore.set({});
    render(<RadarView repositoryId="repo-1" />);

    expect(screen.getByRole("status")).toHaveTextContent("Checking lanes…");
  });

  it("opens_the_new_lane_dialog_from_the_repository_header", () => {
    render(<RadarView repositoryId="repo-1" />);

    fireEvent.click(within(screen.getByRole("banner")).getByRole("button", { name: "New lane…" }));

    expect(uiStore.get().newLane).toEqual({ repositoryId: "repo-1" });
  });

  it("shows_no_inline_lane_composer_on_the_repository_page", () => {
    render(<RadarView repositoryId="repo-1" />);

    expect(screen.queryByRole("textbox")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Start lane" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "More options…" })).not.toBeInTheDocument();
  });

  it("opens_the_new_lane_dialog_for_the_repository_from_the_filter_row", () => {
    render(<RadarView repositoryId="repo-1" />);

    const button = filterRowNewLane();
    expect(button).toHaveAttribute("aria-keyshortcuts");
    fireEvent.click(button);

    expect(uiStore.get().newLane).toEqual({ repositoryId: "repo-1" });
  });

  it("opens_the_new_lane_dialog_for_the_last_used_repository_from_the_overview_header", () => {
    render(<RadarView repositoryId={null} />);
    const header = screen.getByRole("banner");

    expect(screen.getAllByRole("button", { name: "New lane…" })).toHaveLength(1);
    fireEvent.click(within(header).getByRole("button", { name: "New lane…" }));

    expect(uiStore.get().newLane).toEqual({ repositoryId: null });
  });

  it("shows_the_new_lane_tooltip_with_its_shortcut", async () => {
    render(<RadarView repositoryId="repo-1" />);

    await userEvent.hover(filterRowNewLane());

    expect(await screen.findByRole("tooltip")).toHaveTextContent(/New lane.*N/);
  });
});
