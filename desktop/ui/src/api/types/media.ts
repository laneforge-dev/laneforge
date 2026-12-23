export type AgentMediaKind = "Image" | "File";

export type AgentMediaSource = "Tool" | "Generated" | "Written" | "Mentioned" | "Sent";

export const outputMediaSources: AgentMediaSource[] = ["Generated", "Sent", "Written", "Mentioned"];

export interface AgentMediaReference {
  id: string;
  kind: AgentMediaKind;
  sources: AgentMediaSource[];
  name: string;
  mediaType: string;
  sizeBytes: number | null;
  path: string | null;
  caption: string | null;
  line: number | null;
}

export interface AgentMedia {
  id: string;
  sessionId: string;
  kind: AgentMediaKind;
  sources: AgentMediaSource[];
  name: string;
  mediaType: string;
  sizeBytes: number | null;
  path: string | null;
  caption: string | null;
  eventSequence: number;
  createdAt: string;
  missing: boolean;
}

export interface AgentMediaPage {
  items: AgentMedia[];
  nextCursor: string | null;
  total: number;
}

export interface AgentMediaQuery {
  kind?: AgentMediaKind;
  sources?: AgentMediaSource[];
  search?: string;
  before?: string;
  around?: string;
  limit?: number;
}

export interface AgentMediaUpdated {
  sessionId: string;
  laneId: string;
  media: AgentMedia;
}
