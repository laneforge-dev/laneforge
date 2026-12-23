import { toast } from "sonner";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import { archiveAgent, setEmptyLaneArchived, unarchiveAgent } from "../../state/actions";
import type { LaneEntry } from "./laneModel";
import { canToggleSessionArchive } from "./sessionArchive";

const laneArchiveUndoDuration = 8000;

export function canArchiveLane(lane: LaneEntry): boolean {
  return !lane.archived && !lane.isMain && lane.status !== "deleting" && (lane.runs.length === 0 || lane.runs.every(canToggleSessionArchive));
}

export function archiveBlockReason(lane: LaneEntry): string | null {
  if (canArchiveLane(lane) || lane.archived || lane.isMain || lane.status === "deleting") {
    return null;
  }

  const running = lane.runs.some((run) => run.status === "Running" || run.status === "Starting");
  return t(running ? "repositories.lane.archive.blockedRunning" : "repositories.lane.archive.blockedLive");
}

async function applyArchived(lane: LaneEntry, runIds: string[], archived: boolean): Promise<void> {
  if (lane.runs.length === 0) {
    await setEmptyLaneArchived(lane.repositoryId, lane.id, archived);
    return;
  }

  await Promise.all(runIds.map((id) => (archived ? archiveAgent(id) : unarchiveAgent(id))));
}

function failed(error: unknown): void {
  toast.error(error instanceof ApiError ? formatProblem(error) : t("repositories.tree.archiveFailed"));
}

async function restore(lane: LaneEntry, runIds: string[]): Promise<void> {
  try {
    await applyArchived(lane, runIds, false);
  } catch (error) {
    failed(error);
  }
}

export async function setLaneArchived(lane: LaneEntry, archived: boolean): Promise<void> {
  const runIds = lane.runs.filter((run) => Boolean(run.archivedAt) !== archived).map((run) => run.id);
  try {
    await applyArchived(lane, runIds, archived);
    if (archived) {
      toast.success(t("repositories.tree.archived", { lane: lane.name }), {
        id: `lane-archived-${lane.id}`,
        duration: laneArchiveUndoDuration,
        action: { label: t("tasks.toast.undo"), onClick: () => void restore(lane, runIds) }
      });
    }
  } catch (error) {
    failed(error);
  }
}
