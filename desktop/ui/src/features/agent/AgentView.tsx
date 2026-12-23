import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { toast } from "sonner";
import { Power } from "lucide-react";
import { IconAction } from "@/components/IconAction";
import type { AgentSession } from "../../api/types/agents";
import { EmptyState } from "../../components/EmptyState";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { Topbar } from "@/components/shell/Topbar";
import { t } from "@/i18n";
import { folderName, formatCost } from "../../lib/format";
import { Hint } from "../../components/Hint";
import { contextHint, contextUsage } from "../../domain/lanes/cockpitLanes";
import { sessionLaneName } from "../../domain/lanes/sessionLaneName";
import { agentModeLabel, isAgentMode } from "../../domain/lanes/modeLabels";
import { clearAgent, loadOlderAgentEvents, markAgentRead, openAgentEvents, stopAgent, storeAgent } from "../../state/actions";
import { Button } from "@/components/ui/button";
import { holdReadSession, releaseReadSession } from "../../domain/lanes/heldReadSessions";
import { lastPrompt, needsNewSession } from "./agentActivity";
import { readDraft, sessionDraftKey, writeDraft } from "../../domain/drafts/drafts";
import { PendingInputCard } from "../../components/agents/PendingInputCard";
import { hasUnreadResponse } from "../../domain/pendingInputs/unreadResponses";
import { pendingInputsStore } from "../../domain/pendingInputs/pendingInputs";
import type { PendingInput } from "../../api/types/pendingInputs";
import { firstPresentFocusable, presenceProps } from "@/components/motion";
import { useFocusFallback } from "@/lib/focusRescue";
import { useLeavingItems } from "@/lib/motion";
import { useStore } from "../../state/createStore";
import { useAgentEvents, useAgentHistory } from "../../state/useAgentEvents";
import { agentsStore, radarStore, repositoriesStore, requireClient } from "../../state/stores";
import { ContinueButton } from "../../components/agents/ContinueButton";
import { ObservedSessionBar } from "./ObservedSessionBar";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { EventStream } from "./EventStream";
import { LiveMessageBox } from "./LiveMessageBox";
import { PromptBox } from "./PromptBox";
import { VerificationCard } from "./VerificationCard";
import { WorkingIndicator } from "./WorkingIndicator";
import { EarlierRuns } from "./EarlierRuns";
import { findLaneContext } from "../../domain/timeline/laneFiles";
import { tasksStore } from "../../domain/tasks/taskStore";
import { eventsSinceClear, sessionBarTitle } from "./sessionBarTitle";
import type { PendingApprovals } from "./timeline/chatRows";
import { AttachmentDropZone } from "../../components/attachments/AttachmentDropZone";
import { useAttachments } from "../../components/attachments/useAttachments";
import { outputMediaSources } from "../../api/types/media";
import { MediaDialog } from "./media/MediaDialog";
import type { MediaDialogRequest } from "./media/MediaDialogRequest";
import type { MediaViewer } from "./media/MediaViewer";
import { MediaViewerContext } from "./media/MediaViewerContext";
import { OutputsButton } from "./media/OutputsButton";
import { problemText } from "./problemText";
import { sessionModelName, useAgentModels } from "../../domain/agentModels/agentModels";
import { Callout } from "../../components/Callout";

interface AgentViewProps {
  id: string;
  focusRunId?: string | null;
  focusSequence?: number | null;
  earlierRuns?: AgentSession[];
  readOnly?: boolean;
  readOnlyNote?: ReactNode;
  embedded?: boolean;
  toolbarSlot?: HTMLElement | null;
  onSessionTitle?: (title: string | null) => void;
}

const noRuns: AgentSession[] = [];

function pendingInputKey(input: PendingInput): string {
  return input.id;
}

function isAttending(): boolean {
  return document.visibilityState === "visible" && document.hasFocus();
}

function markRead(id: string): void {
  holdReadSession(id);
  void markAgentRead(id).catch(() => undefined);
}

function sessionCostHint(session: AgentSession, agent: string): string {
  if (session.totalCostUsd === null) {
    return t("agent.view.costUnknown");
  }

  const cost = formatCost(session.totalCostUsd);
  return session.costEstimated ? t("agent.view.costEstimatedHint", { cost }) : t("agent.view.costReportedHint", { cost, agent });
}

export function AgentView({
  id,
  focusRunId = null,
  focusSequence = null,
  earlierRuns = noRuns,
  readOnly = false,
  readOnlyNote,
  embedded = false,
  toolbarSlot = null,
  onSessionTitle
}: AgentViewProps) {
  const agentLabel = useAgentLabel();
  const session = useStore(agentsStore)[id];
  const events = useAgentEvents(id);
  const hasOlder = useAgentHistory(id)?.hasOlder ?? false;
  const radar = useStore(radarStore);
  const repositories = useStore(repositoriesStore);
  const models = useAgentModels();
  const tasks = useStore(tasksStore).byId;
  const pendingInputs = useStore(pendingInputsStore).filter((input) => input.sessionId === id);
  const dockInputs = useLeavingItems(pendingInputs, pendingInputKey);
  const dockFallback = useFocusFallback<HTMLDivElement>((dock) => firstPresentFocusable(dock) ?? dock.closest("section")?.querySelector<HTMLElement>("form textarea"));
  const [loading, setLoading] = useState(true);
  const [missing, setMissing] = useState(false);
  const [ending, setEnding] = useState(false);
  const [renewing, setRenewing] = useState(false);
  const [confirmingEnd, setConfirmingEnd] = useState(false);
  const [mediaDialog, setMediaDialog] = useState<MediaDialogRequest | null>(null);
  const [jump, setJump] = useState<{ sequence: number; token: number } | null>(null);
  const opened = useRef(false);
  const attachments = useAttachments(id);
  const unreadSequence = session && hasUnreadResponse(session) ? (session.lastResponseSequence ?? null) : null;
  const approvalToolIds = pendingInputs
    .filter((input) => input.kind === "Approval")
    .map((input) => input.toolUseId ?? "")
    .join(" ");
  const hasApproval = pendingInputs.some((input) => input.kind === "Approval");
  const pendingApprovals = useMemo<PendingApprovals | null>(
    () => (hasApproval ? { toolUseIds: new Set(approvalToolIds.split(" ").filter(Boolean)) } : null),
    [hasApproval, approvalToolIds]
  );
  const barTitle = session ? sessionBarTitle(session, Object.values(tasks), events) : null;

  useEffect(() => {
    onSessionTitle?.(barTitle);
  }, [onSessionTitle, barTitle]);

  useEffect(() => {
    if (loading) {
      return;
    }

    const first = !opened.current;
    opened.current = true;
    if (unreadSequence !== null && (first || isAttending())) {
      markRead(id);
    }
  }, [id, loading, unreadSequence]);

  useEffect(() => {
    if (loading || unreadSequence === null) {
      return;
    }

    const onFocus = () => markRead(id);
    window.addEventListener("focus", onFocus);
    return () => window.removeEventListener("focus", onFocus);
  }, [id, loading, unreadSequence]);

  useEffect(() => {
    setLoading(true);
    setMissing(false);
    Promise.all([requireClient().getAgent(id).then(storeAgent), openAgentEvents(id)])
      .catch(() => setMissing(true))
      .finally(() => setLoading(false));
  }, [id]);

  useEffect(() => () => releaseReadSession(id), [id]);

  const context = useMemo(
    () => (session?.repositoryId ? findLaneContext(radar[session.repositoryId], session.cwd) : null),
    [radar, session?.repositoryId, session?.cwd]
  );

  const viewer = useMemo<MediaViewer>(
    () => ({ sessionId: id, open: (around) => setMediaDialog({ around, sources: [], title: t("agent.media.title") }) }),
    [id]
  );

  useEffect(() => {
    setMediaDialog(null);
    setJump(null);
  }, [id]);

  if (missing && !session) {
    return <EmptyState title={t("agent.view.notFound")} body={t("agent.view.notFoundBody")} />;
  }

  if (!session) {
    return (
      <div className="relative h-full">
        <LoadingOverlay label={t("agent.view.loading")} />
      </div>
    );
  }

  const canEnd = !readOnly && session.kind === "Managed" && (session.isLive || session.status === "Resumable");
  const canAttach = !readOnly && (session.kind === "Managed" || session.isConnected);
  const repository = repositories.find((candidate) => candidate.id === session.repositoryId);
  const repositoryName = repository?.name ?? (session.repositoryId ? t("agent.view.removedRepository") : folderName(session.cwd));
  const firstApprovalId = pendingInputs.find((input) => input.kind === "Approval")?.id ?? null;
  const usage = contextUsage([...eventsSinceClear(events)]);
  const subtitle = [
    agentLabel(session.agentId),
    ...(session.kind === "Managed" ? [sessionModelName(session, models)] : []),
    repositoryName,
    session.kind === "Observed" ? t("agent.view.terminalSession") : isAgentMode(session.mode) ? agentModeLabel(session.mode) : (session.mode ?? ""),
    sessionLaneName(session, radar)
  ]
    .filter(Boolean)
    .join(" · ");

  const end = async () => {
    setConfirmingEnd(false);
    setEnding(true);
    try {
      await stopAgent(id);
    } catch (error) {
      toast.error(problemText(error, t("agent.session.endFailed")));
    } finally {
      setEnding(false);
    }
  };

  const startNewSession = async () => {
    setRenewing(true);
    try {
      const unanswered = lastPrompt(events);
      await clearAgent(id);
      if (readDraft(sessionDraftKey(id)) === "") {
        writeDraft(sessionDraftKey(id), unanswered ?? "");
      }
    } catch (error) {
      toast.error(problemText(error, t("agent.view.startNewSessionFailed")));
    } finally {
      setRenewing(false);
    }
  };

  const sessionActions = (
    <>
      <span className="whitespace-nowrap text-muted-foreground @max-[760px]/topbar:hidden">
        {usage && (
          <Hint label={contextHint(usage)}>
            <span data-context-usage="">{t("agent.view.context", { percent: String(usage.percent) })}</span>
          </Hint>
        )}
        {usage && session.totalCostUsd !== null && " · "}
        {session.totalCostUsd !== null && (
          <Hint label={sessionCostHint(session, agentLabel(session.agentId))}>
            <span data-session-cost="">{formatCost(session.totalCostUsd, session.costEstimated)}</span>
          </Hint>
        )}
      </span>
      <OutputsButton sessionId={id} onOpen={() => setMediaDialog({ around: null, sources: outputMediaSources, title: t("agent.media.outputs") })} />
      {canEnd && (
        <IconAction
          label={ending ? t("agent.session.ending") : t("agent.session.endTooltip")}
          accessibleLabel={t("agent.session.end")}
          size="icon-sm"
          loading={ending}
          onClick={() => setConfirmingEnd(true)}
        >
          <Power aria-hidden="true" />
        </IconAction>
      )}
      {!readOnly && session.kind === "Observed" && session.isConnected && <ContinueButton session={session} />}
    </>
  );

  return (
    <section className="flex h-full min-w-0 flex-col">
      {embedded ? (
        toolbarSlot && createPortal(sessionActions, toolbarSlot)
      ) : (
        <Topbar title={session.title ?? t("agent.view.untitled")} subtitle={subtitle}>
          {sessionActions}
        </Topbar>
      )}
      <AttachmentDropZone onFiles={canAttach ? attachments.add : undefined} className="flex min-h-0 flex-1 flex-col">
        <MediaViewerContext.Provider value={viewer}>
          <EventStream
            agentId={session.agentId}
            sessionKind={session.kind}
            events={events}
            context={context}
            loading={loading}
            focusSequence={jump?.sequence ?? (focusRunId === null || focusRunId === id ? focusSequence : null)}
            focusToken={jump?.token}
            hasOlder={hasOlder}
            onLoadOlder={() => loadOlderAgentEvents(id)}
            earlier={earlierRuns.length > 0 ? (
              <EarlierRuns runs={earlierRuns} latest={session} context={context} focusRunId={focusRunId} focusSequence={focusSequence} />
            ) : undefined}
            pendingApprovals={pendingApprovals}
            footer={dockInputs.length > 0 ? (
              <div
                ref={dockFallback}
                role="group"
                aria-label={t("agent.view.pendingRequests")}
                data-pending-dock=""
                data-scroll-obstruction=""
                className="sticky bottom-0 z-[2] mt-3 grid max-h-[calc(100vh-300px)] w-full gap-2 overflow-y-auto bg-bg pt-1"
              >
                {dockInputs.map(({ item: input, leaving }) => (
                  <div key={input.id} {...presenceProps("panel", leaving)}>
                    <PendingInputCard input={input} shortcuts compact windowShortcuts={!leaving && !readOnly && input.id === firstApprovalId} />
                  </div>
                ))}
              </div>
            ) : (
              <>
                <WorkingIndicator session={session} events={events} />
                {!loading && !readOnly && needsNewSession(session, events) && (
                  <Callout
                    className="mt-3"
                    action={
                      <Button type="button" variant="outline" size="sm" loading={renewing} onClick={() => void startNewSession()}>
                        {t("agent.view.startNewSession")}
                      </Button>
                    }
                  >
                    {t("agent.view.startNewSessionHint")}
                  </Callout>
                )}
                {!loading && session.lastVerification && session.status !== "Running" && session.status !== "Starting" && (
                  <VerificationCard verification={session.lastVerification} />
                )}
              </>
            )}
          />
        </MediaViewerContext.Provider>
        {readOnly && readOnlyNote ? (
          readOnlyNote
        ) : readOnly ? (
          <Callout className="mx-[clamp(16px,2.5vw,32px)] mb-4 flex-none">{t("agent.view.readOnly")}</Callout>
        ) : session.kind === "Managed" ? (
          <PromptBox session={session} events={events} context={context} attachments={attachments} pending={pendingInputs[0]?.kind ?? null} />
        ) : session.isConnected ? (
          <LiveMessageBox session={session} attachments={attachments} />
        ) : (
          <ObservedSessionBar session={session} />
        )}
      </AttachmentDropZone>
      <ConfirmDialog
        open={confirmingEnd}
        title={t("agent.session.endConfirmTitle")}
        body={t("agent.session.endConfirmBody")}
        confirmLabel={t("agent.session.end")}
        tone="danger"
        onConfirm={() => void end()}
        onCancel={() => setConfirmingEnd(false)}
      />
      {mediaDialog && (
        <MediaDialog
          sessionId={id}
          around={mediaDialog.around}
          sources={mediaDialog.sources}
          title={mediaDialog.title}
          laneContext={context}
          onClose={() => setMediaDialog(null)}
          onJump={(sequence) => {
            setMediaDialog(null);
            setJump((current) => ({ sequence, token: (current?.token ?? 0) + 1 }));
          }}
        />
      )}
    </section>
  );
}
