import { useState, type FormEvent, type KeyboardEvent, type Ref } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import type { AgentSession } from "../../api/types/agents";
import { sendPrompt } from "../../state/actions";
import { modeLabel } from "../agents/modeLabels";
import { vendorLabel } from "../../lib/format";
import { AttachButton } from "../agent/attachments/AttachButton";
import { pastedFiles } from "../agent/attachments/attachmentFiles";
import { AttachmentDropZone } from "../agent/attachments/AttachmentDropZone";
import { AttachmentTray } from "../agent/attachments/AttachmentTray";
import { useAttachments } from "../agent/attachments/useAttachments";

interface SessionComposerProps {
  session: AgentSession;
  compact: boolean;
  inputRef?: Ref<HTMLTextAreaElement>;
}

export function SessionComposer({ session, compact, inputRef }: SessionComposerProps) {
  const [text, setText] = useState("");
  const [sending, setSending] = useState(false);
  const title = session.title ?? "this session";
  const attachments = useAttachments(session.id);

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
      <form onSubmit={onSubmit} className="grid gap-2 border-t border-line bg-surface p-3">
        <AttachmentTray items={attachments.items} onRemove={attachments.remove} />
        <textarea
          ref={inputRef}
          value={text}
          onChange={(event) => setText(event.target.value)}
          onKeyDown={onKeyDown}
          onPaste={(event) => {
            const files = pastedFiles(event);
            if (files.length > 0) {
              event.preventDefault();
              attachments.add(files);
            }
          }}
          aria-label={`Message ${title}`}
          placeholder={`Message ${vendorLabel(session.vendor)}`}
          className={cn(
            "w-full resize-none rounded-sm border-0 bg-transparent px-2 py-1.5 text-text outline-none placeholder:text-faint",
            "focus:shadow-[0_0_0_1px_color-mix(in_srgb,var(--text)_22%,transparent)]",
            compact ? "h-9 min-h-9" : "min-h-12"
          )}
        />
        <div className="flex items-center justify-between gap-3 text-[11px] text-muted-foreground">
          <span className="flex min-w-0 items-center gap-1">
            <AttachButton onFiles={attachments.add} />
            <span className="truncate">{modeLabel(session.mode)} · / commands</span>
          </span>
          <Button type="submit" variant="default" disabled={sending || attachments.uploading || (!text.trim() && attachments.readyIds.length === 0)}>
            Send ↑
          </Button>
        </div>
      </form>
    </AttachmentDropZone>
  );
}
