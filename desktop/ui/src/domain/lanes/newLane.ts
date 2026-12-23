import { ApiError } from "../../api/apiError";
import { formatProblem, t } from "@/i18n";
import { laneRoute, parseRoute, type Route } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { refreshRadar, startAgent } from "../../state/actions";
import type { AgentEffort, AgentMode, AgentRunPurpose, AgentSession } from "../../api/types/agents";
import { laneArrival } from "./arrivingLanes";
import type { LaneEntry } from "./laneModel";
import type { DisplayText } from "../../api/types/common";
import { agentsStore, radarStore, uiStore, type NewLaneRequest } from "../../state/stores";
import { startTaskLane, tasksStore } from "../tasks/taskStore";

export const lanePrefix = "lf/";

export function takenBranches(repositoryId: string, extra: Iterable<string> = []): Set<string> {
  const lanes = radarStore.get()[repositoryId]?.lanes ?? [];
  return new Set([...lanes.flatMap((lane) => lane.branch ?? []), ...extra]);
}

export function routeRepositoryId(route: Route): string | null {
  switch (route.name) {
    case "repositories":
      return route.repositoryId;
    case "lane":
    case "revision":
      return route.repositoryId;
    case "session":
      return agentsStore.get()[route.id]?.repositoryId ?? null;
    default:
      return null;
  }
}

export function routeNewLaneRequest(route: Route): NewLaneRequest {
  if (route.name === "task") {
    const task = tasksStore.get().byId[route.taskId];
    return task ? { repositoryId: task.repositoryId, taskId: task.id } : { repositoryId: null };
  }

  return { repositoryId: routeRepositoryId(route) };
}

export function openNewLane(repositoryId?: string | null, taskId?: string): void {
  const target = repositoryId === undefined ? routeNewLaneRequest(parseRoute(window.location.hash)) : { repositoryId, ...(taskId && { taskId }) };
  uiStore.set((current) => ({ ...current, newLane: target }));
}

export function closeNewLane(): void {
  uiStore.set((current) => ({ ...current, newLane: null }));
}

export async function openLane(repositoryId: string, laneId: string): Promise<void> {
  await refreshRadar(repositoryId).catch(() => undefined);
  const arrival = laneArrival(repositoryId, laneId);
  navigate(laneRoute(repositoryId, laneId));
  await arrival;
}

export function canStartIn(lane: LaneEntry): boolean {
  return !lane.isMain && lane.radarLane?.kind === "Branch";
}

export async function startAgentInLane(
  laneId: string,
  prompt: string,
  options: { mode?: AgentMode; attachmentIds?: string[]; agentId?: string; model?: string; effort?: AgentEffort; purpose?: AgentRunPurpose } = {}
): Promise<AgentSession> {
  return startAgent({
    ...(options.agentId && { agentId: options.agentId }),
    laneId,
    prompt,
    ...(options.mode && { mode: options.mode }),
    ...(options.model && { model: options.model }),
    ...(options.effort && { effort: options.effort }),
    ...(options.purpose && { purpose: options.purpose }),
    ...(options.attachmentIds && options.attachmentIds.length > 0 && { attachmentIds: options.attachmentIds })
  });
}

export async function startTasksInLane(
  laneId: string,
  taskIds: readonly string[],
  instructions: string,
  options: { agentId: string; mode?: AgentMode; attachmentIds?: string[]; model?: string; effort?: AgentEffort }
): Promise<{ sessionId: string | null; error: DisplayText | null }> {
  const [first, ...additional] = taskIds;
  const response = await startTaskLane(first, {
    laneId,
    agent: options.agentId,
    ...(options.model && { model: options.model }),
    ...(options.effort && { effort: options.effort }),
    ...(options.mode && { permissionMode: options.mode }),
    ...(additional.length > 0 && { additionalTaskIds: additional }),
    ...(instructions && { instructions }),
    ...(options.attachmentIds && options.attachmentIds.length > 0 && { attachmentIds: options.attachmentIds })
  });
  return { sessionId: response.sessionId, error: response.sessionError };
}

export function startErrorMessage(error: unknown): string {
  if (error instanceof ApiError) {
    return formatProblem(error);
  }

  return t("repositories.startBox.hostDown");
}
