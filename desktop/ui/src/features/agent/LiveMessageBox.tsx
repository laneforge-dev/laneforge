import { isComposerSend } from "@/lib/composerKeys";
import { useRef, type FormEvent, type KeyboardEvent } from "react";
import type { AgentSession } from "../../api/types/agents";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { t } from "@/i18n";
import { UsageLimitsIndicator } from "../../components/usageLimits/UsageLimitsIndicator";
import { agentEntry, agentLabel, useAgentCatalog } from "../../domain/agentCatalog/agentCatalogStore";
import { agentBlockReason } from "../../domain/agentCatalog/agentActionGuard";
import { QueuedMessageList } from "./QueuedMessageList";
import { AttachButton } from "../../components/attachments/AttachButton";
import { AttachmentTray } from "../../components/attachments/AttachmentTray";
import type { AttachmentsController } from "../../components/attachments/useAttachments";
import { sessionTarget } from "../../components/composer/sessionTarget";
import { useComposer } from "../../components/composer/useComposer";
import { SendHint } from "./SendHint";
import { useFocusAfterAttach } from "./useFocusAfterAttach";

interface LiveMessageBoxProps {
  session: AgentSession;
  attachments: AttachmentsController;
}

export function LiveMessageBox({ session, attachments }: LiveMessageBoxProps) {
  const input = useRef<HTMLTextAreaElement>(null);
  useFocusAfterAttach(input, session.id, attachments.items.length);
  const catalog = useAgentCatalog();
  const agent = agentEntry(session.agentId, catalog);
  const shared = agent?.liveMode === "Shared";
  const blocked = agentBlockReason(agent);
  const composer = useComposer(sessionTarget({ sessionId: session.id, attachments, blocked }));

  const submit = async (event?: FormEvent) => {
    event?.preventDefault();
    await composer.submit();
  };

  const onKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (isComposerSend(event)) {
      event.preventDefault();
      void submit();
    }
  };

  return (
    <form data-toast-clearance="" className="mx-[clamp(16px,2.5vw,32px)] mb-4 flex-none rounded-lg bg-raised/60 p-3 focus-border-within" onSubmit={(event) => void submit(event)}>
      <QueuedMessageList session={session} />
      <div>
        <AttachmentTray items={attachments.items} onRemove={attachments.remove} />
        <label htmlFor="live-message-input" className="sr-only">
          {t("agent.chat.live.label")}
        </label>
        <Textarea
          id="live-message-input"
          ref={input}
          rows={1}
          value={composer.text}
          placeholder={t("agent.chat.live.placeholder")}
          className="block max-h-60 min-h-[58px] w-full resize-none rounded-none border-0 bg-transparent p-0 text-text outline-none placeholder:text-faint"
          onChange={(event) => composer.setText(event.target.value)}
          onKeyDown={onKeyDown}
          onPaste={composer.onPaste}
        />
        <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
          <AttachButton onFiles={attachments.add} />
          <p className="min-w-[min(100%,220px)] flex-1 text-[11px] text-muted-foreground">
            {shared
              ? t("agent.chat.live.sharedHint", { agent: agentLabel(session.agentId, catalog) })
              : t("agent.chat.live.terminalHint")}
          </p>
          <div className="ml-auto flex flex-none items-center gap-2">
            <UsageLimitsIndicator agentId={session.agentId} />
            <SendHint label={t("cockpit.composer.send")} reason={blocked ?? null} hint={null}>
              <Button type="submit" variant="default" size="sm" className="min-w-20" loading={composer.sending} loadingLabel={t("cockpit.composer.sending")} disabled={!composer.canSubmit}>
                {t("cockpit.composer.send")}
              </Button>
            </SendHint>
          </div>
        </div>
      </div>
    </form>
  );
}
