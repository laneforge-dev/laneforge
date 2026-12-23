import { Check } from "lucide-react";
import { t } from "@/i18n";
import { ChangeCounts } from "./ChangeCounts";
import type { ToolDetail } from "../../../../domain/timeline/tools/ToolDetail";

interface ToolHeaderFactsProps {
  detail: ToolDetail;
}

export function ToolHeaderFacts({ detail }: ToolHeaderFactsProps) {
  switch (detail.kind) {
    case "edit":
      return (
        <ChangeCounts
          added={detail.files.reduce((sum, file) => sum + file.added, 0)}
          removed={detail.files.reduce((sum, file) => sum + file.removed, 0)}
        />
      );
    case "command":
      return (
        <small className="inline-flex flex-none items-center gap-1 text-muted-foreground">
          {detail.exitCode === 0 && <Check className="size-3 text-good" aria-label={t("agent.timeline.tool.succeeded")} />}
          {detail.exitCode !== null && detail.exitCode !== 0 && <span className="text-destructive">{t("agent.timeline.tool.exit", { code: String(detail.exitCode) })}</span>}{" "}
          {detail.durationMs !== null && <span>{formatDuration(detail.durationMs)}</span>}
        </small>
      );
    case "read":
      return detail.range ? <small className="flex-none text-muted-foreground">{detail.range}</small> : null;
    case "search":
      return detail.matches !== null ? (
        <small className="flex-none text-muted-foreground">
          {detail.matches} {detail.matches === 1 ? detail.unit.replace(/s$/, "") : detail.unit}
          {detail.truncated && "+"}
        </small>
      ) : null;
    default:
      return null;
  }
}

function formatDuration(durationMs: number): string {
  return durationMs < 1000 ? `${durationMs} ms` : `${(durationMs / 1000).toFixed(1)} s`;
}
