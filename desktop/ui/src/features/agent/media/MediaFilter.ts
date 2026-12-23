import type { AgentMediaKind, AgentMediaSource } from "../../../api/types/media";

export interface MediaFilter {
  kind: AgentMediaKind | null;
  sources: AgentMediaSource[];
  search: string;
}
