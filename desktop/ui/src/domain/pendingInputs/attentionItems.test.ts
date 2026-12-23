import { describe, expect, it } from "vitest";
import type { LaneEntry } from "../lanes/laneModel";
import { lane } from "../../test/fixtures";
import { attentionCount, attentionItems } from "./attentionItems";

function entry(name: string, status: LaneEntry["status"], radarLane: LaneEntry["radarLane"]): LaneEntry {
  return { repositoryId: "repo-1", repositoryName: "api", id: `lane-${name}`, name, branch: `lf/${name}`, isMain: false, radarLane, runs: [], status, archived: false };
}

describe("attentionItems", () => {
  it("lists_a_lane_stuck_in_a_merge_with_conflicts", () => {
    const merging = entry("auth", "idle", lane({ id: "lane-auth", operation: "Merge", conflictCount: 1, baseConflictFiles: ["src/auth.ts"] }));

    const items = attentionItems([], new Map(), [merging]);

    expect(items).toEqual([expect.objectContaining({ kind: "mergeConflict", key: "merge:repo-1:lane-auth", laneKey: "repo-1:lane-auth", conflict: { operation: "Merge", files: 1 } })]);
    expect(attentionCount(items)).toEqual({ lanes: 1, decisions: 0, conflicts: 1 });
  });

  it("leaves_out_a_merge_while_the_agent_works_on_it", () => {
    const resolving = entry("auth", "running", lane({ id: "lane-auth", operation: "Merge", conflictCount: 1 }));

    expect(attentionItems([], new Map(), [resolving])).toEqual([]);
  });

  it("counts_base_conflicts_as_conflicts_and_overlaps_apart_from_what_needs_you", () => {
    const behind = entry("dark", "idle", lane({ id: "lane-dark", baseConflictFiles: ["src/theme.ts"] }));
    const overlap = {
      key: "repo-1:a:b",
      repositoryId: "repo-1",
      repositoryName: "api",
      lanes: [{ id: "a", name: "alpha" }, { id: "b", name: "beta" }] as [{ id: string; name: string }, { id: string; name: string }],
      paths: ["src/x.ts"],
      since: "2026-11-01T00:00:00Z",
      highRisk: false,
      summary: null
    };

    const items = attentionItems([], new Map(), [behind], [overlap]);

    expect(items.map((item) => item.kind)).toEqual(["baseConflict", "overlap"]);
    expect(attentionCount(items)).toEqual({ lanes: 1, decisions: 0, conflicts: 1 });
  });
});
