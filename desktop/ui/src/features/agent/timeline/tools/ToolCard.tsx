import { useMemo } from "react";
import { Disclosure } from "../Disclosure";
import type { LaneContext } from "../laneFiles";
import { normalizeTool } from "./normalizeTool";
import type { NormalizedTool } from "./NormalizedTool";
import { RawPayload } from "./RawPayload";
import { toolBody } from "./toolBodies";
import { ToolMedia } from "./ToolMedia";
import { ToolHeader } from "./ToolHeader";
import type { ToolPayload } from "./ToolPayload";

interface ToolCardProps {
  payload: ToolPayload;
  context: LaneContext | null;
}

export function ToolCard({ payload, context }: ToolCardProps) {
  const tool = useMemo(
    () => normalizeTool(payload),
    [payload.name, payload.input, payload.result, payload.resultData, payload.isError]
  );
  const Body = toolBody(tool.detail.kind);
  return (
    <Disclosure
      tone={tool.isError ? "error" : "normal"}
      defaultOpen={opensByDefault(tool) || (payload.media ?? []).some((entry) => entry.kind === "Image" || entry.sources.includes("Written"))}
      summary={<ToolHeader tool={tool} context={context} />}
    >
      {payload.media && payload.media.length > 0 && <ToolMedia media={payload.media} />}
      <Body detail={tool.detail} context={context} />
      <RawPayload input={payload.input} result={payload.result} resultData={payload.resultData} />
    </Disclosure>
  );
}

function opensByDefault(tool: NormalizedTool): boolean {
  switch (tool.detail.kind) {
    case "edit":
      return tool.detail.files.some((file) => file.lines.length > 0);
    case "command":
      return Boolean(tool.detail.output);
    default:
      return false;
  }
}
