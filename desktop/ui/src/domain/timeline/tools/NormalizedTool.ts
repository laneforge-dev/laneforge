import type { ToolDetail } from "./ToolDetail";

export interface NormalizedTool {
  name: string;
  label: string;
  target: string | null;
  isError: boolean;
  detail: ToolDetail;
}
