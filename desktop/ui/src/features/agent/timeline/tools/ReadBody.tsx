import { t } from "@/i18n";
import type { LaneContext } from "../../../../domain/timeline/laneFiles";
import { FilePathLink } from "./FilePathLink";
import { FileContent } from "./FileContent";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";

interface ReadBodyProps {
  detail: Extract<ToolDetail, { kind: "read" }>;
  context: LaneContext | null;
}

export function ReadBody({ detail, context }: ReadBodyProps) {
  return (
    <div className="grid min-w-0 gap-1">
      <p className="m-0 flex min-w-0 items-center gap-2 text-xs text-muted-foreground">
        <FilePathLink path={detail.path} context={context} />
        {detail.range && <span className="flex-none">{detail.range}</span>}
      </p>
      {detail.output && <FileContent text={detail.output} path={detail.path} label={t("agent.timeline.tool.fileContent")} />}
    </div>
  );
}
