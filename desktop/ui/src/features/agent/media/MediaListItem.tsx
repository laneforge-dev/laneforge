import { useEffect, useRef } from "react";
import { FileText } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import type { AgentMedia } from "../../../api/types/media";
import { describeMedia } from "./mediaLabels";
import { MediaListThumbnail } from "./MediaListThumbnail";

interface MediaListItemProps {
  media: AgentMedia;
  selected: boolean;
  onSelect: () => void;
}

export function MediaListItem({ media, selected, onSelect }: MediaListItemProps) {
  const button = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (selected) {
      button.current?.scrollIntoView?.({ block: "nearest" });
    }
  }, [selected]);

  return (
    <li>
      <Button
        ref={button}
        variant="ghost"
        aria-current={selected ? "true" : undefined}
        onClick={onSelect}
        className={cn(
          "flex h-auto min-h-0 w-full min-w-0 items-center justify-start gap-2.5 rounded-md border-0 bg-transparent px-2 py-1.5 transition-colors duration-fast text-left font-normal whitespace-normal hover:bg-raised hover:shadow-none",
          selected && "bg-raised"
        )}
      >
        {media.kind === "Image" ? (
          <MediaListThumbnail media={media} />
        ) : (
          <span className="grid size-10 flex-none place-items-center rounded-md bg-surface">
            <FileText className="size-4 text-muted-foreground" aria-hidden="true" />
          </span>
        )}
        <span className="grid min-w-0 leading-4">
          <span className="truncate text-[13px] text-text">{media.name}</span>
          <span className="truncate text-[11px] text-muted-foreground">{media.missing ? t("agent.media.missing") : describeMedia(media)}</span>
        </span>
      </Button>
    </li>
  );
}
