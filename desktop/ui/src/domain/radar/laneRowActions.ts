import { toast } from "sonner";
import { t } from "@/i18n";
import type { AgentRunPurpose } from "../../api/types/agents";
import type { LaneEntry } from "../lanes/laneModel";
import { canStartIn } from "../lanes/newLane";
import type { LaneRow } from "./laneRows";
import { copyText } from "../../lib/clipboard";
import { navigate } from "../../router/useRoute";
import { stopAgent } from "../../state/actions";
import { requireClient } from "../../state/stores";
import { askLaneAgent, errorMessage, openInEditor } from "../laneGit/laneGitActions";
import { openResolveRequest } from "../laneGit/resolveRequest";
import { baseConflictPrompt } from "./baseConflicts";
import { checkOverlapsPrompt, resolveConflictsPrompt, updateFromBasePrompt } from "./laneAgentPrompts";

export function openLaneChat(repositoryId: string, row: LaneRow): void {
  navigate({ name: "lane", view: "chat", repositoryId, laneId: row.id, path: null, ...(row.pending && row.agent && { run: row.agent.id }) });
}

export function openLaneDiff(repositoryId: string, row: LaneRow): void {
  navigate({ name: "lane", view: "diff", repositoryId, laneId: row.id, path: null });
}

export function openLaneInEditor(repositoryId: string, row: LaneRow): Promise<void> {
  return openInEditor(repositoryId, row.id);
}

export async function copyBranchName(branch: string | null): Promise<void> {
  if (!branch) {
    return;
  }

  if (await copyText(branch)) {
    toast.success(t("radar.lanes.branchCopied", { branch }));
  } else {
    toast.error(t("radar.lanes.copyBranchFailed"));
  }
}

export async function copyLanePath(path: string | null): Promise<void> {
  if (!path) {
    return;
  }

  if (await copyText(path)) {
    toast.success(t("radar.lanes.copied"));
  } else {
    toast.error(t("radar.lanes.copyFailed"));
  }
}

export function canAskAgent(entry: LaneEntry | undefined): entry is LaneEntry {
  return Boolean(entry && (canStartIn(entry) || entry.runs.at(-1)?.kind === "Managed"));
}

async function ask(entry: LaneEntry, prompt: () => Promise<string>, purpose: AgentRunPurpose): Promise<void> {
  try {
    await askLaneAgent(entry, await prompt(), purpose);
  } catch (error) {
    toast.error(errorMessage(error, t("radar.lanes.askFailed")));
  }
}

function startResolving(repositoryId: string, row: LaneRow, entry: LaneEntry): Promise<void> {
  return ask(
    entry,
    async () => {
      if (!row.merging && row.baseConflict) {
        return baseConflictPrompt(row.baseConflict);
      }
      const status = await requireClient().getLaneGitStatus(repositoryId, row.id);
      return resolveConflictsPrompt(status.baseBranch, status.conflictedFiles);
    },
    "ResolveConflicts"
  );
}

export function resolveWithAgent(repositoryId: string, row: LaneRow, entry: LaneEntry): void {
  openResolveRequest({
    lane: entry,
    baseBranch: row.model.lane.baseBranch,
    fileCount: row.merging ? null : (row.baseConflict?.files.length ?? null),
    start: () => startResolving(repositoryId, row, entry)
  });
}

export function updateWithAgent(row: LaneRow, entry: LaneEntry): Promise<void> {
  return ask(entry, async () => updateFromBasePrompt(row.model.lane.baseBranch), "UpdateFromBase");
}

export function checkOverlapsWithAgent(row: LaneRow, entry: LaneEntry): Promise<void> {
  return ask(entry, async () => checkOverlapsPrompt(row.partners), "CheckOverlaps");
}

export async function stopLaneAgent(row: LaneRow): Promise<void> {
  if (!row.agent) {
    return;
  }

  try {
    await stopAgent(row.agent.id);
  } catch (error) {
    toast.error(errorMessage(error, t("radar.lanes.stopFailed")));
  }
}
