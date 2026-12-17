import { describe, expect, it } from "vitest";
import { lane, snapshot } from "../../../test/fixtures";
import { findLaneContext, relativeToLane } from "./laneFiles";

describe("laneFiles", () => {
  const radar = snapshot({
    lanes: [lane(), lane({ id: "main-1", name: "main", worktreePath: "/repo", kind: "Main" })],
    overlaps: [
      {
        path: "src/session.ts",
        lanes: [
          { laneId: "lane-1", laneName: "lf/login", changeKind: "Modified", committed: true, uncommitted: false },
          { laneId: "branch:lf/rate", laneName: "lf/rate", changeKind: "Modified", committed: false, uncommitted: true }
        ],
        risk: "Low",
        summary: { code: "Radar.Overlap", text: "", values: {} }
      }
    ]
  });

  it("findLaneContext_should_pick_lane_whose_worktree_contains_cwd", () => {
    const context = findLaneContext(radar, "/private/lanes/repo/login");

    expect(context?.lane.id).toBe("lane-1");
    expect(context?.overlapping.get("src/session.ts")).toEqual(["lf/rate"]);
  });

  it("relativeToLane_should_return_null_when_file_is_outside_the_lane", () => {
    const context = findLaneContext(radar, "/lanes/repo/login");

    expect(relativeToLane(context, "/lanes/repo/login/src/a.ts")).toBe("src/a.ts");
    expect(relativeToLane(context, "/elsewhere/a.ts")).toBeNull();
  });

  it("laneFiles_should_handle_windows_worktree_paths", () => {
    const windows = snapshot({ lanes: [lane({ worktreePath: "C:\\lanes\\repo\\login\\" }), lane({ id: "main-1", name: "main", worktreePath: "C:\\repo", kind: "Main" })] });
    const context = findLaneContext(windows, "C:\\lanes\\repo\\login\\src");

    expect(context?.lane.id).toBe("lane-1");
    expect(relativeToLane(context, "C:\\lanes\\repo\\login\\src\\a.ts")).toBe("src/a.ts");
    expect(relativeToLane(context, "C:\\lanes\\repo\\login-2\\a.ts")).toBeNull();
  });
});
