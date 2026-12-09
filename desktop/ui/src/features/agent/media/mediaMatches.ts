import type { AgentMedia } from "../../../api/types/media";
import type { MediaFilter } from "./MediaFilter";

export function mediaMatches(media: AgentMedia, filter: MediaFilter): boolean {
  if (filter.kind && media.kind !== filter.kind) {
    return false;
  }

  if (filter.sources.length > 0 && !media.sources.some((source) => filter.sources.includes(source))) {
    return false;
  }

  const search = filter.search.trim().toLowerCase();
  return !search || media.name.toLowerCase().includes(search) || (media.path ?? "").toLowerCase().includes(search);
}
