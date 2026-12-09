import type { AgentMediaSource } from "../../../api/types/media";
import { formatSize } from "../attachments/attachmentFiles";

const sourceLabels: Record<AgentMediaSource, string> = {
  Tool: "Tool",
  Generated: "Generated",
  Sent: "Shared",
  Written: "Written",
  Mentioned: "Mentioned"
};

export const allMediaSources: AgentMediaSource[] = ["Generated", "Sent", "Written", "Mentioned", "Tool"];

export function sourceLabel(source: AgentMediaSource): string {
  return sourceLabels[source];
}

export function describeMedia(media: { sources: AgentMediaSource[]; sizeBytes: number | null }): string {
  const parts = media.sources.map(sourceLabel);
  if (media.sizeBytes !== null) {
    parts.push(formatSize(media.sizeBytes));
  }

  return parts.join(" · ");
}
