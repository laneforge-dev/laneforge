import { useState } from "react";
import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import type { AgentSession } from "../../api/types/agents";
import { ConfirmDialog } from "../../components/ConfirmDialog";
import { Button } from "../../components/ui/button";
import { relativeTime } from "../../lib/format";
import { continueAgent } from "../../state/actions";
import { BusyLabel } from "../../components/BusyLabel";
import { agentShortLabel } from "../agentCatalog/agentCatalogStore";
import { useAgentBlockReason } from "../agentCatalog/agentActionGuard";

const SESSION_ACTIVE = "Agent.SessionActive";

interface ContinueButtonProps {
  session: AgentSession;
  onContinued?: (updated: AgentSession) => void;
}

export function ContinueButton({ session, onContinued }: ContinueButtonProps) {
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);
  const blocked = useAgentBlockReason(session.agentId);

  const submit = async (terminalClosed: boolean) => {
    setConfirming(false);
    setBusy(true);
    try {
      const updated = await continueAgent(session.id, terminalClosed);
      if (updated.kind === "Managed") {
        toast.success("Laneforge now manages this session.");
      } else {
        toast.info(`Waiting for ${agentShortLabel(session.agentId)} to finish its terminal turn.`);
      }
      onContinued?.(updated);
    } catch (error) {
      if (error instanceof ApiError && error.errorCode === SESSION_ACTIVE) {
        setConfirming(true);
      } else {
        toast.error(error instanceof Error ? error.message : "The session could not be taken over.");
      }
    } finally {
      setBusy(false);
    }
  };

  const start = () => (
    session.status === "Running" && !session.isConnected ? setConfirming(true) : void submit(false)
  );

  return (
    <>
      <Button variant="outline" title={blocked ?? undefined} disabled={busy || Boolean(blocked)} onClick={start}>
        <BusyLabel busy={busy} label="Continue in Laneforge" busyLabel="Continuing…" />
      </Button>
      <ConfirmDialog
        open={confirming}
        badge="Active writer"
        title="Take ownership of this chat?"
        body="Another process is still writing to this session. Close the terminal it runs in first, so two writers never change the same session. Its unsent work there may be lost."
        detail={
          <>
            <strong>{session.title ?? "Untitled session"}</strong>
            <p className="text-muted-foreground">
              Writer active {relativeTime(session.updatedAt)} · terminal session
            </p>
          </>
        }
        cancelLabel="Keep current writer"
        confirmLabel="Take ownership"
        tone="danger"
        onConfirm={() => void submit(true)}
        onCancel={() => setConfirming(false)}
      />
    </>
  );
}
