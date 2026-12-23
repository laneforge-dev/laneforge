import { isComposerSend } from "@/lib/composerKeys";
import { useAgentLabel } from "../../domain/agentCatalog/agentCatalogStore";
import { useRef, type FormEvent, type KeyboardEvent } from "react";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { t } from "@/i18n";
import type { AgentSession } from "../../api/types/agents";
import { useAgentBlockReason } from "../../domain/agentCatalog/agentActionGuard";
import { isRunningAgent } from "../../domain/lanes/recentAgents";
import { useStopAgent } from "../../components/agents/useStopAgent";
import { commandKeys } from "../../components/keyboard/shortcutKeys";
import { agentModeLabel, isAgentMode } from "../../domain/lanes/modeLabels";
import { AttachButton } from "../../components/attachments/AttachButton";
import { AttachmentDropZone } from "../../components/attachments/AttachmentDropZone";
import { AttachmentTray } from "../../components/attachments/AttachmentTray";
import { useAttachments } from "../../components/attachments/useAttachments";
import { sessionTarget } from "../../components/composer/sessionTarget";
import { useComposer } from "../../components/composer/useComposer";
import { Hint } from "../../components/Hint";
import { ReasonHint } from "../../components/IconAction";
import { keyParts } from "@/lib/keys";
import type { PendingInputKind } from "../../api/types/pendingInputs";
import { pendingComposerCopy } from "../../domain/pendingInputs/pendingComposer";

interface SessionComposerProps {
  session: AgentSession;
  name: string;
  pending?: PendingInputKind | null;
}

export function SessionComposer({ session, name, pending = null }: SessionComposerProps) {
  const agentLabel = useAgentLabel();
  const pendingCopy = pendingComposerCopy(pending);
  const input = useRef<HTMLTextAreaElement>(null);
  const attachments = useAttachments(session.id);
  const blocked = useAgentBlockReason(session.agentId);
  const composer = useComposer(sessionTarget({ sessionId: session.id, attachments, blocked }));
  const working = isRunningAgent(session);
  const { stopping, stop } = useStopAgent(session);

  const send = () => {
    void composer.submit();
    input.current?.focus();
  };

  const onSubmit = (event: FormEvent) => {
    event.preventDefault();
    send();
  };

  const onKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (isComposerSend(event)) {
      event.preventDefault();
      send();
    } else if (event.key === "Escape") {
      event.currentTarget.blur();
    }
  };

  const sendButton = (
    <Button type="submit" variant="default" size="sm" className="min-w-20 flex-none" loading={composer.sending} loadingLabel={t("cockpit.composer.sending")} disabled={!composer.canSubmit}>
      {pendingCopy ? pendingCopy.send : t("cockpit.composer.send")}
    </Button>
  );

  return (
    <AttachmentDropZone onFiles={attachments.add} className="min-w-0">
      <form onSubmit={onSubmit} className="mx-3 mb-3 grid min-w-0 grid-cols-[minmax(0,1fr)] gap-2 rounded-lg border border-transparent bg-raised/60 p-3 focus-border-within">
        <AttachmentTray items={attachments.items} onRemove={attachments.remove} />
        <Textarea
          ref={input}
          rows={1}
          value={composer.text}
          onChange={(event) => composer.setText(event.target.value)}
          onKeyDown={onKeyDown}
          onPaste={composer.onPaste}
          aria-label={t("cockpit.composer.label", { name })}
          placeholder={pendingCopy ? pendingCopy.placeholder : t("cockpit.composer.placeholder", { agent: agentLabel(session.agentId) })}
          className="block max-h-60 min-h-[58px] rounded-none border-0 bg-transparent p-0 focus-visible:border-transparent"
        />
        <div className="flex items-center justify-between gap-3 text-[11px] text-muted-foreground">
          <span className="flex min-w-0 items-center gap-1">
            <AttachButton onFiles={attachments.add} />
            <span className="truncate">{t("cockpit.composer.mode", { mode: isAgentMode(session.mode) ? agentModeLabel(session.mode) : (session.mode ?? t("cockpit.composer.modeUnknown")) })}</span>
          </span>
          <span className="flex flex-none items-center gap-2">
            {working && (
              <Hint label={null} keys={commandKeys("stop-agent")?.keys}>
                <Button type="button" variant="outline" size="sm" className="min-w-16" onClick={() => void stop()} loading={stopping} loadingLabel={t("agent.prompt.stopping")}>
                  {t("agent.prompt.stop")}
                </Button>
              </Hint>
            )}
            <ReasonHint reason={blocked} label={pendingCopy?.hint ?? (pendingCopy ? pendingCopy.send : t("cockpit.composer.send"))} keys={keyParts({ key: "↵", mod: true })}>
              {sendButton}
            </ReasonHint>
          </span>
        </div>
      </form>
    </AttachmentDropZone>
  );
}
