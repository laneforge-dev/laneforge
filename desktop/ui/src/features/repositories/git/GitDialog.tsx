import { useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import type { LaneGitStatus, LanePullRequest, PullRequestMergeMethod } from "../../../api/types/laneGit";
import { BusyLabel } from "../../../components/BusyLabel";
import { Field } from "../../../components/Field";
import { useRetainedValue } from "../../../lib/useRetainedValue";
import { navigate } from "../../../router/useRoute";
import { deleteLane } from "../../../state/actions";
import { requireClient } from "../../../state/stores";
import type { LaneEntry } from "../laneModel";
import { CommitFilePicker } from "./CommitFilePicker";
import { afterLaneGit, errorMessage } from "./laneGitActions";

export type GitDialogMode = "pullRequest" | "mergeLocally" | "mergePullRequest";

export interface GitDialogLane {
  entry: LaneEntry;
  radarLaneId: string;
}

interface GitDialogProps {
  mode: GitDialogMode | null;
  lane: GitDialogLane;
  status: LaneGitStatus;
  pullRequest: LanePullRequest | null;
  initialMethod?: PullRequestMergeMethod;
  onClose: () => void;
}

const methodLabels: Record<PullRequestMergeMethod, string> = {
  Merge: "Create a merge commit",
  Squash: "Squash and merge",
  Rebase: "Rebase and merge"
};

const titles: Record<GitDialogMode, string> = {
  pullRequest: "Create pull request",
  mergeLocally: "Merge locally",
  mergePullRequest: "Merge pull request"
};

function chatTitle(lane: LaneEntry): string | null {
  const titled = [...lane.runs].reverse().find((run) => run.title && run.title.trim().length > 0);
  return titled?.title?.trim() ?? null;
}

export function commitMessageFor(lane: LaneEntry): string {
  return chatTitle(lane) ?? `Update ${lane.name}`;
}

export function pullRequestTitleFor(lane: LaneEntry, status: LaneGitStatus): string {
  return chatTitle(lane) ?? status.commitSubjects[0] ?? lane.name;
}

export function pullRequestBodyFor(lane: LaneEntry, status: LaneGitStatus, pendingCommit: string | null): string {
  const subjects = pendingCommit ? [...status.commitSubjects, pendingCommit] : status.commitSubjects;
  const lines: string[] = [];
  const prompt = lane.runs.find((run) => run.title)?.title;
  if (prompt) {
    lines.push(prompt, "");
  }

  if (subjects.length > 0) {
    lines.push("## Commits", "", ...subjects.map((subject) => `- ${subject}`));
  }

  return lines.join("\n").trim();
}

export function GitDialog({ mode, lane, status, pullRequest, initialMethod = "Merge", onClose }: GitDialogProps) {
  const open = mode !== null;
  const shownMode = useRetainedValue(mode);
  const wide = shownMode !== null && shownMode !== "mergePullRequest" && status.uncommittedFiles.length > 0;
  return (
    <Dialog open={open} onOpenChange={(next) => !next && onClose()}>
      <DialogContent
        showCloseButton={false}
        className={
          wide
            ? "h-[min(860px,88vh)] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-[min(1200px,94vw)]"
            : "max-w-[640px]"
        }
      >
        {shownMode && (
          <GitDialogBody
            key={shownMode}
            mode={shownMode}
            lane={lane}
            status={status}
            pullRequest={pullRequest}
            initialMethod={initialMethod}
            onClose={onClose}
          />
        )}
      </DialogContent>
    </Dialog>
  );
}

function GitDialogBody({ mode, lane, status: liveStatus, pullRequest, initialMethod, onClose }: GitDialogProps & { mode: GitDialogMode; initialMethod: PullRequestMergeMethod }) {
  const [submittedStatus, setSubmittedStatus] = useState<LaneGitStatus | null>(null);
  const status = submittedStatus ?? liveStatus;
  const repositoryId = lane.entry.repositoryId;
  const files = status.uncommittedFiles;
  const committing = mode !== "mergePullRequest" && files.length > 0;
  const [selected, setSelected] = useState<Set<string>>(() => new Set(files.map((file) => file.path)));
  const [message, setMessage] = useState(() => commitMessageFor(lane.entry));
  const [title, setTitle] = useState(() => pullRequestTitleFor(lane.entry, status));
  const [body, setBody] = useState(() => pullRequestBodyFor(lane.entry, status, committing ? commitMessageFor(lane.entry) : null));
  const [draft, setDraft] = useState(false);
  const [method, setMethod] = useState<PullRequestMergeMethod>(initialMethod);
  const [deleteBranch, setDeleteBranch] = useState(true);
  const [removeAfter, setRemoveAfter] = useState(false);
  const [busy, setBusy] = useState(false);
  const [output, setOutput] = useState<string | null>(null);

  const willCommit = committing && selected.size > 0;
  const blocker = mode === "mergeLocally" && status.localMergeBlocker && !(status.aheadOfBase === 0 && willCommit)
    ? status.localMergeBlocker.text
    : null;
  const nothingToShip = mode !== "mergePullRequest" && status.aheadOfBase === 0 && !willCommit;
  const invalid =
    (willCommit && message.trim().length === 0) ||
    (mode === "pullRequest" && title.trim().length === 0) ||
    (mode === "mergePullRequest" && !pullRequest);
  const disabled = busy || status.agentRunning || blocker !== null || nothingToShip || invalid;

  const actionLabel = {
    pullRequest: "create pull request",
    mergeLocally: "merge",
    mergePullRequest: "merge"
  }[mode];
  const primaryLabel = willCommit ? `Commit and ${actionLabel}` : titles[mode];

  const check = (paths: string[], checked: boolean) =>
    setSelected((current) => {
      const next = new Set(current);
      for (const path of paths) {
        if (checked) {
          next.add(path);
        } else {
          next.delete(path);
        }
      }
      return next;
    });

  const finishRemoval = async () => {
    if (!removeAfter) {
      return;
    }

    try {
      await deleteLane(repositoryId, lane.radarLaneId, { mode: "Now", removeWorktree: true, removeAgentFiles: false });
      navigate({ name: "repositories", repositoryId });
      toast.success(`${lane.entry.name} deleted`);
    } catch (error) {
      toast.error(errorMessage(error, "The lane could not be deleted."));
    }
  };

  const submit = async () => {
    setBusy(true);
    setOutput(null);
    setSubmittedStatus(liveStatus);
    const client = requireClient();
    try {
      if (willCommit) {
        const commit = await client.commitLaneChanges(repositoryId, lane.radarLaneId, message.trim(), [...selected]);
        if (commit.outcome !== "Succeeded") {
          setOutput(commit.output.text || "The commit failed. Nothing was committed.");
          setSubmittedStatus(null);
          await afterLaneGit(repositoryId, lane.radarLaneId);
          return;
        }
      }

      if (mode === "pullRequest") {
        const created = await client.createPullRequest(repositoryId, lane.radarLaneId, { title: title.trim(), body, confirmed: true, draft });
        await afterLaneGit(repositoryId, lane.radarLaneId);
        onClose();
        toast.success("Pull request created", { description: created.url });
        return;
      }

      const result = mode === "mergeLocally"
        ? await client.mergeLaneLocally(repositoryId, lane.radarLaneId)
        : await client.mergePullRequest(repositoryId, lane.radarLaneId, { method, deleteBranch });
      await afterLaneGit(repositoryId, lane.radarLaneId);
      if (result.outcome !== "Succeeded") {
        setOutput(result.output.text || "The merge failed.");
        setSubmittedStatus(null);
        return;
      }

      onClose();
      toast.success(mode === "mergeLocally" ? `${lane.entry.name} merged into ${status.baseBranch}` : `Pull request #${pullRequest?.number} merged`);
      await finishRemoval();
    } catch (error) {
      setOutput(errorMessage(error, `${titles[mode]} failed.`));
      setSubmittedStatus(null);
      await afterLaneGit(repositoryId, lane.radarLaneId).catch(() => undefined);
    } finally {
      setBusy(false);
    }
  };

  const description = {
    pullRequest: `Push ${status.branch ?? "the lane's branch"} and open a pull request against ${status.baseBranch}.`,
    mergeLocally: `Merge ${status.branch ?? "the lane"} into ${status.baseBranch} in the main checkout. Nothing is pushed.`,
    mergePullRequest: pullRequest ? `Merge #${pullRequest.number} “${pullRequest.title}” on GitHub.` : "This lane has no open pull request."
  }[mode];

  const fields = (
    <>
      {status.agentRunning && (
        <p role="alert" className="rounded-[var(--r-md)] border border-line bg-raised p-3 text-warn">
          The lane's agent is running. Wait for it to finish or stop it first.
        </p>
      )}
      {committing && (
        <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0" aria-label="Commit">
          <legend className="sr-only">
            Commit {selected.size} of {files.length} uncommitted {files.length === 1 ? "file" : "files"} first
          </legend>
          <Field id="git-commit-message" label="Commit message">
            <Textarea id="git-commit-message" value={message} onChange={(event) => setMessage(event.target.value)} disabled={busy} />
          </Field>
        </fieldset>
      )}
      {mode === "pullRequest" && (
        <>
          <Field id="pull-request-title" label="Title">
            <Input id="pull-request-title" value={title} maxLength={256} onChange={(event) => setTitle(event.target.value)} disabled={busy} />
          </Field>
          <Field id="pull-request-body" label="Description">
            <Textarea id="pull-request-body" value={body} maxLength={65536} onChange={(event) => setBody(event.target.value)} disabled={busy} />
          </Field>
          <label className="flex items-center gap-2">
            <input type="checkbox" checked={draft} onChange={(event) => setDraft(event.target.checked)} disabled={busy} className="accent-[var(--accent)]" />
            Create as draft
          </label>
        </>
      )}
      {mode === "mergePullRequest" && (
        <>
          <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
            <legend className="mb-2 text-xs text-muted-foreground">Merge method</legend>
            {(Object.keys(methodLabels) as PullRequestMergeMethod[]).map((value) => (
              <label key={value} className="flex items-center gap-2">
                <input
                  type="radio"
                  name="merge-method"
                  value={value}
                  checked={method === value}
                  onChange={() => setMethod(value)}
                  disabled={busy}
                  className="accent-[var(--accent)]"
                />
                {methodLabels[value]}
              </label>
            ))}
          </fieldset>
          <label className="flex items-center gap-2">
            <input
              type="checkbox"
              checked={deleteBranch}
              onChange={(event) => setDeleteBranch(event.target.checked)}
              disabled={busy}
              className="accent-[var(--accent)]"
            />
            Delete the remote branch
          </label>
        </>
      )}
      {mode !== "pullRequest" && (
        <label className="flex items-start gap-2">
          <input
            type="checkbox"
            checked={removeAfter}
            onChange={(event) => setRemoveAfter(event.target.checked)}
            disabled={busy}
            className="mt-1 accent-[var(--accent)]"
          />
          <span>
            Delete the lane afterwards
            <small className="block text-muted-foreground">Deletes its chats and their Claude Code or Codex transcripts, the worktree and the local branch. Its spend stays in Costs.</small>
          </span>
        </label>
      )}
      {blocker && (
        <p role="alert" className="text-warn">
          {blocker}
        </p>
      )}
      {nothingToShip && !blocker && <p className="text-muted-foreground">The lane has no commits ahead of {status.baseBranch}.</p>}
      {output && (
        <div role="alert" className="grid gap-2">
          <strong className="text-warn">Git stopped. Nothing else was changed.</strong>
          <pre className="max-h-48 overflow-auto rounded-[var(--r-md)] border border-line bg-raised p-3 text-xs whitespace-pre-wrap">{output}</pre>
        </div>
      )}
    </>
  );

  return (
    <>
      <DialogHeader>
        <DialogTitle>{titles[mode]}</DialogTitle>
        <DialogDescription className="mt-1">{description}</DialogDescription>
      </DialogHeader>
      {committing ? (
        <div className="grid min-h-0 grid-rows-[minmax(0,1fr)_auto] gap-4">
          <CommitFilePicker
            repositoryId={repositoryId}
            laneId={lane.radarLaneId}
            files={files}
            checked={selected}
            disabled={busy}
            onCheck={check}
          />
          <div className="grid max-h-[34vh] gap-4 overflow-y-auto pr-1">{fields}</div>
        </div>
      ) : (
        <div className="grid max-h-[60vh] gap-4 overflow-y-auto">{fields}</div>
      )}
      <DialogFooter>
        <Button variant="ghost" onClick={onClose} disabled={busy}>
          Cancel
        </Button>
        <Button variant="default" onClick={() => void submit()} disabled={disabled}>
          <BusyLabel busy={busy} label={primaryLabel} busyLabel="Working…" />
        </Button>
      </DialogFooter>
    </>
  );
}
