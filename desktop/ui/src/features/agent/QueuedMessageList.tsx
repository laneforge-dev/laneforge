import { useState } from "react";
import { Paperclip } from "lucide-react";
import { toast } from "sonner";
import type { AgentSession } from "../../api/types/agents";
import { Button } from "@/components/ui/button";
import { cancelQueuedMessage } from "../../state/actions";

interface QueuedMessageListProps {
  session: AgentSession;
}

export function QueuedMessageList({ session }: QueuedMessageListProps) {
  const [cancelling, setCancelling] = useState<string | null>(null);

  if (session.queuedMessages.length === 0) {
    return null;
  }

  const cancel = async (messageId: string) => {
    setCancelling(messageId);
    try {
      await cancelQueuedMessage(session.id, messageId);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The message could not be cancelled.");
    } finally {
      setCancelling(null);
    }
  };

  return (
    <ul aria-label="Waiting messages" className="m-0 mb-2 flex list-none flex-col gap-1.5 p-0">
      {session.queuedMessages.map((message) => (
        <li
          key={message.id}
          className="flex items-start justify-between gap-3 rounded-sm border border-dashed border-line-strong bg-surface px-3 py-2"
        >
          <div className="min-w-0">
            <p className="m-0 text-[11px] text-muted-foreground">Waiting for the agent to finish its turn</p>
            {message.text !== "" && <p className="m-0 text-[13px] leading-5 break-words whitespace-pre-wrap text-text">{message.text}</p>}
            {message.attachments && message.attachments.length > 0 && (
              <p className="m-0 flex items-center gap-1 text-[11px] text-muted-foreground">
                <Paperclip className="size-3 flex-none" aria-hidden="true" />
                <span className="truncate">{message.attachments.map((attachment) => attachment.name).join(", ")}</span>
              </p>
            )}
          </div>
          <Button
            type="button"
            variant="ghost"
            disabled={cancelling === message.id}
            aria-label={`Cancel message: ${message.text || message.attachments?.map((attachment) => attachment.name).join(", ") || "attachments"}`}
            onClick={() => void cancel(message.id)}
          >
            Cancel
          </Button>
        </li>
      ))}
    </ul>
  );
}
