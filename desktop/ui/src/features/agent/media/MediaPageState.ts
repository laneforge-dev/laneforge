import type { AgentMedia } from "../../../api/types/media";

export interface MediaPageState {
  items: AgentMedia[];
  total: number;
  nextCursor: string | null;
}
