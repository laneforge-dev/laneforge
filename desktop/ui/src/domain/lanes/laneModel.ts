import type { AgentSession } from "../../api/types/agents";
import type { Lane, RadarSnapshot } from "../../api/types/radar";
import type { Repository } from "../../api/types/repositories";
import { isRunningAgent } from "./recentAgents";
import { folderName } from "../../lib/format";
import type { SessionTone } from "./sessionState";
import { findLaneContext, isUnderLane } from "../timeline/laneFiles";
import { hasUnreadResponse } from "../pendingInputs/unreadResponses";
import { t, type MessageKey } from "@/i18n";
import { hiddenLanesStore } from "./hiddenLanes";
import { repositoryLaneKey } from "./laneKeySet";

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

type SessionLane =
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

const statusLabels: Record<LaneStatus, MessageKey> = {
  deleting: "home.status.deleting",
  waiting: "home.status.waiting",
  running: "home.status.running",
  unread: "home.status.unread",
  failed: "home.status.failed",
  idle: "home.status.idle"
};

export function laneTone(status: LaneStatus): SessionTone {
  return statusTones[status];
}

export function laneStatusLabel(status: LaneStatus): string {
  return t(statusLabels[status]);
}

function isActiveStatus(status: LaneStatus): boolean {
  return status === "waiting" || status === "running" || status === "unread";
}

export const mainLaneName = "main";

export function isMainLane(laneId: string, repository: Repository | undefined): boolean {
  return repository?.mainLaneId === laneId;
}

export function laneNameOfFolder(cwd: string, repository: Repository, snapshot: RadarSnapshot | undefined): string {
  const context = snapshot ? findLaneContext(snapshot, cwd) : null;
  if (context) {
    return context.lane.kind === "Main" ? mainLaneName : context.lane.name;
  }

  return isUnderLane(cwd, repository.path) ? mainLaneName : folderName(cwd);
}

export function runStatus(run: AgentSession, waiting: boolean): LaneStatus {
  if (run.deletionPending) {
    return "deleting";
  }

  if (waiting) {
    return "waiting";
  }

  if (isRunningAgent(run)) {
    return "running";
  }

  if (run.status === "Failed") {
    return "failed";
  }

  return hasUnreadResponse(run) ? "unread" : "idle";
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

  if (open.at(-1)?.status === "Failed") {
    return "failed";
  }

  return open.some(hasUnreadResponse) ? "unread" : "idle";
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
    isMain: id === repository.mainLaneId,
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
    runsByLane.set(session.laneId, [...(runsByLane.get(session.laneId) ?? []), session]);
  }

  const mainLaneId = repository.mainLaneId;
  const radarLanes = snapshot.lanes.filter((lane) => lane.id !== mainLaneId && lane.kind !== "Main");
  const known = new Set(radarLanes.map((lane) => lane.id));
  const mainRuns = runsByLane.get(mainLaneId) ?? [];
  const mainLane = entry(repository, mainLaneId, mainLaneName, repository.baseBranch, snapshot.lanes.find((lane) => lane.id === mainLaneId) ?? null, mainRuns, pending);
  const main = mainRuns.length > 0 ? [mainLane] : [];
  const fromRadar = radarLanes.map((lane) => entry(repository, lane.id, lane.name, lane.branch, lane, runsByLane.get(lane.id) ?? [], pending));
  const gone = [...runsByLane.entries()]
    .filter(([id]) => id !== mainLaneId && !known.has(id))
    .map(([id, runs]) => entry(repository, id, folderName(runs[0].cwd), null, null, runs, pending))
    .sort((left, right) => left.name.localeCompare(right.name));

  return { repository, loading: false, lanes: [...main, ...fromRadar, ...gone], mainLane };
}

function holdsPath(repository: Repository, snapshot: RadarSnapshot | undefined, cwd: string): boolean {
  return isUnderLane(cwd, repository.path)
    || Boolean(snapshot?.lanes.some((lane) => lane.worktreePath && isUnderLane(cwd, lane.worktreePath)));
}

function owningRepository(session: AgentSession, repositories: Repository[]): Repository | undefined {
  return session.repositoryId ? repositories.find((repository) => repository.id === session.repositoryId) : undefined;
}

function folderRepository(
  cwd: string,
  repositories: Repository[],
  radar: Record<string, RadarSnapshot>
): Repository | undefined {
  return repositories
    .filter((repository) => holdsPath(repository, radar[repository.id], cwd))
    .sort((left, right) => right.path.length - left.path.length)[0];
}

function withoutHidden(group: RepositoryLanes, hidden: ReadonlySet<string>): RepositoryLanes {
  if (hidden.size === 0) {
    return group;
  }

  return { ...group, lanes: group.lanes.filter((lane) => !hidden.has(repositoryLaneKey(lane.repositoryId, lane.id))) };
}

export function allRepositoryLanes(
  repositories: Repository[],
  radar: Record<string, RadarSnapshot>,
  sessions: AgentSession[],
  pending: ReadonlySet<string>,
  hidden: ReadonlySet<string> = hiddenLanesStore.get()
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
    .map((repository) => repositoryLanes(repository, radar[repository.id], byRepository.get(repository.id) ?? [], pending))
    .map((group) => withoutHidden(group, hidden));
}

function isSettledStatus(status: LaneStatus): boolean {
  return status === "idle" || status === "failed";
}

function listedAsUnread(lane: LaneEntry, held: ReadonlySet<string>): boolean {
  return isSettledStatus(lane.status) && lane.runs.some((run) => held.has(run.id) || (!run.archivedAt && hasUnreadResponse(run)));
}

function activeRank(lane: LaneEntry): number {
  return statusRank[isSettledStatus(lane.status) ? "unread" : lane.status];
}

export function activeLanes(groups: RepositoryLanes[], held: ReadonlySet<string>): LaneEntry[] {
  return groups
    .flatMap((group) => group.lanes)
    .filter((lane) => !lane.archived && (isActiveStatus(lane.status) || listedAsUnread(lane, held)))
    .sort(
      (left, right) =>
        activeRank(left) - activeRank(right)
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

export function currentRun(lane: LaneEntry, pending: ReadonlySet<string>): AgentSession | undefined {
  const open = lane.runs.filter((run) => !run.archivedAt);
  return open.filter((run) => pending.has(run.id)).at(-1) ??open.at(-1) ?? lane.runs.at(-1);
}

export function matchesLane(lane: LaneEntry, query: string): boolean {
  const needle = query.trim().toLowerCase();
  if (!needle) {
    return true;
  }

  return [lane.name, lane.branch ?? "", lane.repositoryName, ...lane.runs.map((run) => run.title ?? "")]
    .some((text) => text.toLowerCase().includes(needle));
}

export function findLane(group: RepositoryLanes | undefined, laneId: string): LaneEntry | undefined {
  if (!group) {
    return undefined;
  }

  return isMainLane(laneId, group.repository) ? (group.mainLane ?? undefined) : group.lanes.find((lane) => lane.id === laneId);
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

  const laneId = session.laneId;
  return { kind: "lane", repositoryId: repository.id, laneId, known: isMainLane(laneId, repository) || snapshot.lanes.some((lane) => lane.id === laneId) };
}
