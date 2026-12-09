import { Copy, ExternalLink, FileText, FolderOpen, TriangleAlert } from "lucide-react";
import { Button } from "@/components/ui/button";
import type { AgentMedia } from "../../../api/types/media";
import { formatSize } from "../attachments/attachmentFiles";
import { copyMediaPath, openMedia, revealMedia } from "./mediaActions";

interface MediaFileCardProps {
  media: AgentMedia;
}

export function MediaFileCard({ media }: MediaFileCardProps) {
  return (
    <div className="grid w-full max-w-[520px] gap-3 rounded-[var(--r-md)] border border-line bg-raised p-4">
      <div className="flex min-w-0 items-start gap-3">
        <FileText className="mt-0.5 size-8 flex-none text-muted-foreground" aria-hidden="true" />
        <div className="grid min-w-0 gap-0.5">
          <strong className="text-[15px] [overflow-wrap:anywhere]">{media.name}</strong>
          <span className="text-xs text-muted-foreground">
            {[media.mediaType, media.sizeBytes === null ? null : formatSize(media.sizeBytes)].filter(Boolean).join(" · ")}
          </span>
          {media.path && <code className="selectable text-xs [overflow-wrap:anywhere] text-muted-foreground">{media.path}</code>}
        </div>
      </div>
      {media.missing && (
        <p role="note" className="m-0 flex items-center gap-2 text-warn">
          <TriangleAlert className="size-3.5" aria-hidden="true" />
          File no longer exists
        </p>
      )}
      <div className="flex flex-wrap gap-2">
        <Button size="sm" onClick={() => void openMedia(media.sessionId, media)}>
          <ExternalLink />
          Open
        </Button>
        <Button size="sm" onClick={() => void revealMedia(media.sessionId, media)}>
          <FolderOpen />
          Show in folder
        </Button>
        <Button size="sm" disabled={!media.path} onClick={() => void copyMediaPath(media)}>
          <Copy />
          Copy path
        </Button>
      </div>
    </div>
  );
}
