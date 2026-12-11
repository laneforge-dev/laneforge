import type { AgentSession } from "../../api/types/agents";
import type { ChangedFile, Lane, RadarSnapshot } from "../../api/types/radar";
import { laneAgent } from "./laneAgent";

export interface LaneFile {
  file: ChangedFile;
  conflictWith: string[];
}

export interface LaneFolder {
  path: string;
  files: LaneFile[];
}

export interface LaneView {
  lane: Lane;
  label: string;
  agent: AgentSession | null;
  folders: LaneFolder[];
  fileCount: number;
  conflictCount: number;
}

export interface ConflictView {
  path: string;
  lanes: { laneId: string; label: string; agent: AgentSession | null; isMain: boolean }[];
}

export interface RadarLanes {
  lanes: LaneView[];
  conflicts: ConflictView[];
}

function tail(name: string): string {
  return name.slice(name.lastIndexOf("/") + 1) || name;
}

export function laneLabels(lanes: Lane[]): Map<string, string> {
  const tails = lanes.map((lane) => tail(lane.name));
  return new Map(
    lanes.map((lane, index) => [
      lane.id,
      tails.filter((candidate) => candidate === tails[index]).length > 1 ? lane.name : tails[index]
    ])
  );
}

function directory(path: string): string {
  const slash = path.lastIndexOf("/");
  return slash < 0 ? "" : path.slice(0, slash);
}

export function fileName(path: string): string {
  return path.slice(path.lastIndexOf("/") + 1);
}

export function buildRadarLanes(snapshot: RadarSnapshot, sessions: AgentSession[], query = ""): RadarLanes {
  const needle = query.trim().toLowerCase();
  const changed = snapshot.lanes.filter((lane) => !lane.isMainWorktree || lane.changedFiles.length > 0);
  const labels = laneLabels(changed);
  const agents = new Map(changed.map((lane) => [lane.id, laneAgent(lane, sessions)]));
  const conflictsByPath = new Map(snapshot.overlaps.map((overlap) => [overlap.path, overlap.lanes.map((lane) => lane.laneId)]));

  const lanes = changed
    .map((lane): LaneView => {
      const files = lane.changedFiles
        .filter((file) => needle === "" || file.path.toLowerCase().includes(needle))
        .map((file) => ({
          file,
          conflictWith: (conflictsByPath.get(file.path) ?? [])
            .filter((laneId) => laneId !== lane.id)
            .map((laneId) => labels.get(laneId) ?? laneId)
        }));
      const byFolder = new Map<string, LaneFile[]>();
      for (const entry of files) {
        const folder = directory(entry.file.path);
        byFolder.set(folder, [...(byFolder.get(folder) ?? []), entry]);
      }

      return {
        lane,
        label: labels.get(lane.id) ?? lane.name,
        agent: agents.get(lane.id) ?? null,
        folders: [...byFolder.entries()]
          .sort(([left], [right]) => left.localeCompare(right))
          .map(([path, entries]) => ({
            path,
            files: [...entries].sort((left, right) => fileName(left.file.path).localeCompare(fileName(right.file.path)))
          })),
        fileCount: lane.changedFiles.length,
        conflictCount: lane.changedFiles.filter((file) => conflictsByPath.has(file.path)).length
      };
    })
    .filter((view) => needle === "" || view.folders.length > 0)
    .sort((left, right) => Number(right.lane.isMainWorktree === false) - Number(left.lane.isMainWorktree === false) || right.conflictCount - left.conflictCount);

  const conflicts = snapshot.overlaps
    .filter((overlap) => needle === "" || overlap.path.toLowerCase().includes(needle))
    .map((overlap) => ({
      path: overlap.path,
      lanes: overlap.lanes.map((entry) => {
        const lane = changed.find((candidate) => candidate.id === entry.laneId);
        return {
          laneId: entry.laneId,
          label: labels.get(entry.laneId) ?? entry.laneName,
          agent: agents.get(entry.laneId) ?? null,
          isMain: lane?.isMainWorktree ?? false
        };
      })
    }));

  return { lanes, conflicts };
}
