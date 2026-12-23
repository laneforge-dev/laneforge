import { describe, expect, it } from "vitest";
import { lane } from "../../test/fixtures";
import type { LaneEntry } from "./laneModel";
import { isMergedLane, laneLifecycle } from "./laneLifecycle";

function entry(overrides: Partial<LaneEntry> = {}): LaneEntry {
  return {
    repositoryId: "repo-1",
    repositoryName: "app",
    id: "lane-1",
    name: "login",
    branch: "lf/login",
    isMain: false,
    radarLane: lane({ id: "lane-1" }),
    runs: [],
    status: "idle",
    archived: false,
    ...overrides
  };
}

describe("laneLifecycle", () => {
  it("is_merged_only_when_the_merged_lane_has_nothing_new", () => {
    expect(isMergedLane(lane({ mergedAt: "2026-12-20T10:00:00Z", aheadBy: 0, hasUncommittedChanges: false }))).toBe(true);
    expect(isMergedLane(lane({ mergedAt: "2026-12-20T10:00:00Z", aheadBy: 1 }))).toBe(false);
    expect(isMergedLane(lane({ mergedAt: "2026-12-20T10:00:00Z", aheadBy: 0, hasUncommittedChanges: true }))).toBe(false);
    expect(isMergedLane(lane({ mergedAt: null, aheadBy: 0 }))).toBe(false);
  });

  it("puts_archived_before_merged_and_ignores_main", () => {
    const merged = lane({ id: "lane-1", mergedAt: "2026-12-20T10:00:00Z", aheadBy: 0, hasUncommittedChanges: false });
    expect(laneLifecycle(entry({ radarLane: merged }))).toBe("merged");
    expect(laneLifecycle(entry({ radarLane: merged, archived: true }))).toBe("archived");
    expect(laneLifecycle(entry({ radarLane: merged, isMain: true }))).toBe("active");
    expect(laneLifecycle(entry())).toBe("active");
  });
});
