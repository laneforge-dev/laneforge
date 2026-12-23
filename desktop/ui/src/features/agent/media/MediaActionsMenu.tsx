import { Copy, ExternalLink, FolderOpen } from "lucide-react";
import { DropdownMenuContent, DropdownMenuItem } from "@/components/ui/dropdown-menu";
import { t } from "@/i18n";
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
        {t("agent.media.open")}
      </DropdownMenuItem>
      <DropdownMenuItem onSelect={() => void revealMedia(sessionId, media)}>
        <FolderOpen />
        {t("agent.media.showInFolder")}
      </DropdownMenuItem>
      <DropdownMenuItem disabled={!media.path} onSelect={() => void copyMediaPath(media)}>
        <Copy />
        {t("agent.media.copyPath")}
      </DropdownMenuItem>
    </DropdownMenuContent>
  );
}
