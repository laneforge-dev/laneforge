import { Share2 } from "lucide-react";
import type { AgentMediaReference } from "../../../api/types/media";
import { t } from "@/i18n";
import { formatSize } from "../../../components/attachments/attachmentFiles";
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
    <div className="grid w-full min-w-0 gap-3">
      {shared.map((entry) => (
        <figure
          key={entry.id}
          aria-label={t("agent.timeline.shared.label", { name: entry.name })}
          className="m-0 grid min-w-0 gap-2 rounded-lg bg-raised/60 p-3"
        >
          <small className="flex items-center gap-1.5 text-muted-foreground">
            <Share2 className="size-3" aria-hidden="true" />
            {t("agent.timeline.shared.kind", { kind: entry.kind })}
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
