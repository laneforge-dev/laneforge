import { agentLabel } from "../agentCatalog/agentCatalogStore";
import { useEffect, useMemo, useRef, useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import type { AgentSession } from "../../api/types/agents";
import { EmptyState } from "../../components/EmptyState";
import { Topbar } from "@/components/shell/Topbar";
import { estimatedCostHint, folderName, formatCost } from "../../lib/format";
import { contextPercent } from "../cockpit/cockpitLanes";
import { laneBranch } from "../agents/laneBranch";
import { modeLabel } from "../agents/modeLabels";
import { loadOlderAgentEvents, markAgentRead, openAgentEvents, stopAgent, storeAgent } from "../../state/actions";
import { PendingInputCard } from "../pendingInputs/PendingInputCard";
import { hasUnreadResponse } from "../pendingInputs/unreadResponses";
import { pendingInputsStore } from "../../state/pendingInputs";
import { useStore } from "../../state/createStore";
import { agentEventsStore, agentHistoryStore, agentsStore, radarStore, repositoriesStore, requireClient } from "../../state/stores";
import { ContinueButton } from "./ContinueButton";
import { ObservedSessionBar } from "./ObservedSessionBar";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { EventStream } from "./EventStream";
import { LiveMessageBox } from "./LiveMessageBox";
import { PromptBox } from "./PromptBox";
import { VerificationCard } from "./VerificationCard";
import { WorkingIndicator } from "./WorkingIndicator";
import { EarlierRuns } from "./EarlierRuns";
import { findLaneContext } from "./timeline/laneFiles";
import { AttachmentDropZone } from "./attachments/AttachmentDropZone";
import { useAttachments } from "./attachments/useAttachments";
import { outputMediaSources } from "../../api/types/media";
import { MediaDialog } from "./media/MediaDialog";
import type { MediaDialogRequest } from "./media/MediaDialogRequest";
import type { MediaViewer } from "./media/MediaViewer";
import { MediaViewerContext } from "./media/MediaViewerContext";
import { OutputsButton } from "./media/OutputsButton";
import { BusyLabel } from "../../components/BusyLabel";

interface AgentViewProps {
  id: string;
  focusRunId?: string | null;
  focusSequence?: number | null;
  earlierRuns?: AgentSession[];
  readOnly?: boolean;
  showThemeToggle?: boolean;
}

const noEvents: never[] = [];
const noRuns: AgentSession[] = [];

function isAttending(): boolean {
  return document.visibilityState === "visible" && document.hasFocus();
}

function markRead(id: string): void {
  void markAgentRead(id).catch(() => undefined);
}

export function AgentView({ id, focusRunId = null, focusSequence = null, earlierRuns = noRuns, readOnly = false, showThemeToggle = true }: AgentViewProps) {
  const session = useStore(agentsStore)[id];
  const events = useStore(agentEventsStore)[id] ?? noEvents;
  const hasOlder = useStore(agentHistoryStore)[id]?.hasOlder ?? false;
  const radar = useStore(radarStore);
  const repositories = useStore(repositoriesStore);
  const pendingInputs = useStore(pendingInputsStore).filter((input) => input.sessionId === id);
  const [loading, setLoading] = useState(true);
  const [missing, setMissing] = useState(false);
  const [ending, setEnding] = useState(false);
  const [mediaDialog, setMediaDialog] = useState<MediaDialogRequest | null>(null);
  const [jump, setJump] = useState<{ sequence: number; token: number } | null>(null);
  const opened = useRef(false);
  const attachments = useAttachments(id);
  const unreadSequence = session && hasUnreadResponse(session) ? (session.lastResponseSequence ?? null) : null;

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

  const context = useMemo(
    () => (session?.repositoryId ? findLaneContext(radar[session.repositoryId], session.cwd) : null),
    [radar, session?.repositoryId, session?.cwd]
  );

  const viewer = useMemo<MediaViewer>(
    () => ({ sessionId: id, open: (around) => setMediaDialog({ around, sources: [], title: "Media" }) }),
    [id]
  );

  useEffect(() => {
    setMediaDialog(null);
    setJump(null);
  }, [id]);

  if (missing && !session) {
    return <EmptyState title="Agent not found" body="This session no longer exists. It may have been removed." />;
  }

  if (!session) {
    return (
      <div className="relative h-full">
        <LoadingOverlay label="Loading the agent…" />
      </div>
    );
  }

  const canEnd = !readOnly && session.kind === "Managed" && (session.isLive || session.status === "Resumable");
  const canAttach = !readOnly && (session.kind === "Managed" || session.isConnected);
  const repository = repositories.find((candidate) => candidate.id === session.repositoryId);
  const repositoryName = repository?.name ?? (session.repositoryId ? "Removed repository" : folderName(session.cwd));
  const percent = contextPercent(events);
  const subtitle = [
    agentLabel(session.agentId),
    repositoryName,
    session.kind === "Observed" ? "terminal session" : modeLabel(session.mode).toLowerCase(),
    laneBranch(session, radar)
  ].join(" · ");

  const end = async () => {
    setEnding(true);
    try {
      await stopAgent(id);
      toast.success("Session ended. Send a message to resume it.");
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The session could not be ended.");
    } finally {
      setEnding(false);
    }
  };

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar title={session.title ?? "Untitled session"} subtitle={subtitle} showThemeToggle={showThemeToggle}>
        <span className="text-muted-foreground max-[720px]:hidden" title={session.costEstimated ? estimatedCostHint : undefined}>
          {percent !== null && `${percent}% context · `}
          {formatCost(session.totalCostUsd, session.costEstimated)}
        </span>
        <OutputsButton sessionId={id} onOpen={() => setMediaDialog({ around: null, sources: outputMediaSources, title: "Outputs" })} />
        {canEnd && (
          <Button variant="quietDanger" className="mr-3" onClick={() => void end()} disabled={ending}>
            <BusyLabel busy={ending} label="End session" busyLabel="Ending…" />
          </Button>
        )}
        {!readOnly && session.kind === "Observed" && session.isConnected && <ContinueButton session={session} />}
      </Topbar>
      <AttachmentDropZone onFiles={canAttach ? attachments.add : undefined} className="flex min-h-0 flex-1 flex-col">
        <MediaViewerContext.Provider value={viewer}>
          <EventStream
            agentId={session.agentId}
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
            footer={pendingInputs.length > 0 ? (
              <div className="mt-3 grid w-[min(82%,1000px)] gap-3 max-[780px]:w-full" aria-label="Pending requests">
                {pendingInputs.map((input) => <PendingInputCard key={input.id} input={input} />)}
              </div>
            ) : (
              <>
                <WorkingIndicator session={session} events={events} />
                {!loading && session.lastVerification && session.status !== "Running" && session.status !== "Starting" && (
                  <VerificationCard verification={session.lastVerification} />
                )}
              </>
            )}
          />
        </MediaViewerContext.Provider>
        {readOnly ? (
          <p className="mx-[clamp(16px,2.5vw,32px)] mb-4 rounded-[var(--r-md)] border border-line-strong bg-raised p-3 text-muted-foreground">
            Read only. Sessions on the main checkout can't be prompted from Laneforge; agents work in their own lanes.
          </p>
        ) : session.kind === "Managed" ? (
          <PromptBox session={session} events={events} context={context} attachments={attachments} />
        ) : session.isConnected ? (
          <LiveMessageBox session={session} attachments={attachments} />
        ) : (
          <ObservedSessionBar session={session} />
        )}
      </AttachmentDropZone>
      {mediaDialog && (
        <MediaDialog
          sessionId={id}
          around={mediaDialog.around}
          sources={mediaDialog.sources}
          title={mediaDialog.title}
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
