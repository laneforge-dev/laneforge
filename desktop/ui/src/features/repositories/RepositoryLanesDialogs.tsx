import { useEffect, useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { isRunningAgent } from "../../components/recentAgents";
import { useRetainedValue } from "../../lib/useRetainedValue";
import { archiveAgent, deleteLane, setEmptyLaneArchived } from "../../state/actions";
import { runBusyTask } from "../../state/busyTask";
import { canToggleSessionArchive } from "../agents/sessionArchive";
import type { LaneEntry, RepositoryLanes } from "./laneModel";

export type RepositoryLanesAction = { kind: "archive" | "delete"; group: RepositoryLanes };

interface RepositoryLanesDialogProps {
  action: RepositoryLanesAction | null;
  onClose: () => void;
}

interface LaneFailure {
  lane: LaneEntry;
  message: string;
}

function plural(count: number, one: string, many: string): string {
  return `${count} ${count === 1 ? one : many}`;
}

export function archivableLanes(group: RepositoryLanes): LaneEntry[] {
  return group.lanes.filter((lane) => !lane.archived && !lane.isMain && (lane.runs.length === 0 || lane.runs.every(canToggleSessionArchive)));
}

export function deletableLanes(group: RepositoryLanes): LaneEntry[] {
  return group.lanes.filter((lane) => lane.status !== "deleting" && (!lane.isMain || lane.runs.length > 0));
}

async function settle(lanes: LaneEntry[], work: (lane: LaneEntry) => Promise<unknown>): Promise<LaneFailure[]> {
  const results = await Promise.allSettled(lanes.map(work));
  return results.flatMap((result, index) =>
    result.status === "rejected"
      ? [{ lane: lanes[index], message: result.reason instanceof Error ? result.reason.message : "Unknown error" }]
      : []
  );
}

function report(verb: string, total: number, failures: LaneFailure[]): void {
  if (failures.length === 0) {
    toast.success(`${verb} ${plural(total, "lane", "lanes")}`);
    return;
  }

  toast.error(`${verb} ${total - failures.length} of ${plural(total, "lane", "lanes")}`, {
    description: failures.map((failure) => `${failure.lane.name}: ${failure.message}`).join("\n")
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
  const count = plural(lanes.length, "lane", "lanes");

  const confirm = async () => {
    if (!action || lanes.length === 0) {
      return;
    }

    onClose();
    if (!deleting) {
      const failures = await runBusyTask({ title: `Archiving ${count}…`, body: name }, () =>
        settle(lanes, (lane) =>
          lane.runs.length === 0
            ? setEmptyLaneArchived(lane.repositoryId, lane.id, true)
            : Promise.all(lane.runs.filter((run) => !run.archivedAt).map((run) => archiveAgent(run.id)))
        )
      );
      report("Archived", lanes.length, failures);
      return;
    }

    const failures = await runBusyTask(
      { title: `Deleting ${count}…`, body: removeWorktrees ? "Deleting their chats, worktrees and branches." : "Deleting their chats." },
      () =>
        settle(lanes, (lane) =>
          deleteLane(action.group.repository.id, lane.id, {
            removeWorktree: removeWorktrees && !lane.isMain && lane.radarLane !== null,
            removeAgentFiles,
            whenFinished: true
          })
        )
    );
    report("Deleted", lanes.length, failures);
  };

  return (
    <Dialog open={openAction !== null} onOpenChange={(next) => !next && onClose()}>
      <DialogContent role="alertdialog" showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>{deleting ? `Delete all ${count} in ${name}?` : `Archive all ${count} in ${name}?`}</DialogTitle>
          <DialogDescription className="mt-1">
            {deleting
              ? "Their chats are deleted from Laneforge, and their Claude Code and Codex transcripts are deleted from disk. This cannot be undone."
              : "Their chats move to the archive. You can restore them with Show archived."}
          </DialogDescription>
        </DialogHeader>
        {deleting && lanes.length > 0 && (
          <div className="grid gap-3 rounded-[var(--r-md)] border border-line bg-raised p-4 text-sm">
            {worktrees > 0 && (
              <label className="flex items-start gap-2">
                <input
                  type="checkbox"
                  checked={removeWorktrees}
                  onChange={(event) => setRemoveWorktrees(event.target.checked)}
                  className="mt-1 accent-[var(--accent)]"
                />
                <span>
                  Also delete {plural(worktrees, "worktree", "worktrees")} and their <code>lf/</code> branches
                  <small className="block text-muted-foreground">Uncommitted changes are lost. The main worktree always stays.</small>
                </span>
              </label>
            )}
            <label className="flex items-start gap-2">
              <input
                type="checkbox"
                checked={removeAgentFiles}
                onChange={(event) => setRemoveAgentFiles(event.target.checked)}
                className="mt-1 accent-[var(--accent)]"
              />
              <span>
                Also delete other agent files
                <small className="block text-muted-foreground">File history, task lists and shell snapshots the agents kept for these chats.</small>
              </span>
            </label>
            {running > 0 && (
              <p className="text-muted-foreground">
                {plural(running, "lane has", "lanes have")} a running agent and {running === 1 ? "is" : "are"} deleted when it finishes.
              </p>
            )}
          </div>
        )}
        <DialogFooter>
          <Button variant="ghost" onClick={onClose} autoFocus>
            Cancel
          </Button>
          <Button variant={deleting ? "destructive" : "default"} disabled={lanes.length === 0} onClick={() => void confirm()}>
            {deleting ? `Delete ${count}` : `Archive ${count}`}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
