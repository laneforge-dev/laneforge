import type { DisplayText } from "../../api/types/common";
import type { RadarLaneModel, RadarRepoModel } from "./workspaceRadar";

export type OverlapKind = "conflict" | "shared";

export interface OverlapLaneRef {
  id: string;
  label: string;
  isMain: boolean;
}

export interface OverlapFile {
  path: string;
  kind: OverlapKind;
  lanes: OverlapLaneRef[];
  summary: DisplayText;
}

export interface LanePair {
  key: string;
  first: OverlapLaneRef;
  second: OverlapLaneRef;
  kind: OverlapKind;
  files: OverlapFile[];
}

export interface UncheckedLane {
  lane: RadarLaneModel;
  error: DisplayText;
}

export interface OverlapReport {
  lanes: OverlapLaneRef[];
  conflicts: LanePair[];
  shared: LanePair[];
  files: OverlapFile[];
  unchecked: UncheckedLane[];
  clearPairs: number;
}

function byLabel(left: OverlapLaneRef, right: OverlapLaneRef): number {
  return left.label.localeCompare(right.label);
}

function byKindThenPath(left: OverlapFile, right: OverlapFile): number {
  return Number(right.kind === "conflict") - Number(left.kind === "conflict") || left.path.localeCompare(right.path, undefined, { numeric: true });
}

function byFilesThenLabels(left: LanePair, right: LanePair): number {
  return right.files.length - left.files.length || byLabel(left.first, right.first) || byLabel(left.second, right.second);
}

function laneRef(lane: RadarLaneModel): OverlapLaneRef {
  return { id: lane.id, label: lane.label, isMain: lane.isMain };
}

export function buildOverlapReport(repo: RadarRepoModel): OverlapReport {
  const snapshotLanes = repo.snapshot?.lanes ?? [];
  const errors = new Map(snapshotLanes.flatMap((lane) => (lane.error && lane.error.text !== "" ? [[lane.id, lane.error] as const] : [])));
  const visible = repo.lanes.filter((lane) => !lane.isMain || lane.fileCount > 0);
  const unchecked = visible.filter((lane) => errors.has(lane.id)).map((lane) => ({ lane, error: errors.get(lane.id)! }));
  const compared = visible.filter((lane) => !errors.has(lane.id)).map(laneRef);
  const known = new Map(repo.lanes.map((lane) => [lane.id, laneRef(lane)]));

  const files: OverlapFile[] = [];
  for (const overlap of repo.snapshot?.overlaps ?? []) {
    const lanes = [...new Map(overlap.lanes.map((lane) => [lane.laneId, known.get(lane.laneId) ?? { id: lane.laneId, label: lane.laneName, isMain: false }])).values()];
    if (lanes.length < 2) {
      continue;
    }
    files.push({ path: overlap.path, kind: overlap.risk === "High" ? "conflict" : "shared", lanes: lanes.sort(byLabel), summary: overlap.summary });
  }
  files.sort(byKindThenPath);

  const pairs = new Map<string, LanePair>();
  for (const file of files) {
    for (const [index, first] of file.lanes.entries()) {
      for (const second of file.lanes.slice(index + 1)) {
        const key = `${first.id}\u0000${second.id}`;
        const pair = pairs.get(key) ?? { key, first, second, kind: "shared", files: [] };
        pair.files.push(file);
        if (file.kind === "conflict") {
          pair.kind = "conflict";
        }
        pairs.set(key, pair);
      }
    }
  }

  const all = [...pairs.values()].sort(byFilesThenLabels);
  const conflicts = all.filter((pair) => pair.kind === "conflict");
  const shared = all.filter((pair) => pair.kind === "shared");
  const possible = (compared.length * (compared.length - 1)) / 2;

  return {
    lanes: compared,
    conflicts,
    shared,
    files,
    unchecked,
    clearPairs: Math.max(0, possible - conflicts.length - shared.length)
  };
}

export function comparedLaneCount(report: OverlapReport): number {
  return report.lanes.filter((lane) => !lane.isMain).length;
}

export function diffLane(lanes: OverlapLaneRef[]): OverlapLaneRef {
  return lanes.find((lane) => !lane.isMain) ?? lanes[0];
}
