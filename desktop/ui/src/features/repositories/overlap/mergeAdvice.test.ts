import { describe, expect, it } from "vitest";
import type { LanePair, OverlapKind, OverlapLaneRef, OverlapReport } from "../../../domain/radar/overlapReport";
import { mergeAdvice } from "./mergeAdvice";

function ref(label: string, isMain = false): OverlapLaneRef {
  return { id: label, label, isMain };
}

function pair(first: OverlapLaneRef, second: OverlapLaneRef, kind: OverlapKind): LanePair {
  return { key: `${first.id}+${second.id}`, first, second, kind, files: [] };
}

function report(lanes: OverlapLaneRef[], pairs: LanePair[] = []): OverlapReport {
  return {
    lanes,
    conflicts: pairs.filter((entry) => entry.kind === "conflict"),
    shared: pairs.filter((entry) => entry.kind === "shared"),
    files: [],
    unchecked: [],
    clearPairs: 0
  };
}

const [a, b, c, d] = ["a", "b", "c", "d"].map((label) => ref(label));

describe("mergeAdvice", () => {
  it("says_there_is_nothing_to_compare_without_agent_lanes", () => {
    expect(mergeAdvice(report([ref("main", true)]))).toEqual([{ kind: "noLanes" }]);
  });

  it("says_every_lane_can_merge_in_any_order_when_nothing_overlaps", () => {
    expect(mergeAdvice(report([a, b, c]))).toEqual([{ kind: "anyOrder", count: 3 }]);
  });

  it("names_conflicting_pairs_first_and_lanes_without_overlap_last", () => {
    expect(mergeAdvice(report([a, b, c, d], [pair(a, b, "conflict"), pair(b, c, "shared")]))).toEqual([
      { kind: "mergeFirst", first: "a", second: "b" },
      { kind: "usuallyClean", first: "b", second: "c" },
      { kind: "anyTime", lanes: ["d"] }
    ]);
  });

  it("omits_the_any_time_line_when_every_lane_overlaps", () => {
    expect(mergeAdvice(report([a, b], [pair(a, b, "shared")]))).toEqual([{ kind: "usuallyClean", first: "a", second: "b" }]);
  });

  it("asks_to_commit_the_checkout_first_when_it_conflicts_with_a_lane", () => {
    const main = ref("main", true);
    expect(mergeAdvice(report([main, a, b], [pair(main, a, "conflict")]))).toEqual([
      { kind: "commitCheckoutFirst", lane: "a" },
      { kind: "anyTime", lanes: ["b"] }
    ]);
  });
});
