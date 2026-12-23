import { t } from "@/i18n";
import type { TimelineItem } from "../../../domain/timeline/buildTimeline";
import { Disclosure } from "./Disclosure";
import { GeneratedImageCard } from "./GeneratedImageCard";
import { imageGenerationTool } from "./readImageGeneration";
import { SharedFileCard } from "./SharedFileCard";
import { FileChips } from "./FileChips";
import type { LaneContext } from "../../../domain/timeline/laneFiles";
import { PromptBubble } from "./PromptBubble";
import { TextBlock } from "./TextBlock";
import { ToolCard } from "./tools/ToolCard";
import { TurnSummary } from "./TurnSummary";
import { Callout } from "@/components/Callout";

interface TimelineEntryProps {
  item: TimelineItem;
  context: LaneContext | null;
  muted?: boolean;
}

export function TimelineEntry({ item, context, muted = false }: TimelineEntryProps) {
  switch (item.kind) {
    case "prompt":
      return <PromptBubble text={item.text} sessionId={item.sessionId} attachments={item.attachments} duringTurn={item.duringTurn} queued={item.queued} unread={item.unread} />;
    case "text":
      return <TextBlock text={item.text} muted={muted} media={item.media} />;
    case "thinking":
      return (
        <Disclosure summary={<span className="min-w-0 truncate">{t("agent.timeline.thinking")}</span>}>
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
        <Callout role="note" tone="error" className="selectable w-full whitespace-pre-wrap">
          {item.text}
        </Callout>
      );
    case "turn":
      return (
        <TurnSummary
          costUsd={item.costUsd}
          estimated={item.estimated}
          inputTokens={item.inputTokens}
          outputTokens={item.outputTokens}
          cachedTokens={item.cachedTokens}
          stopped={item.stopped}
          failed={item.failed}
          substituteModel={item.substituteModel}
        />
      );
    case "status":
      return <div className="text-xs text-muted-foreground">{item.text}</div>;
    case "divider":
      return (
        <div role="separator" aria-label={item.text} className="my-2 flex w-full items-center gap-3 text-[11px] text-muted-foreground">
          <span className="h-px flex-1 bg-divider" aria-hidden="true" />
          <span aria-hidden="true">{item.text}</span>
          <span className="h-px flex-1 bg-divider" aria-hidden="true" />
        </div>
      );
  }
}
