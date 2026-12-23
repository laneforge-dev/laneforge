import type { AgentAttachment } from "../../../api/types/agents";
import { SentAttachments } from "../../../components/attachments/SentAttachments";
import { Badge } from "@/components/ui/badge";
import { t } from "@/i18n";

interface PromptBubbleProps {
  text: string;
  sessionId: string;
  attachments: AgentAttachment[];
  duringTurn?: boolean;
  queued?: boolean;
  unread?: boolean;
}

function deliveryLabel(queued: boolean, unread: boolean): string {
  if (queued) {
    return t("agent.timeline.queued");
  }
  return t(unread ? "agent.timeline.unread" : "agent.timeline.sentDuringTurn");
}

export function PromptBubble({ text, sessionId, attachments, duringTurn = false, queued = false, unread = false }: PromptBubbleProps) {
  return (
    <article className="selectable ml-auto grid w-fit max-w-[75%] min-w-0 justify-items-end gap-1 max-[780px]:max-w-[92%]">
      {text !== "" && <p className="w-fit max-w-full rounded-lg bg-raised px-2.5 py-1 whitespace-pre-wrap [overflow-wrap:anywhere]">{text}</p>}
      {duringTurn && <Badge variant="secondary">{deliveryLabel(queued, unread)}</Badge>}
      <SentAttachments sessionId={sessionId} attachments={attachments} />
    </article>
  );
}
