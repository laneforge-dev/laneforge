import { useEffect, useRef, useState, type ReactElement, type ReactNode } from "react";
import { ArrowDownToLine, ArrowUpFromLine, ChevronDown, FileDiff, GitCommitHorizontal, GitMerge, GitPullRequest, RefreshCw, Sparkles } from "lucide-react";
import { toast } from "sonner";
import { Skeleton } from "@/components/ui/skeleton";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import { displayTextToString, t, type MessageKey } from "@/i18n";
import type { LaneGitResult, LaneGitStatus, LanePullRequestStatus, PullRequestMergeMethod } from "../../../api/types/laneGit";
import { ConfirmDialog } from "../../../components/ConfirmDialog";
import { Hint } from "../../../components/Hint";
import { FitLabels, type FitLabel } from "../../../components/FitLabels";
import { IconAction } from "../../../components/IconAction";
import { CodeBlock, InlineCode } from "../../../components/Code";
import { StatusIcon } from "../../../components/StatusIcon";
import { requireClient } from "../../../state/stores";
import type { LaneEntry } from "../../../domain/lanes/laneModel";
import { GitDialog, type GitDialogMode } from "./GitDialog";
import { LaneAlerts } from "./LaneAlerts";
import { PlainMono } from "./PlainMono";
import { openResolveRequest } from "../../../domain/laneGit/resolveRequest";
import { useResolverText } from "../../../domain/laneGit/useResolverText";
import {
  afterLaneGit,
  askAgentToResolve,
  errorMessage,
  openInEditor,
  resolvePrompt,
  runLaneGit,
  type LaneConflict,
  type LaneGitFailure
} from "../../../domain/laneGit/laneGitActions";
import { refreshLaneGitStatus, useLaneGit } from "../../../domain/laneGit/laneGitStore";
import { useRetainedValue } from "../../../lib/useRetainedValue";
import { headerPrimaryAttribute } from "../../../components/HeaderAction";
import { ariaKeyShortcuts } from "@/lib/keys";
import { commandKeys } from "../../../components/keyboard/shortcutKeys";
import type { AppCommandId } from "../../../app/appCommands";
import type { LaneDiscardAction } from "../../../domain/radar/laneMenu";
import { useLaneCommands } from "../useLaneCommands";
import type { LaneGitCommand } from "../../../domain/laneGit/laneGitRequest";
import { baseConflictPrompt, laneBaseConflict, operationConflict, operationProgressText, type LaneBaseConflict } from "../../../domain/radar/baseConflicts";

const mergePollMs = 4_000;
const proportionalCharacterScale = 0.8;
const operationIcon = <StatusIcon tone="warning" icon={GitMerge} className="size-3" />;
const operationFrame = { className: "h-6 gap-1 rounded-md bg-raised px-1.5", width: "1.75rem" };

interface LaneGitPanelProps {
  lane: LaneEntry;
  radarLaneId: string;
  revision: string;
  menuCommands?: boolean;
}

export interface LaneGitPanel {
  status: ReactNode;
  alerts: ReactNode;
  operation: ReactNode;
  toolbar: ReactNode;
  actions: ReactNode;
  dialogs: ReactNode;
  ready: boolean;
  canPush: boolean;
  run: (command: LaneGitCommand) => string | null;
  requestDiscard: (paths: string[]) => void;
  discard: LaneDiscardAction | null;
}

type GitAction = "update" | "pull" | "push" | "abort";

function isMergedIntoBase(status: LaneGitStatus, mergedAt: string | null | undefined): boolean {
  return Boolean(mergedAt) && status.aheadOfBase === 0;
}

function StatusStrip({ status, merged }: { status: LaneGitStatus; merged: boolean }) {
  const uncommitted = status.uncommittedFiles.length;
  const baseText = t("repositories.lane.git.base", { ahead: String(status.aheadOfBase), behind: String(status.behindBase), base: status.baseBranch });
  const upstreamText = t("repositories.lane.git.upstream", { ahead: String(status.aheadOfUpstream), behind: String(status.behindUpstream) });
  const uncommittedText = t("repositories.lane.git.uncommitted", { count: uncommitted });
  const parts: FitLabel[] = [
    ...(merged
      ? []
      : [{
          key: "base",
          attributes: { "data-git-base": "" },
          full: baseText,
          compact: t("repositories.lane.git.counts", { ahead: String(status.aheadOfBase), behind: String(status.behindBase) }),
          hint: t("repositories.lane.git.baseHint", { ahead: status.aheadOfBase, behind: status.behindBase, base: status.baseBranch })
        }]),
    ...(uncommitted > 0
      ? [{
          key: "uncommitted",
          attributes: { "data-git-uncommitted": "" },
          full: uncommittedText,
          compact: String(uncommitted),
          hint: t("repositories.lane.git.uncommittedHint", { count: uncommitted }),
          icon: <FileDiff aria-hidden="true" className="size-3 flex-none" />,
          className: "text-text"
        }]
      : []),
    ...(status.upstream
      ? [{
          key: "upstream",
          attributes: { "data-git-upstream": "" },
          full: upstreamText,
          compact: t("repositories.lane.git.counts", { ahead: String(status.aheadOfUpstream), behind: String(status.behindUpstream) }),
          hint: t("repositories.lane.git.upstreamHint", { ahead: status.aheadOfUpstream, behind: status.behindUpstream, upstream: status.upstream })
        }]
      : [])
  ];
  return (
    <span data-git-status-strip="" className="flex shrink-[1000000] flex-nowrap items-center gap-x-3 whitespace-nowrap font-mono text-xs text-muted-foreground" aria-label={t("repositories.lane.git.statusLabel")}>
      {merged && <span>{t("repositories.lane.git.merged", { base: status.baseBranch })}</span>}
      <FitLabels labels={parts} className="shrink-[100]" attributes={{ "data-git-counts": "" }} />
    </span>
  );
}

function OperationChip({ status, onOpen }: { status: LaneGitStatus; onOpen: () => void }) {
  const rebase = status.operation === "Rebase";
  const conflict = operationConflict(status.operation, status.conflictedFiles.length);
  const label = conflict ? operationProgressText(conflict) : "";
  const compact = conflict && conflict.files > 0 ? String(conflict.files) : "";
  const explanation = [
    t(rebase ? "repositories.lane.git.banner.rebase" : "repositories.lane.git.banner.merge"),
    status.conflictMarkersRemain
      ? t("repositories.lane.git.banner.markers", { count: status.conflictedFiles.length })
      : t("repositories.lane.git.banner.noMarkers"),
    t("repositories.lane.git.banner.wait"),
    t("repositories.lane.git.chip.open")
  ].join(" ");
  return (
    <Hint label={<span className="block max-w-80">{explanation}</span>} side="bottom">
      <Button
        variant="ghost"
        size="xs"
        data-git-operation={status.operation}
        aria-label={label}
        className="h-6 min-h-6 shrink-[1000] justify-start rounded-md p-0 font-sans text-xs text-text hover:shadow-none"
        onClick={onOpen}
      >
        <FitLabels labels={[{ key: "operation", full: label, compact, leading: operationIcon, frame: operationFrame }]} characterScale={proportionalCharacterScale} />
      </Button>
    </Hint>
  );
}

function ConflictDialog({
  conflict: openConflict,
  mergeInProgress,
  resolver,
  onAskAgent,
  onOpenEditor,
  onClose
}: {
  conflict: LaneConflict | null;
  mergeInProgress: boolean;
  resolver: string | null;
  onAskAgent: () => void;
  onOpenEditor: () => void;
  onClose: () => void;
}) {
  const conflict = useRetainedValue(openConflict);
  return (
    <Dialog open={openConflict !== null} onOpenChange={(next) => !next && onClose()}>
      <DialogContent role="alertdialog" showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>{t("repositories.lane.git.conflict.title", { action: conflict?.title ?? "" })}</DialogTitle>
          <DialogDescription className="mt-1">
            {t(mergeInProgress ? "repositories.lane.git.conflict.bodyInProgress" : "repositories.lane.git.conflict.body")}
          </DialogDescription>
        </DialogHeader>
        <ul className="m-0 grid max-h-48 list-none gap-1 overflow-y-auto rounded-lg bg-raised/60 p-3" aria-label={t("repositories.lane.git.conflict.files")}>
          {conflict?.files.map((file) => (
            <li key={file}>
              <InlineCode>{file}</InlineCode>
            </li>
          ))}
        </ul>
        {resolver && <p className="text-xs text-muted-foreground">{resolver}</p>}
        <DialogFooter>
          <Button variant="ghost" onClick={onClose}>
            {t("repositories.lane.git.conflict.later")}
          </Button>
          {mergeInProgress && <Button variant="outline" onClick={onOpenEditor}>{t("repositories.lane.git.conflict.yourself")}</Button>}
          <Button variant="default" onClick={onAskAgent}>
            {t("repositories.lane.git.conflict.agent")}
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
          <DialogTitle>{t("repositories.lane.git.failure.title", { action: failure?.title ?? "" })}</DialogTitle>
          <DialogDescription className="mt-1">{t("repositories.lane.git.failure.body")}</DialogDescription>
        </DialogHeader>
        <CodeBlock className="max-h-64">{failure?.output}</CodeBlock>
        <DialogFooter>
          <Button variant="default" onClick={onClose} autoFocus>
            {t("common.close")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function keysOf(command: AppCommandId): string[] | undefined {
  return commandKeys(command)?.keys;
}

function ariaKeysOf(command: AppCommandId): string | undefined {
  const keys = keysOf(command);
  return keys ? ariaKeyShortcuts(keys) : undefined;
}

function MenuTriggerHint({ label, command, children }: { label: string; command: AppCommandId; children: ReactElement }) {
  return (
    <Hint label={label} keys={keysOf(command)}>
      {children}
    </Hint>
  );
}

const splitTrigger = "rounded-l-none border-l-0 w-6";

function gitHubReason(pullRequestStatus: LanePullRequestStatus | null, hasRemote: boolean): string {
  if (!hasRemote) {
    return t("repositories.lane.git.reason.noRemote");
  }

  return pullRequestStatus?.message ?? t("repositories.lane.git.reason.gitHubUnavailable");
}

function ShipButton({
  status,
  pullRequestStatus,
  disabled,
  reason,
  optionsOpen,
  onOptionsOpenChange,
  onOpen
}: {
  status: LaneGitStatus;
  pullRequestStatus: LanePullRequestStatus | null;
  disabled: boolean;
  reason: string | null;
  optionsOpen: boolean;
  onOptionsOpenChange: (open: boolean) => void;
  onOpen: (mode: GitDialogMode, method?: PullRequestMergeMethod) => void;
}) {
  const gitHubReady = pullRequestStatus?.gitHub === "Available";
  const openPullRequest = pullRequestStatus?.pullRequest?.state === "Open" ? pullRequestStatus.pullRequest : null;

  if (openPullRequest) {
    const notMergeable = openPullRequest.mergeable === false;
    const checksFailing = openPullRequest.checks === "Failing";
    const mergeReason =
      reason ??
      (!gitHubReady
        ? gitHubReason(pullRequestStatus, status.hasRemote)
        : notMergeable
          ? t("repositories.lane.git.reason.notMergeable")
          : checksFailing
            ? t("repositories.lane.git.reason.checksFailing")
            : null);
    const mergeDisabled = disabled || !gitHubReady || notMergeable || checksFailing;
    return (
      <div className="flex" {...{ [headerPrimaryAttribute]: "" }}>
        <IconAction
          label={t("repositories.git.title.mergePullRequest")}
          reason={mergeReason}
          outlined
          size="icon-sm"
          className="rounded-r-none"
          disabled={mergeDisabled}
          keys={keysOf("ship-lane")}
          onClick={() => onOpen("mergePullRequest", "Merge")}
        >
          <GitMerge aria-hidden="true" />
        </IconAction>
        <DropdownMenu open={optionsOpen && !mergeDisabled} onOpenChange={onOptionsOpenChange}>
          <MenuTriggerHint label={t("repositories.lane.git.mergeOptions")} command="ship-options">
            <DropdownMenuTrigger asChild>
              <Button variant="outline" size="icon-sm" className={splitTrigger} disabled={mergeDisabled} aria-label={t("repositories.lane.git.mergeOptions")} aria-keyshortcuts={ariaKeysOf("ship-options")}>
                <ChevronDown aria-hidden="true" />
              </Button>
            </DropdownMenuTrigger>
          </MenuTriggerHint>
          <DropdownMenuContent align="end">
            <DropdownMenuItem onSelect={() => onOpen("mergePullRequest", "Merge")}>{t("repositories.lane.git.mergeCommit")}</DropdownMenuItem>
            <DropdownMenuItem onSelect={() => onOpen("mergePullRequest", "Squash")}>{t("repositories.lane.git.squash")}</DropdownMenuItem>
            <DropdownMenuItem onSelect={() => onOpen("mergePullRequest", "Rebase")}>{t("repositories.lane.git.rebase")}</DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </div>
    );
  }

  const nothingToShip = status.aheadOfBase === 0 && status.uncommittedFiles.length === 0;
  const shipReason = reason ?? (nothingToShip ? t("repositories.lane.git.reason.nothingToShip", { base: status.baseBranch }) : null);
  const shipDisabled = disabled || nothingToShip;
  const primary: GitDialogMode = gitHubReady ? "pullRequest" : "mergeLocally";
  const hasOptions = primary === "pullRequest" || status.hasRemote;
  return (
    <div className="flex" {...{ [headerPrimaryAttribute]: "" }}>
      <IconAction
        label={t(primary === "pullRequest" ? "repositories.git.title.pullRequest" : "repositories.git.title.mergeLocally")}
        reason={shipReason}
        outlined
        size="icon-sm"
        className={hasOptions ? "rounded-r-none" : undefined}
        disabled={shipDisabled}
        keys={keysOf("ship-lane")}
        onClick={() => onOpen(primary)}
      >
        {primary === "pullRequest" ? <GitPullRequest aria-hidden="true" /> : <GitMerge aria-hidden="true" />}
      </IconAction>
      {hasOptions && <DropdownMenu open={optionsOpen && !shipDisabled} onOpenChange={onOptionsOpenChange}>
        <MenuTriggerHint label={t("repositories.lane.git.moreWays")} command="ship-options">
          <DropdownMenuTrigger asChild>
            <Button variant="outline" size="icon-sm" className={splitTrigger} disabled={shipDisabled} aria-label={t("repositories.lane.git.moreWays")} aria-keyshortcuts={ariaKeysOf("ship-options")}>
              <ChevronDown aria-hidden="true" />
            </Button>
          </DropdownMenuTrigger>
        </MenuTriggerHint>
        <DropdownMenuContent align="end" className="max-w-[320px]">
          {primary === "pullRequest" ? (
            <DropdownMenuItem onSelect={() => onOpen("mergeLocally")}>{t("repositories.lane.git.mergeLocallyInto", { base: status.baseBranch })}</DropdownMenuItem>
          ) : (
            <>
              <DropdownMenuItem disabled>{t("repositories.git.title.pullRequest")}</DropdownMenuItem>
              <DropdownMenuLabel className="font-normal text-muted-foreground">{gitHubReason(pullRequestStatus, status.hasRemote)}</DropdownMenuLabel>
            </>
          )}
        </DropdownMenuContent>
      </DropdownMenu>}
    </div>
  );
}

function primaryShip(
  status: LaneGitStatus,
  pullRequestStatus: LanePullRequestStatus | null,
  blocked: boolean
): { mode: GitDialogMode; method?: PullRequestMergeMethod } | null {
  if (blocked) {
    return null;
  }

  const gitHubReady = pullRequestStatus?.gitHub === "Available";
  const openPullRequest = pullRequestStatus?.pullRequest?.state === "Open" ? pullRequestStatus.pullRequest : null;
  if (openPullRequest) {
    return gitHubReady && openPullRequest.mergeable !== false && openPullRequest.checks !== "Failing" ? { mode: "mergePullRequest", method: "Merge" } : null;
  }

  if (status.aheadOfBase === 0 && status.uncommittedFiles.length === 0) {
    return null;
  }

  return { mode: gitHubReady ? "pullRequest" : "mergeLocally" };
}

const actionTitles: Record<GitAction, MessageKey> = {
  update: "repositories.lane.git.update.title",
  pull: "repositories.lane.git.pull.title",
  push: "repositories.lane.git.push.title",
  abort: "repositories.lane.git.abort.title"
};

export function useLaneGitPanel({ lane, radarLaneId, revision, menuCommands = true }: LaneGitPanelProps): LaneGitPanel {
  const repositoryId = lane.repositoryId;
  const git = useLaneGit(repositoryId, radarLaneId, revision);
  const [dialog, setDialog] = useState<{ mode: GitDialogMode; method?: PullRequestMergeMethod } | null>(null);
  const [conflict, setConflict] = useState<LaneConflict | null>(null);
  const [failure, setFailure] = useState<LaneGitFailure | null>(null);
  const [discarding, setDiscarding] = useState<string[] | null>(null);
  const [busy, setBusy] = useState<GitAction | null>(null);
  const [confirmingAbort, setConfirmingAbort] = useState(false);
  const resolver = useResolverText(lane);
  const [shipOptionsOpen, setShipOptionsOpen] = useState(false);
  const conflictSource = useRef<GitAction | null>(null);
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
  const actionTitle = (action: GitAction) => (action === "update" ? t("repositories.lane.git.update.label", { base: status?.baseBranch ?? "" }) : t(actionTitles[action]));
  const run = async (action: GitAction, success: string, operation: () => Promise<LaneGitResult>) => {
    setBusy(action);
    conflictSource.current = action;
    try {
      await runLaneGit(repositoryId, radarLaneId, { title: actionTitle(action), success }, operation, handlers);
    } finally {
      setBusy(null);
    }
  };

  const client = () => requireClient();
  const update = () =>
    void run("update", t("repositories.lane.git.update.done", { base: status?.baseBranch ?? "" }), () => client().updateLaneFromBase(repositoryId, radarLaneId));
  const pull = () => void run("pull", t("repositories.lane.git.pull.done"), () => client().pullLane(repositoryId, radarLaneId));
  const push = () => void run("push", t("repositories.lane.git.push.done"), () => client().pushLane(repositoryId, radarLaneId));
  const abortMerge = () => {
    setConfirmingAbort(false);
    void run("abort", t("repositories.lane.git.abort.done"), () => client().abortLaneMerge(repositoryId, radarLaneId));
  };

  const askAgent = async () => {
    const current = conflict;
    setConflict(null);
    if (!current || !status) {
      return;
    }

    const source = conflictSource.current === "pull" ? (status.upstream ?? "origin") : status.baseBranch;
    try {
      await askAgentToResolve(lane, current.resolvePrompt ?? resolvePrompt(source, current.files, current.title));
    } catch (error) {
      toast.error(errorMessage(error, t("repositories.lane.git.conflict.askFailed")));
    }
  };

  const openConflictsInEditor = async () => {
    const current = conflict;
    setConflict(null);
    if (!current) {
      return;
    }

    await openInEditor(repositoryId, radarLaneId, current.files[0]);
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
      if (result.outcome !== "Succeeded") {
        setFailure({ title: t("repositories.lane.git.discard.title"), output: displayTextToString(result.output) });
      }
    } catch (error) {
      toast.error(errorMessage(error, t("repositories.lane.git.discard.failed")));
    }
  };

  const blocked = !status || merging || status.agentRunning || busy !== null;
  const blockedTitle = status?.agentRunning
    ? t("repositories.lane.git.blocked.agent")
    : merging
      ? t("repositories.lane.git.blocked.merge")
      : busy !== null
        ? t("repositories.lane.git.blocked.busy")
        : null;
  const pullRequest = git.pullRequest?.pullRequest ?? null;
  const merged = status !== null && isMergedIntoBase(status, lane.radarLane?.mergedAt);
  const baseConflict = merging || merged ? null : laneBaseConflict(lane.radarLane);
  const resolveBaseConflict = async (current: LaneBaseConflict) => {
    try {
      await askAgentToResolve(lane, baseConflictPrompt(current));
    } catch (error) {
      toast.error(errorMessage(error, t("repositories.lane.git.conflict.askFailed")));
    }
  };

  const statusStrip = status ? <StatusStrip status={status} merged={merged} /> : null;
  const alerts = status ? <LaneAlerts pullRequest={pullRequest} baseConflict={baseConflict} /> : null;

  const toolbar = status ? (
    <>
      {baseConflict && (
        <IconAction label={t("repositories.lane.git.resolve")} reason={blockedTitle} size="icon-sm" onClick={() => openResolveRequest({ lane, baseBranch: baseConflict.baseBranch, fileCount: baseConflict.files.length, start: () => resolveBaseConflict(baseConflict) })} disabled={blocked}>
          <Sparkles aria-hidden="true" />
        </IconAction>
      )}
      {status.behindBase > 0 && !merged && (
        <IconAction
          label={t("repositories.lane.git.update.label", { base: status.baseBranch })}
          reason={blockedTitle}
          size="icon-sm"
          className={baseConflict ? "@max-[760px]/topbar:hidden" : undefined}
          onClick={update}
          disabled={blocked && busy !== "update"}
          loading={busy === "update"}
          loadingLabel={t("repositories.lane.git.update.busy")}
        >
          <RefreshCw aria-hidden="true" />
        </IconAction>
      )}
      {status.upstream && status.behindUpstream > 0 && (
        <IconAction
          label={t("repositories.lane.git.pull.title")}
          reason={blockedTitle}
          size="icon-sm"
          onClick={pull}
          disabled={blocked && busy !== "pull"}
          loading={busy === "pull"}
          loadingLabel={t("repositories.lane.git.pull.busy")}
        >
          <ArrowDownToLine aria-hidden="true" />
        </IconAction>
      )}
    </>
  ) : null;

  const nothingToPush = status !== null && ((status.upstream !== null && status.aheadOfUpstream === 0) || (status.upstream === null && status.aheadOfBase === 0));
  const pushDisabled = !status || (blocked && busy !== "push") || nothingToPush;
  const commitReason = blockedTitle ?? (status?.uncommittedFiles.length === 0 ? t("repositories.lane.git.reason.noChanges") : null);
  const pushReason = blockedTitle ?? (nothingToPush ? t("repositories.lane.git.reason.nothingToPush") : null);

  const commitDisabled = !status || blocked || status.uncommittedFiles.length === 0;
  const openShipDialog = () => {
    const ship = status ? primaryShip(status, git.pullRequest, blocked) : null;
    if (ship) {
      setDialog(ship);
    }
  };

  useLaneCommands(
    menuCommands
      ? {
          "commit-lane": () => !commitDisabled && setDialog({ mode: "commit" }),
          "push-lane": () => status?.hasRemote && !pushDisabled && push(),
          "ship-lane": openShipDialog,
          "ship-options": () => status && primaryShip(status, git.pullRequest, blocked) && setShipOptionsOpen((open) => !open)
        }
      : {}
  );

  const runCommand = (command: LaneGitCommand): string | null => {
    if (!status) {
      return t("repositories.lane.git.statusUnavailable");
    }

    switch (command) {
      case "commit":
        if (commitDisabled) {
          return commitReason;
        }
        setDialog({ mode: "commit" });
        return null;
      case "push":
        if (!status.hasRemote) {
          return t("repositories.lane.git.reason.noRemote");
        }
        if (pushDisabled) {
          return pushReason;
        }
        push();
        return null;
      case "ship": {
        const ship = primaryShip(status, git.pullRequest, blocked);
        if (!ship) {
          return blockedTitle ?? t("repositories.lane.git.reason.nothingToShip", { base: status.baseBranch });
        }
        setDialog(ship);
        return null;
      }
      case "update":
        if (blocked) {
          return blockedTitle;
        }
        update();
        return null;
      case "abort":
        if (!merging) {
          return t("radar.lanes.reason.noMerge");
        }
        if (busy !== null || status.agentRunning) {
          return blockedTitle;
        }
        setConfirmingAbort(true);
        return null;
    }
  };

  const actions = status ? (
    <>
      <IconAction
        label={t("repositories.git.title.commit")}
        reason={commitReason}
        size="icon-sm"
        keys={keysOf("commit-lane")}
        onClick={() => setDialog({ mode: "commit" })}
        disabled={commitDisabled}
      >
        <GitCommitHorizontal aria-hidden="true" />
      </IconAction>
      {status.hasRemote && (
        <IconAction
          label={t("repositories.lane.git.push.title")}
          reason={pushReason}
          size="icon-sm"
          keys={keysOf("push-lane")}
          onClick={push}
          loading={busy === "push"}
          loadingLabel={t("repositories.lane.git.push.busy")}
          disabled={pushDisabled}
        >
          <ArrowUpFromLine aria-hidden="true" />
        </IconAction>
      )}
      <ShipButton
        status={status}
        pullRequestStatus={git.pullRequest}
        disabled={blocked}
        reason={blocked ? blockedTitle : null}
        optionsOpen={shipOptionsOpen}
        onOptionsOpenChange={setShipOptionsOpen}
        onOpen={(mode, method) => setDialog({ mode, method })}
      />
    </>
  ) : git.error === null ? (
    <Skeleton data-git-actions-placeholder="" className="h-[30px] w-[130px] rounded-md" />
  ) : null;

  const operation = status && merging ? (
    <OperationChip
      status={status}
      onOpen={() => void openInEditor(repositoryId, radarLaneId, status.conflictedFiles[0])}
    />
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
        mergeInProgress={merging}
        resolver={resolver}
        onAskAgent={() => void askAgent()}
        onOpenEditor={() => void openConflictsInEditor()}
        onClose={() => setConflict(null)}
      />
      <FailureDialog failure={failure} onClose={() => setFailure(null)} />
      <ConfirmDialog
        open={discarding !== null}
        title={
          discarding?.length === 1
            ? t("repositories.lane.git.discard.confirmOne", { path: discarding[0] })
            : t("repositories.lane.git.discard.confirmMany", { count: discarding?.length ?? 0 })
        }
        body={t("repositories.lane.git.discard.body")}
        confirmLabel={t("repositories.lane.git.discard.confirm")}
        tone="danger"
        detail={
          discarding && discarding.length > 1 ? (
            <ul className="m-0 grid max-h-40 list-none gap-1 overflow-y-auto p-0">
              {discarding.map((path) => (
                <li key={path}>
                  <PlainMono>{path}</PlainMono>
                </li>
              ))}
            </ul>
          ) : undefined
        }
        onConfirm={() => void discard()}
        onCancel={() => setDiscarding(null)}
      />
      <ConfirmDialog
        open={confirmingAbort}
        title={t(status?.operation === "Rebase" ? "repositories.lane.git.abort.confirmRebaseTitle" : "repositories.lane.git.abort.confirmTitle")}
        body={t("repositories.lane.git.abort.confirmBody")}
        confirmLabel={t("repositories.lane.git.abort.title")}
        tone="danger"
        onConfirm={abortMerge}
        onCancel={() => setConfirmingAbort(false)}
      />
    </>
  );

  const discardAll = status
    ? { disabled: status.uncommittedFiles.length === 0 || blocked, request: () => setDiscarding(status.uncommittedFiles.map((file) => file.path)) }
    : null;

  return { status: statusStrip, alerts, operation, toolbar, actions, dialogs, ready: status !== null, canPush: status?.hasRemote ?? false, run: runCommand, requestDiscard: (paths) => setDiscarding(paths), discard: discardAll };
}
