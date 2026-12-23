import { describe, expect, it } from "vitest";
import { changedFile, lane, repository, session, snapshot } from "../../test/fixtures";
import { buildLaneRow, laneChanges, primaryAction, type LaneRow } from "./laneRows";
import { buildWorkspaceRadar } from "./workspaceRadar";

function rowOf(overrides: Parameters<typeof lane>[0], withAgent: boolean) {
  const repo = repository({ id: "repo-1" });
  const merged = lane({ id: "fix", repositoryId: "repo-1", name: "Fix header", kind: "Branch", branch: "lf/fix", worktreePath: "/w/fix", ...overrides });
  const agents = withAgent ? [session({ id: "s-1", laneId: "fix", repositoryId: "repo-1", cwd: "/w/fix", isLive: false })] : [];
  const model = buildWorkspaceRadar([repo], { "repo-1": snapshot({ repositoryId: "repo-1", lanes: [merged] }) }, agents)[0];
  return buildLaneRow(model, model.lanes.find((candidate) => candidate.id === "fix")!, new Map(), new Map(), [], () => "Claude");
}

function state(overrides: Partial<Pick<LaneRow, "status" | "behindBy" | "aheadBy" | "changes">>) {
  return { status: "done" as const, behindBy: 0, aheadBy: 0, changes: { kind: "none" as const }, ...overrides };
}

describe("laneRows", () => {
  it("sums_line_counts_when_every_file_has_them", () => {
    const files = [{ ...changedFile("a.ts"), additions: 3, deletions: 1 }, { ...changedFile("b.ts"), additions: 2, deletions: 0 }];

    expect(laneChanges(files)).toEqual({ kind: "lines", additions: 5, deletions: 1, files: 2 });
  });

  it("falls_back_to_the_file_count_when_a_file_lacks_line_counts", () => {
    expect(laneChanges([{ ...changedFile("a.ts"), additions: 3, deletions: 1 }, changedFile("b.ts")])).toEqual({ kind: "files", files: 2 });
    expect(laneChanges([])).toEqual({ kind: "none" });
  });

  it("shows_a_merged_lane_as_merged_with_or_without_an_agent", () => {
    for (const withAgent of [false, true]) {
      const row = rowOf({ mergedAt: "2026-12-20T10:00:00Z", aheadBy: 0, baseBranch: "main" }, withAgent);
      expect(row.status).toBe("merged");
      expect(row.stateText).toBe("Merged into main");
      expect(row.primary).toBeNull();
    }
  });

  it("keeps_a_lane_with_new_commits_after_its_merge_out_of_the_merged_state", () => {
    expect(rowOf({ mergedAt: "2026-12-20T10:00:00Z", aheadBy: 1 }, false).status).toBe("noAgent");
  });

  it.each([
    [state({ status: "needsYou" }), "respond"],
    [state({ status: "working" }), "stop"],
    [state({ status: "conflict" }), "resolve"],
    [state({ status: "noAgent" }), "start"],
    [state({ behindBy: 2, aheadBy: 1 }), "updateWithAgent"],
    [state({ aheadBy: 1 }), "ship"],
    [state({ changes: { kind: "files", files: 1 } }), "ship"],
    [state({}), null],
    [state({ status: "main" }), null],
    [state({ status: "error" }), null]
  ] as const)("picks_the_primary_action_%#", (row, expected) => {
    expect(primaryAction(row)).toBe(expected);
  });
});
