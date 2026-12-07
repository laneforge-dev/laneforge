import { TriangleAlert } from "lucide-react";
import type { TimelineItem } from "./buildTimeline";
import { Disclosure } from "./Disclosure";
import { FileChips } from "./FileChips";
import type { LaneContext } from "./laneFiles";
import { PromptBubble } from "./PromptBubble";
import { TextBlock } from "./TextBlock";
import { ToolCall } from "./ToolCall";
import { TurnSummary } from "./TurnSummary";

interface TimelineEntryProps {
  item: TimelineItem;
  context: LaneContext | null;
  meta: string;
}

export function TimelineEntry({ item, context, meta }: TimelineEntryProps) {
  switch (item.kind) {
    case "prompt":
      return <PromptBubble text={item.text} meta={meta} sessionId={item.sessionId} attachments={item.attachments} />;
    case "text":
      return <TextBlock text={item.text} meta={meta} />;
    case "thinking":
      return (
        <Disclosure summary={<span className="text-muted-foreground">Thinking</span>}>
          <p className="whitespace-pre-wrap text-muted-foreground">{item.text}</p>
        </Disclosure>
      );
    case "tool":
      return <ToolCall name={item.name} input={item.input} result={item.result} isError={item.isError} />;
    case "files":
      return <FileChips paths={item.paths} context={context} />;
    case "error":
      return (
        <div role="note" className="selectable flex w-[min(82%,1000px)] items-start gap-2 rounded-sm border border-warn bg-warn-soft p-3 whitespace-pre-wrap text-warn">
          <TriangleAlert className="mt-0.5 size-3.5 flex-none" />
          {item.text}
        </div>
      );
    case "turn":
      return (
        <TurnSummary
          costUsd={item.costUsd}
          estimated={item.estimated}
          inputTokens={item.inputTokens}
          outputTokens={item.outputTokens}
          cachedTokens={item.cachedTokens}
        />
      );
    case "status":
      return <div className="text-xs text-muted-foreground">{item.text}</div>;
  }
}
