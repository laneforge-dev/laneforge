import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import type { Overlap } from "../../../api/types/radar";
import { TooltipProvider } from "@/components/ui/tooltip";
import { runMenuCommand } from "../../../app/menuCommands";
import { radarStore, repositoriesStore } from "../../../state/stores";
import { narrowOverridesStore, narrowWindowStore, overlapNavHiddenStore, paneHiddenStore, resetSidebars, setNarrowWindow, togglePane } from "../../../state/sidebar";
import { connectFakeHost } from "../../../test/fakeHost";
import { changedFile, displayText, lane, mainLane, snapshot } from "../../../test/fixtures";
import type { OverlapPage } from "../../../router/route";
import { RadarView } from "../lanes/RadarView";

const api = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main", registeredAt: "" };

function agentLane(name: string, paths: string[], error: string | null = null) {
  return lane({ id: name, name: `${name}`, branch: `lf/${name}`, worktreePath: `/lanes/${name}`, changedFiles: paths.map((path) => changedFile(path)), error: error ? displayText(error) : null });
}

function overlap(path: string, lanes: string[], risk: Overlap["risk"], code: string, values: Record<string, string> = {}): Overlap {
  return { path, risk, summary: { ...displayText("", code), values }, lanes: lanes.map((laneId) => ({ laneId, laneName: `lf/${laneId}`, changeKind: "Modified", committed: true, uncommitted: false })) };
}

const lanes = [mainLane({ id: "main" }), agentLane("oauth", ["api/token.ts", "api/client.ts"]), agentLane("retry", ["api/token.ts"]), agentLane("docs", ["README.md", "api/client.ts"]), agentLane("ci", ["ci.yml"])];

const overlaps = [overlap("api/token.ts", ["oauth", "retry"], "High", "Overlap.SameLines", { start: "36", end: "48" }), overlap("api/client.ts", ["oauth", "docs"], "Low", "Overlap.SeparateEdits")];

function seed(overrides: { lanes?: ReturnType<typeof lane>[]; overlaps?: Overlap[]; error?: string } = {}) {
  radarStore.set({
    "repo-1": snapshot({
      repositoryId: "repo-1",
      analyzedAt: new Date().toISOString(),
      lanes: overrides.lanes ?? lanes,
      overlaps: overrides.overlaps ?? overlaps,
      error: overrides.error ? displayText(overrides.error) : null
    })
  });
}

function pageSidebarHidden(): boolean {
  return narrowWindowStore.get() ? !narrowOverridesStore.get().paneShown : paneHiddenStore.get();
}

function renderPage(page: OverlapPage = "overview") {
  return render(
    <TooltipProvider>
      <RadarView repositoryId="repo-1" section="overlap" overlapPage={page} />
    </TooltipProvider>
  );
}

describe("OverlapTab", () => {
  beforeEach(() => {
    repositoriesStore.set([api]);
    seed();
  });

  afterEach(() => {
    repositoriesStore.set([]);
    radarStore.set({});
    resetSidebars({ narrow: false });
    window.localStorage.clear();
    window.location.hash = "";
  });

  it("shows_the_nav_with_counts_and_marks_the_current_page", () => {
    renderPage();

    const nav = screen.getByRole("navigation", { name: "Overlap pages" });
    expect(within(nav).getByRole("button", { name: "Overview" })).toHaveAttribute("aria-current", "page");
    expect(within(nav).getByRole("button", { name: "Same-line edits, 1 lane pair" })).toHaveTextContent("1");
    expect(within(nav).getByRole("button", { name: "Shared files, 1 lane pair" })).toBeInTheDocument();
    expect(within(nav).getByRole("button", { name: "By file, 2 files" })).toBeInTheDocument();
    expect(within(nav).getByRole("button", { name: "Unchecked lanes, 0 lanes" })).toBeInTheDocument();
  });

  it("selects_a_sub_page_through_the_route", () => {
    renderPage();

    fireEvent.click(screen.getByRole("button", { name: "By file, 2 files" }));

    expect(window.location.hash).toBe("#/repositories/repo-1/overlap?overlap=files");
  });

  it("collapses_the_nav_to_an_icon_strip_with_its_own_toggle_and_remembers_it", () => {
    renderPage();

    fireEvent.click(screen.getByRole("button", { name: "Collapse overlap sidebar" }));
    expect(overlapNavHiddenStore.get()).toBe(true);
    expect(window.localStorage.getItem("laneforge.overlapNavCollapsed")).toBe("true");
    expect(screen.queryByRole("navigation", { name: "Overlap pages" })).not.toBeInTheDocument();
    const strip = screen.getByRole("group", { name: "Overlap pages, collapsed" });
    expect(within(strip).getByRole("button", { name: "Overview" })).toHaveAttribute("aria-current", "page");

    fireEvent.click(within(strip).getByRole("button", { name: "By file, 2 files" }));
    expect(window.location.hash).toBe("#/repositories/repo-1/overlap?overlap=files");

    fireEvent.click(within(strip).getByRole("button", { name: "Expand overlap sidebar" }));
    expect(overlapNavHiddenStore.get()).toBe(false);
    expect(window.localStorage.getItem("laneforge.overlapNavCollapsed")).toBe("false");
    expect(screen.getByRole("navigation", { name: "Overlap pages" })).toBeInTheDocument();
    expect(screen.queryByRole("group", { name: "Overlap pages, collapsed" })).not.toBeInTheDocument();
  });

  it("toggles_the_overlap_nav_and_the_page_sidebar_independently", () => {
    renderPage();

    act(() => togglePane());
    expect(paneHiddenStore.get()).toBe(true);
    expect(overlapNavHiddenStore.get()).toBe(false);
    expect(screen.getByRole("navigation", { name: "Overlap pages" })).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Collapse overlap sidebar" }));
    expect(overlapNavHiddenStore.get()).toBe(true);
    expect(paneHiddenStore.get()).toBe(true);

    act(() => togglePane());
    expect(paneHiddenStore.get()).toBe(false);
    expect(overlapNavHiddenStore.get()).toBe(true);
    expect(screen.getByRole("group", { name: "Overlap pages, collapsed" })).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Expand overlap sidebar" }));
    expect(overlapNavHiddenStore.get()).toBe(false);
    expect(paneHiddenStore.get()).toBe(false);

    act(() => runMenuCommand("toggle-overlap-nav"));
    expect(overlapNavHiddenStore.get()).toBe(true);
    expect(paneHiddenStore.get()).toBe(false);

    act(() => runMenuCommand("toggle-overlap-nav"));
    expect(overlapNavHiddenStore.get()).toBe(false);
    expect(paneHiddenStore.get()).toBe(false);
  });

  it("opens_the_collapsed_nav_as_an_overlay_in_a_narrow_window_without_touching_the_page_sidebar", () => {
    act(() => setNarrowWindow(true));
    renderPage();

    const strip = screen.getByRole("group", { name: "Overlap pages, collapsed" });
    fireEvent.click(within(strip).getByRole("button", { name: "Expand overlap sidebar" }));
    expect(screen.getByRole("navigation", { name: "Overlap pages" })).toBeInTheDocument();
    expect(pageSidebarHidden()).toBe(true);

    act(() => togglePane());
    expect(pageSidebarHidden()).toBe(false);
    expect(screen.getByRole("navigation", { name: "Overlap pages" })).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Collapse overlap sidebar" }));
    expect(screen.queryByRole("navigation", { name: "Overlap pages" })).not.toBeInTheDocument();
    expect(pageSidebarHidden()).toBe(false);
    expect(overlapNavHiddenStore.get()).toBe(false);

    act(() => runMenuCommand("toggle-overlap-nav"));
    expect(screen.getByRole("navigation", { name: "Overlap pages" })).toBeInTheDocument();
    expect(pageSidebarHidden()).toBe(false);
  });

  it("summarizes_pairs_and_recommends_a_merge_order_on_the_overview", () => {
    renderPage();

    expect(screen.getByText(/^4 lanes compared against main/)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Same-line edits: 1 lane pair" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Shared files: 1 lane pair" })).toBeInTheDocument();
    expect(screen.getByRole("group", { name: "No overlap: 4 lane pairs" })).toBeInTheDocument();
    const advice = screen.getByRole("list", { name: "What this means" });
    expect(advice).toHaveTextContent("Merge oauth or retry first, then ask the other lane's agent to update from the base branch.");
    expect(advice).toHaveTextContent("docs and oauth change the same files in different places.");
    expect(advice).toHaveTextContent("ci doesn't overlap with another lane and can be merged at any time.");
    expect(within(advice).getByText("ci", { selector: "span" })).toBeInTheDocument();
  });

  it("opens_the_conflicts_page_from_its_kpi_card", () => {
    renderPage();

    fireEvent.click(screen.getByRole("button", { name: "Same-line edits: 1 lane pair" }));

    expect(window.location.hash).toBe("#/repositories/repo-1/overlap?overlap=conflicts");
  });

  it("says_every_lane_can_merge_in_any_order_when_nothing_overlaps", () => {
    seed({ overlaps: [] });
    renderPage();

    expect(screen.getByRole("group", { name: "No overlap: 6 lane pairs" })).toBeInTheDocument();
    expect(screen.getByRole("list", { name: "What this means" })).toHaveTextContent(
      "Your 4 lanes can be merged in any order. Laneforge checks again when a lane changes."
    );
  });

  it("checks_again_from_the_header", async () => {
    const fetcher = connectFakeHost({ "GET /api/repos/repo-1/radar": { body: snapshot({ repositoryId: "repo-1" }) } });
    renderPage();

    fireEvent.click(screen.getByRole("button", { name: "Check again" }));

    await waitFor(() => expect(fetcher).toHaveBeenCalledTimes(1));
  });

  it("checks_again_with_the_r_key", async () => {
    const fetcher = connectFakeHost({ "GET /api/repos/repo-1/radar": { body: snapshot({ repositoryId: "repo-1" }) } });
    renderPage();

    fireEvent.keyDown(window, { key: "r" });

    await waitFor(() => expect(fetcher).toHaveBeenCalledTimes(1));
  });

  it("explains_each_conflict_pair_and_offers_the_file_in_both_lanes", async () => {
    renderPage("conflicts");

    const row = screen.getByRole("listitem", { name: "oauth and retry" });
    expect(row).toHaveTextContent("Both change lines 36–48 of api/token.ts.");
    await userEvent.click(within(row).getByRole("button", { name: "Compare" }));
    expect(await screen.findByRole("menuitem", { name: "api/token.ts in oauth" })).toBeInTheDocument();
    await userEvent.click(screen.getByRole("menuitem", { name: "api/token.ts in retry" }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/retry?view=diff&path=api%2Ftoken.ts");
  });

  it("lists_the_files_each_sharing_pair_changes", () => {
    renderPage("shared");

    expect(screen.getByRole("listitem", { name: "docs and oauth" })).toHaveTextContent("Both change api/client.ts.");
  });

  it("lists_every_shared_file_with_its_lanes", () => {
    renderPage("files");

    expect(screen.getByRole("listitem", { name: "api/token.ts" })).toHaveTextContent("oauth, retry · same lines");
    const client = screen.getByRole("listitem", { name: "api/client.ts" });
    expect(client).toHaveTextContent("docs, oauth · different places");
    fireEvent.click(within(client).getByRole("button", { name: "Open diff" }));
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/docs?view=diff&path=api%2Fclient.ts");
  });

  it("lists_unchecked_lanes_with_their_error_and_a_delete_action", () => {
    seed({ lanes: [...lanes, agentLane("gone", [], "The worktree is missing.")] });
    renderPage("unchecked");

    const row = screen.getByRole("listitem", { name: "gone" });
    expect(row).toHaveTextContent("The worktree is missing.");
    fireEvent.click(within(row).getByRole("button", { name: "Delete gone" }));
    expect(screen.getByRole("alertdialog", { name: "Delete gone?" })).toBeInTheDocument();
  });

  it.each<[OverlapPage, string]>([
    ["conflicts", "No same-line edits"],
    ["shared", "No shared files"],
    ["files", "No shared files"],
    ["unchecked", "All lanes were checked"]
  ])("shows_an_empty_state_on_%s", (page, title) => {
    seed({ overlaps: [] });
    renderPage(page);

    expect(screen.getByRole("heading", { name: title })).toBeInTheDocument();
  });

  it("shows_the_snapshot_error_above_the_page", () => {
    seed({ error: "git diff failed." });
    renderPage();

    expect(screen.getByRole("alert")).toHaveTextContent("git diff failed.");
  });

  it("shows_a_loading_state_until_the_first_snapshot_arrives", () => {
    radarStore.set({});
    paneHiddenStore.set(false);
    renderPage();

    expect(screen.getByRole("status")).toHaveTextContent("Checking lanes…");
  });
});
