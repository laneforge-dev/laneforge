import { useEffect, useState, type ReactNode } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { ApiError } from "../../api/apiError";
import type { LaneDeletionPreview } from "../../api/types/laneDeletions";
import { useRetainedValue } from "../../lib/useRetainedValue";
import { deleteLane, loadLaneDeletion } from "../../state/actions";
import { runBusyTask } from "../../state/busyTask";

export interface DeletableLane {
  repositoryId: string;
  id: string;
  label: string;
}

interface DeleteLaneDialogProps {
  lane: DeletableLane | null;
  onClose: () => void;
}

type PreviewState = { kind: "loading" } | { kind: "loaded"; preview: LaneDeletionPreview } | { kind: "failed"; message: string };

function plural(count: number, one: string, many: string): string {
  return `${count} ${count === 1 ? one : many}`;
}

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof ApiError || error instanceof Error ? error.message : fallback;
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="grid min-w-0 gap-1">
      <h3 className="text-[11px] font-bold tracking-[.12em] text-muted-foreground uppercase">{title}</h3>
      <div className="grid min-w-0 gap-1 text-sm">{children}</div>
    </section>
  );
}

function PathList({ paths }: { paths: string[] }) {
  return (
    <ul className="max-h-28 min-w-0 overflow-auto rounded-sm bg-surface px-2 py-1 font-mono text-[11px] text-muted-foreground">
      {paths.map((path) => (
        <li key={path} className="truncate" title={path}>
          {path}
        </li>
      ))}
    </ul>
  );
}

function Toggle({ checked, onChange, children }: { checked: boolean; onChange: (checked: boolean) => void; children: ReactNode }) {
  return (
    <label className="flex min-w-0 items-start gap-2">
      <input
        type="checkbox"
        checked={checked}
        onChange={(event) => onChange(event.target.checked)}
        className="mt-1 accent-[var(--accent)]"
      />
      <span className="min-w-0">{children}</span>
    </label>
  );
}

export function DeleteLaneDialog({ lane: openLane, onClose }: DeleteLaneDialogProps) {
  const lane = useRetainedValue(openLane);
  const [state, setState] = useState<PreviewState>({ kind: "loading" });
  const [removeWorktree, setRemoveWorktree] = useState(true);
  const [removeAgentFiles, setRemoveAgentFiles] = useState(false);
  const [whenFinished, setWhenFinished] = useState(true);

  useEffect(() => {
    if (!openLane) {
      return;
    }

    let current = true;
    setState({ kind: "loading" });
    setRemoveWorktree(true);
    setRemoveAgentFiles(false);
    setWhenFinished(true);
    loadLaneDeletion(openLane.repositoryId, openLane.id)
      .then((preview) => current && setState({ kind: "loaded", preview }))
      .catch((error: unknown) => current && setState({ kind: "failed", message: errorMessage(error, "The lane could not be read.") }));
    return () => {
      current = false;
    };
  }, [openLane?.repositoryId, openLane?.id]);

  const preview = state.kind === "loaded" ? state.preview : null;
  const isMain = preview?.isMain ?? false;
  const runs = preview?.runs ?? [];
  const running = runs.filter((run) => run.running).length;
  const transcripts = runs.flatMap((run) => run.transcripts);
  const agentFiles = runs.flatMap((run) => run.agentFiles);
  const attachments = runs.reduce((total, run) => total + run.attachments, 0);
  const removesWorktree = Boolean(preview?.canRemoveWorktree) && removeWorktree;
  const blocked = running > 0 && !whenFinished;
  const noun = isMain ? "chat" : "lane";
  const confirmLabel = running > 0 ? `Delete ${noun} when finished` : `Delete ${noun}`;

  const confirm = async () => {
    if (!lane || !preview) {
      return;
    }

    const request = { removeWorktree: removesWorktree, removeAgentFiles, whenFinished: running > 0 };
    onClose();
    try {
      const result = await runBusyTask(
        {
          title: `Deleting ${lane.label}…`,
          body: removesWorktree ? "Deleting its chats, the worktree and the branch." : "Deleting its chats."
        },
        () => deleteLane(lane.repositoryId, lane.id, request)
      );
      toast.success(
        result.pendingRuns > 0
          ? `${lane.label} is deleted when ${plural(result.pendingRuns, "agent finishes", "agents finish")}`
          : `${lane.label} deleted`
      );
    } catch (error) {
      toast.error(errorMessage(error, "The lane could not be deleted."));
    }
  };

  return (
    <Dialog open={openLane !== null} onOpenChange={(next) => !next && onClose()}>
      <DialogContent role="alertdialog" showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>{isMain ? `Delete the chat in ${lane?.label ?? "main"}?` : `Delete ${lane?.label ?? "lane"}?`}</DialogTitle>
          <DialogDescription className="mt-1">
            {isMain
              ? "Only its chat history is deleted. The main worktree and its branch stay."
              : "This cannot be undone."}
          </DialogDescription>
        </DialogHeader>
        {state.kind === "loading" ? (
          <p className="text-sm text-muted-foreground">Checking what this removes…</p>
        ) : state.kind === "failed" ? (
          <p role="alert" className="text-sm text-destructive">
            {state.message}
          </p>
        ) : (
          <div className="grid min-w-0 gap-4 rounded-[var(--r-md)] border border-line bg-raised p-4">
            <Section title="Laneforge">
              <p>
                {runs.length === 0
                  ? "No chats in Laneforge."
                  : `${plural(runs.length, "chat", "chats")} with ${runs.length === 1 ? "its" : "their"} history and ${plural(attachments, "attachment", "attachments")}. Their spend stays in Costs and budgets as deleted lanes.`}
              </p>
            </Section>
            <Section title="Agent">
              {transcripts.length === 0 ? (
                <p>No transcript files.</p>
              ) : (
                <>
                  <p>{plural(transcripts.length, "transcript", "transcripts")} of Claude Code or Codex, so the chat cannot be resumed or imported again:</p>
                  <PathList paths={transcripts} />
                </>
              )}
              {agentFiles.length > 0 && (
                <Toggle checked={removeAgentFiles} onChange={setRemoveAgentFiles}>
                  Also delete {plural(agentFiles.length, "other agent file", "other agent files")}
                  <small className="block text-muted-foreground">File history, task lists and shell snapshots the agent kept for these chats.</small>
                  {removeAgentFiles && <PathList paths={agentFiles} />}
                </Toggle>
              )}
            </Section>
            <Section title="Git">
              {preview?.canRemoveWorktree ? (
                <Toggle checked={removeWorktree} onChange={setRemoveWorktree}>
                  Delete the worktree{preview.branch ? <> and branch <code>{preview.branch}</code></> : null}
                  {preview.worktreePath && <small className="block truncate text-muted-foreground" title={preview.worktreePath}>{preview.worktreePath}</small>}
                  <small className="block text-muted-foreground">Uncommitted changes are lost. Without this the lane stays in Radar.</small>
                </Toggle>
              ) : (
                <p>Nothing in Git changes.</p>
              )}
            </Section>
            {running > 0 && (
              <Toggle checked={whenFinished} onChange={setWhenFinished}>
                Delete when finished
                <small className="block text-muted-foreground">
                  {plural(running, "agent is", "agents are")} still working. The {noun} is deleted once {running === 1 ? "it finishes its turn or waits for you" : "they finish their turns or wait for you"}; until then it shows as deleting and you can cancel.
                </small>
              </Toggle>
            )}
            {blocked && <p className="text-sm text-muted-foreground">Stop the running agents first, or delete when they finish.</p>}
          </div>
        )}
        <DialogFooter>
          <Button variant="ghost" onClick={onClose} autoFocus>
            Cancel
          </Button>
          <Button variant="destructive" disabled={!preview || blocked} onClick={() => void confirm()}>
            {confirmLabel}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
