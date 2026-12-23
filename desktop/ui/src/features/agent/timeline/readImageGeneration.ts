import type { AgentMediaReference } from "../../../api/types/media";
import type { ImageGenerationState } from "./ImageGenerationState";
import { asObject, num, parseObject, str } from "../../../domain/timeline/tools/jsonValues";

export const imageGenerationTool = "imageGeneration";

export function readImageGeneration(resultData: string | null, isError: boolean, media: AgentMediaReference[]): ImageGenerationState {
  const data = parseObject(resultData);
  const status = str(data, "status");
  const failure = asObject(data?.failure);
  if (str(failure, "type") === "usageLimitExceeded") {
    return { state: "usageLimit", resetsAt: num(failure, "resetsAt") };
  }

  if (status === "failed" || failure || isError) {
    return { state: "failed" };
  }

  if (status === "completed") {
    const image =
      media.find((entry) => entry.kind === "Image" && entry.sources.includes("Generated")) ?? media.find((entry) => entry.kind === "Image");
    return image ? { state: "done", image, revisedPrompt: str(data, "revisedPrompt") } : { state: "noImage" };
  }

  return { state: "inProgress" };
}
