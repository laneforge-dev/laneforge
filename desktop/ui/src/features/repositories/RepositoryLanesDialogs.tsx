import { useEffect, useState } from "react";
import { Checkbox } from "@/components/ui/checkbox";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { isRunningAgent } from "../../domain/lanes/recentAgents";
import { useRetainedValue } from "../../lib/useRetainedValue";
import { archiveAgent, deleteLane, setEmptyLaneArchived } from "../../state/actions";
import { runBusyTask } from "../../state/busyTask";
import { canToggleSessionArchive } from "../../domain/lanes/sessionArchive";
import type { LaneEntry, RepositoryLanes } from "../../domain/lanes/laneModel";
import { ApiError } from "../../api/apiError";
import { InlineCode } from "../../components/Code";
import { formatProblem, t } from "@/i18n";

const laneBranchPrefix = "lf/";

export type RepositoryLanesAction = { kind: "archive" | "delete"; group: RepositoryLanes };

interface RepositoryLanesDialogProps {
  action: RepositoryLanesAction | null;
  onClose: () => void;
}

interface LaneFailure {
  lane: LaneEntry;
  message: string;
}

export function archivableLanes(group: RepositoryLanes): LaneEntry[] {
  return group.lanes.filter((lane) => !lane.archived && !lane.isMain && (lane.runs.length === 0 || lane.runs.every(canToggleSessionArchive)));
}

function lanesKeptFromArchive(group: RepositoryLanes): LaneEntry[] {
  const archivable = new Set(archivableLanes(group).map((lane) => lane.id));
  return group.lanes.filter((lane) => !lane.archived && !lane.isMain && !archivable.has(lane.id));
}

export function deletableLanes(group: RepositoryLanes): LaneEntry[] {
  return group.lanes.filter((lane) => lane.status !== "deleting" && !lane.isMain);
}

async function settle(lanes: LaneEntry[], work: (lane: LaneEntry) => Promise<unknown>): Promise<LaneFailure[]> {
  const results = await Promise.allSettled(lanes.map(work));
  return results.flatMap((result, index) =>
    result.status === "rejected"
      ? [{ lane: lanes[index], message: failureMessage(result.reason) }]
      : []
  );
}

function failureMessage(reason: unknown): string {
  if (reason instanceof ApiError) {
    return formatProblem(reason);
  }

  return reason instanceof Error ? reason.message : t("repositories.laneDialogs.unknownError");
}

function report(kind: RepositoryLanesAction["kind"], total: number, failures: LaneFailure[]): void {
  if (failures.length === 0) {
    return;
  }

  const partial = kind === "delete" ? "repositories.laneDialogs.deletedPartial" : "repositories.laneDialogs.archivedPartial";
  toast.error(t(partial, { done: total - failures.length, count: total }), {
    description: failures
      .map((failure) => t("repositories.laneDialogs.failure", { lane: failure.lane.name, message: failure.message }))
      .join("\n")
  });
}

export function RepositoryLanesDialog({ action: openAction, onClose }: RepositoryLanesDialogProps) {
  const action = useRetainedValue(openAction);
  const [removeWorktrees, setRemoveWorktrees] = useState(true);
  const [removeAgentFiles, setRemoveAgentFiles] = useState(false);

  useEffect(() => {
    if (openAction) {
      setRemoveWorktrees(true);
      setRemoveAgentFiles(false);
    }
  }, [openAction]);

  const deleting = action?.kind === "delete";
  const lanes = action ? (deleting ? deletableLanes(action.group) : archivableLanes(action.group)) : [];
  const name = action?.group.repository.name ?? "";
  const running = lanes.filter((lane) => lane.runs.some(isRunningAgent)).length;
  const worktrees = lanes.filter((lane) => !lane.isMain && lane.radarLane).length;
  const count = lanes.length;
  const kept = action && !deleting ? lanesKeptFromArchive(action.group) : [];

  const confirm = async () => {
    if (!action || lanes.length === 0) {
      return;
    }

    onClose();
    if (!deleting) {
      const failures = await runBusyTask({ title: t("repositories.laneDialogs.archiving", { count }), body: name }, () =>
        settle(lanes, (lane) =>
          lane.runs.length === 0
            ? setEmptyLaneArchived(lane.repositoryId, lane.id, true)
            : Promise.all(lane.runs.filter((run) => !run.archivedAt).map((run) => archiveAgent(run.id)))
        )
      );
      report("archive", lanes.length, failures);
      return;
    }

    const failures = await runBusyTask(
      {
        title: t("repositories.laneDialogs.deleting", { count }),
        body: t(removeWorktrees ? "repositories.laneDialogs.deletingWorktrees" : "repositories.laneDialogs.deletingChats")
      },
      () =>
        settle(lanes, (lane) =>
          deleteLane(action.group.repository.id, lane.id, {
            mode: "WhenIdle",
            removeWorktree: removeWorktrees && lane.radarLane !== null,
            removeAgentFiles
          })
        )
    );
    report("delete", lanes.length, failures);
  };

  return (
    <Dialog open={openAction !== null} onOpenChange={(next) => !next && onClose()}>
      <DialogContent role="alertdialog" showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>{t(deleting ? "repositories.laneDialogs.deleteTitle" : "repositories.laneDialogs.archiveTitle", { count, repository: name })}</DialogTitle>
          <DialogDescription className="mt-1">
            {t(deleting ? "repositories.laneDialogs.deleteDescription" : "repositories.laneDialogs.archiveDescription")}
          </DialogDescription>
          {kept.length > 0 && (
            <p className="mt-2 text-muted-foreground">
              {t("repositories.laneDialogs.archiveSkipped", { count: kept.length, lanes: kept.map((lane) => lane.name).join(", ") })}
            </p>
          )}
        </DialogHeader>
        {deleting && lanes.length > 0 && (
          <div className="grid gap-3 rounded-lg bg-raised/60 p-3.5 text-sm">
            {worktrees > 0 && (
              <label className="flex items-start gap-2">
                <Checkbox
                  checked={removeWorktrees}
                  onCheckedChange={(checked) => setRemoveWorktrees(checked === true)}
                  className="mt-0.5"
                />
                <span>
                  {t("repositories.laneDialogs.alsoDeleteWorktrees", { count: worktrees })} <InlineCode>{laneBranchPrefix}</InlineCode>{" "}
                  {t("repositories.laneDialogs.branches")}
                  <small className="block text-muted-foreground">{t("repositories.laneDialogs.worktreesHint")}</small>
                </span>
              </label>
            )}
            <label className="flex items-start gap-2">
              <Checkbox
                checked={removeAgentFiles}
                onCheckedChange={(checked) => setRemoveAgentFiles(checked === true)}
                className="mt-0.5"
              />
              <span>
                {t("repositories.laneDialogs.alsoDeleteAgentFiles")}
                <small className="block text-muted-foreground">{t("repositories.laneDialogs.agentFilesHint")}</small>
              </span>
            </label>
            {running > 0 && (
              <p className="text-muted-foreground">
                {t("repositories.laneDialogs.running", { count: running })}
              </p>
            )}
          </div>
        )}
        <DialogFooter>
          <Button variant="ghost" onClick={onClose} autoFocus>
            {t("common.cancel")}
          </Button>
          <Button variant={deleting ? "destructive" : "default"} disabled={lanes.length === 0} onClick={() => void confirm()}>
            {t(deleting ? "repositories.laneDialogs.delete" : "repositories.laneDialogs.archive", { count })}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
