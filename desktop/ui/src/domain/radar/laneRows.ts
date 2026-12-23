import type { AgentRunPurpose, AgentSession } from "../../api/types/agents";
import type { DisplayText } from "../../api/types/common";
import type { PendingInput } from "../../api/types/pendingInputs";
import type { ChangedFile } from "../../api/types/radar";
import type { TaskContract } from "../../api/types/tasks";
import { runStatus } from "../lanes/laneModel";
import { taskKey } from "../tasks/taskLabels";
import { t } from "@/i18n";
import { baseConflictText, laneBaseConflict, type LaneBaseConflict } from "./baseConflicts";
import type { ConflictRisk, RadarLaneModel, RadarRepoModel } from "./workspaceRadar";

export const behindWarningThreshold = 5;

export type LaneRowStatus = "error" | "needsYou" | "working" | "conflict" | "failed" | "unread" | "done" | "merged" | "noAgent" | "main";

export type LaneRowAction = "respond" | "stop" | "resolve" | "start" | "updateWithAgent" | "ship";

export interface LanePartner {
  laneId: string;
  label: string;
  risk: ConflictRisk;
  files: string[];
}

export type LaneChanges =
  | { kind: "none" }
  | { kind: "lines"; additions: number; deletions: number; files: number }
  | { kind: "files"; files: number };

export interface LaneRow {
  id: string;
  label: string;
  model: RadarLaneModel;
  agent: AgentSession | null;
  pending: PendingInput | null;
  status: LaneRowStatus;
  stateText: string;
  error: DisplayText | null;
  agentLabel: string | null;
  taskKeys: string[];
  partners: LanePartner[];
  changes: LaneChanges;
  aheadBy: number;
  behindBy: number;
  behindWarning: boolean;
  merging: boolean;
  conflictCount: number;
  baseConflict: LaneBaseConflict | null;
  activeAt: string;
  primary: LaneRowAction | null;
}

export function laneChanges(files: ChangedFile[]): LaneChanges {
  if (files.length === 0) {
    return { kind: "none" };
  }

  if (files.some((file) => file.additions === undefined || file.deletions === undefined)) {
    return { kind: "files", files: files.length };
  }

  return {
    kind: "lines",
    additions: files.reduce((sum, file) => sum + (file.additions ?? 0), 0),
    deletions: files.reduce((sum, file) => sum + (file.deletions ?? 0), 0),
    files: files.length
  };
}

function lanePartners(repo: RadarRepoModel, laneId: string): LanePartner[] {
  const partners = new Map<string, LanePartner>();
  for (const group of repo.conflicts) {
    if (!group.lanes.some((lane) => lane.laneId === laneId)) {
      continue;
    }

    for (const other of group.lanes) {
      if (other.laneId === laneId) {
        continue;
      }

      const current = partners.get(other.laneId) ?? { laneId: other.laneId, label: other.label, risk: group.risk, files: [] };
      partners.set(other.laneId, {
        ...current,
        risk: current.risk === "high" || group.risk === "high" ? "high" : "low",
        files: [...new Set([...current.files, ...group.paths])]
      });
    }
  }

  return [...partners.values()].sort(
    (left, right) =>
      Number(right.risk === "high") - Number(left.risk === "high") || right.files.length - left.files.length || left.label.localeCompare(right.label)
  );
}

function purposeText(purpose: AgentRunPurpose | null | undefined, baseBranch: string, conflictCount: number): string {
  switch (purpose) {
    case "UpdateFromBase":
      return t("radar.lanes.state.updating", { base: baseBranch });
    case "ResolveConflicts":
      return t("radar.lanes.state.resolving", { count: conflictCount });
    case "CheckOverlaps":
      return t("radar.lanes.state.checking");
    default:
      return t("radar.lanes.state.working");
  }
}

function rowStatus(model: RadarLaneModel, pending: PendingInput | null, error: DisplayText | null, conflicted: boolean): LaneRowStatus {
  if (error) {
    return "error";
  }

  if (model.isMain) {
    return "main";
  }

  const run = model.agent ? runStatus(model.agent, pending !== null) : null;
  if (run === "waiting") {
    return "needsYou";
  }

  if (run === "running") {
    return "working";
  }

  if (conflicted) {
    return "conflict";
  }

  if (model.lane.mergedAt && model.lane.aheadBy === 0 && !model.lane.hasUncommittedChanges) {
    return "merged";
  }

  if (!model.agent) {
    return "noAgent";
  }

  return run === "failed" || run === "unread" ? run : "done";
}

function stateText(
  status: LaneRowStatus,
  row: { agent: AgentSession | null; baseBranch: string; conflictCount: number; baseConflict: LaneBaseConflict | null }
): string {
  switch (status) {
    case "needsYou":
      return t("radar.lanes.state.needsYou");
    case "working":
      return purposeText(row.agent?.runPurpose, row.baseBranch, row.conflictCount);
    case "conflict":
      return row.baseConflict ? baseConflictText(row.baseConflict) : t("radar.lanes.state.conflict", { count: row.conflictCount });
    case "failed":
      return t("radar.lanes.state.failed");
    case "unread":
      return t("radar.lanes.state.unread");
    case "done":
      return t("radar.lanes.state.done");
    case "merged":
      return t("radar.lanes.state.merged", { base: row.baseBranch });
    case "noAgent":
      return t("radar.lanes.state.noAgent");
    case "main":
      return t("radar.lanes.state.main");
    case "error":
      return "";
  }
}

export function primaryAction(row: Pick<LaneRow, "status" | "behindBy" | "changes" | "aheadBy">): LaneRowAction | null {
  switch (row.status) {
    case "needsYou":
      return "respond";
    case "working":
      return "stop";
    case "conflict":
      return "resolve";
    case "noAgent":
      return "start";
    case "unread":
    case "done":
    case "failed":
      if (row.behindBy > 0) {
        return "updateWithAgent";
      }
      return row.changes.kind !== "none" || row.aheadBy > 0 ? "ship" : null;
    default:
      return null;
  }
}

export function buildLaneRows(
  repo: RadarRepoModel,
  pending: Map<string, PendingInput>,
  errors: Map<string, DisplayText>,
  tasks: TaskContract[],
  agentLabel: (agentId: string) => string
): LaneRow[] {
  return repo.lanes.filter((model) => !model.isMain || model.fileCount > 0).map((model) => buildLaneRow(repo, model, pending, errors, tasks, agentLabel));
}

export function buildLaneRow(
  repo: RadarRepoModel,
  model: RadarLaneModel,
  pending: Map<string, PendingInput>,
  errors: Map<string, DisplayText>,
  tasks: TaskContract[],
  agentLabel: (agentId: string) => string
): LaneRow {
  const lane = model.lane;
  const agent = model.agent;
  const waiting = agent ? (pending.get(agent.id) ?? null) : null;
  const error = errors.get(model.id) ?? null;
  const merging = (lane.operation ?? "None") !== "None";
  const conflictCount = lane.conflictCount ?? 0;
  const baseConflict = merging ? null : laneBaseConflict(lane);
  const status = rowStatus(model, waiting, error, merging || baseConflict !== null);
  const changes = laneChanges(lane.changedFiles);
  const row = {
    status,
    behindBy: lane.behindBy,
    aheadBy: lane.aheadBy,
    changes
  };
  return {
    id: model.id,
    label: model.label,
    model,
    agent,
    pending: waiting,
    status,
    stateText: stateText(status, { agent, baseBranch: lane.baseBranch, conflictCount: conflictCount || (baseConflict?.files.length ?? 0), baseConflict }),
    error,
    agentLabel: agent ? agentLabel(agent.agentId) : null,
    taskKeys: tasks
      .filter((task) => task.repositoryId === repo.repository.id && !task.deletedAt && task.laneIds.includes(model.id))
      .map((task) => taskKey(task)),
    partners: lanePartners(repo, model.id),
    changes,
    aheadBy: lane.aheadBy,
    behindBy: lane.behindBy,
    behindWarning: lane.behindBy >= behindWarningThreshold,
    merging,
    conflictCount,
    baseConflict,
    activeAt: agent?.updatedAt ?? lane.createdAt,
    primary: primaryAction(row)
  };
}

interface RepoOverlapSummary {
  lanes: number;
  files: number;
}

export function repoOverlapSummary(repo: RadarRepoModel): RepoOverlapSummary | null {
  const lanes = new Set<string>();
  const files = new Set<string>();
  for (const group of repo.conflicts) {
    group.lanes.forEach((lane) => lanes.add(lane.laneId));
    group.paths.forEach((path) => files.add(path));
  }

  return files.size === 0 ? null : { lanes: lanes.size, files: files.size };
}
