import { ChevronLeft, ChevronRight, MessageSquareText } from "lucide-react";
import { Button } from "@/components/ui/button";
import type { AgentMedia } from "../../../api/types/media";
import { MediaFileCard } from "./MediaFileCard";
import { MediaLargeImage } from "./MediaLargeImage";
import { describeMedia } from "./mediaLabels";

interface MediaPreviewProps {
  media: AgentMedia | null;
  position: number;
  total: number;
  canStepBack: boolean;
  canStepForward: boolean;
  onStep: (delta: number) => void;
  onJump: (sequence: number) => void;
}

export function MediaPreview({ media, position, total, canStepBack, canStepForward, onStep, onJump }: MediaPreviewProps) {
  return (
    <section aria-label="Preview" className="grid min-h-0 min-w-0 grid-rows-[auto_1fr_auto] gap-3">
      <header className="flex min-w-0 items-center gap-2 pr-8">
        <Button size="icon-sm" variant="ghost" aria-label="Previous item" disabled={!canStepBack} onClick={() => onStep(-1)}>
          <ChevronLeft />
        </Button>
        <span className="text-xs text-muted-foreground tabular-nums" aria-live="polite">
          {media ? `${position} / ${total}` : `0 / ${total}`}
        </span>
        <Button size="icon-sm" variant="ghost" aria-label="Next item" disabled={!canStepForward} onClick={() => onStep(1)}>
          <ChevronRight />
        </Button>
        <strong className="min-w-0 truncate text-[13px]">{media?.name}</strong>
      </header>
      <div className="grid min-h-0 min-w-0 place-items-center overflow-auto rounded-sm bg-raised p-3">
        {!media ? (
          <p className="text-muted-foreground">Nothing selected.</p>
        ) : media.kind === "Image" ? (
          <MediaLargeImage key={media.id} sessionId={media.sessionId} mediaId={media.id} name={media.name} className="size-full [&_img]:max-h-[60vh]" />
        ) : (
          <MediaFileCard media={media} />
        )}
      </div>
      {media && (
        <footer className="flex min-w-0 flex-wrap items-center justify-between gap-2 text-xs text-muted-foreground">
          <span className="min-w-0 truncate">{describeMedia(media)}</span>
          <Button size="sm" variant="ghost" onClick={() => onJump(media.eventSequence)}>
            <MessageSquareText />
            Show in timeline
          </Button>
        </footer>
      )}
      {media?.caption && <p className="selectable m-0 -mt-2 text-[13px] whitespace-pre-wrap">{media.caption}</p>}
    </section>
  );
}
