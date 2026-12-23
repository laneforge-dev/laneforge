import { describe, expect, it } from "vitest";
import { lane } from "../../test/fixtures";
import { laneConflictLabel, laneMergeConflict, mergeConflictText, operationConflict, operationProgressText } from "./baseConflicts";

describe("operation conflicts", () => {
  it("derives_the_same_conflict_from_the_radar_lane_and_the_lane_git_status", () => {
    const radarLane = lane({ operation: "Merge", conflictCount: 1 });
    const gitStatus = { operation: "Merge" as const, conflictedFiles: ["README.md"], conflictMarkersRemain: false };

    const fromRadar = laneMergeConflict(radarLane);
    const fromGit = operationConflict(gitStatus.operation, gitStatus.conflictedFiles.length);

    expect(fromRadar).toEqual({ operation: "Merge", files: 1 });
    expect(fromGit).toEqual(fromRadar);
    expect(operationProgressText(fromGit!)).toBe("Merging · 1 conflict");
    expect(laneConflictLabel(radarLane)).toBe("Merge conflict · 1 file");
  });

  it("says_no_conflicts_are_left_once_every_file_is_resolved", () => {
    const radarLane = lane({ operation: "Rebase", conflictCount: 0 });
    const conflict = laneMergeConflict(radarLane)!;

    expect(mergeConflictText(conflict)).toBe("Rebasing · no conflicts left");
    expect(laneConflictLabel(radarLane)).toBe(operationProgressText(operationConflict("Rebase", 0)!));
  });

  it("reports_no_operation_conflict_outside_a_merge_or_rebase", () => {
    expect(operationConflict("None", 3)).toBeNull();
    expect(operationConflict(undefined, 0)).toBeNull();
    expect(laneMergeConflict(lane({ operation: "None", conflictCount: 0 }))).toBeNull();
  });
});
