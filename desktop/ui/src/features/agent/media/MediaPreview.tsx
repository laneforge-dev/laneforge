import { useState } from "react";
import { ChevronLeft, ChevronRight, MessageSquareText } from "lucide-react";
import { Segmented } from "@/components/Segmented";
import { Button } from "@/components/ui/button";
import { IconAction } from "@/components/IconAction";
import { t } from "@/i18n";
import type { AgentMedia } from "../../../api/types/media";
import { formatSize } from "../../../components/attachments/attachmentFiles";
import { relativeToLane, type LaneContext } from "../../../domain/timeline/laneFiles";
import { MediaFileBody } from "./MediaFileBody";
import { MediaLargeImage } from "./MediaLargeImage";
import { MediaPreviewActions } from "./MediaPreviewActions";
import { MediaPreviewMessage } from "./MediaPreviewMessage";
import { mediaPreviewKind, type MediaPreviewKind } from "./mediaPreviewKind";
import type { MediaPreviewView } from "./MediaPreviewView";

interface MediaPreviewProps {
  media: AgentMedia | null;
  laneContext: LaneContext | null;
  position: number;
  total: number;
  canStepBack: boolean;
  canStepForward: boolean;
  onStep: (delta: number) => void;
  onJump: (sequence: number) => void;
}

function viewOptions(kind: MediaPreviewKind) {
  if (kind === "markdown") {
    return { label: t("agent.media.markdownView"), rendered: t("agent.media.view.preview") };
  }
  if (kind === "csv") {
    return { label: t("agent.media.csvView"), rendered: t("agent.media.view.table") };
  }
  return null;
}

function describeFile(media: AgentMedia, laneContext: LaneContext | null): string {
  const path = media.path ? (relativeToLane(laneContext, media.path) ?? media.path) : null;
  return [media.mediaType, media.sizeBytes === null ? null : formatSize(media.sizeBytes), path].filter(Boolean).join(" · ");
}

export function MediaPreview({ media, laneContext, position, total, canStepBack, canStepForward, onStep, onJump }: MediaPreviewProps) {
  const [view, setView] = useState<MediaPreviewView>("rendered");
  const kind = media ? mediaPreviewKind(media) : "none";
  const options = viewOptions(kind);

  return (
    <section aria-label={t("agent.media.preview")} className="grid min-h-0 min-w-0 grid-rows-[auto_1fr_auto] gap-3">
      <header className="flex min-w-0 items-center gap-2 pr-8">
        <Button size="icon-sm" variant="ghost" aria-label={t("agent.media.previous")} disabled={!canStepBack} onClick={() => onStep(-1)}>
          <ChevronLeft />
        </Button>
        <span className="text-xs text-muted-foreground tabular-nums" aria-live="polite">
          {t("agent.media.position", { position: String(media ? position : 0), total: String(total) })}
        </span>
        <Button size="icon-sm" variant="ghost" aria-label={t("agent.media.next")} disabled={!canStepForward} onClick={() => onStep(1)}>
          <ChevronRight />
        </Button>
        <strong className="min-w-0 flex-1 truncate text-[13px]">{media?.name}</strong>
        {options && (
          <Segmented
            compact
            label={options.label}
            value={view}
            onChange={setView}
            options={[
              { value: "rendered", label: options.rendered },
              { value: "source", label: t("agent.media.view.source") }
            ]}
          />
        )}
        {media && <MediaPreviewActions media={media} />}
      </header>
      <div className="relative grid min-h-0 min-w-0 overflow-hidden rounded-lg bg-raised/60">
        {!media ? (
          <MediaPreviewMessage text={t("agent.media.nothingSelected")} />
        ) : kind === "image" ? (
          <div className="grid min-h-0 place-items-center overflow-auto p-3">
            <MediaLargeImage key={media.id} sessionId={media.sessionId} mediaId={media.id} name={media.name} className="size-full [&_img]:max-h-[60vh]" />
          </div>
        ) : (
          <MediaFileBody key={media.id} media={media} kind={kind} view={view} />
        )}
      </div>
      {media && (
        <footer className="flex min-w-0 items-center justify-between gap-2 text-xs text-muted-foreground">
          <span className="selectable min-w-0 truncate" title={media.path ?? undefined}>
            {describeFile(media, laneContext)}
          </span>
          <IconAction label={t("agent.media.showInTimeline")} size="icon-sm" className="flex-none" onClick={() => onJump(media.eventSequence)}>
            <MessageSquareText aria-hidden="true" />
          </IconAction>
        </footer>
      )}
      {media?.caption && <p className="selectable m-0 -mt-2 text-[13px] whitespace-pre-wrap">{media.caption}</p>}
    </section>
  );
}
