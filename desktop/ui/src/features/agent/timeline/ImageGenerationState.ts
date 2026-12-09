import type { AgentMediaReference } from "../../../api/types/media";

export type ImageGenerationState =
  | { state: "inProgress" }
  | { state: "done"; image: AgentMediaReference; revisedPrompt: string | null }
  | { state: "failed" }
  | { state: "usageLimit"; resetsAt: number | null }
  | { state: "noImage" };
