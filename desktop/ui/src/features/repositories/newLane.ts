import { ApiError } from "../../api/apiError";
import { laneRoute, parseRoute, type Route } from "../../router/route";
import { navigate } from "../../router/useRoute";
import { createLane, refreshRadar, startAgent } from "../../state/actions";
import type { AgentMode } from "../../api/types/agents";
import type { LaneEntry } from "./laneModel";
import { agentsStore, radarStore, uiStore } from "../../state/stores";
import { suggestLaneName } from "../agents/laneName";

export const lanePrefix = "lf/";

const maxNameLength = 64;
const startAttempts = 5;

export function laneNameOfBranch(branch: string | null): string | null {
  return branch?.startsWith(lanePrefix) ? branch.slice(lanePrefix.length) : null;
}

export function takenLaneNames(repositoryId: string): Set<string> {
  const lanes = radarStore.get()[repositoryId]?.lanes ?? [];
  return new Set(lanes.flatMap((lane) => laneNameOfBranch(lane.branch) ?? []));
}

export function uniqueLaneName(base: string, taken: ReadonlySet<string>): string {
  const root = base || "lane";
  if (!taken.has(root)) {
    return root;
  }

  for (let number = 2; ; number++) {
    const suffix = `-${number}`;
    const candidate = `${root.slice(0, maxNameLength - suffix.length).replace(/-+$/, "")}${suffix}`;
    if (!taken.has(candidate)) {
      return candidate;
    }
  }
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

export function openNewLane(repositoryId: string | null = routeRepositoryId(parseRoute(window.location.hash)), prompt?: string): void {
  uiStore.set((current) => ({ ...current, newLane: { repositoryId, ...(prompt && { prompt }) } }));
}

export function closeNewLane(): void {
  uiStore.set((current) => ({ ...current, newLane: null }));
}

export async function openLane(repositoryId: string, laneId: string): Promise<void> {
  await refreshRadar(repositoryId).catch(() => undefined);
  navigate(laneRoute(repositoryId, laneId));
}

export async function startLaneFromPrompt(repositoryId: string, prompt: string): Promise<string> {
  const taken = takenLaneNames(repositoryId);
  const base = suggestLaneName(prompt);
  for (let attempt = 1; ; attempt++) {
    const name = uniqueLaneName(base, taken);
    let laneId: string;
    try {
      laneId = (await createLane(repositoryId, { name })).id;
    } catch (error) {
      if (!(error instanceof ApiError && error.errorCode === "Lane.AlreadyExists") || attempt >= startAttempts) {
        throw error;
      }

      taken.add(name);
      continue;
    }

    await startAgent({ laneId, prompt });
    await openLane(repositoryId, laneId);
    return name;
  }
}

export function canStartIn(lane: LaneEntry): boolean {
  return !lane.isMain && lane.radarLane?.kind === "Branch";
}

export async function startAgentInLane(
  laneId: string,
  prompt: string,
  options: { mode?: AgentMode; attachmentIds?: string[] } = {}
): Promise<void> {
  await startAgent({
    laneId,
    prompt,
    ...(options.mode && { mode: options.mode }),
    ...(options.attachmentIds && options.attachmentIds.length > 0 && { attachmentIds: options.attachmentIds })
  });
}

export function startErrorMessage(error: unknown): string {
  if (error instanceof ApiError) {
    return error.message;
  }

  return "The agent could not be started. Check that the Laneforge host is running.";
}
