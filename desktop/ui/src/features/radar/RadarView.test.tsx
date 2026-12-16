import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { agentsStore, radarStore, repositoriesStore, uiStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { changedFile, displayText, lane, session, snapshot } from "../../test/fixtures";
import { RadarView } from "./RadarView";

const repositories = [
  { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" },
  { id: "repo-2", name: "web", path: "/code/web", baseBranch: "main", mainLaneId: "main-repo-2", registeredAt: "" }
];

function overlapLane(laneId: string, laneName: string) {
  return { laneId, laneName, changeKind: "Modified" as const, committed: true, uncommitted: false };
}

describe("RadarView", () => {
  beforeEach(() => {
    repositoriesStore.set(repositories);
    agentsStore.set({ "agent-1": session({ id: "agent-1", cwd: "/lanes/api/oauth", agentId: "codex", laneId: "a" }) });
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: [
          lane({ id: "a", name: "lf/oauth", branch: "lf/oauth", worktreePath: "/lanes/api/oauth", changedFiles: [changedFile("api/token.ts"), changedFile("api/client.ts")] }),
          lane({ id: "b", name: "lf/retry", branch: "lf/retry", worktreePath: "/lanes/api/retry", changedFiles: [changedFile("api/token.ts")] })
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
        lanes: [lane({ id: "c", name: "lf/site", branch: "lf/site", worktreePath: "/lanes/web/site", changedFiles: [changedFile("index.html")] })]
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

  it("summarizes_overlaps_across_repositories", () => {
    render(<RadarView repositoryId={null} />);

    expect(screen.getByLabelText("Overlap summary")).toHaveTextContent("1 high risk");
    expect(screen.getByText("Both lanes edit lines 36–48 of api/token.ts.")).toBeInTheDocument();
    expect(screen.getByText("1 lane clear")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /api/, expanded: true })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /web/, expanded: false })).toBeInTheDocument();
    expect(screen.getByText("api/token.ts", { selector: "bdi" })).toBeInTheDocument();
    expect(screen.getByText(/Codex · 2 files/)).toBeInTheDocument();
  });

  it("starts_with_every_conflict_collapsed", () => {
    render(<RadarView repositoryId="repo-1" />);

    expect(screen.getByText("Both lanes edit lines 36–48 of api/token.ts.").closest("details")).not.toHaveAttribute("open");
  });

  it("shortens_many_overlapping_lanes_to_one_line_with_the_full_list_for_screen_readers", () => {
    const names = ["lf/alpha-long-lane-name", "lf/beta-long-lane-name", "lf/gamma", "lf/delta", "lf/epsilon"];
    radarStore.set({
      "repo-1": snapshot({
        repositoryId: "repo-1",
        lanes: names.map((name, index) =>
          lane({ id: `l${index}`, name, branch: name, worktreePath: `/lanes/api/${index}`, changedFiles: [changedFile("api/token.ts")] })
        ),
        overlaps: [{ path: "api/token.ts", lanes: names.map((name, index) => overlapLane(`l${index}`, name)), risk: "High", summary: displayText("") }]
      })
    });

    const { container } = render(<RadarView repositoryId="repo-1" />);

    const header = container.querySelector("[data-conflict-lanes]")!;
    expect(header).toHaveTextContent("+3");
    expect(header).toHaveTextContent("alpha-long-lane-name overlaps with beta-long-lane-name, delta, epsilon, gamma");
    expect(header.querySelectorAll("strong")).toHaveLength(2);

    const overlaps = container.querySelectorAll("[data-lane-overlaps]");
    expect(overlaps).toHaveLength(5);
    expect(overlaps[0]).toHaveTextContent("↔ beta-long-lane-name+3");
    expect(screen.getByRole("button", { name: /^alpha-long-lane-name.*Overlaps with beta-long-lane-name, delta, epsilon, gamma/ })).toBeInTheDocument();
  });

  it("switches_to_the_list_layout", () => {
    render(<RadarView repositoryId={null} />);

    fireEvent.click(screen.getByRole("radio", { name: "List" }));

    expect(screen.getByRole("columnheader", { name: "Overlaps with" })).toBeInTheDocument();
    expect(screen.getAllByText("lf/retry").length).toBeGreaterThan(0);
  });

  it("opens_the_lane_diff_from_the_map", () => {
    render(<RadarView repositoryId={null} />);

    fireEvent.click(screen.getByRole("button", { name: /^oauth/ }));

    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/a");
  });

  it("titles_the_page_repositories_when_showing_every_repository", () => {
    render(<RadarView repositoryId={null} />);

    expect(screen.getByRole("heading", { name: "Repositories" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Expand all" })).toBeInTheDocument();
  });

  it("shows_only_the_selected_repository_with_its_header", () => {
    render(<RadarView repositoryId="repo-2" />);

    expect(screen.getByRole("heading", { name: "web" })).toBeInTheDocument();
    expect(screen.getByText(/\/code\/web · based on main · 1 lane/)).toBeInTheDocument();
    expect(screen.queryByText("Both lanes edit lines 36–48 of api/token.ts.")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Expand all" })).not.toBeInTheDocument();
    expect(screen.getByRole("radio", { name: "Map" })).toBeInTheDocument();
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
  it("asks_before_removing_a_lane_from_its_map_card", () => {
    render(<RadarView repositoryId="repo-1" />);

    fireEvent.click(screen.getByRole("button", { name: "Delete oauth" }));

    expect(screen.getByRole("alertdialog", { name: "Delete oauth?" })).toBeInTheDocument();
  });

  it("shows_lanes_without_changes_as_no_changes_yet", () => {
    radarStore.set({
      "repo-2": snapshot({
        repositoryId: "repo-2",
        lanes: [
          lane({ id: "main", name: "main", branch: "main", kind: "Main", worktreePath: "/code/web" }),
          lane({ id: "e", name: "lf/empty", branch: "lf/empty", worktreePath: "/lanes/web/empty" })
        ]
      })
    });
    render(<RadarView repositoryId="repo-2" />);

    expect(screen.getByRole("button", { name: /empty.*No changes yet/ })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Your checkout/ })).not.toBeInTheDocument();

    fireEvent.click(screen.getByRole("radio", { name: "List" }));
    expect(screen.getByRole("row", { name: /empty.*No changes yet/ })).toBeInTheDocument();
  });

  it("opens_the_new_lane_dialog_from_the_repository_header", () => {
    render(<RadarView repositoryId="repo-1" />);

    fireEvent.click(screen.getByRole("button", { name: "New lane…" }));

    expect(uiStore.get().newLane).toEqual({ repositoryId: "repo-1" });
  });

  it("starts_a_lane_from_the_repository_prompt_with_a_free_name", async () => {
    radarStore.set({
      "repo-2": snapshot({ repositoryId: "repo-2", lanes: [lane({ id: "c", name: "lf/fix-login", branch: "lf/fix-login", worktreePath: "/lanes/web/fix-login" })] })
    });
    const fetcher = connectFakeHost({
      "POST /api/repos/repo-2/lanes": { status: 201, body: lane({ id: "lane-new", name: "fix-login-2", branch: "lf/fix-login-2" }) },
      "POST /api/agents": { status: 201, body: session({ id: "started", cwd: "/lanes/web/fix-login-2", laneId: "lane-new" }) },
      "GET /api/repos/repo-2/radar": { body: snapshot({ repositoryId: "repo-2" }) }
    });
    render(<RadarView repositoryId="repo-2" />);

    await userEvent.type(screen.getByLabelText("Start a lane…"), "Fix login");
    await userEvent.click(screen.getByRole("button", { name: "Start lane" }));

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-2/lanes/lane-new"));
    const request = fetcher.mock.calls.find(([url, init]) => String(url).endsWith("/api/agents") && init?.method === "POST");
    expect(JSON.parse(String(request?.[1]?.body))).toEqual({ laneId: "lane-new", prompt: "Fix login" });
  });

  it("asks_for_a_prompt_before_starting_a_lane", async () => {
    const fetcher = connectFakeHost({});
    render(<RadarView repositoryId="repo-1" />);

    await userEvent.click(screen.getByRole("button", { name: "Start lane" }));

    expect(screen.getByRole("alert")).toHaveTextContent("Write a prompt first.");
    expect(fetcher).not.toHaveBeenCalled();
  });

  it("hands_the_prompt_to_the_new_lane_dialog_for_more_options", async () => {
    render(<RadarView repositoryId="repo-1" />);

    await userEvent.type(screen.getByLabelText("Start a lane…"), "Add dark mode");
    await userEvent.click(screen.getByRole("button", { name: "More options…" }));

    expect(uiStore.get().newLane).toEqual({ repositoryId: "repo-1", prompt: "Add dark mode" });
  });
});
