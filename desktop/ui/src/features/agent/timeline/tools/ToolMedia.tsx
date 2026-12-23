import type { AgentMediaReference } from "../../../../api/types/media";
import { t } from "@/i18n";
import { MediaFileChip } from "../../media/MediaFileChip";
import { MediaThumbnail } from "../../media/MediaThumbnail";
import { useMediaViewer } from "../../media/useMediaViewer";

interface ToolMediaProps {
  media: AgentMediaReference[];
}

export function ToolMedia({ media }: ToolMediaProps) {
  const viewer = useMediaViewer();
  if (!viewer) {
    return null;
  }

  const images = media.filter((entry) => entry.kind === "Image");
  const written = media.filter((entry) => entry.kind === "File" && entry.sources.includes("Written"));
  return (
    <>
      {images.length > 0 && (
        <ul aria-label={t("agent.timeline.tool.images")} className="m-0 mb-2 flex list-none flex-wrap gap-2 p-0">
          {images.map((entry) => (
            <li key={entry.id}>
              <MediaThumbnail sessionId={viewer.sessionId} mediaId={entry.id} name={entry.name} onOpen={() => viewer.open(entry.id)} />
            </li>
          ))}
        </ul>
      )}
      {written.length > 0 && (
        <ul aria-label={t("agent.timeline.tool.writtenFiles")} className="m-0 mb-2 flex list-none flex-wrap gap-2 p-0">
          {written.map((entry) => (
            <li key={entry.id} className="max-w-full min-w-0">
              <MediaFileChip sessionId={viewer.sessionId} media={entry} />
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
