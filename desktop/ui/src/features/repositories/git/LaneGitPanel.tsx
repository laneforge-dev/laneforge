import { useEffect, useState, type ReactNode } from "react";
import { ChevronDown, Ellipsis } from "lucide-react";
import { toast } from "sonner";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import type { LaneGitResult, LaneGitStatus, LanePullRequest, LanePullRequestStatus, PullRequestMergeMethod } from "../../../api/types/laneGit";
import { ConfirmDialog } from "../../../components/ConfirmDialog";
import { openExternal } from "../../../lib/openExternal";
import { requireClient } from "../../../state/stores";
import { DeleteLaneDialog, type DeletableLane } from "../../radar/DeleteLaneDialog";
import type { LaneEntry } from "../laneModel";
import { GitDialog, type GitDialogMode } from "./GitDialog";
import {
  afterLaneGit,
  askAgentToResolve,
  errorMessage,
  openInEditor,
  resolvePrompt,
  runLaneGit,
  type LaneConflict,
  type LaneGitFailure
} from "./laneGitActions";
import { refreshLaneGitStatus, useLaneGit } from "./laneGitStore";
import { BusyLabel } from "../../../components/BusyLabel";
import { useRetainedValue } from "../../../lib/useRetainedValue";

export const mergePollMs = 4_000;

interface LaneGitPanelProps {
  lane: LaneEntry;
  radarLaneId: string;
  revision: string;
}

export interface LaneGitPanel {
  toolbar: ReactNode;
  banner: ReactNode;
  dialogs: ReactNode;
  requestDiscard: (paths: string[]) => void;
}

const checksLabels: Record<LanePullRequest["checks"], string | null> = {
  None: null,
  Pending: "checks running",
  Passing: "checks passed",
  Failing: "checks failing"
};

const reviewLabels: Record<LanePullRequest["review"], string | null> = {
  None: null,
  ReviewRequired: "review required",
  Approved: "approved",
  ChangesRequested: "changes requested"
};

function pullRequestVariant(pullRequest: LanePullRequest): "good" | "destructive" | "secondary" | "default" {
  if (pullRequest.state === "Merged") {
    return "good";
  }

  if (pullRequest.state === "Closed" || pullRequest.checks === "Failing" || pullRequest.review === "ChangesRequested") {
    return "destructive";
  }

  return pullRequest.isDraft ? "secondary" : "default";
}

function PullRequestBadge({ pullRequest }: { pullRequest: LanePullRequest }) {
  const parts = [
    pullRequest.isDraft ? "draft" : pullRequest.state.toLowerCase(),
    checksLabels[pullRequest.checks],
    reviewLabels[pullRequest.review]
  ].filter(Boolean);
  return (
    <button
      type="button"
      className="cursor-pointer"
      title={`${pullRequest.title} — open on GitHub`}
      onClick={() => void openExternal(pullRequest.url).catch(() => toast.error("GitHub could not be opened."))}
    >
      <Badge variant={pullRequestVariant(pullRequest)}>
        #{pullRequest.number} · {parts.join(" · ")}
      </Badge>
    </button>
  );
}

function StatusStrip({ status, pullRequest }: { status: LaneGitStatus; pullRequest: LanePullRequest | null }) {
  const uncommitted = status.uncommittedFiles.length;
  return (
    <span className="mr-auto flex min-w-0 flex-wrap items-center gap-x-3 gap-y-1 font-mono text-xs text-muted-foreground" aria-label="Lane Git status">
      <span title={`${status.aheadOfBase} ahead of, ${status.behindBase} behind ${status.baseBranch}`}>
        ↑{status.aheadOfBase} ↓{status.behindBase} {status.baseBranch}
      </span>
      {uncommitted > 0 && (
        <span className="text-brand-ink" title="Uncommitted files">
          {uncommitted} uncommitted
        </span>
      )}
      {status.upstream && (
        <span title={`${status.aheadOfUpstream} ahead of, ${status.behindUpstream} behind ${status.upstream}`}>
          ↑{status.aheadOfUpstream} ↓{status.behindUpstream} origin
        </span>
      )}
      {pullRequest && <PullRequestBadge pullRequest={pullRequest} />}
    </span>
  );
}

function ConflictDialog({
  conflict: openConflict,
  onAskAgent,
  onOpenEditor,
  onClose
}: {
  conflict: LaneConflict | null;
  onAskAgent: () => void;
  onOpenEditor: () => void;
  onClose: () => void;
}) {
  const conflict = useRetainedValue(openConflict);
  return (
    <Dialog open={openConflict !== null} onOpenChange={(next) => !next && onClose()}>
      <DialogContent role="alertdialog" showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>{conflict?.title} hit merge conflicts</DialogTitle>
          <DialogDescription className="mt-1">Git aborted the merge, so the lane is unchanged. These files conflict:</DialogDescription>
        </DialogHeader>
        <ul className="grid max-h-48 gap-1 overflow-y-auto rounded-[var(--r-md)] border border-line bg-raised p-3" aria-label="Conflicting files">
          {conflict?.files.map((file) => (
            <li key={file}>
              <code>{file}</code>
            </li>
          ))}
        </ul>
        <DialogFooter>
          <Button variant="ghost" onClick={onClose}>
            Cancel
          </Button>
          <Button onClick={onOpenEditor}>Open in editor</Button>
          <Button variant="default" onClick={onAskAgent}>
            Ask the agent
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function FailureDialog({ failure: openFailure, onClose }: { failure: LaneGitFailure | null; onClose: () => void }) {
  const failure = useRetainedValue(openFailure);
  return (
    <Dialog open={openFailure !== null} onOpenChange={(next) => !next && onClose()}>
      <DialogContent role="alertdialog" showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>{failure?.title} failed</DialogTitle>
          <DialogDescription className="mt-1">Git stopped and changed nothing. Its output:</DialogDescription>
        </DialogHeader>
        <pre className="max-h-64 overflow-auto rounded-[var(--r-md)] border border-line bg-raised p-3 text-xs whitespace-pre-wrap">{failure?.output}</pre>
        <DialogFooter>
          <Button variant="default" onClick={onClose} autoFocus>
            Close
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function SplitButton({
  status,
  pullRequestStatus,
  disabled,
  onOpen
}: {
  status: LaneGitStatus;
  pullRequestStatus: LanePullRequestStatus | null;
  disabled: boolean;
  onOpen: (mode: GitDialogMode, method?: PullRequestMergeMethod) => void;
}) {
  const gitHubReady = pullRequestStatus?.gitHub === "Available";
  const openPullRequest = pullRequestStatus?.pullRequest?.state === "Open" ? pullRequestStatus.pullRequest : null;
  const gitHubFix = pullRequestStatus && !gitHubReady ? pullRequestStatus.message : null;

  if (openPullRequest) {
    return (
      <div className="flex">
        <Button variant="default" size="sm" className="rounded-r-none" disabled={disabled || !gitHubReady} onClick={() => onOpen("mergePullRequest", "Merge")}>
          Merge pull request
        </Button>
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button variant="default" size="icon-sm" className="rounded-l-none border-l-[color-mix(in_srgb,var(--on-brand)_30%,transparent)]" disabled={disabled || !gitHubReady} aria-label="Merge options">
              <ChevronDown aria-hidden="true" />
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent align="end">
            <DropdownMenuItem onSelect={() => onOpen("mergePullRequest", "Merge")}>Create a merge commit</DropdownMenuItem>
            <DropdownMenuItem onSelect={() => onOpen("mergePullRequest", "Squash")}>Squash and merge</DropdownMenuItem>
            <DropdownMenuItem onSelect={() => onOpen("mergePullRequest", "Rebase")}>Rebase and merge</DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </div>
    );
  }

  const primary: GitDialogMode = gitHubReady ? "pullRequest" : "mergeLocally";
  return (
    <div className="flex">
      <Button variant="default" size="sm" className="rounded-r-none" disabled={disabled} onClick={() => onOpen(primary)}>
        {primary === "pullRequest" ? "Create pull request" : "Merge locally"}
      </Button>
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button variant="default" size="icon-sm" className="rounded-l-none border-l-[color-mix(in_srgb,var(--on-brand)_30%,transparent)]" disabled={disabled} aria-label="More ways to ship">
            <ChevronDown aria-hidden="true" />
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end" className="max-w-[320px]">
          {primary === "pullRequest" ? (
            <DropdownMenuItem onSelect={() => onOpen("mergeLocally")}>Merge locally into {status.baseBranch}</DropdownMenuItem>
          ) : (
            <>
              <DropdownMenuItem disabled>Create pull request</DropdownMenuItem>
              {gitHubFix && <DropdownMenuLabel className="font-normal text-muted-foreground">{gitHubFix}</DropdownMenuLabel>}
            </>
          )}
        </DropdownMenuContent>
      </DropdownMenu>
    </div>
  );
}

export function useLaneGitPanel({ lane, radarLaneId, revision }: LaneGitPanelProps): LaneGitPanel {
  const repositoryId = lane.repositoryId;
  const git = useLaneGit(repositoryId, radarLaneId, revision);
  const [dialog, setDialog] = useState<{ mode: GitDialogMode; method?: PullRequestMergeMethod } | null>(null);
  const [conflict, setConflict] = useState<LaneConflict | null>(null);
  const [failure, setFailure] = useState<LaneGitFailure | null>(null);
  const [discarding, setDiscarding] = useState<string[] | null>(null);
  const [removing, setRemoving] = useState<DeletableLane | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const status = git.status;
  const merging = status !== null && status.operation !== "None";

  useEffect(() => {
    if (!merging) {
      return;
    }

    const timer = window.setInterval(() => void refreshLaneGitStatus(repositoryId, radarLaneId), mergePollMs);
    return () => window.clearInterval(timer);
  }, [merging, repositoryId, radarLaneId]);

  const handlers = { onConflict: setConflict, onFailure: setFailure };
  const run = async (label: string, success: string, operation: (keep: boolean) => Promise<LaneGitResult>) => {
    setBusy(label);
    try {
      await runLaneGit(repositoryId, radarLaneId, { title: label, success }, operation, handlers);
    } finally {
      setBusy(null);
    }
  };

  const client = () => requireClient();
  const update = () =>
    void run("Update from base", `Updated from ${status?.baseBranch}`, (keep) => client().updateLaneFromBase(repositoryId, radarLaneId, keep));
  const pull = () => void run("Pull", "Pulled from origin", (keep) => client().pullLane(repositoryId, radarLaneId, keep));
  const push = () => void run("Push", "Pushed to origin", () => client().pushLane(repositoryId, radarLaneId));
  const finishMerge = () => void run("Finish merge", "Merge finished", () => client().continueLaneMerge(repositoryId, radarLaneId));
  const abortMerge = () => void run("Abort merge", "Merge aborted", () => client().abortLaneMerge(repositoryId, radarLaneId));

  const askAgent = async () => {
    const current = conflict;
    setConflict(null);
    if (!current || !status) {
      return;
    }

    const source = current.title === "Pull" ? (status.upstream ?? "origin") : status.baseBranch;
    try {
      const result = await current.retry(true);
      if (result.outcome === "Failed") {
        setFailure({ title: current.title, output: result.output });
        return;
      }

      await askAgentToResolve(lane, resolvePrompt(source, current.files, current.title));
      toast.success("Asked the agent to resolve the conflicts");
    } catch (error) {
      toast.error(errorMessage(error, "The agent could not be asked."));
    }
  };

  const openConflictsInEditor = async () => {
    const current = conflict;
    setConflict(null);
    if (!current) {
      return;
    }

    try {
      const result = await current.retry(true);
      if (result.outcome === "Failed") {
        setFailure({ title: current.title, output: result.output });
        return;
      }

      await openInEditor(repositoryId, radarLaneId, result.conflictedFiles[0]);
    } catch (error) {
      toast.error(errorMessage(error, "The merge could not be started."));
    }
  };

  const discard = async () => {
    const paths = discarding;
    setDiscarding(null);
    if (!paths) {
      return;
    }

    try {
      const result = await requireClient().discardLaneChanges(repositoryId, radarLaneId, paths);
      await afterLaneGit(repositoryId, radarLaneId);
      if (result.outcome === "Succeeded") {
        toast.success(paths.length === 1 ? `Discarded ${paths[0]}` : `Discarded ${paths.length} files`);
      } else {
        setFailure({ title: "Discard", output: result.output });
      }
    } catch (error) {
      toast.error(errorMessage(error, "The changes could not be discarded."));
    }
  };

  const blocked = !status || merging || status.agentRunning || busy !== null;
  const blockedTitle = status?.agentRunning ? "The lane's agent is running" : merging ? "Finish or abort the merge first" : undefined;
  const pullRequest = git.pullRequest?.pullRequest ?? null;

  const toolbar = status ? (
    <>
      <StatusStrip status={status} pullRequest={pullRequest} />
      {status.behindBase > 0 && (
        <Button size="sm" onClick={update} disabled={blocked} title={blockedTitle}>
          <BusyLabel busy={busy === "Update from base"} label={`Update from ${status.baseBranch}`} busyLabel="Updating…" />
        </Button>
      )}
      {status.upstream && (
        <Button size="sm" onClick={pull} disabled={blocked} title={blockedTitle}>
          <BusyLabel busy={busy === "Pull"} label="Pull" busyLabel="Pulling…" />
        </Button>
      )}
      {status.hasRemote && (
        <Button
          size="sm"
          onClick={push}
          disabled={blocked || (status.upstream !== null && status.aheadOfUpstream === 0) || (status.upstream === null && status.aheadOfBase === 0)}
          title={blockedTitle}
        >
          <BusyLabel busy={busy === "Push"} label="Push" busyLabel="Pushing…" />
        </Button>
      )}
      <SplitButton
        status={status}
        pullRequestStatus={git.pullRequest}
        disabled={blocked}
        onOpen={(mode, method) => setDialog({ mode, method })}
      />
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button size="icon-sm" variant="ghost" aria-label="More lane actions">
            <Ellipsis aria-hidden="true" />
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end">
          <DropdownMenuItem onSelect={() => void openInEditor(repositoryId, radarLaneId)}>Open in editor</DropdownMenuItem>
          <DropdownMenuItem
            disabled={status.uncommittedFiles.length === 0 || blocked}
            onSelect={() => setDiscarding(status.uncommittedFiles.map((file) => file.path))}
          >
            Discard changes…
          </DropdownMenuItem>
          <DropdownMenuSeparator />
          <DropdownMenuItem
            variant="destructive"
            onSelect={() => setRemoving({ repositoryId, id: radarLaneId, label: lane.name })}
          >
            Delete lane…
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
    </>
  ) : null;

  const banner = status && merging ? (
    <div role="status" className="flex flex-wrap items-center gap-3 border-b border-line bg-warn-soft px-6 py-2.5 max-[720px]:px-3.5">
      <span className="mr-auto min-w-0">
        <strong>{status.operation === "Rebase" ? "Rebase" : "Merge"} in progress.</strong>{" "}
        {status.conflictMarkersRemain
          ? `Resolve the conflict markers in ${status.conflictedFiles.length} ${status.conflictedFiles.length === 1 ? "file" : "files"}, then finish the merge.`
          : "No conflict markers remain. Finish the merge to commit it."}
        {" "}Other Git actions wait until then.
      </span>
      <Button size="sm" onClick={() => void openInEditor(repositoryId, radarLaneId, status.conflictedFiles[0])}>
        Open in editor
      </Button>
      <Button size="sm" variant="quietDanger" onClick={abortMerge} disabled={busy !== null || status.agentRunning}>
        Abort merge
      </Button>
      <Button size="sm" variant="default" onClick={finishMerge} disabled={busy !== null || status.conflictMarkersRemain || status.agentRunning}>
        Finish merge
      </Button>
    </div>
  ) : null;

  const dialogs = (
    <>
      {status && (
        <GitDialog
          mode={dialog?.mode ?? null}
          lane={{ entry: lane, radarLaneId }}
          status={status}
          pullRequest={pullRequest}
          initialMethod={dialog?.method}
          onClose={() => setDialog(null)}
        />
      )}
      <ConflictDialog
        conflict={conflict}
        onAskAgent={() => void askAgent()}
        onOpenEditor={() => void openConflictsInEditor()}
        onClose={() => setConflict(null)}
      />
      <FailureDialog failure={failure} onClose={() => setFailure(null)} />
      <ConfirmDialog
        open={discarding !== null}
        title={discarding?.length === 1 ? `Discard changes to ${discarding[0]}?` : `Discard ${discarding?.length ?? 0} uncommitted files?`}
        body="The files return to their last committed state. New files are deleted. This cannot be undone."
        confirmLabel="Discard"
        tone="danger"
        detail={
          discarding && discarding.length > 1 ? (
            <ul className="grid max-h-40 gap-1 overflow-y-auto">
              {discarding.map((path) => (
                <li key={path}>
                  <code>{path}</code>
                </li>
              ))}
            </ul>
          ) : undefined
        }
        onConfirm={() => void discard()}
        onCancel={() => setDiscarding(null)}
      />
      <DeleteLaneDialog lane={removing} onClose={() => setRemoving(null)} />
    </>
  );

  return { toolbar, banner, dialogs, requestDiscard: (paths) => setDiscarding(paths) };
}
