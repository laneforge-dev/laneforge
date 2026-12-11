import type { AgentSession } from "../../api/types/agents";
import type { Lane, RadarSnapshot } from "../../api/types/radar";
import type { Repository } from "../../api/types/repositories";
import { isRunningAgent } from "../../components/recentAgents";
import { folderName } from "../../lib/format";
import { mainLaneId } from "../../router/route";
import type { SessionTone } from "../agents/sessionState";
import { findLaneContext, isUnderLane } from "../agent/timeline/laneFiles";
import { hasUnreadResponse } from "../pendingInputs/unreadResponses";

export type LaneStatus = "deleting" | "waiting" | "running" | "unread" | "failed" | "idle";

export interface LaneEntry {
  repositoryId: string;
  repositoryName: string;
  id: string;
  name: string;
  branch: string | null;
  isMain: boolean;
  radarLane: Lane | null;
  runs: AgentSession[];
  status: LaneStatus;
  archived: boolean;
}

export interface RepositoryLanes {
  repository: Repository;
  loading: boolean;
  lanes: LaneEntry[];
  mainLane: LaneEntry | null;
}

export type SessionLane =
  | { kind: "lane"; repositoryId: string; laneId: string; known: boolean }
  | { kind: "notImported"; repositoryId: string }
  | { kind: "unregistered" }
  | { kind: "loading" };

const statusRank: Record<LaneStatus, number> = { waiting: 0, running: 1, unread: 2, deleting: 3, failed: 4, idle: 5 };

const statusTones: Record<LaneStatus, SessionTone> = {
  deleting: "failed",
  waiting: "waiting",
  running: "live",
  unread: "observed",
  failed: "failed",
  idle: "idle"
};

const statusLabels: Record<LaneStatus, string> = {
  deleting: "Deleting",
  waiting: "Waiting for you",
  running: "Running",
  unread: "Response ready",
  failed: "Failed",
  idle: "Idle"
};

export function laneTone(status: LaneStatus): SessionTone {
  return statusTones[status];
}

export function laneStatusLabel(status: LaneStatus): string {
  return statusLabels[status];
}

export function isActiveStatus(status: LaneStatus): boolean {
  return status === "waiting" || status === "running" || status === "unread";
}

export function laneIdOfFolder(cwd: string, repository: Repository, snapshot: RadarSnapshot): string {
  const context = findLaneContext(snapshot, cwd);
  if (context && !context.lane.isMainWorktree) {
    return context.lane.id;
  }

  return context || isUnderLane(cwd, repository.path) ? mainLaneId : `worktree:${cwd}`;
}

export function laneIdOf(session: AgentSession, repository: Repository, snapshot: RadarSnapshot): string {
  return laneIdOfFolder(session.cwd, repository, snapshot);
}

export function laneNameOfFolder(cwd: string, repository: Repository, snapshot: RadarSnapshot | undefined): string {
  if (!snapshot) {
    return folderName(cwd);
  }

  const laneId = laneIdOfFolder(cwd, repository, snapshot);
  if (laneId === mainLaneId) {
    return mainLaneId;
  }

  return snapshot.lanes.find((candidate) => candidate.id === laneId)?.name ?? folderName(cwd);
}

export function isMainLane(laneId: string, snapshot: RadarSnapshot | undefined): boolean {
  return laneId === mainLaneId || Boolean(snapshot?.lanes.some((lane) => lane.isMainWorktree && lane.id === laneId));
}

function laneStatus(runs: AgentSession[], pending: ReadonlySet<string>): LaneStatus {
  if (runs.some((run) => run.deletionPending)) {
    return "deleting";
  }

  const open = runs.filter((run) => !run.archivedAt);
  if (open.some((run) => pending.has(run.id))) {
    return "waiting";
  }

  if (open.some(isRunningAgent)) {
    return "running";
  }

  if (open.some(hasUnreadResponse)) {
    return "unread";
  }

  return open.at(-1)?.status === "Failed" ? "failed" : "idle";
}

function byCreation(left: AgentSession, right: AgentSession): number {
  return left.createdAt.localeCompare(right.createdAt) || left.id.localeCompare(right.id);
}

function entry(
  repository: Repository,
  id: string,
  name: string,
  branch: string | null,
  radarLane: Lane | null,
  runs: AgentSession[],
  pending: ReadonlySet<string>
): LaneEntry {
  const sorted = [...runs].sort(byCreation);
  return {
    repositoryId: repository.id,
    repositoryName: repository.name,
    id,
    name,
    branch,
    isMain: id === mainLaneId,
    radarLane,
    runs: sorted,
    status: laneStatus(sorted, pending),
    archived: Boolean(radarLane?.archivedAt) || (sorted.length > 0 && sorted.every((run) => Boolean(run.archivedAt)))
  };
}

export function repositoryLanes(
  repository: Repository,
  snapshot: RadarSnapshot | undefined,
  sessions: AgentSession[],
  pending: ReadonlySet<string>
): RepositoryLanes {
  if (!snapshot) {
    return { repository, loading: true, lanes: [], mainLane: null };
  }

  const runsByLane = new Map<string, AgentSession[]>();
  for (const session of sessions) {
    const laneId = laneIdOf(session, repository, snapshot);
    runsByLane.set(laneId, [...(runsByLane.get(laneId) ?? []), session]);
  }

  const radarLanes = snapshot.lanes.filter((lane) => !lane.isMainWorktree);
  const known = new Set(radarLanes.map((lane) => lane.id));
  const mainRuns = runsByLane.get(mainLaneId) ?? [];
  const mainLane = entry(repository, mainLaneId, mainLaneId, repository.baseBranch, snapshot.lanes.find((lane) => lane.isMainWorktree) ?? null, mainRuns, pending);
  const main = mainRuns.length > 0 ? [mainLane] : [];
  const fromRadar = radarLanes.map((lane) => entry(repository, lane.id, lane.name, lane.branch, lane, runsByLane.get(lane.id) ?? [], pending));
  const gone = [...runsByLane.entries()]
    .filter(([id]) => id !== mainLaneId && !known.has(id))
    .map(([id, runs]) => entry(repository, id, folderName(id.slice("worktree:".length)), null, null, runs, pending))
    .sort((left, right) => left.name.localeCompare(right.name));

  return { repository, loading: false, lanes: [...main, ...fromRadar, ...gone], mainLane };
}

function holdsPath(repository: Repository, snapshot: RadarSnapshot | undefined, cwd: string): boolean {
  return isUnderLane(cwd, repository.path)
    || Boolean(snapshot?.lanes.some((lane) => lane.worktreePath && isUnderLane(cwd, lane.worktreePath)));
}

export function owningRepository(session: AgentSession, repositories: Repository[]): Repository | undefined {
  return session.repositoryId ? repositories.find((repository) => repository.id === session.repositoryId) : undefined;
}

export function folderRepository(
  cwd: string,
  repositories: Repository[],
  radar: Record<string, RadarSnapshot>
): Repository | undefined {
  return repositories
    .filter((repository) => holdsPath(repository, radar[repository.id], cwd))
    .sort((left, right) => right.path.length - left.path.length)[0];
}

export function allRepositoryLanes(
  repositories: Repository[],
  radar: Record<string, RadarSnapshot>,
  sessions: AgentSession[],
  pending: ReadonlySet<string>
): RepositoryLanes[] {
  const byRepository = new Map<string, AgentSession[]>();
  for (const session of sessions) {
    const owner = owningRepository(session, repositories);
    if (owner) {
      byRepository.set(owner.id, [...(byRepository.get(owner.id) ?? []), session]);
    }
  }

  return [...repositories]
    .sort((left, right) => left.name.localeCompare(right.name, undefined, { sensitivity: "base" }))
    .map((repository) => repositoryLanes(repository, radar[repository.id], byRepository.get(repository.id) ?? [], pending));
}

export function activeLanes(groups: RepositoryLanes[]): LaneEntry[] {
  return groups
    .flatMap((group) => group.lanes)
    .filter((lane) => !lane.archived && isActiveStatus(lane.status))
    .sort(
      (left, right) =>
        statusRank[left.status] - statusRank[right.status]
        || left.repositoryName.localeCompare(right.repositoryName)
        || left.name.localeCompare(right.name)
    );
}

export function laneBySession(groups: RepositoryLanes[]): Map<string, LaneEntry> {
  const lanes = new Map<string, LaneEntry>();
  for (const lane of groups.flatMap((group) => group.lanes)) {
    for (const run of lane.runs) {
      lanes.set(run.id, lane);
    }
  }

  return lanes;
}

export function laneTitle(lane: LaneEntry): string {
  return `${lane.repositoryName} / ${lane.name}`;
}

export function currentRun(lane: LaneEntry, pending: ReadonlySet<string>): AgentSession | undefined {
  const open = lane.runs.filter((run) => !run.archivedAt);
  return open.filter((run) => pending.has(run.id)).at(-1) ??open.at(-1) ?? lane.runs.at(-1);
}

export function changedFileCount(lane: LaneEntry): number {
  return lane.radarLane?.changedFiles.length ?? 0;
}

export function matchesLane(lane: LaneEntry, query: string): boolean {
  const needle = query.trim().toLowerCase();
  if (!needle) {
    return true;
  }

  return [lane.name, lane.branch ?? "", lane.repositoryName, ...lane.runs.map((run) => run.title ?? "")]
    .some((text) => text.toLowerCase().includes(needle));
}

export function findLane(group: RepositoryLanes | undefined, laneId: string, snapshot: RadarSnapshot | undefined): LaneEntry | undefined {
  if (!group) {
    return undefined;
  }

  return isMainLane(laneId, snapshot) ? (group.mainLane ?? undefined) : group.lanes.find((lane) => lane.id === laneId);
}

export function relocatedLane(group: RepositoryLanes | undefined, laneId: string): LaneEntry | undefined {
  if (!group || !laneId.startsWith("worktree:")) {
    return undefined;
  }

  const folder = laneId.slice("worktree:".length);
  return group.lanes.find((entry) => entry.id !== laneId && entry.radarLane?.worktreePath && isUnderLane(folder, entry.radarLane.worktreePath));
}

export function sessionLane(
  session: AgentSession,
  repositories: Repository[],
  radar: Record<string, RadarSnapshot>
): SessionLane {
  const repository = owningRepository(session, repositories);
  if (!repository) {
    const holder = folderRepository(session.cwd, repositories, radar);
    return holder ? { kind: "notImported", repositoryId: holder.id } : { kind: "unregistered" };
  }

  const snapshot = radar[repository.id];
  if (!snapshot) {
    return { kind: "loading" };
  }

  const laneId = laneIdOf(session, repository, snapshot);
  return { kind: "lane", repositoryId: repository.id, laneId, known: laneId === mainLaneId || snapshot.lanes.some((lane) => lane.id === laneId) };
}
