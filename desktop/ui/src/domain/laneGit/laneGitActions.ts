import { toast } from "sonner";
import { displayTextToString, formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import type { AgentRunPurpose } from "../../api/types/agents";
import type { LaneGitResult } from "../../api/types/laneGit";
import { catalogAgents } from "../agentCatalog/agentCatalogStore";
import { choiceRequest, initialChoice } from "../agentModels/agentModels";
import { refreshRadar, sendPrompt } from "../../state/actions";
import { requireClient, settingsStore } from "../../state/stores";
import type { LaneEntry } from "../lanes/laneModel";
import { canStartIn, startAgentInLane } from "../lanes/newLane";
import { refreshLaneGit } from "./laneGitStore";

export interface LaneGitFailure {
  title: string;
  output: string;
}

export interface LaneConflict {
  title: string;
  files: string[];
  resolvePrompt: string | null;
}

interface LaneGitHandlers {
  onFailure: (failure: LaneGitFailure) => void;
  onConflict: (conflict: LaneConflict) => void;
}

export function errorMessage(error: unknown, fallback: string): string {
  return error instanceof ApiError ? formatProblem(error) : fallback;
}

export async function afterLaneGit(repositoryId: string, laneId: string): Promise<void> {
  await Promise.all([refreshLaneGit(repositoryId, laneId), refreshRadar(repositoryId).catch(() => undefined)]);
}

export async function runLaneGit(
  repositoryId: string,
  laneId: string,
  labels: { title: string; success: string },
  operation: () => Promise<LaneGitResult>,
  handlers: LaneGitHandlers
): Promise<LaneGitResult | null> {
  try {
    const result = await operation();
    await afterLaneGit(repositoryId, laneId);
    if (result.outcome === "Succeeded") {
      toast.success(labels.success);
    } else if (result.outcome === "Conflict") {
      handlers.onConflict({
        title: labels.title,
        files: result.conflictedFiles,
        resolvePrompt: result.resolvePrompt
      });
    } else {
      handlers.onFailure({ title: labels.title, output: displayTextToString(result.output) });
    }

    return result;
  } catch (error) {
    toast.error(errorMessage(error, t("repositories.git.actionFailed", { action: labels.title })));
    return null;
  }
}

export function resolvePrompt(baseBranch: string, files: string[], action: string): string {
  const list = files.map((file) => `- ${file}`).join("\n");
  return t("repositories.lane.git.resolvePrompt", { action, base: baseBranch, files: list });
}

export async function askLaneAgent(lane: LaneEntry, prompt: string, purpose?: AgentRunPurpose): Promise<void> {
  const latest = lane.runs.at(-1);
  if (latest && latest.kind === "Managed") {
    await sendPrompt(latest.id, prompt, [], purpose);
    return;
  }

  if (!canStartIn(lane)) {
    throw new Error(t("repositories.lane.onlyCreated"));
  }

  const choice = initialChoice(catalogAgents(), settingsStore.get());
  await startAgentInLane(lane.id, prompt, {
    ...(choice.agentId && { agentId: choice.agentId, ...choiceRequest(choice) }),
    ...(purpose && { purpose })
  });
}

export function askAgentToResolve(lane: LaneEntry, prompt: string): Promise<void> {
  return askLaneAgent(lane, prompt, "ResolveConflicts");
}

export async function openInEditor(repositoryId: string, laneId: string, path?: string): Promise<void> {
  try {
    await requireClient().openLaneInEditor(repositoryId, laneId, path);
  } catch (error) {
    toast.error(errorMessage(error, t("repositories.lane.git.editorFailed")));
  }
}
