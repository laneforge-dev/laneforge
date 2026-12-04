import { describe, expect, it } from "vitest";
import { lane, snapshot } from "../../../test/fixtures";
import { findLaneContext, relativeToLane } from "./laneFiles";

describe("laneFiles", () => {
  const radar = snapshot({
    lanes: [lane(), lane({ id: "branch:main", name: "main", worktreePath: "/repo", isMainWorktree: true })],
    overlaps: [
      {
        path: "src/session.ts",
        lanes: [
          { laneId: "branch:lf/login", laneName: "lf/login", changeKind: "Modified", committed: true, uncommitted: false },
          { laneId: "branch:lf/rate", laneName: "lf/rate", changeKind: "Modified", committed: false, uncommitted: true }
        ]
      }
    ]
  });

  it("findLaneContext_should_pick_lane_whose_worktree_contains_cwd", () => {
    const context = findLaneContext(radar, "/private/lanes/repo/login");

    expect(context?.lane.id).toBe("branch:lf/login");
    expect(context?.overlapping.get("src/session.ts")).toEqual(["lf/rate"]);
  });

  it("relativeToLane_should_return_null_when_file_is_outside_the_lane", () => {
    const context = findLaneContext(radar, "/lanes/repo/login");

    expect(relativeToLane(context, "/lanes/repo/login/src/a.ts")).toBe("src/a.ts");
    expect(relativeToLane(context, "/elsewhere/a.ts")).toBeNull();
  });

  it("laneFiles_should_handle_windows_worktree_paths", () => {
    const windows = snapshot({ lanes: [lane({ worktreePath: "C:\\lanes\\repo\\login\\" }), lane({ id: "branch:main", name: "main", worktreePath: "C:\\repo", isMainWorktree: true })] });
    const context = findLaneContext(windows, "C:\\lanes\\repo\\login\\src");

    expect(context?.lane.id).toBe("branch:lf/login");
    expect(relativeToLane(context, "C:\\lanes\\repo\\login\\src\\a.ts")).toBe("src/a.ts");
    expect(relativeToLane(context, "C:\\lanes\\repo\\login-2\\a.ts")).toBeNull();
  });
});
