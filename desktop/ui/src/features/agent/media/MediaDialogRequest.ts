import type { AgentMediaSource } from "../../../api/types/media";

export interface MediaDialogRequest {
  around: string | null;
  sources: AgentMediaSource[];
  title: string;
}
