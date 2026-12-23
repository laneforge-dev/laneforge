import { useState } from "react";
import { FileText, MoreHorizontal } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { DropdownMenu, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { Hint } from "../../../components/Hint";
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
        "inline-flex max-w-full min-w-0 items-center rounded-md bg-raised align-middle text-xs transition-colors duration-fast hover:bg-soft",
        inline ? "mx-0.5 min-h-5" : "min-h-6"
      )}
      onContextMenu={(event) => {
        event.preventDefault();
        setMenuOpen(true);
      }}
    >
      <Hint label={media.path ?? media.name}>
      <Button
        variant="ghost"
        aria-label={t("agent.media.openItem", { name: text })}
        onClick={() => void openMedia(sessionId, media)}
        className="min-h-0 min-w-0 justify-start gap-1.5 rounded-none rounded-l-md border-0 bg-transparent py-0.5 pr-1 pl-2 text-xs text-text hover:bg-transparent hover:shadow-none"
      >
        <FileText className="size-3 flex-none text-muted-foreground" aria-hidden="true" />
        <span className="truncate font-mono">{text}</span>
      </Button>
      </Hint>
      <DropdownMenu modal={false} open={menuOpen} onOpenChange={setMenuOpen}>
        <DropdownMenuTrigger
          aria-label={t("agent.media.moreActions", { name: text })}
          className="grid min-h-5 cursor-pointer place-items-center self-stretch rounded-r-md bg-transparent px-1 text-muted-foreground hover:text-text"
        >
          <MoreHorizontal className="size-3" aria-hidden="true" />
        </DropdownMenuTrigger>
        <MediaActionsMenu sessionId={sessionId} media={media} />
      </DropdownMenu>
    </span>
  );
}
