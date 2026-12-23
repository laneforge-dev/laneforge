import { describe, expect, it } from "vitest";
import type { RadarLaneModel } from "../../../domain/radar/workspaceRadar";
import { lane, session } from "../../../test/fixtures";
import { laneStatusOf } from "./radarFilter";

function model(overrides: Partial<RadarLaneModel> = {}): RadarLaneModel {
  return {
    id: "lane-dark",
    lane: lane({ id: "lane-dark", name: "Dark mode" }),
    label: "Dark mode",
    branch: "lf/dark-mode",
    isMain: false,
    agent: session({ id: "agent-1", status: "Idle" }),
    fileCount: 0,
    overlapsWith: [],
    risk: null,
    ...overrides
  };
}

describe("laneStatusOf", () => {
  it("counts_a_lane_that_conflicts_with_its_base_as_needing_you_like_home_does", () => {
    expect(laneStatusOf(model({ lane: lane({ id: "lane-dark", baseConflictFiles: ["src/theme.ts"] }) }), new Map())).toBe("needsYou");
    expect(laneStatusOf(model({ agent: null, lane: lane({ id: "lane-dark", operation: "Merge", conflictCount: 1 }) }), new Map())).toBe("needsYou");
  });

  it("keeps_a_quiet_lane_idle_and_a_lane_without_agent_apart", () => {
    expect(laneStatusOf(model(), new Map())).toBe("idle");
    expect(laneStatusOf(model({ agent: null }), new Map())).toBe("noAgent");
  });
});
