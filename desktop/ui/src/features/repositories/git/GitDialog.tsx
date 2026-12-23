import { useEffect, useState, type KeyboardEvent, type ReactNode } from "react";
import { RefreshCw, Sparkles } from "lucide-react";
import { Checkbox } from "@/components/ui/checkbox";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import type { LaneGitStatus, LanePullRequest, PullRequestMergeMethod } from "../../../api/types/laneGit";
import { Field } from "../../../components/Field";
import { Callout } from "../../../components/Callout";
import { ConfirmDialog } from "../../../components/ConfirmDialog";
import { CodeBlock } from "../../../components/Code";
import { EmptyState } from "../../../components/EmptyState";
import { useRetainedValue } from "../../../lib/useRetainedValue";
import { navigate } from "../../../router/useRoute";
import { deleteLane } from "../../../state/actions";
import { requireClient } from "../../../state/stores";
import type { LaneEntry } from "../../../domain/lanes/laneModel";
import { CommitFilePicker } from "./CommitFilePicker";
import { defaultCommitMessage } from "../../../domain/laneGit/commitMessage";
import { tasksStore } from "../../../domain/tasks/taskStore";
import { useStore } from "../../../state/createStore";
import { afterLaneGit, askAgentToResolve, errorMessage } from "../../../domain/laneGit/laneGitActions";
import { ApiError } from "../../../api/apiError";
import { displayTextToString, formatProblem, t, type MessageKey } from "@/i18n";
import { baseConflictPrompt } from "../../../domain/radar/baseConflicts";
import { useResolverText } from "../../../domain/laneGit/useResolverText";
import { behindBaseCode, MergeReadinessNote, mergeReadiness, MonoMessage, type UpdateConflict } from "./MergeReadiness";

export type GitDialogMode = "commit" | "pullRequest" | "mergeLocally" | "mergePullRequest";

interface GitDialogLane {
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

const methodLabels: Record<PullRequestMergeMethod, MessageKey> = {
  Merge: "repositories.git.method.Merge",
  Squash: "repositories.git.method.Squash",
  Rebase: "repositories.git.method.Rebase"
};

const titles: Record<GitDialogMode, MessageKey> = {
  commit: "repositories.git.title.commit",
  pullRequest: "repositories.git.title.pullRequest",
  mergeLocally: "repositories.git.title.mergeLocally",
  mergePullRequest: "repositories.git.title.mergePullRequest"
};

const commitAndActionLabels: Record<GitDialogMode, MessageKey> = {
  commit: "repositories.git.title.commit",
  pullRequest: "repositories.git.commitAndPullRequest",
  mergeLocally: "repositories.git.commitAndMerge",
  mergePullRequest: "repositories.git.commitAndMerge"
};

function problemText(error: unknown, fallback: string): string {
  return error instanceof ApiError ? formatProblem(error) : errorMessage(error, fallback);
}

function modeDescription(mode: GitDialogMode, status: LaneGitStatus, pullRequest: LanePullRequest | null, laneName: string): ReactNode {
  const base = status.baseBranch;
  switch (mode) {
    case "commit":
      return t("repositories.git.description.commit", { files: status.uncommittedFiles.length });
    case "pullRequest":
      return status.branch
        ? t("repositories.git.description.pullRequest", { branch: status.branch, base })
        : t("repositories.git.description.pullRequestNoBranch", { base });
    case "mergeLocally":
      return <MonoMessage id="repositories.git.description.mergeLocally" mono={{ lane: laneName, base }} />;
    case "mergePullRequest":
      return pullRequest
        ? t(pullRequest.checks === "Pending" ? "repositories.git.description.mergePullRequestChecksRunning" : "repositories.git.description.mergePullRequest", {
            number: pullRequest.number,
            title: pullRequest.title
          })
        : t("repositories.git.description.noPullRequest");
  }
}

const runTitleMaxLength = 80;

export function wholeWords(title: string): string {
  if (title.length < runTitleMaxLength) {
    return title;
  }

  const cut = title.lastIndexOf(" ");
  return cut > 0 ? title.slice(0, cut).replace(/[\s,;:.\-–—]+$/u, "") : title;
}

function chatTitle(lane: LaneEntry): string | null {
  const titled = [...lane.runs].reverse().find((run) => run.title && run.title.trim().length > 0);
  const title = titled?.title?.trim();
  return title ? wholeWords(title) : null;
}

function useCommitMessageDefault(lane: GitDialogLane, mode: GitDialogMode): string {
  const tasks = useStore(tasksStore).byId;
  return defaultCommitMessage({
    repositoryId: lane.entry.repositoryId,
    laneIds: [lane.entry.id, lane.radarLaneId],
    tasks: Object.values(tasks),
    fallback: mode === "commit" ? "" : mode === "mergeLocally" ? t("repositories.git.mergeCommitMessage", { lane: lane.entry.name }) : lane.entry.name
  });
}

function pullRequestTitleFor(lane: LaneEntry, status: LaneGitStatus): string {
  return chatTitle(lane) ?? status.commitSubjects[0] ?? lane.name;
}

function pullRequestBodyFor(lane: LaneEntry, status: LaneGitStatus, pendingCommit: string | null): string {
  const subjects = pendingCommit ? [...status.commitSubjects, pendingCommit] : status.commitSubjects;
  const lines: string[] = [];
  const prompt = chatTitle(lane);
  if (prompt) {
    lines.push(prompt, "");
  }

  if (subjects.length > 0) {
    lines.push(`## ${t("repositories.git.pullRequestCommitsHeading")}`, "", ...subjects.map((subject) => `- ${subject}`));
  }

  return lines.join("\n").trim();
}

export function GitDialog({ mode, lane, status, pullRequest, initialMethod = "Merge", onClose }: GitDialogProps) {
  const open = mode !== null;
  const [busy, setBusy] = useState(false);
  const [edited, setEdited] = useState(false);
  const [confirmingDiscard, setConfirmingDiscard] = useState(false);
  const requestClose = () => (edited ? setConfirmingDiscard(true) : onClose());
  const keepOpenWhileBusy = (event: Event) => {
    if (busy) {
      event.preventDefault();
    }
  };
  const keepOpenWhileSearching = (event: Event) => {
    keepOpenWhileBusy(event);
    if (event.target instanceof HTMLInputElement && event.target.closest("[data-commit-files]")) {
      event.preventDefault();
    }
  };
  const shownMode = useRetainedValue(mode);
  const liveWide = mode !== null && mode !== "mergePullRequest" && status.uncommittedFiles.length > 0;
  const wide = useRetainedValue(open && !busy ? liveWide : null) ?? false;
  const focusCommitMessage = (event: Event) => {
    const message = event.currentTarget instanceof HTMLElement ? event.currentTarget.querySelector<HTMLTextAreaElement>("#git-commit-message") : null;
    if (message) {
      event.preventDefault();
      message.focus();
      message.setSelectionRange(message.value.length, message.value.length);
    }
  };
  return (
    <>
      <Dialog open={open} onOpenChange={(next) => !next && !busy && requestClose()}>
        <DialogContent
          showCloseButton={false}
          onOpenAutoFocus={focusCommitMessage}
          onEscapeKeyDown={keepOpenWhileSearching}
          onInteractOutside={keepOpenWhileBusy}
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
              onCancel={requestClose}
              onBusyChange={setBusy}
              onEditedChange={setEdited}
            />
          )}
        </DialogContent>
      </Dialog>
      <ConfirmDialog
        open={open && confirmingDiscard}
        title={t("repositories.git.discardText.title")}
        body={t("repositories.git.discardText.body")}
        confirmLabel={t("repositories.git.discardText.confirm")}
        cancelLabel={t("repositories.git.discardText.keep")}
        tone="danger"
        onConfirm={() => {
          setConfirmingDiscard(false);
          onClose();
        }}
        onCancel={() => setConfirmingDiscard(false)}
      />
    </>
  );
}

function GitDialogBody({
  mode,
  lane,
  status: liveStatus,
  pullRequest,
  initialMethod,
  onClose,
  onCancel,
  onBusyChange,
  onEditedChange
}: GitDialogProps & {
  mode: GitDialogMode;
  initialMethod: PullRequestMergeMethod;
  onCancel: () => void;
  onBusyChange: (busy: boolean) => void;
  onEditedChange: (edited: boolean) => void;
}) {
  const [submittedStatus, setSubmittedStatus] = useState<LaneGitStatus | null>(null);
  const status = submittedStatus ?? liveStatus;
  const repositoryId = lane.entry.repositoryId;
  const files = status.uncommittedFiles;
  const committing = mode !== "mergePullRequest" && files.length > 0;
  const [selected, setSelected] = useState<Set<string>>(() => new Set(files.map((file) => file.path)));
  const suggestedMessage = useCommitMessageDefault(lane, mode);
  const [message, setMessage] = useState(suggestedMessage);
  const [title, setTitle] = useState(() => pullRequestTitleFor(lane.entry, status));
  const [body, setBody] = useState(() => pullRequestBodyFor(lane.entry, status, committing && suggestedMessage ? suggestedMessage : null));
  const [initialText] = useState({ message, title, body });
  const typed = (text: string, initial: string) => text.trim().length > 0 && text !== initial;
  const edited =
    (committing && typed(message, initialText.message)) ||
    (mode === "pullRequest" && (typed(title, initialText.title) || typed(body, initialText.body)));
  useEffect(() => {
    onEditedChange(edited);
    return () => onEditedChange(false);
  }, [edited, onEditedChange]);
  const resolver = useResolverText(lane.entry);
  const [draft, setDraft] = useState(false);
  const [method, setMethod] = useState<PullRequestMergeMethod>(initialMethod);
  const [deleteBranch, setDeleteBranch] = useState(true);
  const [removeAfter, setRemoveAfter] = useState(false);
  const [busy, setBusyState] = useState(false);
  const setBusy = (next: boolean) => {
    setBusyState(next);
    onBusyChange(next);
  };
  const [output, setOutput] = useState<string | null>(null);
  const [updatedFrom, setUpdatedFrom] = useState<LaneGitStatus | null>(null);
  const [updateConflict, setUpdateConflict] = useState<UpdateConflict | null>(null);

  const willCommit = committing && selected.size > 0;
  const leftOut = committing ? files.length - selected.size : 0;
  const partialPullRequest = mode === "pullRequest" && leftOut > 0;
  const blocker = mode === "mergeLocally" && status.localMergeBlocker && status.localMergeBlocker.code !== behindBaseCode && !(status.aheadOfBase === 0 && willCommit)
    ? displayTextToString(status.localMergeBlocker)
    : null;
  const readiness = mode === "mergeLocally"
    ? mergeReadiness({ status, radarLane: lane.entry.radarLane, updateConflict, updated: updatedFrom === liveStatus, blocked: blocker !== null })
    : null;
  const mergeReady = readiness === null || readiness.kind === "upToDate" || readiness.kind === "blocked";
  const nothingToShip = mode === "commit" ? !willCommit : mode !== "mergePullRequest" && status.aheadOfBase === 0 && !willCommit;
  const invalid =
    (willCommit && message.trim().length === 0) ||
    (mode === "pullRequest" && title.trim().length === 0) ||
    (mode === "mergePullRequest" && !pullRequest) ||
    partialPullRequest;
  const disabled = busy || status.agentRunning || blocker !== null || nothingToShip || invalid;
  const preconditionDisabled = busy || status.agentRunning;

  const primaryLabel = t(willCommit ? commitAndActionLabels[mode] : titles[mode]);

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
    } catch (error) {
      toast.error(problemText(error, t("repositories.git.laneDeleteFailed")));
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
          setOutput(displayTextToString(commit.output) || t("repositories.git.commitFailed"));
          setSubmittedStatus(null);
          await afterLaneGit(repositoryId, lane.radarLaneId);
          return;
        }
      }

      if (mode === "commit") {
        await afterLaneGit(repositoryId, lane.radarLaneId);
        onClose();
        toast.success(t("repositories.git.committed", { count: selected.size }));
        return;
      }

      if (mode === "pullRequest") {
        const created = await client.createPullRequest(repositoryId, lane.radarLaneId, { title: title.trim(), body, confirmed: true, draft });
        await afterLaneGit(repositoryId, lane.radarLaneId);
        onClose();
        toast.success(t("repositories.git.pullRequestCreated"), { description: created.url });
        return;
      }

      const result = mode === "mergeLocally"
        ? await client.mergeLaneLocally(repositoryId, lane.radarLaneId)
        : await client.mergePullRequest(repositoryId, lane.radarLaneId, { method, deleteBranch });
      await afterLaneGit(repositoryId, lane.radarLaneId);
      if (result.outcome !== "Succeeded") {
        setOutput(displayTextToString(result.output) || t("repositories.git.mergeFailed"));
        setSubmittedStatus(null);
        return;
      }

      onClose();
      toast.success(
        mode === "mergeLocally"
          ? t("repositories.git.mergedLocally", { lane: lane.entry.name, base: status.baseBranch })
          : t("repositories.git.pullRequestMerged", { number: pullRequest?.number ?? "" })
      );
      await finishRemoval();
    } catch (error) {
      setOutput(problemText(error, t("repositories.git.actionFailed", { action: t(titles[mode]) })));
      setSubmittedStatus(null);
      await afterLaneGit(repositoryId, lane.radarLaneId).catch(() => undefined);
    } finally {
      setBusy(false);
    }
  };

  const updateFromBase = async () => {
    const from = liveStatus;
    setBusy(true);
    setOutput(null);
    try {
      const result = await requireClient().updateLaneFromBase(repositoryId, lane.radarLaneId);
      await afterLaneGit(repositoryId, lane.radarLaneId);
      if (result.outcome === "Succeeded") {
        setUpdatedFrom(from);
      } else if (result.outcome === "Conflict") {
        setUpdateConflict({ files: result.conflictedFiles, resolvePrompt: result.resolvePrompt });
      } else {
        setOutput(displayTextToString(result.output) || t("repositories.git.updateFailed"));
      }
    } catch (error) {
      setOutput(problemText(error, t("repositories.git.actionFailed", { action: t("repositories.lane.git.update.label", { base: status.baseBranch }) })));
    } finally {
      setBusy(false);
    }
  };

  const resolveWithAgent = async () => {
    if (readiness?.kind !== "conflict") {
      return;
    }

    setBusy(true);
    setOutput(null);
    try {
      await askAgentToResolve(lane.entry, readiness.resolvePrompt ?? baseConflictPrompt({ baseBranch: status.baseBranch, files: readiness.files }));
      setBusy(false);
      onClose();
    } catch (error) {
      setBusy(false);
      toast.error(errorMessage(error, t("radar.lanes.askFailed")));
    }
  };

  const primary = (() => {
    switch (readiness?.kind) {
      case "behind":
        return {
          label: t("repositories.lane.git.update.label", { base: status.baseBranch }),
          icon: <RefreshCw aria-hidden="true" />,
          loadingLabel: t("repositories.lane.git.update.busy"),
          disabled: preconditionDisabled,
          run: updateFromBase
        };
      case "conflict":
        return {
          label: t("repositories.git.merge.resolve"),
          icon: <Sparkles aria-hidden="true" />,
          loadingLabel: t("repositories.git.merge.asking"),
          disabled: preconditionDisabled,
          run: resolveWithAgent
        };
      default:
        return { label: primaryLabel, icon: null, loadingLabel: t("repositories.git.working"), disabled, run: submit };
    }
  })();

  const description = modeDescription(mode, status, pullRequest, status.branch ?? lane.entry.branch ?? lane.entry.name);
  const submitWithKeyboard = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key === "Enter" && (event.metaKey || event.ctrlKey) && !event.nativeEvent.isComposing) {
      event.preventDefault();
      if (!primary.disabled) {
        void primary.run();
      }
    }
  };

  const note = readiness ? <MergeReadinessNote readiness={readiness} status={status} lane={status.branch ?? lane.entry.branch ?? lane.entry.name} resolver={resolver} /> : null;

  const fields = (
    <>
      {status.agentRunning && (
        <Callout role="alert" tone="warning">
          {t("repositories.git.agentRunning")}
        </Callout>
      )}
      {committing && (
        <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0" aria-label={t("repositories.git.commitGroup")}>
          <legend className="sr-only">
            {t("repositories.git.commitLegend", { selected: selected.size, count: files.length })}
          </legend>
          <Field id="git-commit-message" label={t("repositories.git.commitMessage")}>
            <Textarea
              id="git-commit-message"
              value={message}
              placeholder={t("repositories.git.commitMessagePlaceholder")}
              onChange={(event) => setMessage(event.target.value)}
              disabled={busy}
            />
          </Field>
        </fieldset>
      )}
      {mode === "pullRequest" && (
        <>
          <Field id="pull-request-title" label={t("repositories.git.pullRequestTitle")}>
            <Input id="pull-request-title" value={title} maxLength={256} onChange={(event) => setTitle(event.target.value)} disabled={busy} />
          </Field>
          <Field id="pull-request-body" label={t("repositories.git.pullRequestBody")}>
            <Textarea id="pull-request-body" value={body} maxLength={65536} onChange={(event) => setBody(event.target.value)} disabled={busy} />
          </Field>
          <label className="flex items-center gap-2">
            <Checkbox checked={draft} onCheckedChange={(checked) => setDraft(checked === true)} disabled={busy} />
            {t("repositories.git.draft")}
          </label>
        </>
      )}
      {mode === "mergePullRequest" && (
        <>
          <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
            <legend className="mb-2 text-xs text-muted-foreground">{t("repositories.git.mergeMethod")}</legend>
            <RadioGroup
              name="merge-method"
              value={method}
              onValueChange={(value) => setMethod(value as PullRequestMergeMethod)}
              disabled={busy}
              className="gap-2"
            >
              {(Object.keys(methodLabels) as PullRequestMergeMethod[]).map((value) => (
                <label key={value} className="flex items-center gap-2">
                  <RadioGroupItem value={value} />
                  {t(methodLabels[value])}
                </label>
              ))}
            </RadioGroup>
          </fieldset>
          <label className="flex items-center gap-2">
            <Checkbox checked={deleteBranch} onCheckedChange={(checked) => setDeleteBranch(checked === true)} disabled={busy} />
            {t("repositories.git.deleteRemoteBranch")}
          </label>
        </>
      )}
      {(mode === "mergeLocally" || mode === "mergePullRequest") && (
        <label className="flex items-start gap-2">
          <Checkbox
            checked={removeAfter}
            onCheckedChange={(checked) => setRemoveAfter(checked === true)}
            disabled={busy}
            className="mt-0.5"
          />
          <span>
            {t("repositories.git.deleteLaneAfterwards")}
            <small className="block text-muted-foreground">{t("repositories.git.deleteLaneAfterwardsHint")}</small>
          </span>
        </label>
      )}
      {partialPullRequest && (
        <p role="alert" className="text-text">
          {t("repositories.git.pullRequestNeedsAllFiles", { count: leftOut })}
        </p>
      )}
      {mode === "mergeLocally" && mergeReady && leftOut > 0 && !nothingToShip && (
        <p className="text-muted-foreground">{t("repositories.git.leftOutOfMerge", { count: leftOut, base: status.baseBranch })}</p>
      )}
      {nothingToShip && !blocker && mergeReady && (
        <EmptyState size="sm" title={mode === "commit" ? t("repositories.git.nothingToCommit") : t("repositories.git.nothingAhead", { base: status.baseBranch })} />
      )}
      {output && (
        <Callout role="alert" tone="error" title={t("repositories.git.stopped")}>
          <CodeBlock className="mt-1">{output}</CodeBlock>
        </Callout>
      )}
    </>
  );

  return (
    <div className="contents" data-submit-scope="" onKeyDown={submitWithKeyboard}>
      <DialogHeader>
        <DialogTitle>{t(titles[mode])}</DialogTitle>
        <DialogDescription className="mt-1">{description}</DialogDescription>
      </DialogHeader>
      {committing ? (
        <div className={note ? "grid min-h-0 grid-rows-[auto_minmax(0,1fr)_auto] gap-4" : "grid min-h-0 grid-rows-[minmax(0,1fr)_auto] gap-4"}>
          {note}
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
        <div className="grid max-h-[60vh] gap-4 overflow-y-auto">
          {note}
          {fields}
        </div>
      )}
      <DialogFooter>
        <Button variant="ghost" onClick={onCancel} disabled={busy}>
          {t("common.cancel")}
        </Button>
        <Button
          variant="default"
          onClick={() => void primary.run()}
          disabled={primary.disabled && !busy}
          loading={busy}
          loadingLabel={primary.loadingLabel}
        >
          {primary.icon}
          {primary.label}
        </Button>
      </DialogFooter>
    </div>
  );
}
