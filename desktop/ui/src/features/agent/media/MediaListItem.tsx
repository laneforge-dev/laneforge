import { useEffect, useRef } from "react";
import { FileText } from "lucide-react";
import { cn } from "@/lib/utils";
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
      <button
        ref={button}
        type="button"
        aria-current={selected ? "true" : undefined}
        onClick={onSelect}
        className={cn(
          "flex w-full min-w-0 cursor-pointer items-center gap-2.5 rounded-sm border border-transparent bg-transparent px-2 py-1.5 text-left hover:bg-raised",
          selected && "border-line-strong bg-raised"
        )}
      >
        {media.kind === "Image" ? (
          <MediaListThumbnail media={media} />
        ) : (
          <span className="grid size-10 flex-none place-items-center rounded-xs border border-line bg-surface">
            <FileText className="size-4 text-muted-foreground" aria-hidden="true" />
          </span>
        )}
        <span className="grid min-w-0 leading-4">
          <span className="truncate text-[13px] text-text">{media.name}</span>
          <span className="truncate text-[11px] text-muted-foreground">{media.missing ? "Missing" : describeMedia(media)}</span>
        </span>
      </button>
    </li>
  );
}
