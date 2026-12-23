import { useEffect, useState, type ReactNode } from "react";
import { Checkbox } from "@/components/ui/checkbox";
import { toast } from "sonner";
import { formatProblem, getLocale, t } from "@/i18n";
import { useAgentLabel } from "../../../domain/agentCatalog/agentCatalogStore";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { ApiError } from "../../../api/apiError";
import type { DeleteLaneRequest, LaneDeletionPreview } from "../../../api/types/laneDeletions";
import { useRetainedValue } from "../../../lib/useRetainedValue";
import { deleteLane, loadLaneDeletion } from "../../../state/actions";
import { runBusyTask } from "../../../state/busyTask";
import { hideLaneUntilGone, showLaneAgain } from "../../../domain/lanes/laneRemoval";
import { parseRoute } from "../../../router/route";
import { Callout } from "../../../components/Callout";
import { InlineCode } from "../../../components/Code";
import { navigate, replaceRoute } from "../../../router/useRoute";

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

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof ApiError ? formatProblem(error) : fallback;
}

function leaveDeletedLane(repositoryId: string, laneId: string): string | null {
  const left = window.location.hash;
  const route = parseRoute(window.location.hash);
  if ((route.name === "lane" || route.name === "revision") && route.repositoryId === repositoryId && route.laneId === laneId) {
    navigate({ name: "repositories", repositoryId });
    return left;
  }

  return null;
}

function returnToLane(repositoryId: string, left: string | null): void {
  const route = parseRoute(window.location.hash);
  if (left !== null && route.name === "repositories" && route.repositoryId === repositoryId) {
    replaceRoute(parseRoute(left));
  }
}

function agentNames(agentIds: string[], agentLabel: (agentId: string) => string): string {
  const names = [...new Set(agentIds)].map(agentLabel);
  return new Intl.ListFormat(getLocale(), { type: "conjunction" }).format(names);
}

async function reportRemoval(label: string, removal: Promise<boolean>): Promise<void> {
  const id = toast.loading(t("deleteLane.busyTitle", { label }));
  const gone = await removal;
  if (gone) {
    toast.success(t("deleteLane.deleted", { label }), { id });
  } else {
    toast.message(t("deleteLane.stillDeleting", { label }), { id });
  }
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="grid min-w-0 gap-1">
      <h3 className="text-xs font-medium text-muted-foreground">{title}</h3>
      <div className="grid min-w-0 gap-1 text-sm">{children}</div>
    </section>
  );
}

function PathList({ paths }: { paths: string[] }) {
  return (
    <ul className="max-h-28 min-w-0 overflow-auto rounded-md bg-surface px-2 py-1 font-mono text-[11px] text-muted-foreground">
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
      <Checkbox checked={checked} onCheckedChange={(next) => onChange(next === true)} className="mt-0.5" />
      <span className="min-w-0">{children}</span>
    </label>
  );
}

export function DeleteLaneDialog({ lane: openLane, onClose }: DeleteLaneDialogProps) {
  const agentLabel = useAgentLabel();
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
      .catch((error: unknown) => current && setState({ kind: "failed", message: errorMessage(error, t("deleteLane.readFailed")) }));
    return () => {
      current = false;
    };
  }, [openLane?.repositoryId, openLane?.id]);

  const preview = state.kind === "loaded" ? state.preview : null;
  const runs = preview?.runs ?? [];
  const running = runs.filter((run) => run.running).length;
  const transcripts = runs.flatMap((run) => run.transcripts);
  const transcriptAgents = agentNames(runs.filter((run) => run.transcripts.length > 0).map((run) => run.agentId), agentLabel);
  const agentFiles = runs.flatMap((run) => run.agentFiles);
  const attachments = runs.reduce((total, run) => total + run.attachments, 0);
  const removesWorktree = Boolean(preview?.canRemoveWorktree) && removeWorktree;
  const blocked = running > 0 && !whenFinished;
  const confirmLabel = running > 0 ? t("deleteLane.confirmWhenFinished") : t("deleteLane.confirm");

  const confirm = async () => {
    if (!lane || !preview) {
      return;
    }

    const request: DeleteLaneRequest = { mode: running > 0 ? "WhenIdle" : "Now", removeWorktree: removesWorktree, removeAgentFiles };
    onClose();
    const left = request.mode === "Now" ? leaveDeletedLane(lane.repositoryId, lane.id) : null;
    const removal = request.mode === "Now" ? hideLaneUntilGone(lane.repositoryId, lane.id) : null;
    try {
      const result = await runBusyTask(
        {
          title: t("deleteLane.busyTitle", { label: lane.label }),
          body: removesWorktree ? t("deleteLane.busyWorktree") : t("deleteLane.busyChats")
        },
        () => deleteLane(lane.repositoryId, lane.id, request)
      );
      if (result.status === "Waiting") {
        showLaneAgain(lane.repositoryId, lane.id);
        returnToLane(lane.repositoryId, left);
        toast.success(t("deleteLane.waiting", { label: lane.label, count: running }));
        return;
      }

      leaveDeletedLane(lane.repositoryId, lane.id);
      void reportRemoval(lane.label, removal ?? hideLaneUntilGone(lane.repositoryId, lane.id));
    } catch (error) {
      showLaneAgain(lane.repositoryId, lane.id);
      returnToLane(lane.repositoryId, left);
      toast.error(errorMessage(error, t("deleteLane.deleteFailed")));
    }
  };

  return (
    <Dialog open={openLane !== null} onOpenChange={(next) => !next && onClose()}>
      <DialogContent role="alertdialog" showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>{t("deleteLane.title", { label: lane?.label ?? t("deleteLane.fallbackLabel") })}</DialogTitle>
          <DialogDescription className="mt-1">{t("deleteLane.irreversible")}</DialogDescription>
        </DialogHeader>
        {state.kind === "loading" ? (
          <p className="text-sm text-muted-foreground">{t("deleteLane.checking")}</p>
        ) : state.kind === "failed" ? (
          <Callout role="alert" tone="error">
            {state.message}
          </Callout>
        ) : (
          <div className="grid min-w-0 gap-4 rounded-lg bg-raised/60 p-3.5">
            <Section title={t("deleteLane.sectionLaneforge")}>
              <p>
                {runs.length === 0
                  ? t("deleteLane.noChats")
                  : attachments > 0
                    ? t("deleteLane.chats", { chats: runs.length, attachments })
                    : t("deleteLane.chatsWithoutAttachments", { chats: runs.length })}
              </p>
            </Section>
            <Section title={t("deleteLane.sectionAgent")}>
              {transcripts.length === 0 ? (
                <p>{t("deleteLane.noTranscripts")}</p>
              ) : (
                <>
                  <p>{t("deleteLane.transcripts", { count: transcripts.length, agents: transcriptAgents })}</p>
                  <PathList paths={transcripts} />
                </>
              )}
              {agentFiles.length > 0 && (
                <Toggle checked={removeAgentFiles} onChange={setRemoveAgentFiles}>
                  {t("deleteLane.alsoDelete", { count: agentFiles.length })}
                  <small className="block text-muted-foreground">{t("deleteLane.agentFilesHint")}</small>
                  {removeAgentFiles && <PathList paths={agentFiles} />}
                </Toggle>
              )}
            </Section>
            <Section title={t("deleteLane.sectionGit")}>
              {preview?.canRemoveWorktree ? (
                <Toggle checked={removeWorktree} onChange={setRemoveWorktree}>
                  {t("deleteLane.worktree")}{preview.branch ? <> {t("deleteLane.andBranch")} <InlineCode>{preview.branch}</InlineCode></> : null}
                  {preview.worktreePath && <small className="block truncate text-muted-foreground" title={preview.worktreePath}>{preview.worktreePath}</small>}
                  <small className="block text-muted-foreground">{t("deleteLane.worktreeHint")}</small>
                </Toggle>
              ) : (
                <p>{t("deleteLane.nothingInGit")}</p>
              )}
            </Section>
            {running > 0 && (
              <Toggle checked={whenFinished} onChange={setWhenFinished}>
                {t("deleteLane.whenFinished")}
                <small className="block text-muted-foreground">{t("deleteLane.whenFinishedHint", { running })}</small>
              </Toggle>
            )}
            {blocked && <p className="text-sm text-muted-foreground">{t("deleteLane.blocked")}</p>}
          </div>
        )}
        <DialogFooter>
          <Button variant="ghost" onClick={onClose} autoFocus>
            {t("common.cancel")}
          </Button>
          <Button variant="destructive" disabled={!preview || blocked} onClick={() => void confirm()}>
            {confirmLabel}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
