import { useState } from "react";
import { FileText, MoreHorizontal } from "lucide-react";
import { cn } from "@/lib/utils";
import { DropdownMenu, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { MediaActionsMenu } from "./MediaActionsMenu";
import { openMedia } from "./mediaActions";
import type { MediaTarget } from "./MediaTarget";

interface MediaFileChipProps {
  sessionId: string;
  media: MediaTarget;
  label?: string;
  inline?: boolean;
}

export function MediaFileChip({ sessionId, media, label, inline = false }: MediaFileChipProps) {
  const [menuOpen, setMenuOpen] = useState(false);
  const text = label ?? media.name;
  return (
    <span
      className={cn(
        "inline-flex max-w-full min-w-0 items-center rounded-[6px] border border-line bg-surface align-middle text-xs",
        inline ? "mx-0.5 min-h-6" : "min-h-7"
      )}
      onContextMenu={(event) => {
        event.preventDefault();
        setMenuOpen(true);
      }}
    >
      <button
        type="button"
        title={media.path ?? media.name}
        aria-label={`Open ${text}`}
        onClick={() => void openMedia(sessionId, media)}
        className="inline-flex min-w-0 cursor-pointer items-center gap-1.5 rounded-l-[6px] bg-transparent py-0.5 pr-1 pl-2 text-text hover:bg-raised"
      >
        <FileText className="size-3 flex-none text-muted-foreground" aria-hidden="true" />
        <span className="truncate font-mono">{text}</span>
      </button>
      <DropdownMenu open={menuOpen} onOpenChange={setMenuOpen}>
        <DropdownMenuTrigger
          aria-label={`More actions for ${text}`}
          className="grid min-h-5 cursor-pointer place-items-center self-stretch rounded-r-[6px] bg-transparent px-1 text-muted-foreground hover:bg-raised hover:text-text"
        >
          <MoreHorizontal className="size-3" aria-hidden="true" />
        </DropdownMenuTrigger>
        <MediaActionsMenu sessionId={sessionId} media={media} />
      </DropdownMenu>
    </span>
  );
}
