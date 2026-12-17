import { describe, expect, it } from "vitest";
import { lane, snapshot } from "../../test/fixtures";
import { workspaceConflicts } from "./workspaceConflicts";

const repository = { id: "repo-1", name: "api", path: "/code/api", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" };

function overlapLane(laneId: string, laneName: string) {
  return { laneId, laneName, changeKind: "Modified" as const, committed: true, uncommitted: false };
}

describe("workspaceConflicts", () => {
  it("groups_shared_files_by_lane_pair_and_ignores_the_main_worktree", () => {
    const radar = {
      "repo-1": snapshot({
        lanes: [lane({ id: "main", kind: "Main" }), lane({ id: "a", name: "oauth" }), lane({ id: "b", name: "retry" })],
        overlaps: [
          { path: "api/token.ts", lanes: [overlapLane("a", "oauth"), overlapLane("b", "retry"), overlapLane("main", "main")], risk: "Low", summary: { code: "Radar.Overlap", text: "", values: {} } },
          { path: "auth/errors.ts", lanes: [overlapLane("b", "retry"), overlapLane("a", "oauth")], risk: "Low", summary: { code: "Radar.Overlap", text: "", values: {} } },
          { path: "README.md", lanes: [overlapLane("a", "oauth"), overlapLane("main", "main")], risk: "Low", summary: { code: "Radar.Overlap", text: "", values: {} } }
        ]
      })
    };

    const conflicts = workspaceConflicts(radar, [repository]);

    expect(conflicts).toHaveLength(1);
    expect(conflicts[0].lanes.map((item) => item.name)).toEqual(["oauth", "retry"]);
    expect(conflicts[0].paths).toEqual(["api/token.ts", "auth/errors.ts"]);
    expect(conflicts[0].repositoryName).toBe("api");
  });
});
