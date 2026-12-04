import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { agentsStore, radarStore, repositoriesStore } from "../../state/stores";
import { changedFile, lane, session, snapshot } from "../../test/fixtures";
import { RadarView } from "./RadarView";

const repositories = [
  { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", registeredAt: "" },
  { id: "repo-2", name: "web", path: "/code/web", baseBranch: "main", registeredAt: "" }
];

function overlapLane(laneId: string, laneName: string) {
  return { laneId, laneName, changeKind: "Modified" as const, committed: true, uncommitted: false };
}

describe("RadarView", () => {
  beforeEach(() => {
    repositoriesStore.set(repositories);
    agentsStore.set({ "agent-1": session({ id: "agent-1", cwd: "/lanes/api/oauth", vendor: "Codex" }) });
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
            summary: "Both lanes edit lines 36–48 of api/token.ts."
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
  });

  it("summarizes_overlaps_across_repositories", () => {
    render(<RadarView repositoryId={null} />);

    expect(screen.getByLabelText("Overlap summary")).toHaveTextContent("1 high risk");
    expect(screen.getByText("Both lanes edit lines 36–48 of api/token.ts.")).toBeInTheDocument();
    expect(screen.getByText("1 lane clear")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /api/, expanded: true })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /web/, expanded: false })).toBeInTheDocument();
    expect(screen.getByText("api/token.ts", { selector: "code" })).toBeInTheDocument();
    expect(screen.getByText(/Codex · 2 files/)).toBeInTheDocument();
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

    expect(window.location.hash).toBe("#/diff/repo-1/a");
  });
});
