import { useEffect, useMemo, useRef, useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { EmptyState } from "../../components/EmptyState";
import { Topbar } from "@/components/shell/Topbar";
import { estimatedCostHint, folderName, formatCost, vendorLabel } from "../../lib/format";
import { contextPercent } from "../cockpit/cockpitSessions";
import { laneBranch } from "../agents/laneBranch";
import { modeLabel } from "../agents/modeLabels";
import { loadAgentEvents, markAgentRead, stopAgent, storeAgent } from "../../state/actions";
import { PendingInputCard } from "../pendingInputs/PendingInputCard";
import { hasUnreadResponse } from "../pendingInputs/unreadResponses";
import { pendingInputsStore } from "../../state/pendingInputs";
import { useStore } from "../../state/createStore";
import { agentEventsStore, agentsStore, radarStore, repositoriesStore, requireClient } from "../../state/stores";
import { UsageLimitsIndicator } from "../usageLimits/UsageLimitsIndicator";
import { ContinueButton } from "./ContinueButton";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { EventStream } from "./EventStream";
import { LiveMessageBox } from "./LiveMessageBox";
import { PromptBox } from "./PromptBox";
import { VerificationCard } from "./VerificationCard";
import { WorkingIndicator } from "./WorkingIndicator";
import { CreatePullRequestButton } from "./CreatePullRequestButton";
import { findLaneContext } from "./timeline/laneFiles";
import { AttachmentDropZone } from "./attachments/AttachmentDropZone";
import { useAttachments } from "./attachments/useAttachments";
import { outputMediaSources } from "../../api/types/media";
import { MediaDialog } from "./media/MediaDialog";
import type { MediaDialogRequest } from "./media/MediaDialogRequest";
import type { MediaViewer } from "./media/MediaViewer";
import { MediaViewerContext } from "./media/MediaViewerContext";
import { OutputsButton } from "./media/OutputsButton";

interface AgentViewProps {
  id: string;
  focusSequence?: number | null;
}

const noEvents: never[] = [];

function isAttending(): boolean {
  return document.visibilityState === "visible" && document.hasFocus();
}

function markRead(id: string): void {
  void markAgentRead(id).catch(() => undefined);
}

export function AgentView({ id, focusSequence = null }: AgentViewProps) {
  const session = useStore(agentsStore)[id];
  const events = useStore(agentEventsStore)[id] ?? noEvents;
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
    requireClient()
      .getAgent(id)
      .then(storeAgent)
      .then(() => loadAgentEvents(id))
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

  const canEnd = session.kind === "Managed" && session.isLive;
  const canAttach = session.kind === "Managed" || session.isConnected;
  const repository = repositories.find((candidate) => candidate.id === session.repositoryId);
  const repositoryName = repository?.name ?? (session.repositoryId ? "Removed repository" : folderName(session.cwd));
  const percent = contextPercent(events);
  const subtitle = [
    vendorLabel(session.vendor),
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
      <Topbar title={session.title ?? "Untitled session"} subtitle={subtitle}>
        <span className="text-muted-foreground max-[720px]:hidden" title={session.costEstimated ? estimatedCostHint : undefined}>
          {percent !== null && `${percent}% context · `}
          {formatCost(session.totalCostUsd, session.costEstimated)}
        </span>
        <OutputsButton sessionId={id} onOpen={() => setMediaDialog({ around: null, sources: outputMediaSources, title: "Outputs" })} />
        {canEnd && (
          <Button variant="quietDanger" className="mr-3" onClick={() => void end()} disabled={ending}>
            {ending ? "Ending…" : "End session"}
          </Button>
        )}
        {session.kind === "Observed" && session.isConnected && <ContinueButton session={session} />}
        {session.kind === "Managed" && session.repositoryId && session.laneId && (repository || repositories.length === 0) && (
          <CreatePullRequestButton
            session={session}
            changedFiles={context?.lane.changedFiles.length ?? null}
            additions={context?.lane.changedFiles.reduce((sum, changed) => sum + (changed.additions ?? 0), 0) ?? 0}
            deletions={context?.lane.changedFiles.reduce((sum, changed) => sum + (changed.deletions ?? 0), 0) ?? 0}
            verification={session.lastVerification ?? null}
          />
        )}
      </Topbar>
      <AttachmentDropZone onFiles={canAttach ? attachments.add : undefined} className="flex min-h-0 flex-1 flex-col">
        <MediaViewerContext.Provider value={viewer}>
          <EventStream
            vendor={session.vendor}
            events={events}
            context={context}
            loading={loading}
            focusSequence={jump?.sequence ?? focusSequence}
            focusToken={jump?.token}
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
        {session.kind === "Managed" ? (
          <PromptBox session={session} events={events} context={context} attachments={attachments} />
        ) : session.isConnected ? (
          <LiveMessageBox session={session} attachments={attachments} />
        ) : (
          <div className="mx-[clamp(16px,2.5vw,32px)] mb-4 flex items-center justify-between gap-4 rounded-[var(--r-md)] border border-line-strong bg-raised p-3">
            <p className="text-muted-foreground">
              {session.vendor === "ClaudeCode"
                ? "View only. Install the Laneforge plugin for Claude Code (./install.sh) to send messages to sessions you start in a terminal."
                : "View only. Install the Laneforge plugin for Codex (./install.sh) to send messages to sessions you start in a terminal."}
            </p>
            <div className="flex flex-none items-center gap-2">
              <UsageLimitsIndicator vendor={session.vendor} />
              <ContinueButton session={session} />
            </div>
          </div>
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
