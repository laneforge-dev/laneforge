import { agentLabel } from "../agentCatalog/agentCatalogStore";
import { useState, type FormEvent, type KeyboardEvent, type Ref } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import type { AgentSession } from "../../api/types/agents";
import { useAutoGrowTextarea } from "../../lib/useAutoGrowTextarea";
import { sendPrompt } from "../../state/actions";
import { modeLabel } from "../agents/modeLabels";
import { AttachButton } from "../agent/attachments/AttachButton";
import { pastedFiles } from "../agent/attachments/attachmentFiles";
import { AttachmentDropZone } from "../agent/attachments/AttachmentDropZone";
import { AttachmentTray } from "../agent/attachments/AttachmentTray";
import { useAttachments } from "../agent/attachments/useAttachments";
import { BusyLabel } from "../../components/BusyLabel";

interface SessionComposerProps {
  session: AgentSession;
  compact: boolean;
  name: string;
  inputRef?: Ref<HTMLTextAreaElement>;
}

export function SessionComposer({ session, compact, name, inputRef }: SessionComposerProps) {
  const [text, setText] = useState("");
  const [sending, setSending] = useState(false);
  const title = name;
  const attachments = useAttachments(session.id);
  const grow = useAutoGrowTextarea(text);
  const attachInput = (element: HTMLTextAreaElement | null) => {
    grow.current = element;
    if (typeof inputRef === "function") {
      inputRef(element);
    } else if (inputRef) {
      inputRef.current = element;
    }
  };

  const send = async () => {
    const prompt = text.trim();
    const attachmentIds = attachments.readyIds;
    if ((!prompt && attachmentIds.length === 0) || sending || attachments.uploading) {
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

  const onSubmit = (event: FormEvent) => {
    event.preventDefault();
    void send();
  };

  const onKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.key === "Enter" && !event.shiftKey && !event.nativeEvent.isComposing) {
      event.preventDefault();
      void send();
    } else if (event.key === "Escape") {
      event.currentTarget.blur();
    }
  };

  return (
    <AttachmentDropZone onFiles={attachments.add}>
      <form onSubmit={onSubmit} className="m-3 grid gap-2 rounded-[var(--r-md)] border border-line-strong bg-raised p-3 focus-within:outline-2 focus-within:-outline-offset-2 focus-within:outline-ring">
        <AttachmentTray items={attachments.items} onRemove={attachments.remove} />
        <textarea
          ref={attachInput}
          rows={1}
          value={text}
          onChange={(event) => setText(event.target.value)}
          autoCapitalize="none"
          autoCorrect="off"
          spellCheck={false}
          onKeyDown={onKeyDown}
          onPaste={(event) => {
            const files = pastedFiles(event);
            if (files.length > 0) {
              event.preventDefault();
              attachments.add(files);
            }
          }}
          aria-label={`Message ${title}`}
          placeholder={`Message ${agentLabel(session.agentId)}`}
          className={cn("block max-h-60 w-full resize-none border-0 bg-transparent text-text outline-none placeholder:text-faint", compact ? "min-h-9" : "min-h-[58px]")}
        />
        <div className="flex items-center justify-between gap-3 text-[11px] text-muted-foreground">
          <span className="flex min-w-0 items-center gap-1">
            <AttachButton onFiles={attachments.add} />
            <span className="truncate">{modeLabel(session.mode)} · / commands</span>
          </span>
          <Button type="submit" variant="default" size="sm" className="min-w-20" disabled={sending || attachments.uploading || (!text.trim() && attachments.readyIds.length === 0)}>
            <BusyLabel busy={sending} label="Send ↑" busyLabel="Sending…" />
          </Button>
        </div>
      </form>
    </AttachmentDropZone>
  );
}
