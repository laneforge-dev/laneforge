import { Share2 } from "lucide-react";
import type { AgentMediaReference } from "../../../api/types/media";
import { formatSize } from "../attachments/attachmentFiles";
import { MediaFileChip } from "../media/MediaFileChip";
import { MediaLargeImage } from "../media/MediaLargeImage";
import { useMediaViewer } from "../media/useMediaViewer";

interface SharedFileCardProps {
  media: AgentMediaReference[];
}

export function SharedFileCard({ media }: SharedFileCardProps) {
  const viewer = useMediaViewer();
  const shared = media.filter((entry) => entry.sources.includes("Sent"));
  return (
    <div className="grid w-[min(82%,640px)] min-w-0 gap-3 max-[780px]:w-[92%]">
      {shared.map((entry) => (
        <figure
          key={entry.id}
          aria-label={`Shared ${entry.name}`}
          className="m-0 grid min-w-0 gap-2 rounded-[var(--r-md)] border border-line bg-surface p-3"
        >
          <small className="flex items-center gap-1.5 text-muted-foreground">
            <Share2 className="size-3" aria-hidden="true" />
            Shared {entry.kind === "Image" ? "image" : "file"}
            {entry.sizeBytes !== null && ` · ${formatSize(entry.sizeBytes)}`}
          </small>
          {viewer && entry.kind === "Image" ? (
            <MediaLargeImage
              sessionId={viewer.sessionId}
              mediaId={entry.id}
              name={entry.name}
              onOpen={() => viewer.open(entry.id)}
              className="max-h-[420px]"
            />
          ) : viewer ? (
            <span>
              <MediaFileChip sessionId={viewer.sessionId} media={entry} />
            </span>
          ) : (
            <span className="font-mono text-xs">{entry.name}</span>
          )}
          {entry.caption && <figcaption className="selectable whitespace-pre-wrap">{entry.caption}</figcaption>}
        </figure>
      ))}
    </div>
  );
}
