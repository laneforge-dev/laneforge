import { useState } from "react";
import { toast } from "sonner";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import type { AgentSession } from "../../api/types/agents";
import { ConfirmDialog } from "../ConfirmDialog";
import { Button } from "../ui/button";
import { relativeTime } from "../../lib/format";
import { continueAgent } from "../../state/actions";
import { agentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { useAgentBlockReason } from "../../domain/agentCatalog/agentActionGuard";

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
      if (updated.kind !== "Managed") {
        toast.info(t("continue.waiting", { agent: agentLabel(session.agentId) }));
      }
      onContinued?.(updated);
    } catch (error) {
      if (error instanceof ApiError && error.errorCode === SESSION_ACTIVE) {
        setConfirming(true);
      } else {
        toast.error(error instanceof ApiError ? formatProblem(error) : t("continue.failed"));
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
      <Button variant="outline" title={blocked ?? undefined} disabled={Boolean(blocked)} loading={busy} loadingLabel={t("continue.loading")} onClick={start}>
        {t("continue.action")}
      </Button>
      <ConfirmDialog
        open={confirming}
        badge={t("continue.badge")}
        title={t("continue.title")}
        body={t("continue.body")}
        detail={
          <>
            <strong>{session.title ?? t("continue.untitled")}</strong>
            <p className="text-muted-foreground">
              {t("continue.writerActive", { time: relativeTime(session.updatedAt) })}
            </p>
          </>
        }
        cancelLabel={t("continue.keep")}
        confirmLabel={t("continue.take")}
        tone="danger"
        onConfirm={() => void submit(true)}
        onCancel={() => setConfirming(false)}
      />
    </>
  );
}
