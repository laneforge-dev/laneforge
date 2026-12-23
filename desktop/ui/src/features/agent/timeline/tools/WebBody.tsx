import { t } from "@/i18n";
import { OutputBlock } from "./OutputBlock";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";

interface WebBodyProps {
  detail: Extract<ToolDetail, { kind: "web" }>;
}

export function WebBody({ detail }: WebBodyProps) {
  return (
    <div className="grid min-w-0 gap-1">
      <p className="m-0 flex min-w-0 flex-wrap gap-x-3 text-xs text-muted-foreground">
        <span className="font-mono [word-break:break-all] text-text">{detail.target}</span>
        {detail.detail && <span>{detail.detail}</span>}
      </p>
      {detail.output && <OutputBlock text={detail.output} label={t("agent.timeline.tool.webResult")} />}
    </div>
  );
}
