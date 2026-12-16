import { useState, type FormEvent, type KeyboardEvent } from "react";
import { toast } from "sonner";
import type { AgentSession } from "../../api/types/agents";
import { Button } from "@/components/ui/button";
import { useAutoGrowTextarea } from "../../lib/useAutoGrowTextarea";
import { sendPrompt } from "../../state/actions";
import { UsageLimitsIndicator } from "../usageLimits/UsageLimitsIndicator";
import { agentEntry, agentLabel, useAgentCatalog } from "../agentCatalog/agentCatalogStore";
import { agentBlockReason } from "../agentCatalog/agentActionGuard";
import { QueuedMessageList } from "./QueuedMessageList";
import { AttachButton } from "./attachments/AttachButton";
import { pastedFiles } from "./attachments/attachmentFiles";
import { AttachmentTray } from "./attachments/AttachmentTray";
import type { AttachmentsController } from "./attachments/useAttachments";
import { BusyLabel } from "../../components/BusyLabel";

interface LiveMessageBoxProps {
  session: AgentSession;
  attachments: AttachmentsController;
}

export function LiveMessageBox({ session, attachments }: LiveMessageBoxProps) {
  const [text, setText] = useState("");
  const [sending, setSending] = useState(false);
  const input = useAutoGrowTextarea(text);
  const catalog = useAgentCatalog();
  const agent = agentEntry(session.agentId, catalog);
  const shared = agent?.liveMode === "Shared";
  const blocked = agentBlockReason(agent);

  const submit = async (event?: FormEvent) => {
    event?.preventDefault();
    const prompt = text.trim();
    const attachmentIds = attachments.readyIds;
    if ((prompt === "" && attachmentIds.length === 0) || sending || attachments.uploading || blocked) {
      return;
    }

    setSending(true);
    try {
      await sendPrompt(session.id, prompt, attachmentIds);
      setText("");
      attachments.sent();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The message could not be sent.");
    } finally {
      setSending(false);
    }
  };

  const onKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.key === "Enter" && !event.shiftKey && !event.nativeEvent.isComposing) {
      event.preventDefault();
      void submit();
    }
  };

  return (
    <form className="mx-[clamp(16px,2.5vw,32px)] mb-4 flex-none rounded-[var(--r-md)] border border-line-strong bg-raised p-3 focus-within:outline-2 focus-within:-outline-offset-2 focus-within:outline-ring" onSubmit={(event) => void submit(event)}>
      <QueuedMessageList session={session} />
      <div>
        <AttachmentTray items={attachments.items} onRemove={attachments.remove} />
        <label htmlFor="live-message-input" className="sr-only">
          Message the terminal session
        </label>
        <textarea
          id="live-message-input"
          ref={input}
          rows={1}
          value={text}
          placeholder="Message the agent in its terminal"
          autoCapitalize="none"
          autoCorrect="off"
          spellCheck={false}
          className="block max-h-60 min-h-[58px] w-full resize-none border-0 bg-transparent text-text outline-none placeholder:text-faint"
          onChange={(event) => setText(event.target.value)}
          onKeyDown={onKeyDown}
          onPaste={(event) => {
            const files = pastedFiles(event);
            if (files.length > 0) {
              event.preventDefault();
              attachments.add(files);
            }
          }}
        />
        <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
          <AttachButton onFiles={attachments.add} />
          <p className="min-w-[min(100%,220px)] flex-1 text-[11px] text-muted-foreground">
            {shared
              ? `${agentLabel(session.agentId, catalog)} receives queued messages after it finishes its current turn.`
              : "This session runs in a terminal. Laneforge hands your message over when the agent finishes its current turn."}
          </p>
          <div className="ml-auto flex flex-none items-center gap-2">
            <UsageLimitsIndicator agentId={session.agentId} />
            <Button type="submit" variant="default" size="sm" className="min-w-20" title={blocked ?? undefined} disabled={Boolean(blocked) || sending || attachments.uploading || (text.trim() === "" && attachments.readyIds.length === 0)}>
              <BusyLabel busy={sending} label="Send ↑" busyLabel="Sending…" />
            </Button>
          </div>
        </div>
      </div>
    </form>
  );
}
