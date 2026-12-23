import { describe, expect, it } from "vitest";
import type { Overlap } from "../../api/types/radar";
import { changedFile, displayText, lane, mainLane, repository, snapshot } from "../../test/fixtures";
import { buildOverlapReport, comparedLaneCount, diffLane } from "./overlapReport";
import { buildWorkspaceRadar } from "./workspaceRadar";

const repo = repository({ id: "repo-1", name: "api" });

function agentLane(name: string, paths: string[], error: string | null = null) {
  return lane({ id: name, name: `${name}`, branch: `lf/${name}`, worktreePath: `/lanes/${name}`, changedFiles: paths.map((path) => changedFile(path)), error: error ? displayText(error) : null });
}

function overlap(path: string, lanes: string[], risk: Overlap["risk"]): Overlap {
  return { path, risk, summary: displayText(""), lanes: lanes.map((laneId) => ({ laneId, laneName: `lf/${laneId}`, changeKind: "Modified", committed: true, uncommitted: false })) };
}

function report(lanes: ReturnType<typeof lane>[], overlaps: Overlap[] = []) {
  const [model] = buildWorkspaceRadar([repo], { [repo.id]: snapshot({ repositoryId: repo.id, lanes, overlaps }) }, []);
  return buildOverlapReport(model);
}

describe("buildOverlapReport", () => {
  it("groups_files_into_lane_pairs_and_marks_a_pair_as_conflict_when_any_file_conflicts", () => {
    const result = report(
      [agentLane("a", ["x.ts", "y.ts"]), agentLane("b", ["x.ts", "y.ts"]), agentLane("c", ["z.ts"])],
      [overlap("x.ts", ["a", "b"], "Low"), overlap("y.ts", ["b", "a"], "High")]
    );

    expect(result.conflicts).toHaveLength(1);
    expect(result.conflicts[0]).toMatchObject({ first: { label: "a" }, second: { label: "b" }, kind: "conflict" });
    expect(result.conflicts[0].files.map((file) => file.path)).toEqual(["y.ts", "x.ts"]);
    expect(result.shared).toEqual([]);
    expect(result.clearPairs).toBe(2);
  });

  it("splits_a_file_changed_by_three_lanes_into_three_pairs", () => {
    const result = report([agentLane("a", ["x.ts"]), agentLane("b", ["x.ts"]), agentLane("c", ["x.ts"])], [overlap("x.ts", ["a", "b", "c"], "Low")]);

    expect(result.shared.map((pair) => `${pair.first.label}+${pair.second.label}`)).toEqual(["a+b", "a+c", "b+c"]);
    expect(result.files).toHaveLength(1);
    expect(result.clearPairs).toBe(0);
  });

  it("lists_lanes_with_errors_as_unchecked_and_leaves_them_out_of_the_comparison", () => {
    const result = report([mainLane(), agentLane("a", ["x.ts"]), agentLane("b", [], "Worktree missing.")]);

    expect(result.unchecked.map((entry) => entry.lane.id)).toEqual(["b"]);
    expect(result.unchecked[0].error.text).toBe("Worktree missing.");
    expect(result.lanes.map((entry) => entry.id)).toEqual(["a"]);
    expect(comparedLaneCount(result)).toBe(1);
  });

  it("opens_diffs_in_the_first_lane_that_is_not_the_checkout", () => {
    expect(diffLane([{ id: "main", label: "main", isMain: true }, { id: "a", label: "a", isMain: false }]).id).toBe("a");
  });
});
