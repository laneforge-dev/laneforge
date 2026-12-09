import { Copy, ExternalLink, FolderOpen } from "lucide-react";
import { DropdownMenuContent, DropdownMenuItem } from "@/components/ui/dropdown-menu";
import { copyMediaPath, openMedia, revealMedia } from "./mediaActions";
import type { MediaTarget } from "./MediaTarget";

interface MediaActionsMenuProps {
  sessionId: string;
  media: MediaTarget;
}

export function MediaActionsMenu({ sessionId, media }: MediaActionsMenuProps) {
  return (
    <DropdownMenuContent align="start">
      <DropdownMenuItem onSelect={() => void openMedia(sessionId, media)}>
        <ExternalLink />
        Open
      </DropdownMenuItem>
      <DropdownMenuItem onSelect={() => void revealMedia(sessionId, media)}>
        <FolderOpen />
        Show in folder
      </DropdownMenuItem>
      <DropdownMenuItem disabled={!media.path} onSelect={() => void copyMediaPath(media)}>
        <Copy />
        Copy path
      </DropdownMenuItem>
    </DropdownMenuContent>
  );
}
