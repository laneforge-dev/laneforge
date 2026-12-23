import { describe, expect, it } from "vitest";
import type { WorkspaceConflict } from "../../domain/pendingInputs/workspaceConflicts";
import type { LaneEntry, RepositoryLanes } from "../../domain/lanes/laneModel";
import { changedFile, lane, repository, session } from "../../test/fixtures";
import { homeLanes } from "../../domain/lanes/cockpitLanes";
import { lastActivity, laneChanges, movedKey, nextWaitingKey, overlapPartners } from "./homeLanes";

function entry(name: string, status: LaneEntry["status"], overrides: Partial<LaneEntry> = {}): LaneEntry {
  return { repositoryId: "repo-1", repositoryName: "api", id: `lane-${name}`, name, branch: `lf/${name}`, isMain: false, radarLane: null, runs: [], status, archived: false, ...overrides };
}

describe("homeLanes", () => {
  it("orders_lanes_by_status_then_name_inside_each_repository_and_drops_archived_ones", () => {
    const groups: RepositoryLanes[] = [
      { repository: repository({ id: "repo-1" }), loading: false, mainLane: null, lanes: [entry("zeta", "idle"), entry("beta", "running"), entry("alpha", "waiting"), entry("gone", "idle", { archived: true })] },
      { repository: repository({ id: "repo-2" }), loading: false, mainLane: null, lanes: [entry("web", "waiting", { repositoryId: "repo-2" })] }
    ];

    expect(homeLanes(groups).map((item) => item.name)).toEqual(["alpha", "beta", "zeta", "web"]);
  });

  it("names_the_overlap_partner_of_both_lanes_of_a_conflict", () => {
    const conflict: WorkspaceConflict = {
      key: "repo-1:a:b",
      repositoryId: "repo-1",
      repositoryName: "api",
      lanes: [{ id: "a", name: "alpha" }, { id: "b", name: "beta" }],
      paths: ["src/x.ts"],
      since: "2026-11-01T00:00:00Z",
      highRisk: false,
      summary: null
    };

    expect(overlapPartners([conflict], "a")).toEqual(["beta"]);
    expect(overlapPartners([conflict], "b")).toEqual(["alpha"]);
  });

  it("sums_changed_lines_and_finds_the_latest_activity", () => {
    const item = entry("alpha", "running", {
      radarLane: lane({ changedFiles: [{ ...changedFile("a.ts"), additions: 4, deletions: 1 }, changedFile("b.ts")] }),
      runs: [session({ id: "one", updatedAt: "2026-11-01T10:00:00Z" }), session({ id: "two", updatedAt: "2026-11-01T11:00:00Z" })]
    });

    expect(laneChanges(item)).toEqual({ files: 2, additions: 4, deletions: 1 });
    expect(lastActivity(item)).toBe("2026-11-01T11:00:00Z");
  });

  it("moves_within_bounds_and_cycles_to_the_next_waiting_lane", () => {
    const keys = ["a", "b", "c"];

    expect(movedKey(keys, null, 1)).toBe("a");
    expect(movedKey(keys, "c", 1)).toBe("c");
    expect(movedKey(keys, "a", -1)).toBe("a");
    expect(movedKey([], "a", 1)).toBeNull();
    expect(nextWaitingKey(keys, new Set(["a", "c"]), "c")).toBe("a");
    expect(nextWaitingKey(keys, new Set(["a", "c"]), "a")).toBe("c");
    expect(nextWaitingKey(keys, new Set(), "a")).toBeNull();
  });
});
