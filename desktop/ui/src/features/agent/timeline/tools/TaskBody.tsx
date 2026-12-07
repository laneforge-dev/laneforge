import { OutputBlock } from "./OutputBlock";
import type { ToolDetail } from "./ToolDetail";

interface TaskBodyProps {
  detail: Extract<ToolDetail, { kind: "task" }>;
}

export function TaskBody({ detail }: TaskBodyProps) {
  return (
    <div className="grid min-w-0 gap-1">
      {detail.agent && <p className="m-0 text-xs text-muted-foreground">Agent: {detail.agent}</p>}
      {detail.prompt && <OutputBlock text={detail.prompt} label="Task prompt" previewLines={8} />}
      {detail.output && <OutputBlock text={detail.output} label="Task result" />}
    </div>
  );
}
