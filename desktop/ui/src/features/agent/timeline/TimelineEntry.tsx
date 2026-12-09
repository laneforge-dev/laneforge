import { TriangleAlert } from "lucide-react";
import type { TimelineItem } from "./buildTimeline";
import { Disclosure } from "./Disclosure";
import { GeneratedImageCard } from "./GeneratedImageCard";
import { imageGenerationTool } from "./readImageGeneration";
import { SharedFileCard } from "./SharedFileCard";
import { FileChips } from "./FileChips";
import type { LaneContext } from "./laneFiles";
import { PromptBubble } from "./PromptBubble";
import { TextBlock } from "./TextBlock";
import { ToolCard } from "./tools/ToolCard";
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
      return <TextBlock text={item.text} meta={meta} media={item.media} />;
    case "thinking":
      return (
        <Disclosure summary={<span className="text-muted-foreground">Thinking</span>}>
          <p className="whitespace-pre-wrap text-muted-foreground">{item.text}</p>
        </Disclosure>
      );
    case "tool":
      if (item.name === imageGenerationTool) {
        return <GeneratedImageCard resultData={item.resultData} isError={item.isError} media={item.media} />;
      }

      return item.media.some((entry) => entry.sources.includes("Sent")) ? <SharedFileCard media={item.media} /> : <ToolCard payload={item} context={context} />;
    case "files":
      return <FileChips paths={item.paths} context={context} media={item.media} />;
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
