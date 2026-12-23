import type { AgentMediaSource } from "../../../api/types/media";
import { t, type MessageKey } from "@/i18n";
import { formatSize } from "../../../components/attachments/attachmentFiles";

const sourceLabels: Record<AgentMediaSource, MessageKey> = {
  Tool: "agent.media.source.Tool",
  Generated: "agent.media.source.Generated",
  Sent: "agent.media.source.Sent",
  Written: "agent.media.source.Written",
  Mentioned: "agent.media.source.Mentioned"
};

export const allMediaSources: AgentMediaSource[] = ["Generated", "Sent", "Written", "Mentioned", "Tool"];

export function sourceLabel(source: AgentMediaSource): string {
  return t(sourceLabels[source]);
}

export function describeMedia(media: { sources: AgentMediaSource[]; sizeBytes: number | null }): string {
  const parts = media.sources.map(sourceLabel);
  if (media.sizeBytes !== null) {
    parts.push(formatSize(media.sizeBytes));
  }

  return parts.join(" · ");
}
