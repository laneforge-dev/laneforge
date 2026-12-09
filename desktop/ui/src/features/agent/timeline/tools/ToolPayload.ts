import type { AgentMediaReference } from "../../../../api/types/media";

export interface ToolPayload {
  name: string;
  input: string | null;
  result: string | null;
  resultData: string | null;
  isError: boolean;
  media?: AgentMediaReference[];
}
