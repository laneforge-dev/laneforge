import type { AgentSession } from "../../api/types/agents";
import type { RadarSnapshot } from "../../api/types/radar";
import type { Repository } from "../../api/types/repositories";
import { repositoryLanes } from "../lanes/laneModel";
import { buildWorkspaceRadar, type RadarRepoModel } from "./workspaceRadar";

const noPending: ReadonlySet<string> = new Set();

export function snapshotWithoutArchivedLanes(repository: Repository, snapshot: RadarSnapshot, sessions: AgentSession[]): RadarSnapshot {
  const archived = new Set(
    repositoryLanes(repository, snapshot, sessions, noPending)
      .lanes.filter((lane) => lane.archived && !lane.isMain)
      .map((lane) => lane.id)
  );
  if (archived.size === 0) {
    return snapshot;
  }

  return {
    ...snapshot,
    lanes: snapshot.lanes.filter((lane) => !archived.has(lane.id)),
    overlaps: snapshot.overlaps
      .map((overlap) => ({ ...overlap, lanes: overlap.lanes.filter((lane) => !archived.has(lane.laneId)) }))
      .filter((overlap) => overlap.lanes.length > 1)
  };
}

export function radarWithoutArchivedLanes(
  repositories: Repository[],
  radar: Record<string, RadarSnapshot>,
  sessions: AgentSession[]
): Record<string, RadarSnapshot> {
  return Object.fromEntries(
    repositories.flatMap((repository) => {
      const snapshot = radar[repository.id];
      return snapshot ? [[repository.id, snapshotWithoutArchivedLanes(repository, snapshot, sessions)] as const] : [];
    })
  );
}

export function shownWorkspaceRadar(repositories: Repository[], radar: Record<string, RadarSnapshot>, sessions: AgentSession[]): RadarRepoModel[] {
  return buildWorkspaceRadar(repositories, radarWithoutArchivedLanes(repositories, radar, sessions), sessions);
}
