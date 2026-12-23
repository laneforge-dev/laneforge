import { OutputBlock } from "./OutputBlock";
import { t } from "@/i18n";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";

interface TaskBodyProps {
  detail: Extract<ToolDetail, { kind: "task" }>;
}

export function TaskBody({ detail }: TaskBodyProps) {
  return (
    <div className="grid min-w-0 gap-1">
      {detail.agent && <p className="m-0 text-xs text-muted-foreground">{t("agent.timeline.tool.agent", { agent: detail.agent })}</p>}
      {detail.prompt && <OutputBlock text={detail.prompt} label={t("agent.timeline.tool.taskPrompt")} previewLines={8} />}
      {detail.output && <OutputBlock text={detail.output} label={t("agent.timeline.tool.taskResult")} />}
    </div>
  );
}
