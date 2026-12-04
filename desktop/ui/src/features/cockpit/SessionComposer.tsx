import { useState, type FormEvent, type KeyboardEvent, type Ref } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import type { AgentSession } from "../../api/types/agents";
import { sendPrompt } from "../../state/actions";
import { modeLabel } from "../agents/modeLabels";
import { vendorLabel } from "../../lib/format";

interface SessionComposerProps {
  session: AgentSession;
  compact: boolean;
  inputRef?: Ref<HTMLTextAreaElement>;
}

export function SessionComposer({ session, compact, inputRef }: SessionComposerProps) {
  const [text, setText] = useState("");
  const [sending, setSending] = useState(false);
  const title = session.title ?? "this session";

  const send = async () => {
    const prompt = text.trim();
    if (!prompt || sending) {
      return;
    }

    setSending(true);
    try {
      await sendPrompt(session.id, prompt);
      setText("");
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
    <form onSubmit={onSubmit} className="grid gap-2 border-t border-line bg-surface p-3 focus-within:outline-2 focus-within:-outline-offset-2 focus-within:outline-ring">
      <textarea
        ref={inputRef}
        value={text}
        onChange={(event) => setText(event.target.value)}
        onKeyDown={onKeyDown}
        aria-label={`Message ${title}`}
        placeholder={`Message ${vendorLabel(session.vendor)}`}
        className={cn("w-full resize-none border-0 bg-transparent text-text outline-none placeholder:text-faint", compact ? "h-9 min-h-9" : "min-h-12")}
      />
      <div className="flex items-center justify-between gap-3 text-[11px] text-muted-foreground">
        <span className="truncate">{modeLabel(session.mode)} · / commands</span>
        <Button type="submit" variant="default" disabled={sending || !text.trim()}>
          Send ↑
        </Button>
      </div>
    </form>
  );
}
