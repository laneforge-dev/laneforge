import type { AgentSession } from "../../api/types/agents";
import type { ChangedFile, Lane, RadarSnapshot } from "../../api/types/radar";
import type { Repository } from "../../api/types/repositories";
import { groupConflicts, type ConflictGroup } from "./conflictGroups";
import { buildRadarLanes } from "./radarLanes";

export type ConflictRisk = "high" | "low";

interface RadarConflictModel extends ConflictGroup {
  risk: ConflictRisk;
  summary: string | null;
}

export interface RadarLaneModel {
  id: string;
  lane: Lane;
  label: string;
  branch: string;
  isMain: boolean;
  agent: AgentSession | null;
  fileCount: number;
  overlapsWith: string[];
  risk: ConflictRisk | null;
}

export interface RadarRepoModel {
  repository: Repository;
  snapshot: RadarSnapshot | null;
  lanes: RadarLaneModel[];
  conflicts: RadarConflictModel[];
  fileCount: number;
}

export function changeLetter(file: ChangedFile): "A" | "M" | "D" {
  return file.changeKind === "Added" ? "A" : file.changeKind === "Deleted" ? "D" : "M";
}

export function buildWorkspaceRadar(
  repositories: Repository[],
  radar: Record<string, RadarSnapshot>,
  sessions: AgentSession[]
): RadarRepoModel[] {
  return repositories.map((repository) => {
    const snapshot = radar[repository.id] ?? null;
    if (!snapshot) {
      return { repository, snapshot, lanes: [], conflicts: [], fileCount: 0 };
    }

    const { lanes, conflicts } = buildRadarLanes(snapshot, sessions);
    const byPath = new Map(snapshot.overlaps.map((overlap) => [overlap.path, overlap]));
    const groups: RadarConflictModel[] = groupConflicts(conflicts)
      .map((group) => {
        const overlaps = group.paths.map((path) => byPath.get(path));
        const risk: ConflictRisk = overlaps.some((overlap) => overlap?.risk === "High") ? "high" : "low";
        const summary = overlaps.find((overlap) => overlap?.risk === "High" && overlap.summary.text)?.summary.text
          ?? overlaps.find((overlap) => overlap?.summary.text)?.summary.text
          ?? null;
        return { ...group, risk, summary };
      })
      .sort((left, right) => Number(right.risk === "high") - Number(left.risk === "high"));
    const partners = new Map<string, Set<string>>();
    const laneRisk = new Map<string, ConflictRisk>();
    for (const group of groups) {
      for (const lane of group.lanes) {
        const others = partners.get(lane.laneId) ?? new Set<string>();
        group.lanes.filter((other) => other.laneId !== lane.laneId).forEach((other) => others.add(other.label));
        partners.set(lane.laneId, others);
        if (laneRisk.get(lane.laneId) !== "high") {
          laneRisk.set(lane.laneId, group.risk);
        }
      }
    }

    const models = lanes.map((view) => ({
      id: view.lane.id,
      lane: view.lane,
      label: view.label,
      branch: view.lane.branch ?? view.lane.name,
      isMain: view.lane.kind === "Main",
      agent: view.agent,
      fileCount: view.fileCount,
      overlapsWith: [...(partners.get(view.lane.id) ?? [])],
      risk: laneRisk.get(view.lane.id) ?? null
    }));

    return {
      repository,
      snapshot,
      lanes: models,
      conflicts: groups,
      fileCount: new Set(snapshot.lanes.flatMap((lane) => lane.changedFiles.map((file) => file.path))).size
    };
  });
}
