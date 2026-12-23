import type { LanePair, OverlapReport } from "../../../domain/radar/overlapReport";

export type MergeAdvice =
  | { kind: "noLanes" }
  | { kind: "anyOrder"; count: number }
  | { kind: "mergeFirst"; first: string; second: string }
  | { kind: "commitCheckoutFirst"; lane: string }
  | { kind: "usuallyClean"; first: string; second: string }
  | { kind: "anyTime"; lanes: string[] };

function pairAdvice(pair: LanePair): MergeAdvice {
  if (pair.first.isMain || pair.second.isMain) {
    const lane = pair.first.isMain ? pair.second : pair.first;
    return { kind: "commitCheckoutFirst", lane: lane.label };
  }
  return pair.kind === "conflict"
    ? { kind: "mergeFirst", first: pair.first.label, second: pair.second.label }
    : { kind: "usuallyClean", first: pair.first.label, second: pair.second.label };
}

export function mergeAdvice(report: OverlapReport): MergeAdvice[] {
  const lanes = report.lanes.filter((lane) => !lane.isMain);
  if (lanes.length === 0) {
    return [{ kind: "noLanes" }];
  }

  const pairs = [...report.conflicts, ...report.shared];
  if (pairs.length === 0) {
    return [{ kind: "anyOrder", count: lanes.length }];
  }

  const involved = new Set(pairs.flatMap((pair) => [pair.first.id, pair.second.id]));
  const free = lanes.filter((lane) => !involved.has(lane.id)).map((lane) => lane.label);
  return [...pairs.map(pairAdvice), ...(free.length > 0 ? [{ kind: "anyTime" as const, lanes: free }] : [])];
}
