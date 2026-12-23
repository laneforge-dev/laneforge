import { useRef, useState } from "react";
import { useFlipList } from "@/lib/motion";
import { Paperclip, X } from "lucide-react";
import { toast } from "sonner";
import type { AgentSession } from "../../api/types/agents";
import { IconAction } from "@/components/IconAction";
import { t } from "@/i18n";
import { cancelQueuedMessage } from "../../state/actions";
import { problemText } from "./problemText";

interface QueuedMessageListProps {
  session: AgentSession;
}

export function QueuedMessageList({ session }: QueuedMessageListProps) {
  const [cancelling, setCancelling] = useState<string | null>(null);
  const root = useRef<HTMLDivElement>(null);
  useFlipList(root, session.queuedMessages.map((message) => message.id).join(" "));

  const cancel = async (messageId: string) => {
    setCancelling(messageId);
    try {
      await cancelQueuedMessage(session.id, messageId);
    } catch (error) {
      toast.error(problemText(error, t("agent.chat.queue.cancelFailed")));
    } finally {
      setCancelling(null);
    }
  };

  return (
    <div ref={root}>
      {session.queuedMessages.length > 0 && (
        <ul aria-label={t("agent.chat.queue.label")} className="m-0 mb-2 flex list-none flex-col gap-1.5 p-0">
          {session.queuedMessages.map((message) => (
            <li
              key={message.id}
              data-flip-key={message.id}
              className="flex items-start justify-between gap-3 rounded-lg bg-raised/60 px-3 py-2"
            >
              <div className="min-w-0">
                <p className="m-0 text-[11px] text-muted-foreground">{t("agent.chat.queue.waiting")}</p>
                {message.text !== "" && <p className="m-0 text-[13px] leading-5 break-words whitespace-pre-wrap text-text">{message.text}</p>}
                {message.attachments && message.attachments.length > 0 && (
                  <p className="m-0 flex items-center gap-1 text-[11px] text-muted-foreground">
                    <Paperclip className="size-3 flex-none" aria-hidden="true" />
                    <span className="truncate">{message.attachments.map((attachment) => attachment.name).join(", ")}</span>
                  </p>
                )}
              </div>
              <IconAction
                label={t("agent.chat.queue.cancel")}
                accessibleLabel={t("agent.chat.queue.cancelLabel", { message: message.text || message.attachments?.map((attachment) => attachment.name).join(", ") || t("agent.chat.queue.attachments") })}
                size="icon-sm"
                className="flex-none"
                disabled={cancelling === message.id}
                onClick={() => void cancel(message.id)}
              >
                <X aria-hidden="true" />
              </IconAction>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
