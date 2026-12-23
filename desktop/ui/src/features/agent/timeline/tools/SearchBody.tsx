import { OutputBlock } from "./OutputBlock";
import { t } from "@/i18n";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";

interface SearchBodyProps {
  detail: Extract<ToolDetail, { kind: "search" }>;
}

export function SearchBody({ detail }: SearchBodyProps) {
  return (
    <div className="grid min-w-0 gap-1">
      <p className="m-0 flex min-w-0 flex-wrap gap-x-3 text-xs text-muted-foreground">
        <span className="font-mono text-text">{detail.query}</span>
        {detail.scope && <span className="truncate font-mono">{t("agent.timeline.tool.inPath", { path: detail.scope })}</span>}
        {detail.truncated && <span>{t("agent.timeline.tool.truncated")}</span>}
      </p>
      {detail.output ? <OutputBlock text={detail.output} label={t("agent.timeline.tool.searchResults")} /> : <p className="m-0 text-xs text-muted-foreground">{t("agent.timeline.tool.noResults")}</p>}
    </div>
  );
}
