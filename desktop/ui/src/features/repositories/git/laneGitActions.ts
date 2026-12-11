import { toast } from "sonner";
import { ApiError } from "../../../api/apiError";
import type { LaneGitResult } from "../../../api/types/laneGit";
import { refreshRadar, sendPrompt } from "../../../state/actions";
import { requireClient } from "../../../state/stores";
import type { LaneEntry } from "../laneModel";
import { laneNameOfBranch, startAgentInLane } from "../newLane";
import { refreshLaneGit } from "./laneGitStore";

export interface LaneGitFailure {
  title: string;
  output: string;
}

export interface LaneConflict {
  title: string;
  files: string[];
  retry: (keepConflicts: boolean) => Promise<LaneGitResult>;
}

export interface LaneGitHandlers {
  onFailure: (failure: LaneGitFailure) => void;
  onConflict: (conflict: LaneConflict) => void;
}

export function errorMessage(error: unknown, fallback: string): string {
  return error instanceof ApiError || error instanceof Error ? error.message : fallback;
}

export async function afterLaneGit(repositoryId: string, laneId: string): Promise<void> {
  await Promise.all([refreshLaneGit(repositoryId, laneId), refreshRadar(repositoryId).catch(() => undefined)]);
}

export async function runLaneGit(
  repositoryId: string,
  laneId: string,
  labels: { title: string; success: string },
  operation: (keepConflicts: boolean) => Promise<LaneGitResult>,
  handlers: LaneGitHandlers
): Promise<LaneGitResult | null> {
  try {
    const result = await operation(false);
    await afterLaneGit(repositoryId, laneId);
    if (result.outcome === "Succeeded") {
      toast.success(labels.success);
    } else if (result.outcome === "Conflict") {
      handlers.onConflict({
        title: labels.title,
        files: result.conflictedFiles,
        retry: async (keepConflicts) => {
          const retried = await operation(keepConflicts);
          await afterLaneGit(repositoryId, laneId);
          return retried;
        }
      });
    } else {
      handlers.onFailure({ title: labels.title, output: result.output });
    }

    return result;
  } catch (error) {
    toast.error(errorMessage(error, `${labels.title} failed.`));
    return null;
  }
}

export function resolvePrompt(baseBranch: string, files: string[], action: string): string {
  const list = files.map((file) => `- ${file}`).join("\n");
  return [
    `${action} hit merge conflicts. Merge \`${baseBranch}\` into this lane's branch with git, resolve the conflicts, keep both sides' intent, and commit the merge.`,
    "",
    "Conflicting files:",
    list,
    "",
    "Run the project's checks afterwards."
  ].join("\n");
}

export async function askAgentToResolve(lane: LaneEntry, prompt: string): Promise<void> {
  const latest = lane.runs.at(-1);
  if (latest && latest.kind === "Managed") {
    await sendPrompt(latest.id, prompt);
    return;
  }

  const name = laneNameOfBranch(lane.branch);
  if (!name) {
    throw new Error("Laneforge starts agents only in lanes it created.");
  }

  await startAgentInLane(lane.repositoryId, name, prompt);
}

export async function openInEditor(repositoryId: string, laneId: string, path?: string): Promise<void> {
  try {
    await requireClient().openLaneInEditor(repositoryId, laneId, path);
  } catch (error) {
    toast.error(errorMessage(error, "The editor could not be opened."));
  }
}
